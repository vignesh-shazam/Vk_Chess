/**
 * Read-only, server-authoritative wallet endpoint.
 *
 * Route:
 *   GET /wallet/me
 *
 * Backed solely by verified Stage 0 tables:
 *   - public.profiles.coin_balance (protected by triggers & grants)
 *   - public.wallet_transactions   (immutable ledger, scoped to verified.userId)
 *
 * Security invariants:
 *   - Identity derived strictly from verified Supabase JWT (ignores query/body IDs).
 *   - Rejects missing, invalid, expired, and anonymous tokens with 401.
 *   - Rejects banned accounts with 403.
 *   - Never allows clients to mint, credit, or mutate coin balance.
 *   - Sets Cache-Control: no-store to prevent stale balance caching.
 */

const {
  verifyToken: defaultVerifyToken,
  extractBearerToken,
  getServiceSupabase: defaultGetSupabase
} = require('../middleware/auth');

const MAX_RECENT_TRANSACTIONS = 20;

function respond(res, status, body) {
  if (typeof res.setHeader === 'function') {
    res.setHeader('Cache-Control', 'no-store');
  }
  return res.status(status).json(body);
}

function getUtcStartOfTodayIso(nowDate = new Date()) {
  const start = new Date(Date.UTC(
    nowDate.getUTCFullYear(),
    nowDate.getUTCMonth(),
    nowDate.getUTCDate(),
    0, 0, 0, 0
  ));
  return start.toISOString();
}

function toSafeTransactionDto(row) {
  return {
    id:            row.id,
    amount:        row.amount,
    balance_after: row.balance_after,
    tx_type:       row.tx_type,
    reference_id:  row.reference_id,
    created_at:    row.created_at
  };
}

function createWalletHandlers(deps = {}) {
  const verifyTokenFn = deps.verifyToken || defaultVerifyToken;
  const getSupabaseFn = deps.getSupabase || defaultGetSupabase;
  const nowFn         = deps.now || (() => new Date());

  async function handleGetWalletMe(req, res) {
    const token = extractBearerToken(req);
    if (!token) {
      return respond(res, 401, { error: 'unauthorized', message: 'Missing bearer token.' });
    }

    let verified;
    try {
      verified = await verifyTokenFn(token);
    } catch {
      return respond(res, 401, { error: 'unauthorized', message: 'Invalid or expired token.' });
    }

    let supabase;
    try {
      supabase = getSupabaseFn();
    } catch {
      return respond(res, 503, { error: 'server_unconfigured' });
    }

    const { data: profile, error: profErr } = await supabase
      .from('profiles')
      .select('id, coin_balance, is_banned')
      .eq('id', verified.userId)
      .maybeSingle();

    if (profErr) {
      console.error(`[Wallet] balance lookup failed code=${profErr.code || 'unknown'}`);
      return respond(res, 500, { error: 'wallet_lookup_failed' });
    }
    if (!profile) {
      return respond(res, 404, { error: 'profile_not_found', message: 'Profile has not been initialized yet.' });
    }
    if (profile.is_banned) {
      return respond(res, 403, { error: 'account_banned', message: 'Account is suspended.' });
    }

    const now = nowFn();
    const todayStartIso = getUtcStartOfTodayIso(now);

    const { data: recentTx, error: txErr } = await supabase
      .from('wallet_transactions')
      .select('id, amount, balance_after, tx_type, reference_id, created_at')
      .eq('player_id', verified.userId)
      .order('created_at', { ascending: false })
      .limit(MAX_RECENT_TRANSACTIONS);

    if (txErr) {
      console.error(`[Wallet] transactions lookup failed code=${txErr.code || 'unknown'}`);
      return respond(res, 500, { error: 'wallet_history_failed' });
    }

    const { data: todayRows, error: todayErr } = await supabase
      .from('wallet_transactions')
      .select('amount')
      .eq('player_id', verified.userId)
      .gt('amount', 0)
      .gte('created_at', todayStartIso);

    if (todayErr) {
      console.error(`[Wallet] today_earned lookup failed code=${todayErr.code || 'unknown'}`);
      return respond(res, 500, { error: 'wallet_summary_failed' });
    }

    const todayEarned = Array.isArray(todayRows)
      ? todayRows.reduce((sum, row) => sum + (Number.isFinite(row?.amount) && row.amount > 0 ? row.amount : 0), 0)
      : 0;

    const balance = typeof profile.coin_balance === 'number' && profile.coin_balance >= 0
      ? Math.floor(profile.coin_balance)
      : 0;

    return respond(res, 200, {
      coin_balance: balance,
      today_earned: todayEarned,
      transactions: Array.isArray(recentTx) ? recentTx.map(toSafeTransactionDto) : [],
      synced_at:    now.toISOString()
    });
  }

  return { handleGetWalletMe };
}

const defaultHandlers = createWalletHandlers();

module.exports = {
  createWalletHandlers,
  handleGetWalletMe: defaultHandlers.handleGetWalletMe
};
