/**
 * MatchSession — owns a single live game between two players.
 *
 * Authoritative for:
 *   - Move legality (via ServerChessEngine)
 *   - Clocks (server-timed, not client-reported)
 *   - Game result
 *   - Reconnect window
 */

const { ServerChessEngine } = require('../chess/chessRules');
const { createClient }      = require('@supabase/supabase-js');

const TIME_CONTROLS = {
  Bullet1:    60,
  Blitz3:     180,
  Blitz5:     300,
  Rapid10:    600,
  Classical30: 1800
};

const RECONNECT_TIMEOUT_MS =
  parseInt(process.env.RECONNECT_TIMEOUT_SECONDS ?? '30', 10) * 1000;

function safeSend(ws, obj) {
  if (ws && ws.readyState === 1) ws.send(JSON.stringify(obj));
}

class MatchSession {
  constructor(matchId, whiteWs, whiteId, whiteUsername,
              blackWs,  blackId,  blackUsername, timeControl) {
    this.matchId       = matchId;
    this.timeControl   = timeControl;

    this._players = {
      white: { ws: whiteWs, userId: whiteId, username: whiteUsername,
               connected: true, clockSecs: TIME_CONTROLS[timeControl] ?? 300 },
      black: { ws: blackWs, userId: blackId, username: blackUsername,
               connected: true, clockSecs: TIME_CONTROLS[timeControl] ?? 300 }
    };

    this._engine      = new ServerChessEngine();
    this._isActive    = false;
    this._lastMovedAt = null;
    this._clockTimer  = null;
    this._reconnectTimers = { white: null, black: null };
    this._pendingDrawOfferBy = null;

    // Rate limiting: timestamps of recent move requests per player
    this._moveTimestamps = { white: [], black: [] };

    this._start();
  }

  // ------------------------------------------------------------------ //
  //  Initialisation
  // ------------------------------------------------------------------ //

  _start() {
    const { white, black } = this._players;
    const startFen = this._engine.fen;

    // Notify both players
    const matchFoundMsg = {
      type:          'match_found',
      matchId:       this.matchId,
      whitePlayerId: white.userId,
      blackPlayerId: black.userId,
      whiteUsername: white.username,
      blackUsername: black.username,
      timeControl:   this.timeControl
    };
    safeSend(white.ws, matchFoundMsg);
    safeSend(black.ws, matchFoundMsg);

    const startMsg = {
      type:           'match_start',
      matchId:        this.matchId,
      fen:            startFen,
      whiteClockSecs: white.clockSecs,
      blackClockSecs: black.clockSecs
    };
    safeSend(white.ws, startMsg);
    safeSend(black.ws, startMsg);

    this._isActive    = true;
    this._lastMovedAt = Date.now();
    this._startClockTimer();

    console.log(`[Session] Match ${this.matchId} started: ${white.username} vs ${black.username}`);
  }

  // ------------------------------------------------------------------ //
  //  Move handling
  // ------------------------------------------------------------------ //

  handleMove(userId, uciMove, requestId) {
    if (!this._isActive) return;

    const side    = this._getSide(userId);
    if (!side)    return;
    const isWhite = side === 'white';

    // Validate turn
    const expectedTurn = this._engine.turn === 'w' ? 'white' : 'black';
    if (side !== expectedTurn) {
      safeSend(this._players[side].ws, {
        type: 'move_rejected', matchId: this.matchId,
        reason: 'not_your_turn', requestId
      });
      return;
    }

    // Rate limit: max 2 move requests per second per player
    const now = Date.now();
    const recent = this._moveTimestamps[side].filter(t => now - t < 1000);
    this._moveTimestamps[side] = recent;
    if (recent.length >= 2) {
      safeSend(this._players[side].ws, {
        type: 'move_rejected', matchId: this.matchId,
        reason: 'rate_limited', requestId
      });
      return;
    }
    this._moveTimestamps[side].push(now);

    // Apply move
    const result = this._engine.applyMove(uciMove);
    if (!result.ok) {
      safeSend(this._players[side].ws, {
        type: 'move_rejected', matchId: this.matchId,
        reason: result.reason, requestId
      });
      return;
    }

    // Update clocks and clear any pending draw offer
    this._pendingDrawOfferBy = null;
    const elapsed = (now - this._lastMovedAt) / 1000;
    this._players[side].clockSecs = Math.max(0, this._players[side].clockSecs - elapsed);
    this._lastMovedAt = now;

    const { white, black } = this._players;

    // Confirm to mover
    safeSend(this._players[side].ws, {
      type:           'move_confirmed',
      matchId:        this.matchId,
      uciMove,
      fenAfter:       result.fenAfter,
      whiteClockSecs: white.clockSecs,
      blackClockSecs: black.clockSecs,
      requestId
    });

    // Broadcast to opponent
    const opponentSide = side === 'white' ? 'black' : 'white';
    safeSend(this._players[opponentSide].ws, {
      type:           'opponent_move',
      matchId:        this.matchId,
      uciMove,
      fenAfter:       result.fenAfter,
      whiteClockSecs: white.clockSecs,
      blackClockSecs: black.clockSecs
    });

    // Check for game over
    if (this._engine.isGameOver) {
      this._endGame(this._engine.getResult(), 'checkmate');
    }
  }

  // ------------------------------------------------------------------ //
  //  Resign / draw
  // ------------------------------------------------------------------ //

  handleResign(userId) {
    const side = this._getSide(userId);
    if (!side) return;
    const result = side === 'white' ? 'BlackWins' : 'WhiteWins';
    this._endGame(result, 'resign');
  }

  handleDrawOffer(userId) {
    if (!this._isActive) return;
    const side = this._getSide(userId);
    if (!side) return;
    this._pendingDrawOfferBy = side;
    const opponent = side === 'white' ? 'black' : 'white';
    safeSend(this._players[opponent].ws, {
      type: 'draw_offered', matchId: this.matchId
    });
  }

  handleDrawAccept(userId) {
    if (!this._isActive) return;
    const side = this._getSide(userId);
    if (!side || !this._pendingDrawOfferBy || this._pendingDrawOfferBy === side) return;
    this._pendingDrawOfferBy = null;
    this._endGame('Draw', 'draw');
  }

  // ------------------------------------------------------------------ //
  //  Disconnect / reconnect
  // ------------------------------------------------------------------ //

  handleDisconnect(userId) {
    const side = this._getSide(userId);
    if (!side) return;

    this._players[side].connected = false;

    const opponent = side === 'white' ? 'black' : 'white';
    safeSend(this._players[opponent].ws, {
      type: 'opponent_disconnected', matchId: this.matchId
    });

    // Start reconnect timer
    this._reconnectTimers[side] = setTimeout(() => {
      if (!this._players[side].connected)
        this._endGame(side === 'white' ? 'BlackWins' : 'WhiteWins', 'abandoned');
    }, RECONNECT_TIMEOUT_MS);
  }

  handleReconnect(userId, ws) {
    const side = this._getSide(userId);
    if (!side) return false;

    // Clear reconnect timer
    clearTimeout(this._reconnectTimers[side]);
    this._players[side].ws        = ws;
    this._players[side].connected = true;

    const opponent = side === 'white' ? 'black' : 'white';
    safeSend(this._players[opponent].ws, {
      type: 'opponent_reconnected', matchId: this.matchId
    });

    // Send state sync
    const { white, black } = this._players;
    safeSend(ws, {
      type:           'state_sync',
      matchId:        this.matchId,
      fen:            this._engine.fen,
      moveHistoryUCI: '', // full history omitted for brevity
      whiteClockSecs: white.clockSecs,
      blackClockSecs: black.clockSecs,
      isWhiteTurn:    this._engine.turn === 'w'
    });

    return true;
  }

  hasPlayer(userId) {
    return this._players.white.userId === userId ||
           this._players.black.userId === userId;
  }

  // ------------------------------------------------------------------ //
  //  Game over
  // ------------------------------------------------------------------ //

  async _endGame(result, reason) {
    if (!this._isActive) return;
    this._isActive = false;
    this._stopClockTimer();

    const { white, black } = this._players;
    const winnerPlayerId =
      result === 'WhiteWins' ? white.userId :
      result === 'BlackWins' ? black.userId : null;

    const gameOverMsg = {
      type:            'game_over',
      matchId:         this.matchId,
      result,
      reason,
      winnerPlayerId,
      whiteRatingAfter: 1200, // TODO: ELO calculation in Phase 14
      blackRatingAfter: 1200
    };

    safeSend(white.ws, gameOverMsg);
    safeSend(black.ws, gameOverMsg);

    // Persist to Supabase
    await this._persistResult(result, reason, winnerPlayerId);

    console.log(`[Session] Match ${this.matchId} ended: ${result} (${reason})`);
  }

  async _persistResult(result, reason, winnerPlayerId) {
    try {
      const supabase = require('@supabase/supabase-js').createClient(
        process.env.SUPABASE_URL,
        process.env.SUPABASE_SERVICE_ROLE_KEY
      );
      await supabase.from('match_records').insert({
        match_id:         this.matchId,
        white_player_id:  this._players.white.userId,
        black_player_id:  this._players.black.userId,
        time_control:     this.timeControl,
        final_fen:        this._engine.fen,
        result,
        end_reason:       reason,
        winner_player_id: winnerPlayerId,
        ended_at:         new Date().toISOString()
      });
    } catch (err) {
      console.error(`[Session] Failed to persist match ${this.matchId}:`, err.message);
    }
  }

  // ------------------------------------------------------------------ //
  //  Clock timer
  // ------------------------------------------------------------------ //

  _startClockTimer() {
    this._clockTimer = setInterval(() => {
      if (!this._isActive) return;

      const side    = this._engine.turn === 'w' ? 'white' : 'black';
      const elapsed = (Date.now() - this._lastMovedAt) / 1000;
      const remaining = this._players[side].clockSecs - elapsed;

      if (remaining <= 0) {
        // Timeout
        const loser  = side;
        const result = loser === 'white' ? 'BlackWins' : 'WhiteWins';
        this._endGame(result, 'timeout');
      }
    }, 1000);
  }

  _stopClockTimer() {
    clearInterval(this._clockTimer);
  }

  // ------------------------------------------------------------------ //
  //  Helpers
  // ------------------------------------------------------------------ //

  _getSide(userId) {
    if (this._players.white.userId === userId) return 'white';
    if (this._players.black.userId === userId) return 'black';
    return null;
  }
}

module.exports = { MatchSession };
