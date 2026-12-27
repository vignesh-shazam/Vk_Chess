/**
 * Billing & Coin Wallet Security Test Suite
 * Run: node Backend/MatchService/test/verifyPurchase.test.js
 */

const assert = require('assert');
const { createVerifyPurchaseHandler } = require('../src/billing/verifyPurchase');

function makeRes() {
  const out = { status: 0, body: null };
  return {
    out,
    status(code) {
      out.status = code;
      return {
        json(payload) {
          out.body = payload;
          return out;
        }
      };
    }
  };
}

function makeSupabaseMock(opts = {}) {
  const state = {
    rpcCalls: 0,
    lastRpcArgs: null,
    existingByToken: opts.existingByToken ?? null,
    precheckError: opts.precheckError ?? false,
    rpcError: opts.rpcError ?? null,
    balance: opts.initialBalance ?? 1000,
    fulfilledTokens: new Set(opts.fulfilledTokens || []),
    auditLogs: []
  };

  const client = {
    from(table) {
      if (table === 'purchase_records') {
        return {
          select() { return this; },
          eq() { return this; },
          async maybeSingle() {
            if (state.precheckError) throw new Error('db_connection_lost');
            if (state.existingByToken) return { data: state.existingByToken };
            return { data: null };
          },
          async upsert() { return { error: null }; }
        };
      }
      if (table === 'billing_audit_log') {
        return {
          async insert(row) { state.auditLogs.push(row); return { error: null }; }
        };
      }
      return { async upsert() { return { error: null }; } };
    },
    async rpc(name, args) {
      state.rpcCalls += 1;
      state.lastRpcArgs = args;
      if (state.rpcError) {
        return { data: null, error: { message: state.rpcError } };
      }
      if (state.fulfilledTokens.has(args.p_purchase_token)) {
        return { data: [{ already_fulfilled: true, new_balance: state.balance }], error: null };
      }
      state.fulfilledTokens.add(args.p_purchase_token);
      state.balance += args.p_coins;
      state.existingByToken = {
        transaction_id: args.p_transaction_id,
        player_id: args.p_player_id,
        state: 'Purchased',
        fulfillment_status: 'fulfilled',
        coins_granted: args.p_coins
      };
      return { data: [{ already_fulfilled: false, new_balance: state.balance }], error: null };
    }
  };

  return { state, createClient: () => client };
}

function makeGoogleMock({ purchaseState = 0, orderId = 'GPA.1234', quantity = 1, throwError = null } = {}) {
  return {
    auth: { GoogleAuth: class {} },
    androidpublisher() {
      return {
        purchases: {
          products: {
            async get() {
              if (throwError) throw new Error(throwError);
              return { data: { purchaseState, orderId, quantity } };
            }
          }
        }
      };
    }
  };
}

async function runTests() {
  const validAuth = async (token) => {
    if (token !== 'valid-jwt') throw new Error('invalid_jwt');
    return { userId: 'player-1' };
  };

  // 1. Invalid authentication
  {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: {}, body: { productId: 'coins_100', purchaseToken: 'tok-1' } }, res);
    assert.strictEqual(res.out.status, 401);
    assert.strictEqual(res.out.body.valid, false);
  }

  // 2. Player ID mismatch
  {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { playerId: 'player-2', productId: 'coins_100', purchaseToken: 'tok-1' } }, res);
    assert.strictEqual(res.out.status, 403);
  }

  // 3. Invalid product ID
  {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_999999', purchaseToken: 'tok-1' } }, res);
    assert.strictEqual(res.out.status, 400);
    assert.strictEqual(res.out.body.reason, 'invalid_product');
  }

  // 4. Wrong package name
  {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-1', packageName: 'com.fake.app' } }, res);
    assert.strictEqual(res.out.status, 400);
    assert.strictEqual(res.out.body.reason, 'wrong_package_name');
  }

  // 5. Invalid / canceled purchase token from Google Play
  {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ purchaseState: 1 }) });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-bad' } }, res);
    assert.strictEqual(res.out.status, 200);
    assert.strictEqual(res.out.body.valid, false);
    assert.strictEqual(sb.state.rpcCalls, 0);
  }

  // 6. Unverified / Google API error
  {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ throwError: 'invalid_grant' }) });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-err' } }, res);
    assert.strictEqual(res.out.status, 502);
    assert.strictEqual(res.out.body.valid, false);
  }

  // 7. Successful fulfillment + client arbitrary coins ignored
  {
    const sb = makeSupabaseMock({ initialBalance: 1000 });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ purchaseState: 0, orderId: 'GPA.500' }) });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_500', purchaseToken: 'tok-500', coins: 999999, amount: 999999 } }, res);
    assert.strictEqual(res.out.status, 200);
    assert.strictEqual(res.out.body.valid, true);
    assert.strictEqual(res.out.body.coinsGranted, 500);
    assert.strictEqual(res.out.body.newBalance, 1500);
    assert.strictEqual(sb.state.lastRpcArgs.p_coins, 500);

    // 8. Duplicate purchase token
    const resDup = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_500', purchaseToken: 'tok-500' } }, resDup);
    assert.strictEqual(resDup.out.status, 200);
    assert.strictEqual(resDup.out.body.cached, true);
    assert.strictEqual(sb.state.balance, 1500);
  }

  // 9. Concurrent fulfillment
  {
    const sb = makeSupabaseMock({ initialBalance: 100 });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ purchaseState: 0, orderId: 'GPA.CONC' }) });
    const r1 = makeRes();
    const r2 = makeRes();
    await Promise.all([
      handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-conc' } }, r1),
      handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-conc' } }, r2)
    ]);
    assert.strictEqual(sb.state.balance, 200);
    assert.strictEqual(r1.out.body.valid, true);
    assert.strictEqual(r2.out.body.valid, true);
    assert.strictEqual(r2.out.body.cached, true);
  }

  // 10. Database pre-check failure
  {
    const sb = makeSupabaseMock({ precheckError: true });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-dbfail' } }, res);
    assert.strictEqual(res.out.status, 500);
    assert.strictEqual(res.out.body.reason, 'database_error');
  }

  // 11. Wallet credit / RPC failure
  {
    const sb = makeSupabaseMock({ rpcError: 'wallet_update_failed' });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-rpcfail' } }, res);
    assert.strictEqual(res.out.status, 500);
    assert.strictEqual(res.out.body.valid, false);
    assert.strictEqual(res.out.body.reason, 'fulfillment_failed');
  }

  // 12. Refund / revocation handling
  {
    const sb = makeSupabaseMock({
      existingByToken: { transaction_id: 'GPA.REV', player_id: 'player-1', state: 'Refunded', fulfillment_status: 'revoked', coins_granted: 500 }
    });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_500', purchaseToken: 'tok-rev' } }, res);
    assert.strictEqual(res.out.status, 200);
    assert.strictEqual(res.out.body.valid, false);
    assert.strictEqual(res.out.body.reason, 'purchase_revoked');
  }

  console.log('BILLING_SECURITY_SUITE:ALL_12_CASES_PASS');
}

runTests().catch((err) => {
  console.error(err);
  process.exit(1);
});
