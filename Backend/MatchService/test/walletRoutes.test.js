/**
 * Stage 5B Jest unit tests for read-only MatchService GET /wallet/me endpoint.
 * Zero live Supabase calls — all dependencies injected cleanly.
 */

const { createWalletHandlers } = require('../src/wallet/walletRoutes');

function makeRes() {
  return {
    statusCode: 200,
    headers: {},
    body: null,
    setHeader(name, value) {
      this.headers[name] = value;
    },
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
  profile = null,
  profileErr = null,
  recentTx = [],
  todayRows = [],
  txErr = null,
  capturedUserIds = []
} = {}) {
  return {
    from(table) {
      if (table === 'profiles') {
        return {
          select() {
            return {
              eq(col, val) {
                capturedUserIds.push({ table, col, val });
                return {
                  async maybeSingle() {
                    return { data: profile, error: profileErr };
                  }
                };
              }
            };
          }
        };
      }

      if (table === 'wallet_transactions') {
        return {
          select(cols) {
            return {
              eq(col, val) {
                capturedUserIds.push({ table, col, val });
                if (cols === 'amount') {
                  return {
                    gt() {
                      return {
                        async gte() {
                          return { data: todayRows, error: txErr };
                        }
                      };
                    }
                  };
                }
                return {
                  order() {
                    return {
                      async limit() {
                        return { data: recentTx, error: txErr };
                      }
                    };
                  }
                };
              }
            };
          }
        };
      }

      throw new Error(`Unexpected table: ${table}`);
    }
  };
}

describe('GET /wallet/me (Stage 5B read-only authoritative wallet)', () => {
  const validUser = { userId: 'uuid-player-a', email: 'a@example.com' };
  const okVerify = async (token) => {
    if (token !== 'valid-a') throw new Error('unauthorized');
    return validUser;
  };

  test('rejects missing and invalid tokens with 401', async () => {
    const { handleGetWalletMe } = createWalletHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase()
    });

    const r1 = makeRes();
    await handleGetWalletMe({ headers: {} }, r1);
    expect(r1.statusCode).toBe(401);

    const r2 = makeRes();
    await handleGetWalletMe({ headers: { authorization: 'Bearer expired-jwt' } }, r2);
    expect(r2.statusCode).toBe(401);
  });

  test('returns 404 when profile is missing and 403 when banned', async () => {
    const hMissing = createWalletHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({ profile: null })
    });
    const rMissing = makeRes();
    await hMissing.handleGetWalletMe({ headers: { authorization: 'Bearer valid-a' } }, rMissing);
    expect(rMissing.statusCode).toBe(404);

    const hBanned = createWalletHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({ profile: { id: 'uuid-player-a', coin_balance: 500, is_banned: true } })
    });
    const rBanned = makeRes();
    await hBanned.handleGetWalletMe({ headers: { authorization: 'Bearer valid-a' } }, rBanned);
    expect(rBanned.statusCode).toBe(403);
  });

  test('returns authoritative balance, UTC today_earned, recent tx, and ignores client userId query', async () => {
    const captured = [];
    const fixedNow = new Date('2026-12-30T10:00:00.000Z');
    const { handleGetWalletMe } = createWalletHandlers({
      verifyToken: okVerify,
      now: () => fixedNow,
      getSupabase: () => makeFakeSupabase({
        profile: { id: 'uuid-player-a', coin_balance: 1250, is_banned: false },
        recentTx: [
          { id: 'tx-1', amount: 100, balance_after: 1250, tx_type: 'iap_purchase', reference_id: 'iap:GPA.1', created_at: '2026-12-30T09:00:00Z', metadata: { secret: 'omit' } },
          { id: 'tx-2', amount: -50, balance_after: 1150, tx_type: 'shop_spend', reference_id: 'shop:1', created_at: '2026-12-30T08:00:00Z' }
        ],
        todayRows: [{ amount: 100 }, { amount: 25 }, { amount: -10 }],
        capturedUserIds: captured
      })
    });

    const res = makeRes();
    await handleGetWalletMe({
      headers: { authorization: 'Bearer valid-a' },
      url: '/wallet/me?player_id=uuid-spoofed'
    }, res);

    expect(res.statusCode).toBe(200);
    expect(res.headers['Cache-Control']).toBe('no-store');
    expect(res.body.coin_balance).toBe(1250);
    expect(res.body.today_earned).toBe(125);
    expect(res.body.transactions).toHaveLength(2);
    expect(res.body.transactions[0].metadata).toBeUndefined();
    expect(res.body.synced_at).toBe('2026-12-30T10:00:00.000Z');
    expect(captured.every((c) => c.val === 'uuid-player-a')).toBe(true);
  });

  test('fails closed with 500 on DB error without returning fake balance', async () => {
    const { handleGetWalletMe } = createWalletHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({
        profile: { id: 'uuid-player-a', coin_balance: 100, is_banned: false },
        txErr: { code: '42501', message: 'denied' }
      })
    });

    const res = makeRes();
    await handleGetWalletMe({ headers: { authorization: 'Bearer valid-a' } }, res);
    expect(res.statusCode).toBe(500);
    expect(res.body.coin_balance).toBeUndefined();
  });
});
