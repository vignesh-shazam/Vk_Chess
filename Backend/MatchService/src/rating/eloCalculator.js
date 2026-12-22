/**
 * Server-side ELO rating calculator.
 *
 * Rules:
 *   - Ratings are ALWAYS calculated here, never on the client.
 *   - K-factor varies by experience: K=32 (<10 games), K=24 (10-30), K=16 (30+).
 *   - Rating floor: 100 (can never go below).
 *   - Maximum change per game: ±K (enforced by ELO formula).
 *   - Draw outcomes give each player +0 net change if evenly matched.
 *   - Disconnect/abandon = loss for the player who disconnected.
 *
 * Tests: Backend/MatchService/src/rating/eloCalculator.test.js
 */

const RATING_FLOOR = 100;

/**
 * Calculate expected score for playerA against playerB.
 * @param {number} ratingA
 * @param {number} ratingB
 * @returns {number} expected score in [0, 1]
 */
function expectedScore(ratingA, ratingB) {
  return 1 / (1 + Math.pow(10, (ratingB - ratingA) / 400));
}

/**
 * K-factor based on number of games played.
 * @param {number} gamesPlayed
 * @returns {number}
 */
function kFactor(gamesPlayed) {
  if (gamesPlayed < 10)  return 32;
  if (gamesPlayed < 30)  return 24;
  return 16;
}

/**
 * Calculate new ratings after a game.
 *
 * @param {object} white  { rating, gamesPlayed }
 * @param {object} black  { rating, gamesPlayed }
 * @param {string} result 'WhiteWins' | 'BlackWins' | 'Draw' | 'Stalemate'
 * @returns {{ white: { before, after, delta }, black: { before, after, delta } }}
 */
function calculateRatingChange(white, black, result) {
  const eA = expectedScore(white.rating, black.rating);
  const eB = 1 - eA;

  let scoreA, scoreB;
  switch (result) {
    case 'WhiteWins': scoreA = 1; scoreB = 0; break;
    case 'BlackWins': scoreA = 0; scoreB = 1; break;
    case 'Draw':
    case 'Stalemate': scoreA = 0.5; scoreB = 0.5; break;
    default:          scoreA = 0.5; scoreB = 0.5; break; // unknown -> draw
  }

  const kA     = kFactor(white.gamesPlayed);
  const kB     = kFactor(black.gamesPlayed);
  const deltaA = Math.round(kA * (scoreA - eA));
  const deltaB = Math.round(kB * (scoreB - eB));

  const newA = Math.max(RATING_FLOOR, white.rating + deltaA);
  const newB = Math.max(RATING_FLOOR, black.rating + deltaB);

  return {
    white: { before: white.rating, after: newA, delta: newA - white.rating },
    black: { before: black.rating, after: newB, delta: newB - black.rating }
  };
}

/**
 * Update ratings in Supabase after a match.
 * Called by MatchSession._endGame().
 *
 * @param {object} supabase - Supabase client (service role)
 * @param {string} whiteId
 * @param {string} blackId
 * @param {string} result   - GameResult string
 * @param {string} matchId
 * @returns {{ whiteAfter, blackAfter }}
 */
async function applyRatingUpdate(supabase, whiteId, blackId, result, matchId) {
  try {
    // Fetch current ratings
    const { data: profiles, error } = await supabase
      .from('profiles')
      .select('id, rating, games_played, games_won, games_lost, games_drawn, rating_peak')
      .in('id', [whiteId, blackId]);

    if (error || !profiles || profiles.length < 2) {
      console.error('[ELO] Failed to fetch profiles:', error?.message);
      return { whiteAfter: 1200, blackAfter: 1200 };
    }

    const wp = profiles.find(p => p.id === whiteId);
    const bp = profiles.find(p => p.id === blackId);

    const changes = calculateRatingChange(
      { rating: wp.rating, gamesPlayed: wp.games_played },
      { rating: bp.rating, gamesPlayed: bp.games_played },
      result
    );

    // Update white profile
    await supabase.from('profiles').update({
      rating:       changes.white.after,
      rating_peak:  Math.max(wp.rating_peak ?? 1200, changes.white.after),
      games_played: (wp.games_played ?? 0) + 1,
      games_won:    result === 'WhiteWins' ? (wp.games_won  ?? 0) + 1 : (wp.games_won  ?? 0),
      games_lost:   result === 'BlackWins' ? (wp.games_lost ?? 0) + 1 : (wp.games_lost ?? 0),
      games_drawn:  (result === 'Draw' || result === 'Stalemate')
                    ? (wp.games_drawn ?? 0) + 1 : (wp.games_drawn ?? 0)
    }).eq('id', whiteId);

    // Update black profile
    await supabase.from('profiles').update({
      rating:       changes.black.after,
      rating_peak:  Math.max(bp.rating_peak ?? 1200, changes.black.after),
      games_played: (bp.games_played ?? 0) + 1,
      games_won:    result === 'BlackWins' ? (bp.games_won  ?? 0) + 1 : (bp.games_won  ?? 0),
      games_lost:   result === 'WhiteWins' ? (bp.games_lost ?? 0) + 1 : (bp.games_lost ?? 0),
      games_drawn:  (result === 'Draw' || result === 'Stalemate')
                    ? (bp.games_drawn ?? 0) + 1 : (bp.games_drawn ?? 0)
    }).eq('id', blackId);

    // Update match_records with final ratings
    await supabase.from('match_records').update({
      white_rating_before: changes.white.before,
      black_rating_before: changes.black.before,
      white_rating_after:  changes.white.after,
      black_rating_after:  changes.black.after
    }).eq('match_id', matchId);

    console.log(`[ELO] ${whiteId}: ${changes.white.before}->${changes.white.after} ` +
                `| ${blackId}: ${changes.black.before}->${changes.black.after}`);

    return {
      whiteAfter: changes.white.after,
      blackAfter: changes.black.after,
      whiteDelta: changes.white.delta,
      blackDelta: changes.black.delta
    };
  } catch (err) {
    console.error('[ELO] applyRatingUpdate failed:', err.message);
    return { whiteAfter: 1200, blackAfter: 1200 };
  }
}

module.exports = { calculateRatingChange, expectedScore, kFactor, applyRatingUpdate };
