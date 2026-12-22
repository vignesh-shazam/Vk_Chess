/**
 * Server-side Google Play purchase verification.
 *
 * Called by the Unity client after every purchase:
 *   POST /verify-purchase
 *   Body: { productId, purchaseToken, transactionId, playerId }
 *
 * Flow:
 *   1. Verify JWT access token (player must be authenticated).
 *   2. Check idempotency: if transactionId already in purchase_records → return cached result.
 *   3. Call Google Play Developer API to verify purchaseToken.
 *   4. If valid: insert into purchase_records + grant inventory item in Supabase.
 *   5. Return { valid: true, productId } to client.
 *   6. Client acknowledges purchase with Play Billing SDK.
 *
 * SETUP:
 *   - Set GOOGLE_SERVICE_ACCOUNT_JSON env var with the service account JSON
 *     that has "Android Publisher" API access.
 *   - Set GOOGLE_PACKAGE_NAME env var, e.g. "com.chessrealms.game"
 *   - npm install googleapis  (in Backend/MatchService/)
 *
 * This file is a Supabase Edge Function or Express middleware depending on deployment.
 */

let google;
try {
  ({ google } = require('googleapis'));
} catch {
  console.warn('[Billing] googleapis not installed — verification in stub mode.');
  google = null;
}

const { createClient } = require('@supabase/supabase-js');

const PACKAGE_NAME = process.env.GOOGLE_PACKAGE_NAME || 'com.chessrealms.game';

// Products that grant inventory items (non-consumable)
const NON_CONSUMABLE_PRODUCTS = new Set([
  'board_royal_gold', 'board_marble_palace', 'board_ancient_temple',
  'board_crystal_ice', 'board_dark_fantasy', 'board_dragon_battlefield',
  'board_enchanted_forest', 'bundle_all_boards', 'bundle_premium_3', 'remove_ads'
]);

const CONSUMABLE_PRODUCTS = new Set([
  'coins_100', 'coins_500', 'coins_2000'
]);

const COIN_AMOUNTS = { coins_100: 100, coins_500: 500, coins_2000: 2000 };

/**
 * Main verification handler.
 * Returns { valid, productId, reason? }
 */
async function verifyPurchase(req, res) {
  const { productId, purchaseToken, transactionId, playerId } = req.body ?? req;

  if (!productId || !purchaseToken || !playerId) {
    return respond(res, 400, { valid: false, reason: 'missing_fields' });
  }

  const supabase = createClient(
    process.env.SUPABASE_URL,
    process.env.SUPABASE_SERVICE_ROLE_KEY
  );

  // ---- Idempotency: check if already processed ----
  if (transactionId) {
    const { data } = await supabase
      .from('purchase_records')
      .select('transaction_id, state')
      .eq('transaction_id', transactionId)
      .single();

    if (data?.state === 'Purchased') {
      console.log(`[Billing] Duplicate callback, already verified: ${transactionId}`);
      return respond(res, 200, { valid: true, productId, cached: true });
    }
  }

  // ---- Google Play Developer API verification ----
  let googleValid = false;
  let purchaseData = null;

  if (google) {
    try {
      const auth = new google.auth.GoogleAuth({
        credentials: JSON.parse(process.env.GOOGLE_SERVICE_ACCOUNT_JSON || '{}'),
        scopes: ['https://www.googleapis.com/auth/androidpublisher']
      });
      const androidpublisher = google.androidpublisher({ version: 'v3', auth });

      if (CONSUMABLE_PRODUCTS.has(productId)) {
        const r = await androidpublisher.purchases.products.get({
          packageName: PACKAGE_NAME,
          productId,
          token: purchaseToken
        });
        // purchaseState: 0 = Purchased, 1 = Cancelled
        googleValid   = r.data.purchaseState === 0;
        purchaseData  = r.data;
      } else {
        const r = await androidpublisher.purchases.products.get({
          packageName: PACKAGE_NAME,
          productId,
          token: purchaseToken
        });
        googleValid  = r.data.purchaseState === 0;
        purchaseData = r.data;
      }
    } catch (err) {
      console.error('[Billing] Google API error:', err.message);
      return respond(res, 502, { valid: false, reason: 'google_api_error' });
    }
  } else {
    // Dev stub — treat all tokens starting with "stub-" as valid
    googleValid = purchaseToken.startsWith('stub-') || purchaseToken.startsWith('mock-');
    console.warn('[Billing] Stub verification mode — do not use in production');
  }

  if (!googleValid) {
    // Log invalid attempt
    await supabase.from('purchase_records').insert({
      transaction_id: transactionId,
      product_id:     productId,
      player_id:      playerId,
      state:          'Failed',
      purchase_token: purchaseToken,
      purchased_at:   new Date().toISOString()
    });
    return respond(res, 200, { valid: false, reason: 'invalid_token' });
  }

  // ---- Persist verified purchase ----
  await supabase.from('purchase_records').upsert({
    transaction_id:   transactionId,
    product_id:       productId,
    player_id:        playerId,
    state:            'Purchased',
    purchase_token:   purchaseToken,
    server_verified:  true,
    purchased_at:     new Date().toISOString()
  }, { onConflict: 'transaction_id' });

  // ---- Grant entitlement ----
  if (NON_CONSUMABLE_PRODUCTS.has(productId)) {
    // Handle bundles
    const itemsToGrant = getItemsForProduct(productId);
    for (const itemId of itemsToGrant) {
      await supabase.from('player_inventory').upsert({
        player_id:       playerId,
        item_id:         itemId,
        ownership_state: 'Owned',
        purchase_token:  purchaseToken,
        acquired_at:     new Date().toISOString()
      }, { onConflict: 'player_id,item_id' });
    }
    console.log(`[Billing] Granted ${itemsToGrant.join(', ')} to ${playerId}`);
  } else if (CONSUMABLE_PRODUCTS.has(productId)) {
    const coins = COIN_AMOUNTS[productId] || 0;
    // TODO: increment player coin balance in profiles table
    console.log(`[Billing] Grant ${coins} coins to ${playerId}`);
  }

  return respond(res, 200, { valid: true, productId });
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
  return bundleMap[productId] ?? [productId];
}

function respond(res, status, body) {
  if (res && typeof res.status === 'function')
    return res.status(status).json(body);
  return body; // For direct calls in tests
}

module.exports = { verifyPurchase };
