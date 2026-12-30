/**
 * Billing & Coin Wallet Security Jest Suite
 * Run: npm test (from Backend/MatchService/)
 */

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
    precheckErrorObj: opts.precheckErrorObj ?? null,
    precheckThrow: opts.precheckThrow ?? false,
    rpcError: opts.rpcError ?? null,
    inventoryError: opts.inventoryError ?? null,
    balance: opts.initialBalance ?? 1000,
    fulfilledTokens: new Set(opts.fulfilledTokens || []),
    purchaseRecords: [],
    inventoryWrites: [],
    auditLogs: []
  };

  const client = {
    from(table) {
      if (table === 'purchase_records') {
        return {
          select() { return this; },
          eq() { return this; },
          async maybeSingle() {
            if (state.precheckThrow) throw new Error('db_connection_lost');
            if (state.precheckErrorObj) return { data: null, error: state.precheckErrorObj };
            if (state.existingByToken) return { data: state.existingByToken, error: null };
            return { data: null, error: null };
          },
          async upsert(row) {
            state.purchaseRecords.push({ op: 'upsert', row });
            return { error: null };
          },
          async insert(row) {
            state.purchaseRecords.push({ op: 'insert', row });
            return { error: null };
          },
          update(patch) {
            const entry = { op: 'update', patch };
            state.purchaseRecords.push(entry);
            return {
              eq() { return this; },
              then(resolve) { return Promise.resolve({ error: null }).then(resolve); }
            };
          }
        };
      }
      if (table === 'player_inventory') {
        return {
          async upsert(row) {
            state.inventoryWrites.push(row);
            if (state.inventoryError) return { error: { message: state.inventoryError } };
            return { error: null };
          }
        };
      }
      if (table === 'profiles') {
        return {
          select() { return this; },
          eq() { return this; },
          async maybeSingle() { return { data: { coin_balance: state.balance }, error: null }; }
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
        product_id: args.p_product_id,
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

const validAuth = async (token) => {
  if (token !== 'valid-jwt') throw new Error('invalid_jwt');
  return { userId: 'player-1' };
};

describe('verifyPurchaseHandler security & idempotency', () => {
  test('1. rejects missing/invalid authentication with 401', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: {}, body: { productId: 'coins_100', purchaseToken: 'tok-1' } }, res);
    expect(res.out.status).toBe(401);
    expect(res.out.body.valid).toBe(false);
  });

  test('2. rejects playerId impersonation with 403', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { playerId: 'player-2', productId: 'coins_100', purchaseToken: 'tok-1' } }, res);
    expect(res.out.status).toBe(403);
  });

  test('3. rejects invalid product ID with 400', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_999999', purchaseToken: 'tok-1' } }, res);
    expect(res.out.status).toBe(400);
    expect(res.out.body.reason).toBe('invalid_product');
  });

  test('4. rejects wrong package name (including legacy com.vigmate.chess) with 400 and accepts com.vking.chess', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const resFake = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-1', packageName: 'com.fake.app' } }, resFake);
    expect(resFake.out.status).toBe(400);
    expect(resFake.out.body.reason).toBe('wrong_package_name');

    const resOld = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-1', packageName: 'com.vigmate.chess' } }, resOld);
    expect(resOld.out.status).toBe(400);
    expect(resOld.out.body.reason).toBe('wrong_package_name');

    const resNew = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-vking', packageName: 'com.vking.chess' } }, resNew);
    expect(resNew.out.status).toBe(200);
    expect(resNew.out.body.valid).toBe(true);
  });

  test('5. rejects canceled purchase state without crediting coins', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ purchaseState: 1 }) });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-bad' } }, res);
    expect(res.out.status).toBe(200);
    expect(res.out.body.valid).toBe(false);
    expect(sb.state.rpcCalls).toBe(0);
  });

  test('6. fails closed (502) on Google API error', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ throwError: 'invalid_grant' }) });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-err' } }, res);
    expect(res.out.status).toBe(502);
    expect(res.out.body.valid).toBe(false);
  });

  test('7. fulfills verified consumable ignoring client coin fields and deduplicates replay', async () => {
    const sb = makeSupabaseMock({ initialBalance: 1000 });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ purchaseState: 0, orderId: 'GPA.500' }) });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_500', purchaseToken: 'tok-500', coins: 999999, amount: 999999 } }, res);
    expect(res.out.status).toBe(200);
    expect(res.out.body.valid).toBe(true);
    expect(res.out.body.coinsGranted).toBe(500);
    expect(res.out.body.newBalance).toBe(1500);
    expect(sb.state.lastRpcArgs.p_coins).toBe(500);

    const resDup = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_500', purchaseToken: 'tok-500' } }, resDup);
    expect(resDup.out.status).toBe(200);
    expect(resDup.out.body.cached).toBe(true);
    expect(sb.state.balance).toBe(1500);
  });

  test('8. coalesces concurrent fulfillment requests for same token', async () => {
    const sb = makeSupabaseMock({ initialBalance: 100 });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ purchaseState: 0, orderId: 'GPA.CONC' }) });
    const r1 = makeRes();
    const r2 = makeRes();
    await Promise.all([
      handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-conc' } }, r1),
      handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-conc' } }, r2)
    ]);
    expect(sb.state.balance).toBe(200);
    expect(r1.out.body.valid).toBe(true);
    expect(r2.out.body.valid).toBe(true);
    expect(r2.out.body.cached).toBe(true);
  });

  test('9. fails closed (500) when DB pre-check throws', async () => {
    const sb = makeSupabaseMock({ precheckThrow: true });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-dbfail' } }, res);
    expect(res.out.status).toBe(500);
    expect(res.out.body.reason).toBe('database_error');
  });

  test('10. fails closed (500) when DB pre-check returns error object', async () => {
    const sb = makeSupabaseMock({ precheckErrorObj: { message: 'timeout' } });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-dberr' } }, res);
    expect(res.out.status).toBe(500);
    expect(res.out.body.reason).toBe('database_error');
  });

  test('11. fails closed (500) when fulfillment RPC errors', async () => {
    const sb = makeSupabaseMock({ rpcError: 'wallet_update_failed' });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-rpcfail' } }, res);
    expect(res.out.status).toBe(500);
    expect(res.out.body.valid).toBe(false);
    expect(res.out.body.reason).toBe('fulfillment_failed');
  });

  test('12. rejects revoked purchase state and revoked fulfillment_status', async () => {
    const sb = makeSupabaseMock({
      existingByToken: { transaction_id: 'GPA.REV', product_id: 'coins_500', player_id: 'player-1', state: 'Purchased', fulfillment_status: 'revoked', coins_granted: 500 }
    });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_500', purchaseToken: 'tok-rev' } }, res);
    expect(res.out.status).toBe(200);
    expect(res.out.body.valid).toBe(false);
    expect(res.out.body.reason).toBe('purchase_revoked');
  });

  test('13. Stage 0 regression: rejects stub-* and mock-* tokens when googleapis unavailable (no non-prod bypass)', async () => {
    const prevEnv = process.env.NODE_ENV;
    process.env.NODE_ENV = 'development';
    try {
      const sb = makeSupabaseMock();
      const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: null });
      for (const tok of ['stub-free-coins', 'mock-free-coins']) {
        const res = makeRes();
        await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_2000', purchaseToken: tok } }, res);
        expect(res.out.status).toBe(503);
        expect(res.out.body.valid).toBe(false);
        expect(res.out.body.reason).toBe('verification_unavailable');
      }
      expect(sb.state.rpcCalls).toBe(0);
    } finally {
      process.env.NODE_ENV = prevEnv;
    }
  });

  test('14. Stage 0 regression: rejects token replay with mismatched productId (409)', async () => {
    const sb = makeSupabaseMock({
      existingByToken: { transaction_id: 'GPA.100', product_id: 'coins_100', player_id: 'player-1', state: 'Purchased', fulfillment_status: 'fulfilled', coins_granted: 100 }
    });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'bundle_all_boards', purchaseToken: 'tok-100' } }, res);
    expect(res.out.status).toBe(409);
    expect(res.out.body.valid).toBe(false);
    expect(res.out.body.reason).toBe('product_mismatch');
  });

  test('15. Stage 0 regression: rejects non-string and oversized purchase fields (400)', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock() });
    const r1 = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: ['coins_100'], purchaseToken: 'tok-1' } }, r1);
    expect(r1.out.status).toBe(400);
    const r2 = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'x'.repeat(5000) } }, r2);
    expect(r2.out.status).toBe(400);
  });

  test('16. Stage 0 regression: non-consumable inventory upsert failure does not mark fulfilled', async () => {
    const sb = makeSupabaseMock({ inventoryError: 'inv_write_failed' });
    const handler = createVerifyPurchaseHandler({ verifyToken: validAuth, createClient: sb.createClient, google: makeGoogleMock({ purchaseState: 0, orderId: 'GPA.BOARD' }) });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'board_royal_gold', purchaseToken: 'tok-board' } }, res);
    expect(res.out.status).toBe(500);
    expect(res.out.body.valid).toBe(false);
    const markedFulfilled = sb.state.purchaseRecords.some(
      (r) => r.patch?.fulfillment_status === 'fulfilled' || r.row?.fulfillment_status === 'fulfilled'
    );
    expect(markedFulfilled).toBe(false);
  });

  test('17. Stage 0 regression: missing GOOGLE_SERVICE_ACCOUNT_JSON fails closed with 503', async () => {
    const sb = makeSupabaseMock();
    const handler = createVerifyPurchaseHandler({
      verifyToken: validAuth,
      createClient: sb.createClient,
      getCredentials: () => null
    });
    const res = makeRes();
    await handler({ headers: { authorization: 'Bearer valid-jwt' }, body: { productId: 'coins_100', purchaseToken: 'tok-nocreds' } }, res);
    expect(res.out.status).toBe(503);
    expect(res.out.body.valid).toBe(false);
    expect(res.out.body.reason).toBe('verification_unavailable');
  });
});
