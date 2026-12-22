/**
 * ELO calculator unit tests.
 * Run: npm test  (from Backend/MatchService/)
 */

const { calculateRatingChange, expectedScore, kFactor } = require('./eloCalculator');

describe('expectedScore', () => {
  test('equal ratings give 0.5', () => {
    expect(expectedScore(1200, 1200)).toBeCloseTo(0.5, 5);
  });

  test('higher rating gives > 0.5', () => {
    expect(expectedScore(1400, 1200)).toBeGreaterThan(0.5);
  });

  test('lower rating gives < 0.5', () => {
    expect(expectedScore(1000, 1200)).toBeLessThan(0.5);
  });
});

describe('kFactor', () => {
  test('< 10 games => K=32', () => expect(kFactor(0)).toBe(32));
  test('9 games => K=32',    () => expect(kFactor(9)).toBe(32));
  test('10 games => K=24',   () => expect(kFactor(10)).toBe(24));
  test('29 games => K=24',   () => expect(kFactor(29)).toBe(24));
  test('30 games => K=16',   () => expect(kFactor(30)).toBe(16));
  test('100 games => K=16',  () => expect(kFactor(100)).toBe(16));
});

describe('calculateRatingChange', () => {
  const equal = {
    white: { rating: 1200, gamesPlayed: 0 },
    black: { rating: 1200, gamesPlayed: 0 }
  };

  test('equal ratings: white wins -> white +16, black -16', () => {
    const r = calculateRatingChange(equal.white, equal.black, 'WhiteWins');
    expect(r.white.delta).toBe(16);
    expect(r.black.delta).toBe(-16);
    expect(r.white.after).toBe(1216);
    expect(r.black.after).toBe(1184);
  });

  test('equal ratings: draw -> no change', () => {
    const r = calculateRatingChange(equal.white, equal.black, 'Draw');
    expect(r.white.delta).toBe(0);
    expect(r.black.delta).toBe(0);
  });

  test('stalemate treated as draw', () => {
    const r = calculateRatingChange(equal.white, equal.black, 'Stalemate');
    expect(r.white.delta).toBe(0);
    expect(r.black.delta).toBe(0);
  });

  test('favourite loses -> bigger negative change for loser', () => {
    const strong = { rating: 1600, gamesPlayed: 50 };
    const weak   = { rating: 1200, gamesPlayed: 50 };
    const r      = calculateRatingChange(strong, weak, 'BlackWins');
    expect(r.white.delta).toBeLessThan(0);
    expect(r.black.delta).toBeGreaterThan(0);
  });

  test('rating floor prevents going below 100', () => {
    const r = calculateRatingChange(
      { rating: 102, gamesPlayed: 0 },
      { rating: 2800, gamesPlayed: 200 },
      'BlackWins'
    );
    expect(r.white.after).toBeGreaterThanOrEqual(100);
  });

  test('before values are preserved correctly', () => {
    const r = calculateRatingChange(equal.white, equal.black, 'WhiteWins');
    expect(r.white.before).toBe(1200);
    expect(r.black.before).toBe(1200);
  });

  test('unknown result treated as draw', () => {
    const r = calculateRatingChange(equal.white, equal.black, 'SomeUnknown');
    expect(r.white.delta).toBe(0);
    expect(r.black.delta).toBe(0);
  });
});
