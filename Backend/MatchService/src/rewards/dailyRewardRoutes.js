/**
 * Authenticated, server-authoritative Daily Rewards endpoints.
 *
 * Routes:
 *   GET  /rewards/daily/status — UTC eligibility, streak, schedule & next reset countdown
 *   POST /rewards/daily/claim  — atomic claim via Postgres RPC `claim_daily_reward`
 *
 * Security invariants:
 *   - Identity derived strictly from verified Supabase JWT (rejects anonymous & banned users).
 *   - Rejects any client-submitted player_id (403) or amount/streak/day/timestamp override (400).
 *   - Fails closed with 503 if migration 017 has not yet been applied (42883 / 42P01).
 *   - Deduplicates concurrent in-flight claim requests per authenticated user.
 *   - Cache-Control: no-store on all responses; never logs tokens or secrets.
 */

const {
  verifyToken: defaultVerifyToken,
  extractBearerToken,
  getServiceSupabase: defaultGetSupabase,
  respondAuthError
} = require('../middleware/auth');

const IMPERSONATION_FIELDS = new Set(['player_id', 'user_id', 'id', 'playerId', 'userId']);
const FORBIDDEN_OVERRIDE_FIELDS = new Set([
  'amount', 'coins', 'coin_amount', 'reward_amount', 'rewardAmount',
  'streak', 'current_streak', 'day', 'reward_day', 'day_number',
  'claim_date', 'claim_date_utc', 'claimed_at', 'timestamp', 'date'
]);

function respond(res, status, body) {
  if (typeof res.setHeader === 'function') {
    res.setHeader('Cache-Control', 'no-store');
  }
  return res.status(status).json(body);
}

function getUtcDateString(nowDate = new Date()) {
  const y = nowDate.getUTCFullYear();
  const m = String(nowDate.getUTCMonth() + 1).padStart(2, '0');
  const d = String(nowDate.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

function getYesterdayUtcDateString(nowDate = new Date()) {
  const y = new Date(Date.UTC(
    nowDate.getUTCFullYear(),
    nowDate.getUTCMonth(),
    nowDate.getUTCDate() - 1
  ));
  return getUtcDateString(y);
}

function isValidUtcDateString(value) {
  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(value)) {
    return false;
  }
  const ms = Date.parse(`${value}T00:00:00.000Z`);
  if (!Number.isFinite(ms)) return false;
  return new Date(ms).toISOString().slice(0, 10) === value;
}

function getSecondsUntilUtcMidnight(nowDate = new Date()) {
  const nextMidnight = Date.UTC(
    nowDate.getUTCFullYear(),
    nowDate.getUTCMonth(),
    nowDate.getUTCDate() + 1,
    0, 0, 0, 0
  );
  return Math.max(0, Math.floor((nextMidnight - nowDate.getTime()) / 1000));
}

function isMissingSchemaError(err) {
  return err?.code === '42883' || err?.code === '42P01' || err?.code === 'PGRST202' || err?.code === 'PGRST205';
}

function createDailyRewardHandlers(deps = {}) {
  const verifyTokenFn = deps.verifyToken || defaultVerifyToken;
  const getSupabaseFn = deps.getSupabase || defaultGetSupabase;
  const nowFn         = deps.now || (() => new Date());
  const inFlightClaims = new Map();

  async function authenticate(req, res) {
    const token = extractBearerToken(req);
    if (!token) {
      respond(res, 401, { error: 'unauthorized', message: 'Missing bearer token.' });
      return null;
    }
    try {
      return await verifyTokenFn(token);
    } catch (err) {
      respondAuthError(res, err, respond);
      return null;
    }
  }

  async function handleGetDailyStatus(req, res) {
    const verified = await authenticate(req, res);
    if (!verified) return;

    let supabase;
    try { supabase = getSupabaseFn(); }
    catch { return respond(res, 503, { error: 'server_unconfigured' }); }

    const { data: profile, error: profErr } = await supabase
      .from('profiles')
      .select('id, is_banned')
      .eq('id', verified.userId)
      .maybeSingle();

    if (profErr) {
      console.error(`[DailyRewards] status profile lookup failed code=${profErr.code || 'unknown'}`);
      return respond(res, 500, { error: 'profile_lookup_failed' });
    }
    if (!profile) {
      return respond(res, 404, { error: 'profile_not_found', message: 'Profile has not been initialized yet.' });
    }
    if (profile.is_banned) {
      return respond(res, 403, { error: 'account_banned', message: 'Account is suspended.' });
    }

    const { data: configRows, error: cfgErr } = await supabase
      .from('daily_reward_config')
      .select('day_number, coin_amount, label')
      .order('day_number', { ascending: true });

    if (cfgErr) {
      if (isMissingSchemaError(cfgErr)) {
        return respond(res, 503, { error: 'daily_rewards_unavailable', message: 'Daily rewards backend is not deployed yet.' });
      }
      console.error(`[DailyRewards] config lookup failed code=${cfgErr.code || 'unknown'}`);
      return respond(res, 500, { error: 'reward_config_failed' });
    }

    const schedule = Array.isArray(configRows)
      ? configRows.map((r) => ({ day: r.day_number, coins: r.coin_amount, label: r.label || `Day ${r.day_number}` }))
      : [];

    if (schedule.length !== 7) {
      return respond(res, 503, { error: 'daily_rewards_unavailable', message: 'Daily reward schedule is incomplete.' });
    }

    const { data: stateRow, error: stateErr } = await supabase
      .from('daily_reward_state')
      .select('current_streak, last_claim_utc, last_claimed_at')
      .eq('player_id', verified.userId)
      .maybeSingle();

    if (stateErr) {
      if (isMissingSchemaError(stateErr)) {
        return respond(res, 503, { error: 'daily_rewards_unavailable', message: 'Daily rewards backend is not deployed yet.' });
      }
      console.error(`[DailyRewards] state lookup failed code=${stateErr.code || 'unknown'}`);
      return respond(res, 500, { error: 'reward_state_failed' });
    }

    const now = nowFn();
    const todayUtc     = getUtcDateString(now);
    const yesterdayUtc = getYesterdayUtcDateString(now);
    const prevStreak   = stateRow?.current_streak ?? 0;
    const rawLastClaim = stateRow?.last_claim_utc ?? null;
    const lastClaimUtc = typeof rawLastClaim === 'string' ? rawLastClaim.trim() : rawLastClaim;

    // Guard against corrupted or future last_claim_utc (mirrors migration 017 claim_daily_reward check).
    if (lastClaimUtc !== null && lastClaimUtc !== '') {
      if (!isValidUtcDateString(lastClaimUtc)) {
        console.error('[DailyRewards] invalid last_claim_utc detected in status lookup');
        return respond(res, 500, {
          error: 'reward_state_inconsistent',
          message: 'Daily reward state is inconsistent.'
        });
      }
      if (lastClaimUtc > todayUtc) {
        console.error('[DailyRewards] future last_claim_utc detected in status lookup');
        return respond(res, 500, {
          error: 'reward_state_inconsistent',
          message: 'Daily reward state is inconsistent.'
        });
      }
    }

    const alreadyClaimed = lastClaimUtc === todayUtc;
    let effectiveStreak = prevStreak;
    let rewardDay;

    if (alreadyClaimed) {
      rewardDay = ((Math.max(1, prevStreak) - 1) % 7) + 1;
    } else if (lastClaimUtc === yesterdayUtc) {
      const nextStreak = prevStreak + 1;
      rewardDay = ((nextStreak - 1) % 7) + 1;
    } else {
      effectiveStreak = 0; // Missed >= 1 UTC day or never claimed -> next claim starts at Day 1
      rewardDay = 1;
    }

    const dayConfig = schedule.find((s) => s.day === rewardDay) || schedule[0];

    return respond(res, 200, {
      server_utc_date:     todayUtc,
      current_streak:      effectiveStreak,
      current_reward_day:  rewardDay,
      eligible:            !alreadyClaimed,
      already_claimed:     alreadyClaimed,
      next_reward_coins:   alreadyClaimed ? 0 : dayConfig.coins,
      seconds_until_reset: getSecondsUntilUtcMidnight(now),
      last_claimed_at:     stateRow?.last_claimed_at ?? null,
      schedule
    });
  }

  async function handleClaimDailyReward(req, res) {
    const verified = await authenticate(req, res);
    if (!verified) return;

    const body = req.body;
    if (body !== undefined && body !== null) {
      if (typeof body !== 'object' || Array.isArray(body)) {
        return respond(res, 400, { error: 'invalid_body', message: 'Request body must be an empty JSON object.' });
      }
      for (const key of Object.keys(body)) {
        if (IMPERSONATION_FIELDS.has(key)) {
          return respond(res, 403, { error: 'player_mismatch', message: 'Player identity is derived solely from auth token.' });
        }
        if (FORBIDDEN_OVERRIDE_FIELDS.has(key)) {
          return respond(res, 400, { error: 'override_forbidden', message: `Client-supplied '${key}' is forbidden.` });
        }
        return respond(res, 400, { error: 'unknown_field', message: `Unsupported field '${key}'.` });
      }
    }

    let supabase;
    try { supabase = getSupabaseFn(); }
    catch { return respond(res, 503, { error: 'server_unconfigured' }); }

    const userId = verified.userId;

    // Coalesce concurrent requests from the same authenticated player
    if (inFlightClaims.has(userId)) {
      const outcome = await inFlightClaims.get(userId);
      if (outcome.status === 200) {
        return respond(res, 409, {
          ...outcome.body,
          claimed: false,
          already_claimed: true,
          coins_granted: 0,
          error: 'already_claimed',
          message: 'Daily reward already claimed for today (UTC).'
        });
      }
      return respond(res, outcome.status, outcome.body);
    }

    const claimPromise = (async () => {
      const now = nowFn();
      const { data, error } = await supabase.rpc('claim_daily_reward', {
        p_player_id: userId
      });

      if (error) {
        if (isMissingSchemaError(error)) {
          return {
            status: 503,
            body: { error: 'daily_rewards_unavailable', message: 'Daily rewards backend is not deployed yet.' }
          };
        }
        if (String(error.message || '').toLowerCase().includes('suspended')) {
          return { status: 403, body: { error: 'account_banned', message: 'Account is suspended.' } };
        }
        if (String(error.message || '').toLowerCase().includes('profile not found')) {
          return { status: 404, body: { error: 'profile_not_found', message: 'Profile has not been initialized yet.' } };
        }
        console.error(`[DailyRewards] claim rpc failed code=${error.code || 'unknown'}`);
        return { status: 500, body: { error: 'daily_reward_claim_failed' } };
      }

      const row = Array.isArray(data) ? data[0] : data;
      if (!row) {
        return { status: 500, body: { error: 'daily_reward_empty_response' } };
      }

      const payload = {
        claimed:             !row.already_claimed,
        already_claimed:     Boolean(row.already_claimed),
        reward_day:          row.reward_day,
        coins_granted:       row.already_claimed ? 0 : row.coins_granted,
        streak:              row.streak,
        new_balance:         row.new_balance,
        tx_reference:        row.tx_reference,
        claimed_at:          row.claimed_at,
        server_utc_date:     row.claim_date_utc || getUtcDateString(now),
        seconds_until_reset: getSecondsUntilUtcMidnight(now)
      };

      if (row.already_claimed) {
        return {
          status: 409,
          body: { ...payload, error: 'already_claimed', message: 'Daily reward already claimed for today (UTC).' }
        };
      }

      return { status: 200, body: payload };
    })();

    inFlightClaims.set(userId, claimPromise);
    try {
      const outcome = await claimPromise;
      return respond(res, outcome.status, outcome.body);
    } finally {
      inFlightClaims.delete(userId);
    }
  }

  return {
    handleGetDailyStatus,
    handleClaimDailyReward
  };
}

const defaultHandlers = createDailyRewardHandlers();

module.exports = {
  createDailyRewardHandlers,
  handleGetDailyStatus:   defaultHandlers.handleGetDailyStatus,
  handleClaimDailyReward: defaultHandlers.handleClaimDailyReward
};
