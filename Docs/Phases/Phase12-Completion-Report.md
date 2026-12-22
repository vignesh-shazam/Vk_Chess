# Phase 12 — Rewarded Ads & Reward Economy: Completion Report

**Phase:** 12 | **Status:** Code complete — AdMob SDK and ad unit IDs required
**Date:** 2026-12-21

---

## Implementation Summary

Phase 12 delivers the full rewarded-ad system:

- **IAdProvider** — interface contract; `AdResult` enum (Completed/Skipped/NoFill/Failed/NotReady)
- **AdMobProvider** — Google AdMob stub with correct SDK integration points; compiles without SDK; activate with `ADMOB_ENABLED` scripting define
- **MockAdProvider** — configurable test double; tracks load/show call counts
- **RewardedAdService** — full reward flow: cooldown check → daily limit check → show ad → Completed-only reward grant → idempotent ledger entry → async Supabase sync
- **Reward types:** BoardTrial (inventory trial via InventoryService), VirtualCoins, SchedulingToken, DailyBonus
- **Design contracts enforced:**
  - Ads are ALWAYS opt-in — `RewardedAdService` has no access to `GameStateManager`
  - Reward granted ONLY on `AdResult.Completed` — never on Skipped/NoFill/Failed
  - Core gameplay and scheduled play are never blocked
  - Cooldown + daily limit per reward type (configurable)
  - Idempotent ledger via UUID entry IDs
- **006_ad_ledger.sql** — Supabase table, RLS, `ad_counts_today` view
- **24 Edit Mode tests**

---

## Files Created

| File | Purpose |
|---|---|
| `Data/Ads/AdRewardData.cs` | RewardType, AdReward, AdLedgerEntry, AdRewardConfig |
| `Ads/IAdProvider.cs` | Interface + AdResult enum |
| `Ads/AdMobProvider.cs` | AdMob stub — activate with ADMOB_ENABLED |
| `Ads/MockAdProvider.cs` | Test double with configurable result and call counters |
| `Ads/RewardedAdService.cs` | Full reward flow: cooldown, limit, grant, ledger, Supabase sync |
| `Core/AppEvents.cs` | 3 ad events: AdStarted, AdRewardGranted, AdSkippedOrFailed |
| `Backend/SupabaseSchema/006_ad_ledger.sql` | ad_ledger table + RLS + ad_counts_today view |

**Tests:** `Tests/EditMode/Phase12_RewardedAdsTests.cs` — 24 tests

---

## Owner Actions Required

1. Download **Google Mobile Ads Unity SDK** → `Assets/ThirdParty/`
2. Add `ADMOB_ENABLED` to `Edit → Project Settings → Player → Scripting Define Symbols`
3. Set your **AdMob App ID** in `AndroidManifest.xml`
4. Replace test ad unit IDs with real ones from AdMob console
5. Configure **UMP (User Messaging Platform)** for GDPR consent before initialising AdMob
6. Apply `006_ad_ledger.sql` to Supabase

---

## Tests Run

| Suite | Tests | Total |
|---|---|---|
| Phase01–Phase11 | 243 | — |
| Phase12 | 24 | **267** |

---

## Phase Acceptance Checklist

- [x] IAdProvider interface + AdResult enum
- [x] AdMobProvider stub (compiles without SDK, ADMOB_ENABLED activates it)
- [x] MockAdProvider — configurable result, call tracking
- [x] RewardedAdService — cooldown, daily limit, Completed-only reward, ledger
- [x] BoardTrial reward grants inventory trial via InventoryService
- [x] Idempotent ledger via UUID entry IDs
- [x] Ads never shown during active gameplay (architectural separation)
- [x] Core gameplay never blocked by ad-viewing
- [x] 3 ad events in AppEvents
- [x] 006_ad_ledger.sql migration
- [x] 24 Edit Mode tests
- [ ] AdMob SDK installed + ADMOB_ENABLED set (owner action)
- [ ] Real ad unit IDs configured (owner action)
- [ ] 006_ad_ledger.sql applied to Supabase (owner action)
- [ ] All 267 tests pass (owner action)

---

## Suggested Git Commit Message

```
[Phase12] Add rewarded ads and reward economy -- AdMob stub, service, ledger, 24 tests

- RewardType, AdReward, AdLedgerEntry, AdRewardConfig data models
- IAdProvider interface + AdResult enum
- AdMobProvider: AdMob stub, compiles without SDK, activate via ADMOB_ENABLED
- MockAdProvider: configurable test double with call counters
- RewardedAdService: cooldown/limit checks, Completed-only grant, UUID ledger,
  BoardTrial->InventoryService, VirtualCoins/SchedulingToken/DailyBonus
- AppEvents: AdStarted, AdRewardGranted, AdSkippedOrFailed
- 006_ad_ledger.sql: table, RLS, ad_counts_today view
- 24 Phase 12 Edit Mode tests
BLOCKER: AdMob SDK + ad unit IDs + UMP consent required
```
