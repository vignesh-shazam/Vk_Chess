/**
 * Server-side Google Play purchase verification & atomic coin fulfillment.
 *
 * Route:
 *   POST /billing/verify  (alias: /verify-purchase)
 *   Headers: Authorization: Bearer <supabase_jwt>
 *   Body:    { productId, purchaseToken, transactionId?, playerId?, packageName? }
 *
 * Security & Idempotency (fail-closed):
 *   - Player identity is derived strictly from verified Supabase JWT.
 *   - Coin pack amounts are mapped strictly server-side (COIN_AMOUNTS).
 *   - No stub/mock token acceptance exists in runtime code (even outside production).
 *   - Missing googleapis or GOOGLE_SERVICE_ACCOUNT_JSON fails closed with 503.
 *   - Duplicate purchase tokens verify ownership, product_id, and revocation status.
 *   - Raw purchase tokens are never written to logs or audit tables (SHA-256 hashed).
 *   - Consumable coin packs are fulfilled atomically via Supabase RPC `fulfill_coin_purchase`.
 */

const crypto = require('crypto');

let defaultGoogle = null;
try {
  ({ google: defaultGoogle } = require('googleapis'));
} catch {
  console.error('[Billing] googleapis is not installed — billing verification disabled (fail-closed).');
}

const { createClient: defaultCreateClient } = require('@supabase/supabase-js');
const { verifyToken: defaultVerifyToken }   = require('../middleware/auth');

const DEFAULT_PACKAGE_NAME = 'com.vigmate.chess';
const MAX_PRODUCT_ID_LEN   = 64;
const MAX_TOKEN_LEN        = 4096;
const MAX_TX_ID_LEN        = 255;
const MAX_PACKAGE_LEN      = 255;
const MAX_QUANTITY         = 10;

const NON_CONSUMABLE_PRODUCTS = new Set([
  'board_royal_gold', 'board_marble_palace', 'board_ancient_temple',
  'board_crystal_ice', 'board_dark_fantasy', 'board_dragon_battlefield',
  'board_enchanted_forest', 'bundle_all_boards', 'bundle_premium_3', 'remove_ads'
]);

const COIN_AMOUNTS = Object.freeze({
  coins_100:  100,
  coins_500:  500,
  coins_2000: 2000
});

const CONSUMABLE_PRODUCTS = new Set(Object.keys(COIN_AMOUNTS));

function hashToken(token) {
  return crypto.createHash('sha256').update(String(token || '')).digest('hex').slice(0, 16);
}

function getItemsForProduct(productId) {
  const bundleMap = {
    bundle_all_boards: [
      'board_royal_gold', 'board_marble_palace', 'board_ancient_temple',
      'board_crystal_ice', 'board_dark_fantasy', 'board_dragon_battlefield',
      'board_enchanted_forest'
    ],
    bundle_premium_3: ['board_royal_gold', 'board_marble_palace', 'board_ancient_temple']
  };
  return bundleMap[productId] || [productId];
}

function respond(res, status, body) {
  if (res && typeof res.status === 'function') {
    return res.status(status).json(body);
  }
  return body;
}

function isNonEmptyString(value, maxLen) {
  return typeof value === 'string' && value.trim().length > 0 && value.length <= maxLen;
}

function parseServiceAccountCredentials() {
  const raw = process.env.GOOGLE_SERVICE_ACCOUNT_JSON;
  if (!raw || typeof raw !== 'string') return null;
  try {
    const parsed = JSON.parse(raw);
    if (!parsed || typeof parsed !== 'object' || !parsed.client_email || !parsed.private_key) {
      return null;
    }
    return parsed;
  } catch {
    return null;
  }
}

async function writeAuditLog(supabase, { playerId, productId, transactionId, tokenHash, outcome, details }) {
  try {
    const { error } = await supabase.from('billing_audit_log').insert({
      player_id:           playerId || null,
      product_id:          productId || null,
      transaction_id:      transactionId || null,
      purchase_token_hash: tokenHash || null,
      outcome,
      details:             details || {}
    });
    if (error) {
      console.warn(`[Billing] Audit log insert error: ${error.code || error.message}`);
    }
  } catch (err) {
    console.warn(`[Billing] Audit log insert skipped: ${err.message}`);
  }
}

function createVerifyPurchaseHandler(deps = {}) {
  const verifyTokenFn     = deps.verifyToken || defaultVerifyToken;
  const createClientFn    = deps.createClient || defaultCreateClient;
  const googleClient      = deps.google !== undefined ? deps.google : defaultGoogle;
  const getCredentialsFn  = deps.getCredentials || parseServiceAccountCredentials;
  const allowInjectedMock = Boolean(deps.google);
  const inFlightTokens    = new Map();

  async function processVerification(req, res) {
    const authHeader  = req.headers?.authorization || req.headers?.Authorization || '';
    const bearerToken = typeof authHeader === 'string' && authHeader.startsWith('Bearer ')
      ? authHeader.slice(7).trim()
      : null;

    let verifiedUser;
    try {
      verifiedUser = await verifyTokenFn(bearerToken);
    } catch {
      return respond(res, 401, { valid: false, reason: 'unauthorized' });
    }

    const body = req.body ?? req;
    const rawProductId     = body?.productId;
    const rawPurchaseToken = body?.purchaseToken;
    const rawTransactionId = body?.transactionId;
    const rawPlayerId      = body?.playerId;
    const rawPackageName   = body?.packageName;

    if (!isNonEmptyString(rawProductId, MAX_PRODUCT_ID_LEN) || !isNonEmptyString(rawPurchaseToken, MAX_TOKEN_LEN)) {
      return respond(res, 400, { valid: false, reason: 'missing_or_invalid_fields' });
    }
    if (rawTransactionId !== undefined && rawTransactionId !== null && !isNonEmptyString(rawTransactionId, MAX_TX_ID_LEN)) {
      return respond(res, 400, { valid: false, reason: 'invalid_transaction_id' });
    }
    if (rawPackageName !== undefined && rawPackageName !== null && !isNonEmptyString(rawPackageName, MAX_PACKAGE_LEN)) {
      return respond(res, 400, { valid: false, reason: 'invalid_package_name' });
    }
    if (rawPlayerId !== undefined && rawPlayerId !== null && rawPlayerId !== verifiedUser.userId) {
      return respond(res, 403, { valid: false, reason: 'player_mismatch' });
    }

    const productId     = rawProductId.trim();
    const purchaseToken = rawPurchaseToken.trim();
    const transactionId = rawTransactionId ? rawTransactionId.trim() : null;
    const packageName   = rawPackageName ? rawPackageName.trim() : null;

    const isConsumable    = CONSUMABLE_PRODUCTS.has(productId);
    const isNonConsumable = NON_CONSUMABLE_PRODUCTS.has(productId);
    if (!isConsumable && !isNonConsumable) {
      return respond(res, 400, { valid: false, reason: 'invalid_product' });
    }

    const expectedPackage = process.env.GOOGLE_PACKAGE_NAME || DEFAULT_PACKAGE_NAME;
    if (packageName && packageName !== expectedPackage) {
      return respond(res, 400, { valid: false, reason: 'wrong_package_name' });
    }

    const authoritativePlayerId = verifiedUser.userId;
    const tokenHash = hashToken(purchaseToken);
    const supabase  = createClientFn(
      process.env.SUPABASE_URL,
      process.env.SUPABASE_SERVICE_ROLE_KEY
    );

    // 1. Pre-check idempotency by purchase_token (fail closed on DB errors)
    let existingByToken = null;
    try {
      const { data, error: precheckErr } = await supabase
        .from('purchase_records')
        .select('transaction_id, product_id, player_id, state, fulfillment_status, coins_granted')
        .eq('purchase_token', purchaseToken)
        .maybeSingle();

      if (precheckErr) {
        console.error(`[Billing] Pre-check DB error (token=${tokenHash}): ${precheckErr.message}`);
        return respond(res, 500, { valid: false, reason: 'database_error' });
      }
      existingByToken = data;

      if (existingByToken) {
        if (existingByToken.player_id !== authoritativePlayerId) {
          await writeAuditLog(supabase, {
            playerId: authoritativePlayerId, productId, transactionId, tokenHash,
            outcome: 'invalid_token', details: { reason: 'token_belongs_to_other_player' }
          });
          return respond(res, 403, { valid: false, reason: 'token_ownership_mismatch' });
        }
        if (existingByToken.product_id && existingByToken.product_id !== productId) {
          await writeAuditLog(supabase, {
            playerId: authoritativePlayerId, productId,
            transactionId: existingByToken.transaction_id, tokenHash,
            outcome: 'product_mismatch',
            details: { recordedProductId: existingByToken.product_id }
          });
          return respond(res, 409, { valid: false, reason: 'product_mismatch' });
        }
        if (
          existingByToken.state === 'Refunded' ||
          existingByToken.state === 'Revoked' ||
          existingByToken.fulfillment_status === 'revoked'
        ) {
          return respond(res, 200, { valid: false, reason: 'purchase_revoked' });
        }
        if (existingByToken.fulfillment_status === 'fulfilled') {
          let currentBalance = null;
          try {
            const { data: prof } = await supabase
              .from('profiles')
              .select('coin_balance')
              .eq('id', authoritativePlayerId)
              .maybeSingle();
            if (prof && typeof prof.coin_balance === 'number') {
              currentBalance = prof.coin_balance;
            }
          } catch { /* best-effort balance fetch */ }

          await writeAuditLog(supabase, {
            playerId: authoritativePlayerId, productId,
            transactionId: existingByToken.transaction_id, tokenHash, outcome: 'duplicate'
          });
          return respond(res, 200, {
            valid: true,
            productId: existingByToken.product_id || productId,
            cached: true,
            coinsGranted: existingByToken.coins_granted || 0,
            newBalance: currentBalance
          });
        }
      }
    } catch (err) {
      console.error(`[Billing] Pre-check DB error (token=${tokenHash}): ${err.message}`);
      return respond(res, 500, { valid: false, reason: 'database_error' });
    }

    // 2. Verify with Google Play Developer API (always fail closed — no stub/mock bypass)
    if (!googleClient) {
      return respond(res, 503, { valid: false, reason: 'verification_unavailable' });
    }

    const credentials = allowInjectedMock ? (getCredentialsFn() || {}) : getCredentialsFn();
    if (!allowInjectedMock && !credentials) {
      console.error('[Billing] GOOGLE_SERVICE_ACCOUNT_JSON missing or invalid — failing closed.');
      return respond(res, 503, { valid: false, reason: 'verification_unavailable' });
    }

    let googleValid    = false;
    let googlePending  = false;
    let googleCanceled = false;
    let googleOrderId  = transactionId || null;
    let quantity       = 1;

    try {
      const auth = new googleClient.auth.GoogleAuth({
        credentials,
        scopes: ['https://www.googleapis.com/auth/androidpublisher']
      });
      const androidpublisher = googleClient.androidpublisher({ version: 'v3', auth });
      const r = await androidpublisher.purchases.products.get({
        packageName: expectedPackage,
        productId,
        token: purchaseToken
      });
      const data = r?.data || {};
      googleOrderId = data.orderId || googleOrderId;
      const parsedQty = parseInt(data.quantity ?? 1, 10);
      if (!Number.isInteger(parsedQty) || parsedQty < 1 || parsedQty > MAX_QUANTITY) {
        return respond(res, 400, { valid: false, reason: 'invalid_quantity' });
      }
      quantity = parsedQty;

      if (data.purchaseState === 0) {
        googleValid = true;
      } else if (data.purchaseState === 2) {
        googlePending = true;
      } else {
        googleCanceled = true;
      }
    } catch (err) {
      console.error(`[Billing] Google API error (token=${tokenHash}): ${err.message}`);
      await writeAuditLog(supabase, {
        playerId: authoritativePlayerId, productId, transactionId, tokenHash,
        outcome: 'google_api_error', details: { message: err.message }
      });
      return respond(res, 502, { valid: false, reason: 'google_api_error' });
    }

    const txId = existingByToken?.transaction_id || googleOrderId || `gp_${authoritativePlayerId}_${tokenHash}`;

    if (googlePending) {
      return respond(res, 202, { valid: false, pending: true, reason: 'purchase_pending' });
    }

    if (!googleValid) {
      const state   = googleCanceled ? 'Refunded' : 'Failed';
      const outcome = googleCanceled ? 'refunded' : 'invalid_token';
      try {
        if (existingByToken) {
          await supabase
            .from('purchase_records')
            .update({
              state,
              fulfillment_status: googleCanceled ? 'revoked' : 'failed',
              server_verified:    false,
              error_reason:       outcome
            })
            .eq('purchase_token', purchaseToken)
            .eq('player_id', authoritativePlayerId);
        } else {
          await supabase.from('purchase_records').insert({
            transaction_id:     txId,
            product_id:         productId,
            player_id:          authoritativePlayerId,
            state,
            fulfillment_status: googleCanceled ? 'revoked' : 'failed',
            purchase_token:     purchaseToken,
            server_verified:    false,
            error_reason:       outcome,
            purchased_at:       new Date().toISOString()
          });
        }
      } catch { /* best-effort failure record */ }

      await writeAuditLog(supabase, {
        playerId: authoritativePlayerId, productId, transactionId: txId, tokenHash, outcome
      });
      return respond(res, 200, {
        valid: false,
        reason: googleCanceled ? 'purchase_canceled_or_refunded' : 'invalid_token'
      });
    }

    // 3. Atomic fulfillment for consumables via Supabase RPC
    if (isConsumable) {
      const unitCoins  = COIN_AMOUNTS[productId];
      const totalCoins = unitCoins * quantity;

      const { data: rpcData, error: rpcError } = await supabase.rpc('fulfill_coin_purchase', {
        p_player_id:      authoritativePlayerId,
        p_transaction_id: txId,
        p_product_id:     productId,
        p_purchase_token: purchaseToken,
        p_package_name:   expectedPackage,
        p_coins:          totalCoins,
        p_quantity:       quantity
      });

      if (rpcError) {
        console.error(`[Billing] Fulfillment RPC failed (tx=${txId}, token=${tokenHash}): ${rpcError.message}`);
        await writeAuditLog(supabase, {
          playerId: authoritativePlayerId, productId, transactionId: txId, tokenHash,
          outcome: 'fulfillment_failed', details: { message: rpcError.message }
        });
        return respond(res, 500, { valid: false, reason: 'fulfillment_failed' });
      }

      const row = Array.isArray(rpcData) ? rpcData[0] : rpcData;
      const alreadyFulfilled = Boolean(row?.already_fulfilled);
      const newBalance       = row?.new_balance ?? null;

      await writeAuditLog(supabase, {
        playerId: authoritativePlayerId, productId, transactionId: txId, tokenHash,
        outcome: alreadyFulfilled ? 'duplicate' : 'verified',
        details: { coinsGranted: alreadyFulfilled ? 0 : totalCoins, newBalance }
      });

      return respond(res, 200, {
        valid: true,
        productId,
        coinsGranted: alreadyFulfilled ? 0 : totalCoins,
        newBalance,
        cached: alreadyFulfilled
      });
    }

    // Non-consumable board / bundle / remove_ads:
    // Record pending first, grant every inventory item (failing closed on error),
    // and mark fulfilled only after all items succeed.
    const { error: pendingErr } = await supabase.from('purchase_records').upsert({
      transaction_id:     txId,
      product_id:         productId,
      player_id:          authoritativePlayerId,
      state:              'Purchased',
      fulfillment_status: 'pending',
      purchase_token:     purchaseToken,
      package_name:       expectedPackage,
      server_verified:    true,
      purchased_at:       new Date().toISOString()
    }, { onConflict: 'transaction_id' });

    if (pendingErr) {
      return respond(res, 500, { valid: false, reason: 'fulfillment_failed' });
    }

    const itemsToGrant = getItemsForProduct(productId);
    for (const itemId of itemsToGrant) {
      const { error: invErr } = await supabase.from('player_inventory').upsert({
        player_id:       authoritativePlayerId,
        item_id:         itemId,
        ownership_state: 'Owned',
        purchase_token:  purchaseToken,
        acquired_at:     new Date().toISOString()
      }, { onConflict: 'player_id,item_id' });
      if (invErr) {
        console.error(`[Billing] Inventory upsert failed (tx=${txId}, item=${itemId}): ${invErr.message}`);
        await writeAuditLog(supabase, {
          playerId: authoritativePlayerId, productId, transactionId: txId, tokenHash,
          outcome: 'fulfillment_failed', details: { failedItem: itemId }
        });
        return respond(res, 500, { valid: false, reason: 'fulfillment_failed' });
      }
    }

    const { error: markErr } = await supabase.from('purchase_records').update({
      fulfillment_status: 'fulfilled',
      fulfilled_at:       new Date().toISOString(),
      error_reason:       null
    }).eq('transaction_id', txId).eq('player_id', authoritativePlayerId);

    if (markErr) {
      return respond(res, 500, { valid: false, reason: 'fulfillment_failed' });
    }

    await writeAuditLog(supabase, {
      playerId: authoritativePlayerId, productId, transactionId: txId, tokenHash,
      outcome: 'verified', details: { itemsGranted: itemsToGrant }
    });

    return respond(res, 200, { valid: true, productId });
  }

  return async function verifyPurchaseHandler(req, res) {
    const rawToken = (req.body ?? req)?.purchaseToken;
    const token = typeof rawToken === 'string' ? rawToken.trim() : '';
    if (!token) {
      return processVerification(req, res);
    }

    const prev = inFlightTokens.get(token);
    if (prev) {
      try { await prev; } catch { /* ignore */ }
      return processVerification(req, res);
    }

    const promise = processVerification(req, res);
    inFlightTokens.set(token, promise);
    try {
      return await promise;
    } finally {
      if (inFlightTokens.get(token) === promise) {
        inFlightTokens.delete(token);
      }
    }
  };
}

const verifyPurchase = createVerifyPurchaseHandler();

module.exports = {
  verifyPurchase,
  createVerifyPurchaseHandler,
  COIN_AMOUNTS,
  NON_CONSUMABLE_PRODUCTS,
  CONSUMABLE_PRODUCTS,
  hashToken
};
