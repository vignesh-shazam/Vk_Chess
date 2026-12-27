/**
 * Chess Realms 3D — Authoritative Match Service & Billing API
 *
 * Entry point. Creates an HTTP server for health checks and billing verification
 * (`POST /billing/verify`), and attaches the WebSocketServer on the same port
 * for matchmaking and authoritative match sessions.
 */

require('dotenv').config();

const http                = require('http');
const { WebSocketServer } = require('ws');
const { MatchmakingQueue }  = require('./matchmaking/queue');
const { SessionManager }    = require('./session/sessionManager');
const { handleMessage }     = require('./session/messageHandler');
const { verifyPurchase }    = require('./billing/verifyPurchase');

const PORT              = parseInt(process.env.PORT ?? '8080', 10);
const MAX_HTTP_BODY     = 64 * 1024;
const RATE_WINDOW_MS    = 60_000;
const RATE_MAX_REQUESTS = 20;

const billingRateMap = new Map();

function isRateLimited(ip) {
  const now = Date.now();
  if (billingRateMap.size > 1000) {
    for (const [k, v] of billingRateMap) {
      if (now > v.resetAt) billingRateMap.delete(k);
    }
  }
  const entry = billingRateMap.get(ip);
  if (!entry || now > entry.resetAt) {
    billingRateMap.set(ip, { count: 1, resetAt: now + RATE_WINDOW_MS });
    return false;
  }
  entry.count += 1;
  return entry.count > RATE_MAX_REQUESTS;
}

function sendJson(res, statusCode, body) {
  res.writeHead(statusCode, { 'Content-Type': 'application/json' });
  res.end(JSON.stringify(body));
}

function readJsonBody(req) {
  return new Promise((resolve, reject) => {
    let size = 0;
    const chunks = [];
    req.on('data', (chunk) => {
      size += chunk.length;
      if (size > MAX_HTTP_BODY) {
        reject(new Error('payload_too_large'));
        req.destroy();
        return;
      }
      chunks.push(chunk);
    });
    req.on('end', () => {
      try {
        const raw = Buffer.concat(chunks).toString('utf8');
        resolve(raw ? JSON.parse(raw) : {});
      } catch {
        reject(new Error('invalid_json'));
      }
    });
    req.on('error', reject);
  });
}

const server = http.createServer(async (req, res) => {
  const path = (req.url || '/').split('?')[0];
  const ip = req.socket?.remoteAddress || 'unknown';

  if (req.method === 'GET' && path === '/health') {
    return sendJson(res, 200, { ok: true });
  }

  if (req.method === 'POST' && (path === '/billing/verify' || path === '/verify-purchase')) {
    if (isRateLimited(ip)) {
      return sendJson(res, 429, { valid: false, reason: 'rate_limited' });
    }
    try {
      req.body = await readJsonBody(req);
    } catch (err) {
      const code = err.message === 'payload_too_large' ? 413 : 400;
      return sendJson(res, code, { valid: false, reason: err.message });
    }

    const resAdapter = {
      status(statusCode) {
        return {
          json(payload) {
            sendJson(res, statusCode, payload);
          }
        };
      }
    };

    try {
      await verifyPurchase(req, resAdapter);
    } catch (err) {
      console.error('[MatchService] Billing handler error:', err.message);
      if (!res.headersSent) {
        sendJson(res, 500, { valid: false, reason: 'internal_error' });
      }
    }
    return;
  }

  sendJson(res, 404, { error: 'not_found' });
});

const wss = new WebSocketServer({ server, maxPayload: 64 * 1024 });

const queue    = new MatchmakingQueue();
const sessions = new SessionManager();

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

if (require.main === module) {
  server.listen(PORT, '0.0.0.0', () => {
    console.log(`[MatchService] Listening on http/ws://0.0.0.0:${PORT}`);
  });
}

function safeSend(ws, obj) {
  if (ws.readyState === 1) ws.send(JSON.stringify(obj));
}

module.exports = { server, wss };
