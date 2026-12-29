/**
 * VKing Chess — Automated Staging API Integration Test Suite
 * Targets STAGING Supabase, MatchService, and AdminDashboard via HTTP.
 * Zero secrets are hardcoded or logged.
 */

import test, { before, after } from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const envPath = path.join(__dirname, '.env');

if (fs.existsSync(envPath)) {
  for (const rawLine of fs.readFileSync(envPath, 'utf8').split(/\r?\n/)) {
    const line = rawLine.trim();
    if (!line || line.startsWith('#')) continue;
    const eq = line.indexOf('=');
    if (eq <= 0) continue;
    const key = line.slice(0, eq).trim();
    const val = line.slice(eq + 1).trim();
    if (!process.env[key] && val) process.env[key] = val;
  }
}

const SUPABASE_URL  = process.env.STAGING_SUPABASE_URL || '';
const ANON_KEY      = process.env.STAGING_SUPABASE_ANON_KEY || '';
const SERVICE_KEY   = process.env.STAGING_SUPABASE_SERVICE_ROLE_KEY || '';
const PLAYER_A_MAIL = process.env.STAGING_PLAYER_A_EMAIL || '';
const PLAYER_A_PASS = process.env.STAGING_PLAYER_A_PASSWORD || '';
const PLAYER_B_MAIL = process.env.STAGING_PLAYER_B_EMAIL || '';
const PLAYER_B_PASS = process.env.STAGING_PLAYER_B_PASSWORD || '';
const ADMIN_MAIL    = process.env.STAGING_ADMIN_EMAIL || '';
const ADMIN_PASS    = process.env.STAGING_ADMIN_PASSWORD || '';
const MATCH_URL     = (process.env.STAGING_MATCH_SERVICE_URL || '').replace(/\/+$/, '');
const DASHBOARD_URL = (process.env.STAGING_ADMIN_DASHBOARD_URL || '').replace(/\/+$/, '');

// Hard safety guard: never run against production ref
const PROD_REF = 'xfdkuxslstcsfpujgjhs';
if (SUPABASE_URL.includes(PROD_REF)) {
  throw new Error('SAFETY ABORT: STAGING_SUPABASE_URL points to production ref.');
}

const hasSupabaseCore = Boolean(SUPABASE_URL && ANON_KEY && !SUPABASE_URL.includes('YOUR_STAGING_REF'));
const hasPlayerCreds  = Boolean(hasSupabaseCore && PLAYER_A_MAIL && PLAYER_A_PASS && PLAYER_B_MAIL && PLAYER_B_PASS);

const state = {
  playerA: null,
  playerB: null,
  createdTxIds: [],
  createdTrialIds: [],
  createdRunId: crypto.randomUUID().slice(0, 8)
};

function formatHttpFailure(label, endpoint, res) {
  const safeBody = res?.json && typeof res.json === 'object'
    ? JSON.stringify({
        code: res.json.code,
        error_code: res.json.error_code,
        msg: res.json.msg,
        message: res.json.message,
        hint: res.json.hint,
        details: res.json.details,
        reason: res.json.reason,
        error: res.json.error
      })
    : String(res?.json ?? '').slice(0, 200);
  return `${label} [${endpoint}] -> HTTP ${res?.status}: ${safeBody}`;
}

async function safeExternalFetch(label, url, options) {
  try {
    return await fetch(url, options);
  } catch (err) {
    assert.fail(`${label} unreachable at ${url} (${err.cause?.code || err.message}). Start the service or update the URL in .env.`);
  }
}

async function sbFetch(relPath, { method = 'GET', token = null, apiKey = ANON_KEY, body = null, headers = {} } = {}) {
  const reqHeaders = {
    apikey: apiKey,
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
    ...(body ? { 'Content-Type': 'application/json' } : {}),
    ...headers
  };
  const res = await fetch(`${SUPABASE_URL}${relPath}`, {
    method,
    headers: reqHeaders,
    body: body ? JSON.stringify(body) : undefined
  });
  const text = await res.text();
  let json = null;
  try { json = text ? JSON.parse(text) : null; } catch { json = text; }
  return { status: res.status, ok: res.ok, json };
}

async function signInPassword(email, password) {
  return sbFetch('/auth/v1/token?grant_type=password', {
    method: 'POST',
    body: { email, password }
  });
}

async function ensureStagingUser(email, password) {
  let login = await signInPassword(email, password);
  if (login.ok && login.json?.access_token) {
    return { token: login.json.access_token, userId: login.json.user.id };
  }
  if (!SERVICE_KEY) return null;

  await sbFetch('/auth/v1/admin/users', {
    method: 'POST',
    token: SERVICE_KEY,
    apiKey: SERVICE_KEY,
    body: { email, password, email_confirm: true }
  });
  login = await signInPassword(email, password);
  if (login.ok && login.json?.access_token) {
    return { token: login.json.access_token, userId: login.json.user.id };
  }
  return null;
}

function extractCookieValue(setCookieHeader, name) {
  if (!setCookieHeader) return null;
  const re = new RegExp(`${name}=([^;]+)`);
  const m = setCookieHeader.match(re);
  return m ? m[1] : null;
}

before(async () => {
  if (!hasPlayerCreds) return;
  state.playerA = await ensureStagingUser(PLAYER_A_MAIL, PLAYER_A_PASS);
  state.playerB = await ensureStagingUser(PLAYER_B_MAIL, PLAYER_B_PASS);
});

after(async () => {
  if (!SERVICE_KEY || !hasSupabaseCore) return;
  for (const txId of state.createdTxIds) {
    await sbFetch(`/rest/v1/wallet_transactions?reference_id=eq.${encodeURIComponent('iap:' + txId)}`, {
      method: 'DELETE', token: SERVICE_KEY, apiKey: SERVICE_KEY
    });
    await sbFetch(`/rest/v1/purchase_records?transaction_id=eq.${encodeURIComponent(txId)}`, {
      method: 'DELETE', token: SERVICE_KEY, apiKey: SERVICE_KEY
    });
  }
  for (const row of state.createdTrialIds) {
    await sbFetch(`/rest/v1/player_inventory?player_id=eq.${encodeURIComponent(row.playerId)}&item_id=eq.${encodeURIComponent(row.itemId)}`, {
      method: 'DELETE', token: SERVICE_KEY, apiKey: SERVICE_KEY
    });
  }
});

test('AUTH-API: rejects invalid credentials and unauthenticated access', async (t) => {
  if (!hasSupabaseCore) return t.skip('BLOCKED: STAGING_SUPABASE_URL / STAGING_SUPABASE_ANON_KEY not configured');

  const badLogin = await signInPassword(PLAYER_A_MAIL || 'nonexistent@test.local', 'wrong-password-123');
  assert.equal(badLogin.ok, false);
  assert.ok([400, 401, 422].includes(badLogin.status));

  const unauthProfiles = await sbFetch('/rest/v1/profiles?select=id');
  assert.ok(unauthProfiles.status === 401 || unauthProfiles.status === 403 || (Array.isArray(unauthProfiles.json) && unauthProfiles.json.length === 0));

  const unauthWallet = await sbFetch('/rest/v1/wallet_transactions?select=id');
  assert.ok(unauthWallet.status === 401 || unauthWallet.status === 403 || (Array.isArray(unauthWallet.json) && unauthWallet.json.length === 0));
});

test('AUTH-API: Player A and Player B authenticate with distinct JWTs', async (t) => {
  if (!hasPlayerCreds) return t.skip('BLOCKED: staging player credentials not configured');
  assert.ok(state.playerA?.token, 'Player A must authenticate');
  assert.ok(state.playerB?.token, 'Player B must authenticate');
  assert.notEqual(state.playerA.userId, state.playerB.userId);

  const me = await sbFetch('/auth/v1/user', { token: state.playerA.token });
  assert.equal(me.status, 200);
  assert.equal(me.json.id, state.playerA.userId);
});

test('PROFILE-RLS: Player A reads own profile, cannot read B or escalate is_admin/coin_balance', async (t) => {
  if (!state.playerA || !state.playerB) return t.skip('BLOCKED: authenticated staging players unavailable');

  const ownEndpoint = `/rest/v1/profiles?id=eq.${state.playerA.userId}&select=id,is_admin,coin_balance`;
  const own = await sbFetch(ownEndpoint, { token: state.playerA.token });
  assert.equal(own.status, 200, formatHttpFailure('PROFILE-RLS own read', ownEndpoint, own));
  assert.equal(own.json.length, 1, `PROFILE-RLS expected 1 profile row for Player A (${state.playerA.userId}), got ${JSON.stringify(own.json)}`);

  const other = await sbFetch(`/rest/v1/profiles?id=eq.${state.playerB.userId}&select=id`, {
    token: state.playerA.token
  });
  assert.ok(other.status === 403 || (Array.isArray(other.json) && other.json.length === 0));

  const escAdmin = await sbFetch(`/rest/v1/profiles?id=eq.${state.playerA.userId}`, {
    method: 'PATCH', token: state.playerA.token, body: { is_admin: true }
  });
  assert.equal(escAdmin.ok, false);

  const escCoins = await sbFetch(`/rest/v1/profiles?id=eq.${state.playerA.userId}`, {
    method: 'PATCH', token: state.playerA.token, body: { coin_balance: 999999 }
  });
  assert.equal(escCoins.ok, false);

  const impersonate = await sbFetch('/rest/v1/profiles', {
    method: 'POST', token: state.playerA.token, body: { id: state.playerB.userId, username: `imp_${state.createdRunId}` }
  });
  assert.equal(impersonate.ok, false);
});

test('WALLET-RLS: isolated reads and client insert/balance tampering denied', async (t) => {
  if (!state.playerA || !state.playerB) return t.skip('BLOCKED: authenticated staging players unavailable');

  const ownTx = await sbFetch(`/rest/v1/wallet_transactions?player_id=eq.${state.playerA.userId}&select=id`, {
    token: state.playerA.token
  });
  assert.equal(ownTx.status, 200);

  const otherTx = await sbFetch(`/rest/v1/wallet_transactions?player_id=eq.${state.playerB.userId}&select=id`, {
    token: state.playerA.token
  });
  assert.ok(otherTx.status === 403 || (Array.isArray(otherTx.json) && otherTx.json.length === 0));

  const fakeInsert = await sbFetch('/rest/v1/wallet_transactions', {
    method: 'POST',
    token: state.playerA.token,
    body: {
      player_id: state.playerA.userId, amount: 500, balance_after: 500,
      tx_type: 'iap_purchase', reference_id: `iap:fake_${state.createdRunId}`
    }
  });
  assert.equal(fakeInsert.ok, false);
});

test('INVENTORY-AND-AD-VIEW-RLS: ad_counts_today restricted and TrialActive cannot escalate to Owned', async (t) => {
  if (!state.playerA || !state.playerB || !SERVICE_KEY) {
    return t.skip('BLOCKED: authenticated staging players or service key unavailable');
  }

  // ad_counts_today: anon must be denied (SEC-H02)
  const anonView = await sbFetch('/rest/v1/ad_counts_today?select=player_id,reward_type,count_today');
  assert.ok(
    anonView.status === 401 || anonView.status === 403,
    formatHttpFailure('SEC-H02 ad_counts_today anon read', '/rest/v1/ad_counts_today', anonView)
  );

  // ad_counts_today: Player A must never see Player B's rows
  const playerAView = await sbFetch('/rest/v1/ad_counts_today?select=player_id,reward_type,count_today', {
    token: state.playerA.token
  });
  assert.equal(playerAView.status, 200, formatHttpFailure('SEC-H02 ad_counts_today auth read', '/rest/v1/ad_counts_today', playerAView));
  if (Array.isArray(playerAView.json)) {
    const leaked = playerAView.json.filter((row) => row.player_id !== state.playerA.userId);
    assert.equal(leaked.length, 0, 'SEC-H02 ad_counts_today leaked another player row');
  }

  // player_inventory: TrialActive row must not promote to Owned (SEC-H03 / ARCH-C01)
  const trialItemId = `stage0_trial_${state.createdRunId}`;
  const futureExp = new Date(Date.now() + 3600_000).toISOString();
  state.createdTrialIds.push({ playerId: state.playerA.userId, itemId: trialItemId });

  const seedTrial = await sbFetch('/rest/v1/player_inventory', {
    method: 'POST',
    token: SERVICE_KEY,
    apiKey: SERVICE_KEY,
    headers: { Prefer: 'return=representation' },
    body: {
      player_id: state.playerA.userId,
      item_id: trialItemId,
      ownership_state: 'TrialActive',
      trial_expires_at: futureExp,
      is_equipped: false
    }
  });
  assert.ok(seedTrial.ok, formatHttpFailure('SEC-H03 seed trial', '/rest/v1/player_inventory', seedTrial));

  const escOwned = await sbFetch(
    `/rest/v1/player_inventory?player_id=eq.${state.playerA.userId}&item_id=eq.${encodeURIComponent(trialItemId)}`,
    {
      method: 'PATCH',
      token: state.playerA.token,
      body: { ownership_state: 'Owned' }
    }
  );
  assert.equal(escOwned.ok, false, formatHttpFailure('SEC-H03 TrialActive->Owned must fail', '/rest/v1/player_inventory', escOwned));
});

test('BILLING-RPC: authenticated client denied; service_role enforces allowlist, qty, revoked, and idempotency', async (t) => {
  if (!state.playerA) return t.skip('BLOCKED: authenticated staging player unavailable');

  const rpcAttempt = await sbFetch('/rest/v1/rpc/fulfill_coin_purchase', {
    method: 'POST',
    token: state.playerA.token,
    body: {
      p_player_id: state.playerA.userId,
      p_transaction_id: `STAGING_HACK_${state.createdRunId}`,
      p_product_id: 'coins_500',
      p_purchase_token: `tok_hack_${state.createdRunId}`,
      p_package_name: 'com.vigmate.chess',
      p_coins: 500,
      p_quantity: 1
    }
  });
  assert.equal(rpcAttempt.ok, false);
  assert.ok([401, 403, 404].includes(rpcAttempt.status));

  if (!SERVICE_KEY) return;
  const firstEndpoint = '/rest/v1/rpc/fulfill_coin_purchase';

  // Invalid product rejected
  const badProd = await sbFetch(firstEndpoint, {
    method: 'POST', token: SERVICE_KEY, apiKey: SERVICE_KEY,
    body: {
      p_player_id: state.playerA.userId,
      p_transaction_id: `STAGING_BADPROD_${state.createdRunId}`,
      p_product_id: 'coins_999999',
      p_purchase_token: `tok_badprod_${state.createdRunId}`,
      p_package_name: 'com.vigmate.chess',
      p_coins: 999999,
      p_quantity: 1
    }
  });
  assert.equal(badProd.ok, false, formatHttpFailure('BILLING-RPC invalid product must fail', firstEndpoint, badProd));

  // Quantity > 10 rejected
  const badQty = await sbFetch(firstEndpoint, {
    method: 'POST', token: SERVICE_KEY, apiKey: SERVICE_KEY,
    body: {
      p_player_id: state.playerA.userId,
      p_transaction_id: `STAGING_BADQTY_${state.createdRunId}`,
      p_product_id: 'coins_100',
      p_purchase_token: `tok_badqty_${state.createdRunId}`,
      p_package_name: 'com.vigmate.chess',
      p_coins: 1100,
      p_quantity: 11
    }
  });
  assert.equal(badQty.ok, false, formatHttpFailure('BILLING-RPC qty>10 must fail', firstEndpoint, badQty));

  // Coin grant mismatch rejected
  const badCoins = await sbFetch(firstEndpoint, {
    method: 'POST', token: SERVICE_KEY, apiKey: SERVICE_KEY,
    body: {
      p_player_id: state.playerA.userId,
      p_transaction_id: `STAGING_BADCOINS_${state.createdRunId}`,
      p_product_id: 'coins_100',
      p_purchase_token: `tok_badcoins_${state.createdRunId}`,
      p_package_name: 'com.vigmate.chess',
      p_coins: 50000,
      p_quantity: 1
    }
  });
  assert.equal(badCoins.ok, false, formatHttpFailure('BILLING-RPC coin mismatch must fail', firstEndpoint, badCoins));

  // Valid fulfillment + duplicate idempotency
  const txId = `STAGING_TEST_${state.createdRunId}`;
  const tok  = `tok_staging_${state.createdRunId}`;
  state.createdTxIds.push(txId);

  const first = await sbFetch(firstEndpoint, {
    method: 'POST', token: SERVICE_KEY, apiKey: SERVICE_KEY,
    body: {
      p_player_id: state.playerA.userId, p_transaction_id: txId,
      p_product_id: 'coins_100', p_purchase_token: tok,
      p_package_name: 'com.vigmate.chess', p_coins: 100, p_quantity: 1
    }
  });
  assert.equal(first.status, 200, formatHttpFailure('BILLING-RPC fulfill_coin_purchase', firstEndpoint, first));
  assert.equal(first.json[0].already_fulfilled, false, `BILLING-RPC unexpected response: ${JSON.stringify(first.json)}`);
  const balanceAfterFirst = first.json[0].new_balance;

  const dup = await sbFetch(firstEndpoint, {
    method: 'POST', token: SERVICE_KEY, apiKey: SERVICE_KEY,
    body: {
      p_player_id: state.playerA.userId, p_transaction_id: txId,
      p_product_id: 'coins_100', p_purchase_token: tok,
      p_package_name: 'com.vigmate.chess', p_coins: 100, p_quantity: 1
    }
  });
  assert.equal(dup.status, 200, formatHttpFailure('BILLING-RPC duplicate token', firstEndpoint, dup));
  assert.equal(dup.json[0].already_fulfilled, true);
  assert.equal(dup.json[0].new_balance, balanceAfterFirst);

  // Revoked purchase must NOT re-credit
  const revTxId = `STAGING_REV_${state.createdRunId}`;
  const revTok  = `tok_rev_${state.createdRunId}`;
  state.createdTxIds.push(revTxId);

  const seedRev = await sbFetch('/rest/v1/purchase_records', {
    method: 'POST', token: SERVICE_KEY, apiKey: SERVICE_KEY,
    body: {
      transaction_id: revTxId,
      product_id: 'coins_100',
      player_id: state.playerA.userId,
      state: 'Refunded',
      fulfillment_status: 'revoked',
      purchase_token: revTok,
      server_verified: true
    }
  });
  assert.ok(seedRev.ok, formatHttpFailure('BILLING-RPC seed revoked', '/rest/v1/purchase_records', seedRev));

  const revTry = await sbFetch(firstEndpoint, {
    method: 'POST', token: SERVICE_KEY, apiKey: SERVICE_KEY,
    body: {
      p_player_id: state.playerA.userId, p_transaction_id: revTxId,
      p_product_id: 'coins_100', p_purchase_token: revTok,
      p_package_name: 'com.vigmate.chess', p_coins: 100, p_quantity: 1
    }
  });
  assert.equal(revTry.ok, false, formatHttpFailure('BILLING-RPC revoked purchase must fail', firstEndpoint, revTry));
});

test('ADMIN-AUTHORIZATION: login/logout, CSRF, allowlist, HTTP methods, and dashboard guards', async (t) => {
  if (!DASHBOARD_URL || !state.playerA) return t.skip('BLOCKED: STAGING_ADMIN_DASHBOARD_URL or Player A unavailable');

  const dashOrigin = new URL(DASHBOARD_URL).origin;

  async function dashFetch(relPath, options = {}) {
    const res = await safeExternalFetch('AdminDashboard', `${DASHBOARD_URL}${relPath}`, {
      redirect: 'manual',
      ...options
    });
    const text = await res.text();
    let json = null;
    try { json = text ? JSON.parse(text) : null; } catch { json = text; }
    return {
      status: res.status,
      ok: res.ok,
      json,
      location: res.headers.get('location') || '',
      setCookie: res.headers.get('set-cookie') || ''
    };
  }

  await t.test('unauthenticated API -> 401 and dashboard pages -> redirect to /login', async () => {
    const unauthCfg = await dashFetch('/api/admin/config');
    assert.equal(unauthCfg.status, 401, formatHttpFailure('ADMIN unauth GET', '/api/admin/config', unauthCfg));

    const unauthPost = await dashFetch('/api/admin/config', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin },
      body: JSON.stringify({ maintenance_mode: 'false' })
    });
    assert.equal(unauthPost.status, 401, formatHttpFailure('ADMIN unauth POST', '/api/admin/config', unauthPost));

    const unauthBanPost = await dashFetch(`/api/admin/players/${state.playerB?.userId || state.playerA.userId}/ban`, {
      method: 'POST',
      headers: { Origin: dashOrigin }
    });
    assert.equal(unauthBanPost.status, 401, formatHttpFailure('ADMIN unauth ban POST', '/api/admin/players/:id/ban', unauthBanPost));

    const unauthDash = await dashFetch('/dashboard');
    assert.ok([302, 303, 307, 308].includes(unauthDash.status));
    assert.ok(unauthDash.location.includes('/login'));

    const unauthPlayers = await dashFetch('/dashboard/players');
    assert.ok([302, 303, 307, 308].includes(unauthPlayers.status));
    assert.ok(unauthPlayers.location.includes('/login'));
  });

  await t.test('CSRF cross-origin POST rejected -> 403', async () => {
    const evilLogin = await dashFetch('/api/admin/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: 'https://evil.example' },
      body: JSON.stringify({ email: 'a@b.test', password: 'x' })
    });
    assert.equal(evilLogin.status, 403, formatHttpFailure('CSRF login', '/api/admin/login', evilLogin));

    const evilLogout = await dashFetch('/api/admin/logout', {
      method: 'POST',
      headers: { Origin: 'https://evil.example' }
    });
    assert.equal(evilLogout.status, 403, formatHttpFailure('CSRF logout', '/api/admin/logout', evilLogout));

    const evilCfg = await dashFetch('/api/admin/config', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Origin: 'https://evil.example',
        Cookie: `admin-token=${state.playerA.token}`
      },
      body: JSON.stringify({ maintenance_mode: 'false' })
    });
    assert.equal(evilCfg.status, 403, formatHttpFailure('CSRF config POST', '/api/admin/config', evilCfg));
  });

  await t.test('authenticated normal player denied API (403) and dashboard pages (redirect)', async () => {
    const playerCfg = await dashFetch('/api/admin/config', {
      headers: { Cookie: `admin-token=${state.playerA.token}` }
    });
    assert.equal(
      playerCfg.status,
      403,
      `${formatHttpFailure('ADMIN player GET', '/api/admin/config', playerCfg)} (If HTTP 401, verify AdminDashboard .env.local matches STAGING_SUPABASE_URL)`
    );

    const playerPost = await dashFetch('/api/admin/config', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin, Cookie: `admin-token=${state.playerA.token}` },
      body: JSON.stringify({ maintenance_mode: 'false' })
    });
    assert.equal(playerPost.status, 403, formatHttpFailure('ADMIN player POST', '/api/admin/config', playerPost));

    const playerBanPost = await dashFetch(`/api/admin/players/${state.playerB?.userId || state.playerA.userId}/ban`, {
      method: 'POST',
      headers: { Origin: dashOrigin, Cookie: `admin-token=${state.playerA.token}` }
    });
    assert.equal(playerBanPost.status, 403, formatHttpFailure('ADMIN player ban POST', '/api/admin/players/:id/ban', playerBanPost));

    const playerReportPost = await dashFetch('/api/admin/reports/11111111-1111-1111-1111-111111111111/action', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin, Cookie: `admin-token=${state.playerA.token}` },
      body: JSON.stringify({ action: 'Dismissed' })
    });
    assert.equal(playerReportPost.status, 403, formatHttpFailure('ADMIN player report POST', '/api/admin/reports/:id/action', playerReportPost));

    // Stage 0 intentional contract: GET mutation endpoints are removed (405 Method Not Allowed)
    const playerBanGet = await dashFetch(`/api/admin/players/${state.playerB?.userId || state.playerA.userId}/ban`, {
      headers: { Cookie: `admin-token=${state.playerA.token}` }
    });
    assert.equal(playerBanGet.status, 405, formatHttpFailure('ADMIN ban GET removed -> 405', '/api/admin/players/:id/ban', playerBanGet));

    // Dashboard Server Components must independently deny non-admin JWT (SEC-C01)
    for (const p of ['/dashboard', '/dashboard/players', '/dashboard/matches', '/dashboard/reports']) {
      const pageRes = await dashFetch(p, {
        headers: { Cookie: `admin-token=${state.playerA.token}` }
      });
      assert.ok(
        [302, 303, 307, 308].includes(pageRes.status) && pageRes.location.includes('/login'),
        `SEC-C01 expected redirect to /login for non-admin on ${p}, got HTTP ${pageRes.status} Location=${pageRes.location}`
      );
    }
  });

  await t.test('POST /api/admin/login rejects invalid creds (401) and non-admin (403)', async () => {
    const badLogin = await dashFetch('/api/admin/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin },
      body: JSON.stringify({ email: PLAYER_A_MAIL || 'bad@test.local', password: 'wrong-password-123' })
    });
    assert.equal(badLogin.status, 401, formatHttpFailure('ADMIN bad login', '/api/admin/login', badLogin));

    const playerLogin = await dashFetch('/api/admin/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin },
      body: JSON.stringify({ email: PLAYER_A_MAIL, password: PLAYER_A_PASS })
    });
    assert.equal(playerLogin.status, 403, formatHttpFailure('ADMIN non-admin login', '/api/admin/login', playerLogin));
    assert.equal(extractCookieValue(playerLogin.setCookie, 'admin-token'), null, 'Non-admin login must not set admin-token cookie');
  });

  await t.test('authorized admin login/cookie flags, GET config, allowlist 400, GET ban 405, and logout', async (subT) => {
    if (!ADMIN_MAIL || !ADMIN_PASS || !hasSupabaseCore) {
      return subT.skip('BLOCKED: STAGING_ADMIN_EMAIL / STAGING_ADMIN_PASSWORD not configured');
    }

    const loginRes = await dashFetch('/api/admin/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin },
      body: JSON.stringify({ email: ADMIN_MAIL, password: ADMIN_PASS, rememberMe: false })
    });
    assert.equal(loginRes.status, 200, formatHttpFailure('ADMIN login POST', '/api/admin/login', loginRes));
    assert.match(loginRes.setCookie, /HttpOnly/i, 'admin-token cookie must be HttpOnly');
    assert.match(loginRes.setCookie, /SameSite=strict/i, 'admin-token cookie must be SameSite=Strict');

    const adminCookieVal = extractCookieValue(loginRes.setCookie, 'admin-token');
    assert.ok(adminCookieVal, 'admin-token cookie must be set on successful login');
    const cookieHeader = { Cookie: `admin-token=${adminCookieVal}` };

    const adminCfg = await dashFetch('/api/admin/config', { headers: cookieHeader });
    assert.equal(adminCfg.status, 200, formatHttpFailure('ADMIN authorized GET', '/api/admin/config', adminCfg));

    // Config allowlist rejection
    const unknownKey = await dashFetch('/api/admin/config', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin, ...cookieHeader },
      body: JSON.stringify({ evil_secret_key: 'leak' })
    });
    assert.equal(unknownKey.status, 400, formatHttpFailure('ADMIN config unknown key', '/api/admin/config', unknownKey));

    const badRange = await dashFetch('/api/admin/config', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Origin: dashOrigin, ...cookieHeader },
      body: JSON.stringify({ ad_coins_per_view: 999999 })
    });
    assert.equal(badRange.status, 400, formatHttpFailure('ADMIN config out-of-range', '/api/admin/config', badRange));

    // Invalid HTTP method check with valid admin session
    const adminBanGet = await dashFetch(`/api/admin/players/${state.playerA.userId}/ban`, { headers: cookieHeader });
    assert.equal(adminBanGet.status, 405, formatHttpFailure('ADMIN ban GET -> 405', '/api/admin/players/:id/ban', adminBanGet));

    const adminReportGet = await dashFetch('/api/admin/reports/11111111-1111-1111-1111-111111111111/action', { headers: cookieHeader });
    assert.equal(adminReportGet.status, 405, formatHttpFailure('ADMIN report GET -> 405', '/api/admin/reports/:id/action', adminReportGet));

    // Admin logout clears cookie
    const logoutRes = await dashFetch('/api/admin/logout', {
      method: 'POST',
      headers: { Origin: dashOrigin, ...cookieHeader }
    });
    assert.equal(logoutRes.status, 200, formatHttpFailure('ADMIN logout POST', '/api/admin/logout', logoutRes));
    assert.match(logoutRes.setCookie, /Max-Age=0/i, 'logout must expire admin-token cookie');
  });
});

test('MATCH-SERVICE: rejects unauth, player_id impersonation, invalid product, and stub tokens', async (t) => {
  if (!MATCH_URL || !state.playerA || !state.playerB) return t.skip('BLOCKED: STAGING_MATCH_SERVICE_URL or staging players unavailable');

  const health = await safeExternalFetch('MatchService', `${MATCH_URL}/health`);
  assert.equal(health.status, 200, `MatchService /health failed: HTTP ${health.status}`);

  async function postBilling(label, payload, token = null) {
    const res = await safeExternalFetch('MatchService', `${MATCH_URL}/billing/verify`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {})
      },
      body: JSON.stringify(payload)
    });
    const text = await res.text();
    let json = null;
    try { json = text ? JSON.parse(text) : null; } catch { json = text; }
    return { status: res.status, ok: res.ok, json };
  }

  await t.test('missing or invalid token -> 401', async () => {
    const unauthBilling = await postBilling('unauth', { productId: 'coins_100', purchaseToken: 'tok-unauth' });
    assert.equal(unauthBilling.status, 401, formatHttpFailure('MATCH-SERVICE unauth', '/billing/verify', unauthBilling));

    const badJwt = await postBilling('bad-jwt', { productId: 'coins_100', purchaseToken: 'tok-badjwt' }, 'invalid.jwt.token');
    assert.equal(badJwt.status, 401, formatHttpFailure('MATCH-SERVICE bad jwt', '/billing/verify', badJwt));
  });

  await t.test('authenticated player attempting player_id impersonation -> 403', async () => {
    const impersonate = await postBilling(
      'impersonate',
      { playerId: state.playerB.userId, productId: 'coins_100', purchaseToken: 'tok-imp' },
      state.playerA.token
    );
    assert.equal(
      impersonate.status,
      403,
      `${formatHttpFailure('MATCH-SERVICE impersonation', '/billing/verify', impersonate)} (If HTTP 401, ensure MatchService matches STAGING_SUPABASE_URL)`
    );
  });

  await t.test('authenticated player with invalid product -> 400', async () => {
    const badProduct = await postBilling(
      'bad-product',
      { productId: 'coins_999999', purchaseToken: 'tok-bad' },
      state.playerA.token
    );
    assert.equal(badProduct.status, 400, formatHttpFailure('MATCH-SERVICE invalid product', '/billing/verify', badProduct));
  });

  await t.test('stub-* token and unverified token fail closed (valid: false)', async () => {
    for (const tok of [`stub-free-${state.createdRunId}`, `nonstub-${state.createdRunId}`]) {
      const res = await postBilling('unverified-token', { productId: 'coins_100', purchaseToken: tok }, state.playerA.token);
      assert.ok(
        [200, 502, 503].includes(res.status),
        formatHttpFailure('MATCH-SERVICE unverified token', '/billing/verify', res)
      );
      assert.equal(res.json?.valid, false);
    }
  });
});
