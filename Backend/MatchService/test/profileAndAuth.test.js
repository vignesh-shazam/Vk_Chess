/**
 * Stage 5A Jest unit tests for MatchService JWT middleware & profile endpoints.
 * Zero live Supabase calls — all dependencies injected cleanly.
 */

const { verifyToken } = require('../src/middleware/auth');
const { createProfileHandlers } = require('../src/profile/profileRoutes');

function makeRes() {
  return {
    statusCode: 200,
    body: null,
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

function makeFakeSupabase({ row = null, insertErrors = [], updateRow = null } = {}) {
  let currentRow = row;
  let insertAttempt = 0;

  return {
    getLastInsert: null,
    getLastUpdate: null,
    from(table) {
      expect(table).toBe('profiles');
      return {
        select() {
          return {
            eq() {
              return {
                async maybeSingle() {
                  return { data: currentRow, error: null };
                }
              };
            }
          };
        },
        insert(payload) {
          this._payload = payload;
          return {
            select() {
              return {
                async single() {
                  const forced = insertErrors[insertAttempt++];
                  if (forced) return { data: null, error: forced };
                  currentRow = {
                    ...payload,
                    games_played: 0,
                    games_won: 0,
                    games_lost: 0,
                    games_drawn: 0,
                    rating: 1200,
                    rating_peak: 1200,
                    created_at: '2026-12-30T00:00:00Z'
                  };
                  return { data: currentRow, error: null };
                }
              };
            }
          };
        },
        update(patch) {
          return {
            eq() {
              return {
                select() {
                  return {
                    async single() {
                      currentRow = updateRow || { ...currentRow, ...patch };
                      return { data: currentRow, error: null };
                    }
                  };
                }
              };
            }
          };
        }
      };
    }
  };
}

describe('auth middleware verifyToken', () => {
  test('rejects missing token', async () => {
    await expect(verifyToken('')).rejects.toThrow(/No access token/);
  });

  test('rejects invalid/expired token', async () => {
    const supabase = {
      auth: { getUser: async () => ({ data: { user: null }, error: { message: 'invalid JWT' } }) }
    };
    await expect(verifyToken('bad-token', { supabase })).rejects.toThrow(/Token verification failed/);
  });

  test('rejects anonymous user session', async () => {
    const supabase = {
      auth: {
        getUser: async () => ({
          data: { user: { id: 'anon-1', email: null, is_anonymous: true } },
          error: null
        })
      }
    };
    await expect(verifyToken('anon-jwt', { supabase })).rejects.toThrow(/Anonymous/);
  });

  test('returns verified identity for full user', async () => {
    const supabase = {
      auth: {
        getUser: async () => ({
          data: {
            user: {
              id: 'user-1',
              email: 'player@example.com',
              is_anonymous: false,
              user_metadata: { full_name: 'Alice' }
            }
          },
          error: null
        })
      }
    };
    const result = await verifyToken('valid-jwt', { supabase });
    expect(result).toEqual({
      userId: 'user-1',
      email: 'player@example.com',
      userMetadata: { full_name: 'Alice' }
    });
  });
});

describe('profile routes (/profile/me, /profile/ensure)', () => {
  const validUser = { userId: 'uuid-a', email: 'alice@example.com', userMetadata: { full_name: 'Alice' } };
  const okVerify = async (token) => {
    if (token !== 'valid-a') throw new Error('unauthorized');
    return validUser;
  };

  test('GET /profile/me rejects missing/invalid bearer token with 401', async () => {
    const handlers = createProfileHandlers({ verifyToken: okVerify, getSupabase: () => makeFakeSupabase() });
    const res1 = makeRes();
    await handlers.handleGetProfileMe({ headers: {} }, res1);
    expect(res1.statusCode).toBe(401);

    const res2 = makeRes();
    await handlers.handleGetProfileMe({ headers: { authorization: 'Bearer expired' } }, res2);
    expect(res2.statusCode).toBe(401);
  });

  test('GET /profile/me returns 404 when missing and 403 when banned', async () => {
    const hMissing = createProfileHandlers({ verifyToken: okVerify, getSupabase: () => makeFakeSupabase({ row: null }) });
    const rMissing = makeRes();
    await hMissing.handleGetProfileMe({ headers: { authorization: 'Bearer valid-a' } }, rMissing);
    expect(rMissing.statusCode).toBe(404);

    const hBanned = createProfileHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({ row: { id: 'uuid-a', username: 'alice', is_banned: true } })
    });
    const rBanned = makeRes();
    await hBanned.handleGetProfileMe({ headers: { authorization: 'Bearer valid-a' } }, rBanned);
    expect(rBanned.statusCode).toBe(403);
  });

  test('GET /profile/me returns safe DTO without is_admin or coin_balance', async () => {
    const handlers = createProfileHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({
        row: {
          id: 'uuid-a', username: 'alice', display_name: 'Alice',
          rating: 1450, is_admin: true, is_banned: false, coin_balance: 9999
        }
      })
    });
    const res = makeRes();
    await handlers.handleGetProfileMe({ headers: { authorization: 'Bearer valid-a' } }, res);
    expect(res.statusCode).toBe(200);
    expect(res.body.id).toBe('uuid-a');
    expect(res.body.rating).toBe(1450);
    expect(res.body.is_admin).toBeUndefined();
    expect(res.body.is_banned).toBeUndefined();
    expect(res.body.coin_balance).toBeUndefined();
  });

  test('POST /profile/ensure retries username collision (23505) and ignores spoofed fields', async () => {
    const fakeSb = makeFakeSupabase({
      row: null,
      insertErrors: [{ code: '23505', message: 'duplicate username' }]
    });
    const handlers = createProfileHandlers({ verifyToken: okVerify, getSupabase: () => fakeSb });
    const res = makeRes();
    await handlers.handleEnsureProfile({
      headers: { authorization: 'Bearer valid-a' },
      body: { id: 'uuid-b', is_admin: true, coin_balance: 50000, rating: 3000, display_name: 'Alice Real' }
    }, res);

    expect(res.statusCode).toBe(201);
    expect(res.body.id).toBe('uuid-a');
    expect(res.body.display_name).toBe('Alice Real');
    expect(res.body.rating).toBe(1200);
    expect(res.body.is_admin).toBeUndefined();
    expect(res.body.username).toMatch(/^alice_/);
  });

  test('PATCH /profile/me rejects privileged fields with 403', async () => {
    const handlers = createProfileHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({ row: { id: 'uuid-a', username: 'alice', display_name: 'Alice', is_banned: false } })
    });

    for (const badField of ['id', 'is_admin', 'is_banned', 'rating', 'coin_balance', 'games_won', 'username']) {
      const res = makeRes();
      await handlers.handlePatchProfileMe({
        headers: { authorization: 'Bearer valid-a' },
        body: { [badField]: 999 }
      }, res);
      expect(res.statusCode).toBe(403);
    }
  });

  test('PATCH /profile/me validates inputs and updates allowed fields only', async () => {
    const handlers = createProfileHandlers({
      verifyToken: okVerify,
      getSupabase: () => makeFakeSupabase({ row: { id: 'uuid-a', username: 'alice', display_name: 'Alice', is_banned: false } })
    });

    const badName = makeRes();
    await handlers.handlePatchProfileMe({
      headers: { authorization: 'Bearer valid-a' },
      body: { display_name: 'A' }
    }, badName);
    expect(badName.statusCode).toBe(400);

    const httpAvatar = makeRes();
    await handlers.handlePatchProfileMe({
      headers: { authorization: 'Bearer valid-a' },
      body: { avatar_url: 'http://insecure.example.com/a.png' }
    }, httpAvatar);
    expect(httpAvatar.statusCode).toBe(400);

    const okRes = makeRes();
    await handlers.handlePatchProfileMe({
      headers: { authorization: 'Bearer valid-a' },
      body: { display_name: 'Alice Chess', avatar_local_id: 'crest_gold_01' }
    }, okRes);
    expect(okRes.statusCode).toBe(200);
    expect(okRes.body.display_name).toBe('Alice Chess');
    expect(okRes.body.avatar_local_id).toBe('crest_gold_01');
  });
});
