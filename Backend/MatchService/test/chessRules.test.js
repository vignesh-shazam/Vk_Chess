/**
 * Server-side chess move validation regression tests (real chess.js).
 * Run: npm test (from Backend/MatchService/)
 */

const { ServerChessEngine } = require('../src/chess/chessRules');

describe('ServerChessEngine (real chess.js enforcement)', () => {
  test('rejects blatantly illegal moves (e1e8, a1h8) without mutating FEN', () => {
    const eng = new ServerChessEngine();
    const initialFen = eng.fen;

    expect(eng.applyMove('e1e8').ok).toBe(false);
    expect(eng.applyMove('a1h8').ok).toBe(false);
    expect(eng.fen).toBe(initialFen);
    expect(eng.turn).toBe('w');
  });

  test('rejects non-string and malformed UCI moves', () => {
    const eng = new ServerChessEngine();
    expect(eng.applyMove(null).ok).toBe(false);
    expect(eng.applyMove('').ok).toBe(false);
    expect(eng.applyMove('e2e4x').ok).toBe(false);
    expect(eng.applyMove('e2e4; DROP TABLE').ok).toBe(false);
    expect(eng.applyMove('z9z1').ok).toBe(false);
  });

  test('accepts legal opening moves, enforces turn order, and rejects wrong-turn move', () => {
    const eng = new ServerChessEngine();
    expect(eng.applyMove('e2e4').ok).toBe(true);
    expect(eng.turn).toBe('b');
    expect(eng.applyMove('d2d4').ok).toBe(false);
    expect(eng.applyMove('e7e5').ok).toBe(true);
    expect(eng.turn).toBe('w');
  });

  test('rejects moves leaving own king in check (pin)', () => {
    const eng = new ServerChessEngine('4r2k/8/8/8/8/8/4R3/4K3 w - - 0 1');
    expect(eng.applyMove('e2d2').ok).toBe(false);
    expect(eng.applyMove('e2e8').ok).toBe(true);
  });

  test('detects checkmate (Scholar\'s Mate) and reports WhiteWins', () => {
    const eng = new ServerChessEngine();
    expect(eng.applyMove('e2e4').ok).toBe(true);
    expect(eng.applyMove('e7e5').ok).toBe(true);
    expect(eng.applyMove('f1c4').ok).toBe(true);
    expect(eng.applyMove('b8c6').ok).toBe(true);
    expect(eng.applyMove('d1h5').ok).toBe(true);
    expect(eng.applyMove('g8f6').ok).toBe(true);
    const mate = eng.applyMove('h5f7');
    expect(mate.ok).toBe(true);
    expect(eng.isGameOver).toBe(true);
    expect(eng.isCheckmate).toBe(true);
    expect(eng.getResult()).toBe('WhiteWins');
    expect(eng.applyMove('e8e7').ok).toBe(false);
  });

  test('detects stalemate and reports Stalemate', () => {
    const eng = new ServerChessEngine('7k/5Q2/6K1/8/8/8/8/8 b - - 0 1');
    expect(eng.isGameOver).toBe(true);
    expect(eng.isStalemate).toBe(true);
    expect(eng.getResult()).toBe('Stalemate');
  });

  test('supports castling, en passant, and promotion', () => {
    const castleEng = new ServerChessEngine('r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1');
    expect(castleEng.applyMove('e1g1').ok).toBe(true);

    const epEng = new ServerChessEngine('rnbqkbnr/ppp1pppp/8/3pP3/8/8/PPPP1PPP/RNBQKBNR w KQkq d6 0 2');
    expect(epEng.applyMove('e5d6').ok).toBe(true);

    const promoEng = new ServerChessEngine('7k/P7/8/8/8/8/8/7K w - - 0 1');
    expect(promoEng.applyMove('a7a8q').ok).toBe(true);
  });
});
