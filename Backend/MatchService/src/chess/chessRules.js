/**
 * Server-side chess rule validation.
 *
 * Uses the chess.js library as the authoritative server-side rules engine.
 * Fails closed: if chess.js is missing or cannot load, module initialization
 * throws rather than silently accepting illegal moves.
 *
 * chess.js license: MIT — compatible with commercial use.
 */

const { Chess } = require('chess.js');

const UCI_MOVE_RE = /^[a-h][1-8][a-h][1-8][qrbn]?$/;

class ServerChessEngine {
  constructor(fen) {
    this._chess = new Chess(fen);
    this._fen   = this._chess.fen();
  }

  /**
   * Attempt a UCI move. Returns { ok: true, fenAfter, uciMove } on success,
   * or { ok: false, reason } on any invalid/illegal move.
   */
  applyMove(uciMove) {
    if (typeof uciMove !== 'string' || !UCI_MOVE_RE.test(uciMove)) {
      return { ok: false, reason: 'invalid_move_format' };
    }

    try {
      const from  = uciMove.slice(0, 2);
      const to    = uciMove.slice(2, 4);
      const promo = uciMove.length === 5 ? uciMove[4] : undefined;

      const result = this._chess.move({ from, to, promotion: promo });
      if (!result) return { ok: false, reason: 'illegal_move' };

      this._fen = this._chess.fen();
      return { ok: true, fenAfter: this._fen, uciMove };
    } catch {
      return { ok: false, reason: 'illegal_move' };
    }
  }

  get fen()         { return this._fen; }
  get isGameOver()  { return this._chess.isGameOver(); }
  get isCheckmate() { return this._chess.isCheckmate(); }
  get isStalemate() { return this._chess.isStalemate(); }
  get isDraw()      { return this._chess.isDraw(); }
  get turn()        { return this._chess.turn(); } // 'w' or 'b'

  getResult() {
    if (this._chess.isCheckmate()) {
      return this._chess.turn() === 'w' ? 'BlackWins' : 'WhiteWins';
    }
    if (this._chess.isStalemate()) return 'Stalemate';
    if (this._chess.isDraw())      return 'Draw';
    return null;
  }
}

module.exports = { ServerChessEngine, UCI_MOVE_RE };
