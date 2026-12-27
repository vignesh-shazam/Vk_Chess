/**
 * Server-side Google Play purchase verification & atomic coin fulfillment.
 *
 * Route:
 *   POST /billing/verify  (alias: /verify-purchase)
 *   Headers: Authorization: Bearer <supabase_jwt>
 *   Body:    { productId, purchaseToken, transactionId?, playerId?, packageName? }
 *
 * Security & Idempotency:
 *   - Player identity is derived strictly from verified Supabase JWT.
 *   - Coin pack amounts are mapped strictly server-side (COIN_AMOUNTS).
 *   - Raw purchase tokens are never written to logs or audit tables (SHA-256 hashed).
 *   - Concurrent requests for the same purchaseToken are coalesced/serialized.
 *   - Consumable coin packs are fulfilled atomically via Supabase RPC `fulfill_coin_purchase`.
 */

const crypto = require('crypto');

let defaultGoogle = null;
try {
  ({ google: defaultGoogle } = require('googleapis'));
} catch {
  console.warn('[Billing] googleapis not installed — verification in stub mode (non-production only).');
}

const { createClient: defaultCreateClient } = require('@supabase/supabase-js');
const { verifyToken: defaultVerifyToken }   = require('../middleware/auth');

const DEFAULT_PACKAGE_NAME = 'com.vigmate.chess';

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

async function writeAuditLog(supabase, { playerId, productId, transactionId, tokenHash, outcome, details }) {
  try {
    await supabase.from('billing_audit_log').insert({
      player_id:           playerId || null,
      product_id:          productId || null,
      transaction_id:      transactionId || null,
      purchase_token_hash: tokenHash || null,
      outcome,
      details:             details || {}
    });
  } catch (err) {
    console.warn(`[Billing] Audit log insert skipped: ${err.message}`);
  }
}

function createVerifyPurchaseHandler(deps = {}) {
  const verifyTokenFn  = deps.verifyToken || defaultVerifyToken;
  const createClientFn = deps.createClient || defaultCreateClient;
  const googleClient   = deps.google !== undefined ? deps.google : defaultGoogle;
  const inFlightTokens = new Map();

  async function processVerification(req, res) {
    const authHeader  = req.headers?.authorization || req.headers?.Authorization || '';
    const bearerToken = authHeader.startsWith('Bearer ') ? authHeader.slice(7).trim() : null;

    let verifiedUser;
    try {
      verifiedUser = await verifyTokenFn(bearerToken);
    } catch {
      return respond(res, 401, { valid: false, reason: 'unauthorized' });
    }

    const body = req.body ?? req;
    const { productId, purchaseToken, transactionId, playerId, packageName } = body;

    if (!productId || !purchaseToken) {
      return respond(res, 400, { valid: false, reason: 'missing_fields' });
    }
    if (playerId && playerId !== verifiedUser.userId) {
      return respond(res, 403, { valid: false, reason: 'player_mismatch' });
    }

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

    // 1. Pre-check idempotency by purchase_token or transaction_id
    try {
      const { data: existingByToken } = await supabase
        .from('purchase_records')
        .select('transaction_id, player_id, state, fulfillment_status, coins_granted')
        .eq('purchase_token', purchaseToken)
        .maybeSingle();

      if (existingByToken) {
        if (existingByToken.player_id !== authoritativePlayerId) {
          await writeAuditLog(supabase, {
            playerId: authoritativePlayerId, productId, transactionId, tokenHash,
            outcome: 'invalid_token', details: { reason: 'token_belongs_to_other_player' }
          });
          return respond(res, 403, { valid: false, reason: 'token_ownership_mismatch' });
        }
        if (existingByToken.state === 'Refunded' || existingByToken.state === 'Revoked') {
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
            valid: true, productId, cached: true,
            coinsGranted: existingByToken.coins_granted || 0,
            newBalance: currentBalance
          });
        }
      }
    } catch (err) {
      console.error(`[Billing] Pre-check DB error (token=${tokenHash}): ${err.message}`);
      return respond(res, 500, { valid: false, reason: 'database_error' });
    }

    // 2. Verify with Google Play Developer API
    let googleValid    = false;
    let googlePending  = false;
    let googleCanceled = false;
    let googleOrderId  = transactionId || null;
    let quantity       = 1;

    if (googleClient) {
      try {
        const auth = new googleClient.auth.GoogleAuth({
          credentials: JSON.parse(process.env.GOOGLE_SERVICE_ACCOUNT_JSON || '{}'),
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
        quantity      = Math.max(parseInt(data.quantity ?? 1, 10) || 1, 1);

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
    } else if (process.env.NODE_ENV !== 'production') {
      googleValid = purchaseToken.startsWith('stub-') || purchaseToken.startsWith('mock-');
    } else {
      return respond(res, 503, { valid: false, reason: 'verification_unavailable' });
    }

    const txId = googleOrderId || `gp_${authoritativePlayerId}_${tokenHash}`;

    if (googlePending) {
      return respond(res, 202, { valid: false, pending: true, reason: 'purchase_pending' });
    }

    if (!googleValid) {
      const state = googleCanceled ? 'Refunded' : 'Failed';
      const outcome = googleCanceled ? 'refunded' : 'invalid_token';
      try {
        await supabase.from('purchase_records').upsert({
          transaction_id:     txId,
          product_id:         productId,
          player_id:          authoritativePlayerId,
          state,
          fulfillment_status: googleCanceled ? 'revoked' : 'failed',
          purchase_token:     purchaseToken,
          server_verified:    false,
          error_reason:       outcome,
          purchased_at:       new Date().toISOString()
        }, { onConflict: 'transaction_id' });
      } catch { /* best-effort log */ }

      await writeAuditLog(supabase, {
        playerId: authoritativePlayerId, productId, transactionId: txId, tokenHash, outcome
      });
      return respond(res, 200, {
        valid: false,
        reason: googleCanceled ? 'purchase_canceled_or_refunded' : 'invalid_token'
      });
    }

    // 3. Atomic fulfillment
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
        details: { coinsGranted: totalCoins, newBalance }
      });

      return respond(res, 200, {
        valid: true,
        productId,
        coinsGranted: alreadyFulfilled ? 0 : totalCoins,
        newBalance,
        cached: alreadyFulfilled
      });
    }

    // Non-consumable board / bundle / remove_ads
    const { error: upsertErr } = await supabase.from('purchase_records').upsert({
      transaction_id:     txId,
      product_id:         productId,
      player_id:          authoritativePlayerId,
      state:              'Purchased',
      fulfillment_status: 'fulfilled',
      purchase_token:     purchaseToken,
      package_name:       expectedPackage,
      server_verified:    true,
      fulfilled_at:       new Date().toISOString(),
      purchased_at:       new Date().toISOString()
    }, { onConflict: 'transaction_id' });

    if (upsertErr) {
      return respond(res, 500, { valid: false, reason: 'fulfillment_failed' });
    }

    const itemsToGrant = getItemsForProduct(productId);
    for (const itemId of itemsToGrant) {
      await supabase.from('player_inventory').upsert({
        player_id:       authoritativePlayerId,
        item_id:         itemId,
        ownership_state: 'Owned',
        purchase_token:  purchaseToken,
        acquired_at:     new Date().toISOString()
      }, { onConflict: 'player_id,item_id' });
    }

    await writeAuditLog(supabase, {
      playerId: authoritativePlayerId, productId, transactionId: txId, tokenHash,
      outcome: 'verified', details: { itemsGranted: itemsToGrant }
    });

    return respond(res, 200, { valid: true, productId });
  }

  return async function verifyPurchaseHandler(req, res) {
    const token = (req.body ?? req)?.purchaseToken;
    if (!token) {
      return processVerification(req, res);
    }

    const prev = inFlightTokens.get(token);
    if (prev) {
      // Wait for the in-flight request to finish, then run idempotency check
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
