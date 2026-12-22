/**
 * RoomSession — manages a private room from creation through match end.
 *
 * Security enforced here:
 *   - Room codes are server-generated (crypto.randomBytes), not client-supplied.
 *   - Only the host can start the match.
 *   - Join is rejected if: room full, room expired, invalid code, same player twice.
 *   - Rematch creates a new MatchSession — the room persists.
 */

const { randomBytes, randomUUID } = require('crypto');
const { ServerChessEngine }       = require('../chess/chessRules');

const ROOM_EXPIRY_MS = 60 * 60 * 1000; // 1 hour

function generateRoomCode() {
  // 6-char uppercase alphanumeric, excluding ambiguous chars (0,O,1,I)
  const chars = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
  let code = '';
  const bytes = randomBytes(6);
  for (const b of bytes) code += chars[b % chars.length];
  return code;
}

function safeSend(ws, obj) {
  if (ws && ws.readyState === 1) ws.send(JSON.stringify(obj));
}

class RoomSession {
  constructor(roomId, hostWs, hostId, hostUsername, timeControl, colorChoice) {
    this.roomId       = roomId;
    this.roomCode     = generateRoomCode();
    this.timeControl  = timeControl;
    this.colorChoice  = colorChoice;   // 'White' | 'Black' | 'Random'
    this.expiresAt    = new Date(Date.now() + ROOM_EXPIRY_MS);

    this._host  = { ws: hostWs,  userId: hostId,  username: hostUsername,  ready: false };
    this._guest = null;

    this._matchSession = null;
    this._rematchCount = 0;

    // Expire the room if no guest joins within the window
    this._expiryTimer = setTimeout(() => this._expire(), ROOM_EXPIRY_MS);

    // Notify host
    safeSend(hostWs, {
      type:         'room_created',
      roomId:       this.roomId,
      roomCode:     this.roomCode,
      hostPlayerId: hostId,
      hostUsername,
      timeControl,
      expiresAt:    this.expiresAt.toISOString()
    });

    console.log(`[Room] ${hostUsername} created room ${this.roomCode} (${timeControl})`);
  }

  // ------------------------------------------------------------------ //
  //  Join / leave
  // ------------------------------------------------------------------ //

  join(guestWs, guestId, guestUsername) {
    if (this._guest) {
      safeSend(guestWs, { type: 'room_error', code: 'room_full', message: 'Room is full' });
      return false;
    }
    if (guestId === this._host.userId) {
      safeSend(guestWs, { type: 'room_error', code: 'self_join', message: 'Cannot join your own room' });
      return false;
    }
    if (new Date() > this.expiresAt) {
      safeSend(guestWs, { type: 'room_error', code: 'room_expired', message: 'Room has expired' });
      return false;
    }

    this._guest = { ws: guestWs, userId: guestId, username: guestUsername, ready: false };

    // Notify guest
    safeSend(guestWs, {
      type:           'room_joined',
      roomId:         this.roomId,
      roomCode:       this.roomCode,
      hostPlayerId:   this._host.userId,
      hostUsername:   this._host.username,
      guestPlayerId:  guestId,
      guestUsername,
      timeControl:    this.timeControl,
      hostColorChoice: this.colorChoice,
      hostReady:      this._host.ready
    });

    // Notify host
    safeSend(this._host.ws, {
      type:          'guest_joined',
      roomId:        this.roomId,
      guestPlayerId: guestId,
      guestUsername
    });

    console.log(`[Room] ${guestUsername} joined room ${this.roomCode}`);
    return true;
  }

  leave(userId) {
    if (this._host.userId === userId) {
      // Host left — notify guest, close room
      if (this._guest)
        safeSend(this._guest.ws, { type: 'host_disconnected', roomId: this.roomId });
      return 'host_left';
    }
    if (this._guest?.userId === userId) {
      safeSend(this._host.ws, { type: 'guest_left', roomId: this.roomId });
      this._guest = null;
      return 'guest_left';
    }
    return 'not_found';
  }

  // ------------------------------------------------------------------ //
  //  Ready state
  // ------------------------------------------------------------------ //

  setReady(userId, ready) {
    const player = this._getPlayer(userId);
    if (!player) return;

    player.ready = ready;
    const bothReady = this._host.ready && (this._guest?.ready ?? false);

    this._broadcast({
      type:      'player_ready',
      roomId:    this.roomId,
      playerId:  userId,
      ready,
      bothReady
    });
  }

  // ------------------------------------------------------------------ //
  //  Color choice (host only)
  // ------------------------------------------------------------------ //

  chooseColor(userId, colorChoice) {
    if (userId !== this._host.userId) return;
    this.colorChoice = colorChoice;
    this._broadcast({ type: 'color_chosen', roomId: this.roomId, colorChoice });
  }

  // ------------------------------------------------------------------ //
  //  Start match
  // ------------------------------------------------------------------ //

  startMatch(userId, sessions) {
    if (userId !== this._host.userId) {
      safeSend(this._host.ws, { type: 'room_error', code: 'not_host', message: 'Only host can start' });
      return null;
    }
    if (!this._guest) {
      safeSend(this._host.ws, { type: 'room_error', code: 'no_guest', message: 'Waiting for guest' });
      return null;
    }
    if (!this._host.ready || !this._guest.ready) {
      safeSend(this._host.ws, { type: 'room_error', code: 'not_ready', message: 'Both players must be ready' });
      return null;
    }

    return this._createMatch(sessions);
  }

  _createMatch(sessions) {
    // Resolve colors
    let whitePlayer, blackPlayer;
    if (this.colorChoice === 'White') {
      whitePlayer = this._host; blackPlayer = this._guest;
    } else if (this.colorChoice === 'Black') {
      whitePlayer = this._guest; blackPlayer = this._host;
    } else {
      // Random
      if (Math.random() < 0.5) {
        whitePlayer = this._host; blackPlayer = this._guest;
      } else {
        whitePlayer = this._guest; blackPlayer = this._host;
      }
    }

    const matchId = randomUUID();
    const engine  = new ServerChessEngine();

    this._broadcast({
      type:           'room_match_start',
      roomId:         this.roomId,
      matchId,
      whitePlayerId:  whitePlayer.userId,
      blackPlayerId:  blackPlayer.userId,
      fen:            engine.fen,
      whiteClockSecs: this._getClockSecs(),
      blackClockSecs: this._getClockSecs()
    });

    return { matchId, whitePlayer, blackPlayer };
  }

  // ------------------------------------------------------------------ //
  //  Rematch
  // ------------------------------------------------------------------ //

  requestRematch(userId) {
    const opponent = this._getOpponent(userId);
    if (opponent) safeSend(opponent.ws, { type: 'rematch_requested', roomId: this.roomId });
  }

  acceptRematch(userId, sessions) {
    this._host.ready  = false;
    this._guest.ready = false;
    this._rematchCount++;
    return this._createMatch(sessions);
  }

  declineRematch(userId) {
    const opponent = this._getOpponent(userId);
    if (opponent) safeSend(opponent.ws, { type: 'rematch_declined', roomId: this.roomId });
  }

  // ------------------------------------------------------------------ //
  //  Helpers
  // ------------------------------------------------------------------ //

  hasPlayer(userId) {
    return this._host.userId === userId || this._guest?.userId === userId;
  }

  _getPlayer(userId) {
    if (this._host.userId === userId)  return this._host;
    if (this._guest?.userId === userId) return this._guest;
    return null;
  }

  _getOpponent(userId) {
    if (this._host.userId === userId)  return this._guest;
    if (this._guest?.userId === userId) return this._host;
    return null;
  }

  _broadcast(obj) {
    safeSend(this._host.ws, obj);
    if (this._guest) safeSend(this._guest.ws, obj);
  }

  _getClockSecs() {
    const map = { Bullet1: 60, Blitz3: 180, Blitz5: 300, Rapid10: 600, Classical30: 1800 };
    return map[this.timeControl] ?? 300;
  }

  _expire() {
    this._broadcast({ type: 'room_expired', roomId: this.roomId });
    console.log(`[Room] Room ${this.roomCode} expired.`);
  }
}

module.exports = { RoomSession };
