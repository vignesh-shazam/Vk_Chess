/**
 * Stage 5B Daily Rewards Jest unit tests.
 * Covers auth, UTC streak/cycle logic, duplicate/concurrent claim protection,
 * override rejection, banned/missing-schema fail-closed behavior, and atomicity rollback.
 */

const { createDailyRewardHandlers } = require('../src/rewards/dailyRewardRoutes');

const SCHEDULE = [
  { day_number: 1, coin_amount: 100, label: 'Day 1' },
  { day_number: 2, coin_amount: 150, label: 'Day 2' },
  { day_number: 3, coin_amount: 200, label: 'Day 3' },
  { day_number: 4, coin_amount: 250, label: 'Day 4' },
  { day_number: 5, coin_amount: 300, label: 'Day 5' },
  { day_number: 6, coin_amount: 400, label: 'Day 6' },
  { day_number: 7, coin_amount: 500, label: 'Day 7 Special' }
];

function makeRes() {
  return {
    statusCode: 200,
    headers: {},
    body: null,
    setHeader(name, value) { this.headers[name] = value; },
    status(code) {
      this.statusCode = code;
      return {
        json: (payload) => {
          this.body = payload;
          return this;
        }
      };
    }
  };
}

function makeFakeSupabase({
  profile = { id: 'user-a', is_banned: false, coin_balance: 0 },
  schedule = SCHEDULE,
  state = null,
  claims = [],
  walletTx = [],
  configErr = null,
  rpcImpl = null,
  failWalletInsert = false,
  failClaimInsert = false
} = {}) {
  const db = {
    profile: profile ? { ...profile } : null,
    state: state ? { ...state } : null,
    claims: [...claims],
    walletTx: [...walletTx]
  };

  return {
    db,
    from(table) {
      if (table === 'profiles') {
        return {
          select() {
            return {
              eq() {
                return { async maybeSingle() { return { data: db.profile, error: null }; } };
              }
            };
          }
        };
      }
      if (table === 'daily_reward_config') {
        return {
          select() {
            return {
              async order() {
                if (configErr) return { data: null, error: configErr };
                return { data: schedule, error: null };
              }
            };
          }
        };
      }
      if (table === 'daily_reward_state') {
        return {
          select() {
            return {
              eq() {
                return { async maybeSingle() { return { data: db.state, error: null }; } };
              }
            };
          }
        };
      }
      throw new Error(`Unexpected table: ${table}`);
    },
    async rpc(name, args) {
      expect(name).toBe('claim_daily_reward');
      if (rpcImpl) return rpcImpl(args, db);

      if (!db.profile) return { data: null, error: { message: 'Player profile not found' } };
      if (db.profile.is_banned) return { data: null, error: { message: 'Account is suspended' } };

      const todayUtc = args.__todayUtc || '2026-12-30';
      const existing = db.claims.find((c) => c.player_id === args.p_player_id && c.claim_date_utc === todayUtc);
      if (existing) {
        return {
          data: [{
            already_claimed: true,
            reward_day: existing.reward_day,
            coins_granted: existing.coins_granted,
            streak: existing.streak_after,
            new_balance: db.profile.coin_balance,
            tx_reference: existing.wallet_tx_reference,
            claimed_at: existing.claimed_at,
            claim_date_utc: existing.claim_date_utc
          }],
          error: null
        };
      }

      // Simulate Postgres transactional rollback on failure
      const snapshot = {
        balance: db.profile.coin_balance,
        state: db.state ? { ...db.state } : null,
        claimsLen: db.claims.length,
        txLen: db.walletTx.length
      };

      try {
        const yesterdayUtc = args.__yesterdayUtc || '2026-12-29';
        const nextStreak = db.state?.last_claim_utc === yesterdayUtc ? db.state.current_streak + 1 : 1;
        const rewardDay = ((nextStreak - 1) % 7) + 1;
        const coins = schedule.find((s) => s.day_number === rewardDay).coin_amount;
        const txRef = `daily:${args.p_player_id}:${todayUtc}`;
        const claimedAt = `${todayUtc}T10:00:00.000Z`;

        db.profile.coin_balance += coins;
        if (failClaimInsert) throw { code: 'XX000', message: 'claim_insert_failed' };
        db.claims.push({
          player_id: args.p_player_id,
          claim_date_utc: todayUtc,
          reward_day: rewardDay,
          streak_after: nextStreak,
          coins_granted: coins,
          wallet_tx_reference: txRef,
          claimed_at: claimedAt
        });
        db.state = { current_streak: nextStreak, last_claim_utc: todayUtc, last_claimed_at: claimedAt };
        if (failWalletInsert) throw { code: 'XX000', message: 'wallet_insert_failed' };
        db.walletTx.push({ player_id: args.p_player_id, amount: coins, tx_type: 'daily_bonus', reference_id: txRef });

        return {
          data: [{
            already_claimed: false,
            reward_day: rewardDay,
            coins_granted: coins,
            streak: nextStreak,
            new_balance: db.profile.coin_balance,
            tx_reference: txRef,
            claimed_at: claimedAt,
            claim_date_utc: todayUtc
          }],
          error: null
        };
      } catch (err) {
        // Roll back everything atomically
        db.profile.coin_balance = snapshot.balance;
        db.state = snapshot.state;
        db.claims.length = snapshot.claimsLen;
        db.walletTx.length = snapshot.txLen;
        return { data: null, error: err };
      }
    }
  };
}

describe('Daily Rewards API (Stage 5B / Migration 017)', () => {
  const okVerify = async (token) => {
    if (token !== 'valid-a') throw new Error('unauthorized');
    return { userId: 'user-a', email: 'alice@example.com' };
  };

  test('rejects unauthenticated status and claim requests with 401', async () => {
    const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => makeFakeSupabase() });

    const r1 = makeRes();
    await h.handleGetDailyStatus({ headers: {} }, r1);
    expect(r1.statusCode).toBe(401);

    const r2 = makeRes();
    await h.handleClaimDailyReward({ headers: { authorization: 'Bearer bad' }, body: {} }, r2);
    expect(r2.statusCode).toBe(401);
  });

  test('returns server UTC status DTO with full schedule and Cache-Control: no-store', async () => {
    const now = new Date('2026-12-30T23:59:00.000Z');
    const sb = makeFakeSupabase({ state: { current_streak: 2, last_claim_utc: '2026-12-29', last_claimed_at: '2026-12-29T12:00:00Z' } });
    const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sb, now: () => now });

    const res = makeRes();
    await h.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, res);
    expect(res.statusCode).toBe(200);
    expect(res.headers['Cache-Control']).toBe('no-store');
    expect(res.body.server_utc_date).toBe('2026-12-30');
    expect(res.body.current_streak).toBe(2);
    expect(res.body.current_reward_day).toBe(3);
    expect(res.body.eligible).toBe(true);
    expect(res.body.already_claimed).toBe(false);
    expect(res.body.next_reward_coins).toBe(200);
    expect(res.body.seconds_until_reset).toBe(60);
    expect(res.body.schedule).toHaveLength(7);
  });

  test('missed UTC day resets status eligibility back to Day 1', async () => {
    const now = new Date('2026-12-30T10:00:00.000Z');
    const sb = makeFakeSupabase({ state: { current_streak: 5, last_claim_utc: '2026-12-27' } });
    const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sb, now: () => now });

    const res = makeRes();
    await h.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, res);
    expect(res.statusCode).toBe(200);
    expect(res.body.current_streak).toBe(0);
    expect(res.body.current_reward_day).toBe(1);
    expect(res.body.next_reward_coins).toBe(100);
  });

  test('Day 7 wraps to Day 1 on Day 8 while preserving total consecutive streak', async () => {
    const now = new Date('2026-12-30T10:00:00.000Z');
    const sb = makeFakeSupabase({ state: { current_streak: 7, last_claim_utc: '2026-12-29' } });
    const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sb, now: () => now });

    const res = makeRes();
    await h.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, res);
    expect(res.statusCode).toBe(200);
    expect(res.body.current_streak).toBe(7);
    expect(res.body.current_reward_day).toBe(1);
    expect(res.body.next_reward_coins).toBe(100);

    // Day 6 -> Day 7 grants 500
    const sb6 = makeFakeSupabase({ state: { current_streak: 6, last_claim_utc: '2026-12-29' } });
    const h6 = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sb6, now: () => now });
    const c7 = makeRes();
    await h6.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, c7);
    expect(c7.statusCode).toBe(200);
    expect(c7.body.reward_day).toBe(7);
    expect(c7.body.streak).toBe(7);
    expect(c7.body.coins_granted).toBe(500);
    expect(c7.body.new_balance).toBe(500);
  });

  test('first claim succeeds, duplicate claim returns 409 without double credit', async () => {
    const now = new Date('2026-12-30T10:00:00.000Z');
    const sb = makeFakeSupabase();
    const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sb, now: () => now });

    const r1 = makeRes();
    await h.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, r1);
    expect(r1.statusCode).toBe(200);
    expect(r1.body.claimed).toBe(true);
    expect(r1.body.coins_granted).toBe(100);
    expect(r1.body.new_balance).toBe(100);
    expect(sb.db.walletTx).toHaveLength(1);

    const r2 = makeRes();
    await h.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, r2);
    expect(r2.statusCode).toBe(409);
    expect(r2.body.already_claimed).toBe(true);
    expect(r2.body.coins_granted).toBe(0);
    expect(r2.body.new_balance).toBe(100);
    expect(sb.db.walletTx).toHaveLength(1);
  });

  test('concurrent claim requests coalesce to a single RPC execution', async () => {
    let rpcCalls = 0;
    const sb = makeFakeSupabase({
      rpcImpl: async () => {
        rpcCalls++;
        await new Promise((r) => setTimeout(r, 20));
        return {
          data: [{
            already_claimed: false, reward_day: 1, coins_granted: 100,
            streak: 1, new_balance: 100, tx_reference: 'daily:user-a:2026-12-30',
            claimed_at: '2026-12-30T10:00:00Z', claim_date_utc: '2026-12-30'
          }],
          error: null
        };
      }
    });
    const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sb });
    const r1 = makeRes();
    const r2 = makeRes();
    await Promise.all([
      h.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, r1),
      h.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, r2)
    ]);
    expect(rpcCalls).toBe(1);
    expect(r1.statusCode).toBe(200);
    expect(r1.body.claimed).toBe(true);
    expect(r1.body.coins_granted).toBe(100);
    expect(r2.statusCode).toBe(409);
    expect(r2.body.claimed).toBe(false);
    expect(r2.body.already_claimed).toBe(true);
    expect(r2.body.coins_granted).toBe(0);
    expect(r2.body.error).toBe('already_claimed');
  });

  test('rejects client-submitted player_id (403) and reward/streak/day overrides (400)', async () => {
    const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => makeFakeSupabase() });

    const imp = makeRes();
    await h.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: { player_id: 'other' } }, imp);
    expect(imp.statusCode).toBe(403);

    for (const key of ['amount', 'coins', 'streak', 'reward_day', 'timestamp']) {
      const ov = makeRes();
      await h.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: { [key]: 99999 } }, ov);
      expect(ov.statusCode).toBe(400);
    }
  });

  test('denies banned users (403) and fails closed (503) when migration 017 is absent', async () => {
    const hBanned = createDailyRewardHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({ profile: { id: 'user-a', is_banned: true, coin_balance: 0 } })
    });
    const rb1 = makeRes();
    await hBanned.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, rb1);
    expect(rb1.statusCode).toBe(403);
    const rb2 = makeRes();
    await hBanned.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, rb2);
    expect(rb2.statusCode).toBe(403);

    const hMissing = createDailyRewardHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({ configErr: { code: '42P01', message: 'relation missing' } })
    });
    const rm = makeRes();
    await hMissing.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, rm);
    expect(rm.statusCode).toBe(503);
  });

  test('failed wallet credit or claim insert rolls back atomically', async () => {
    const sbWalletFail = makeFakeSupabase({ failWalletInsert: true });
    const h1 = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sbWalletFail });
    const r1 = makeRes();
    await h1.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, r1);
    expect(r1.statusCode).toBe(500);
    expect(sbWalletFail.db.profile.coin_balance).toBe(0);
    expect(sbWalletFail.db.claims).toHaveLength(0);
    expect(sbWalletFail.db.walletTx).toHaveLength(0);

    const sbClaimFail = makeFakeSupabase({ failClaimInsert: true });
    const h2 = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sbClaimFail });
    const r2 = makeRes();
    await h2.handleClaimDailyReward({ headers: { authorization: 'Bearer valid-a' }, body: {} }, r2);
    expect(r2.statusCode).toBe(500);
    expect(sbClaimFail.db.profile.coin_balance).toBe(0);
    expect(sbClaimFail.db.claims).toHaveLength(0);
    expect(sbClaimFail.db.walletTx).toHaveLength(0);
  });

  test('rejects future and invalid last_claim_utc in status lookup without corrupting eligibility', async () => {
    const now = new Date('2026-12-30T10:00:00.000Z');

    for (const badDate of ['2026-12-31', '2027-01-15', '2026-02-30', 'not-a-date']) {
      const sb = makeFakeSupabase({ state: { current_streak: 4, last_claim_utc: badDate } });
      const h = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sb, now: () => now });
      const res = makeRes();
      await h.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, res);
      expect(res.statusCode).toBe(500);
      expect(res.body.error).toBe('reward_state_inconsistent');
      expect(res.body.eligible).toBeUndefined();
    }

    // Valid null and same-day claims continue behaving normally
    const sbNull = makeFakeSupabase({ state: null });
    const hNull = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sbNull, now: () => now });
    const rNull = makeRes();
    await hNull.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, rNull);
    expect(rNull.statusCode).toBe(200);
    expect(rNull.body.eligible).toBe(true);
    expect(rNull.body.current_reward_day).toBe(1);

    const sbToday = makeFakeSupabase({ state: { current_streak: 2, last_claim_utc: '2026-12-30' } });
    const hToday = createDailyRewardHandlers({ verifyToken: okVerify, getSupabase: () => sbToday, now: () => now });
    const rToday = makeRes();
    await hToday.handleGetDailyStatus({ headers: { authorization: 'Bearer valid-a' } }, rToday);
    expect(rToday.statusCode).toBe(200);
    expect(rToday.body.eligible).toBe(false);
    expect(rToday.body.already_claimed).toBe(true);
    expect(rToday.body.current_reward_day).toBe(2);
  });
});
