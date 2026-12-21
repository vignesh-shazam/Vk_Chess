/**
 * Chess Realms 3D — Authoritative Match Service
 *
 * Entry point. Creates the WebSocket server and wires up the matchmaking
 * queue, session manager and move validator.
 */

require('dotenv').config();

const { WebSocketServer } = require('ws');
const { MatchmakingQueue }  = require('./matchmaking/queue');
const { SessionManager }    = require('./session/sessionManager');
const { handleMessage }     = require('./session/messageHandler');
const { verifyToken }       = require('./middleware/auth');

const PORT = parseInt(process.env.PORT ?? '8080', 10);

const wss = new WebSocketServer({ port: PORT });

const queue   = new MatchmakingQueue();
const sessions = new SessionManager();

console.log(`[MatchService] Listening on ws://0.0.0.0:${PORT}`);

wss.on('connection', (ws, req) => {
  const ip = req.socket.remoteAddress;
  console.log(`[MatchService] New connection from ${ip}`);

  ws.isAlive = true;
  ws.on('pong', () => { ws.isAlive = true; });

  ws.on('message', async (data) => {
    try {
      const msg = JSON.parse(data.toString());
      await handleMessage(ws, msg, queue, sessions);
    } catch (err) {
      console.error('[MatchService] Message parse error:', err.message);
      safeSend(ws, { type: 'error', code: 'parse_error', message: 'Invalid JSON' });
    }
  });

  ws.on('close', () => {
    sessions.handleDisconnect(ws, queue);
  });

  ws.on('error', (err) => {
    console.error(`[MatchService] WS error from ${ip}: ${err.message}`);
  });
});

// Heartbeat — terminate silent connections every 30s
const heartbeat = setInterval(() => {
  wss.clients.forEach((ws) => {
    if (!ws.isAlive) { ws.terminate(); return; }
    ws.isAlive = false;
    ws.ping();
  });
}, 30_000);

wss.on('close', () => clearInterval(heartbeat));

function safeSend(ws, obj) {
  if (ws.readyState === 1) ws.send(JSON.stringify(obj));
}

module.exports = { wss };
