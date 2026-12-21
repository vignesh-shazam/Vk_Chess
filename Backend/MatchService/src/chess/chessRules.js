/**
 * Server-side chess rule validation.
 *
 * Uses the chess.js library for move legality. This is the authoritative
 * rules engine on the server — the client's ChessEngine is only used for
 * move highlighting and pre-validation, never for final authority.
 *
 * chess.js license: MIT — compatible with commercial use.
 * Install: npm install chess.js
 *
 * SETUP: run `npm install` in Backend/MatchService/ before starting the server.
 */

let Chess;
try {
  ({ Chess } = require('chess.js'));
} catch {
  // chess.js not installed yet — use stub that accepts all moves for dev
  console.warn('[ChessRules] chess.js not installed. All moves accepted (dev mode).');
  Chess = null;
}

class ServerChessEngine {
  constructor(fen) {
    this._chess = Chess ? new Chess(fen) : null;
    this._fen   = fen ?? 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1';
  }

  /**
   * Attempt a UCI move. Returns { ok, fenAfter, uciMove } on success,
   * { ok: false, reason } on failure.
   */
  applyMove(uciMove) {
    if (!this._chess) {
      // Dev stub — accept all moves
      return { ok: true, fenAfter: this._fen, uciMove };
    }

    try {
      const from = uciMove.slice(0, 2);
      const to   = uciMove.slice(2, 4);
      const promo = uciMove.length === 5 ? uciMove[4] : undefined;

      const result = this._chess.move({ from, to, promotion: promo });
      if (!result) return { ok: false, reason: 'illegal_move' };

      this._fen = this._chess.fen();
      return { ok: true, fenAfter: this._fen, uciMove };
    } catch (err) {
      return { ok: false, reason: err.message };
    }
  }

  get fen()         { return this._fen; }
  get isGameOver()  { return this._chess?.isGameOver()  ?? false; }
  get isCheckmate() { return this._chess?.isCheckmate() ?? false; }
  get isStalemate() { return this._chess?.isStalemate() ?? false; }
  get isDraw()      { return this._chess?.isDraw()      ?? false; }
  get turn()        { return this._chess?.turn() ?? 'w'; }   // 'w' or 'b'

  getResult() {
    if (!this._chess) return null;
    if (this._chess.isCheckmate())
      return this._chess.turn() === 'w' ? 'BlackWins' : 'WhiteWins';
    if (this._chess.isStalemate()) return 'Stalemate';
    if (this._chess.isDraw())      return 'Draw';
    return null;
  }
}

module.exports = { ServerChessEngine };
