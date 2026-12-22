/**
 * SessionManager — tracks all live MatchSessions and maps WebSocket
 * connections to player IDs and sessions.
 */

class SessionManager {
  constructor() {
    // Map<matchId, MatchSession>
    this._sessions = new Map();
    // Map<ws, { userId, matchId }>
    this._wsMap    = new Map();
  }

  registerSession(session) {
    this._sessions.set(session.matchId, session);
  }

  registerPlayer(ws, userId, matchId) {
    this._wsMap.set(ws, { userId, matchId });
  }

  getSessionByMatchId(matchId) {
    return this._sessions.get(matchId) ?? null;
  }

  getSessionForWs(ws) {
    const entry = this._wsMap.get(ws);
    if (!entry) return null;
    return this._sessions.get(entry.matchId) ?? null;
  }

  getUserIdForWs(ws) {
    return this._wsMap.get(ws)?.userId ?? null;
  }

  handleDisconnect(ws, queue) {
    const entry = this._wsMap.get(ws);
    if (!entry) return;

    const { userId, matchId } = entry;
    this._wsMap.delete(ws);

    // Remove from queue if waiting
    queue.dequeue(userId);

    // Notify session
    if (matchId) {
      const session = this._sessions.get(matchId);
      if (session) session.handleDisconnect(userId);
    }
  }

  endSession(matchId) {
    this._sessions.delete(matchId);
  }
}

module.exports = { SessionManager };
