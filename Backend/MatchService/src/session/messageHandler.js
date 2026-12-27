/**
 * Routes incoming WebSocket messages to the appropriate handler.
 * All game-state changes go through MatchSession which is authoritative.
 */

const { verifyToken } = require('../middleware/auth');

async function handleMessage(ws, msg, queue, sessions) {
  const type = msg?.type;
  if (!type) return safeSend(ws, { type: 'error', code: 'missing_type', message: 'No type field' });

  switch (type) {

    case 'join_queue': {
      const { playerId, accessToken, timeControl } = msg;

      // Always verify token server-side — ignore client-reported playerId
      let verified;
      try {
        verified = await verifyToken(accessToken);
      } catch (err) {
        return safeSend(ws, { type: 'error', code: 'auth_failed', message: err.message });
      }

      const userId   = verified.userId;
      const username = verified.email?.split('@')[0] ?? userId.slice(0, 8);

      sessions.registerPlayer(ws, userId, null);

      const session = queue.enqueue(ws, userId, username, timeControl ?? 'Blitz5');
      if (session) {
        sessions.registerSession(session);
        // Update ws → matchId mapping for both players
        sessions.registerPlayer(session._players.white.ws,
          session._players.white.userId, session.matchId);
        sessions.registerPlayer(session._players.black.ws,
          session._players.black.userId, session.matchId);
      } else {
        safeSend(ws, { type: 'queued', timeControl });
      }
      break;
    }

    case 'leave_queue': {
      const userId = sessions.getUserIdForWs(ws);
      if (userId) queue.dequeue(userId);
      break;
    }

    case 'make_move': {
      const userId = sessions.getUserIdForWs(ws);
      if (!userId) return safeSend(ws, { type: 'error', code: 'unauthorized', message: 'Not authenticated' });

      const { matchId, uciMove, requestId } = msg;
      const session = sessions.getSessionByMatchId(matchId);
      if (!session) return safeSend(ws, { type: 'error', code: 'no_session', message: 'Match not found' });

      session.handleMove(userId, uciMove, requestId);
      break;
    }

    case 'resign': {
      const userId = sessions.getUserIdForWs(ws);
      if (!userId) return safeSend(ws, { type: 'error', code: 'unauthorized', message: 'Not authenticated' });
      const session = sessions.getSessionForWs(ws);
      if (!session) return;
      session.handleResign(userId);
      break;
    }

    case 'offer_draw': {
      const userId = sessions.getUserIdForWs(ws);
      if (!userId) return safeSend(ws, { type: 'error', code: 'unauthorized', message: 'Not authenticated' });
      const session = sessions.getSessionForWs(ws);
      if (!session) return;
      session.handleDrawOffer(userId);
      break;
    }

    case 'accept_draw': {
      const userId = sessions.getUserIdForWs(ws);
      if (!userId) return safeSend(ws, { type: 'error', code: 'unauthorized', message: 'Not authenticated' });
      const session = sessions.getSessionForWs(ws);
      if (!session) return;
      session.handleDrawAccept(userId);
      break;
    }

    case 'reconnect': {
      const { matchId, accessToken } = msg;
      let verified;
      try {
        verified = await verifyToken(accessToken);
      } catch (err) {
        return safeSend(ws, { type: 'error', code: 'auth_failed', message: err.message });
      }

      const session = sessions.getSessionByMatchId(matchId);
      if (!session) return safeSend(ws, { type: 'error', code: 'no_session', message: 'Match not found or expired' });

      const ok = session.handleReconnect(verified.userId, ws);
      if (!ok) safeSend(ws, { type: 'error', code: 'reconnect_failed', message: 'Could not rejoin match' });
      else sessions.registerPlayer(ws, verified.userId, matchId);
      break;
    }

    case 'ping': {
      safeSend(ws, { type: 'pong', timestamp: msg.timestamp, serverTime: Date.now() });
      break;
    }

    default:
      safeSend(ws, { type: 'error', code: 'unknown_type', message: `Unknown type: ${type}` });
  }
}

function safeSend(ws, obj) {
  if (ws.readyState === 1) ws.send(JSON.stringify(obj));
}

module.exports = { handleMessage };
