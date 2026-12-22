# VigMate — QA Test Plan & Report
## Phase 18: End-to-End QA, Security & Compliance

**Version:** 0.1.0 | **Date:** 2026-12-22 | **Status:** Tests defined

---

## Test Suite Summary

| Suite | File | Tests | Category |
|---|---|---|---|
| Chess Rules E2E | QA_ChessRulesE2E.cs | 20 | Gameplay |
| Security & Monetization | QA_SecurityMonetization.cs | 30 | Security/Economy |
| Phase 12 Rewarded Ads | Phase12_RewardedAdsTests.cs | 24 | Ads |
| Phase 12 FTP Monetization | Phase12_FTPMonetizationTests.cs | 30 | Monetization |
| Phase 05 Chess Rules | Phase05_ChessRulesTests.cs | 42 | Rules |
| Phase 01-16 (all phases) | Phase01-16_*.cs | 349 | All systems |
| **Total** | | **395+** | |

---

## QA-01 to QA-50: Test Cases

### Chess Rules (QA-01 to QA-20)

| ID | Test | Expected | Status |
|---|---|---|---|
| QA-01 | Start position loads correctly | FEN matches standard start | Defined |
| QA-02 | Illegal move rejected | Board unchanged, returns false | Defined |
| QA-03 | Fools Mate produces checkmate | BlackWins result | Defined |
| QA-04 | En passant available after double push | e6 in legal destinations | Defined |
| QA-05 | Kingside castle moves king and rook | g1=King, f1=Rook, h1=empty | Defined |
| QA-06 | Promotion — all 4 pieces selectable | 4 legal promotion moves | Defined |
| QA-07 | Fifty-move rule draws correctly | DrawReason.FiftyMoveRule | Defined |
| QA-08 | Stalemate detected | GameResult.Stalemate | Defined |
| QA-09 | Insufficient material K vs K | DrawReason.InsufficientMaterial | Defined |
| QA-10 | Undo restores previous position | FEN matches pre-move state | Defined |
| QA-11 | FEN round-trip all 6 fields | Input FEN == output FEN | Defined |
| QA-12 | PGN export contains move pairs | "1." and "2." present | Defined |
| QA-13 | Move history tracks all moves | Count = 3 after 3 moves | Defined |
| QA-14 | Reset restores start position | Standard FEN, 0 moves | Defined |
| QA-15 | KiwiPete perft depth 1 = 48 | Exactly 48 legal moves | Defined |
| QA-16 | Pinned piece cannot move | Returns false | Defined |
| QA-17 | Check evasion — only legal moves | King has evasion squares | Defined |
| QA-18 | Castling blocked by check | g1 and c1 not in destinations | Defined |
| QA-19 | Scholar's Mate | BlackWins checkmate | Defined |
| QA-20 | Full move number increments after black | Increases from 1 to 2 | Defined |

### Security (QA-21 to QA-26)

| ID | Test | Expected | Status |
|---|---|---|---|
| QA-21 | XSS script tag stripped | No `<script>` in output | Defined |
| QA-22 | SQL injection stripped | No `DROP TABLE` or `'--` in output | Defined |
| QA-23 | Normal text passes through | Unchanged | Defined |
| QA-24 | Rate limiter blocks after max requests | 4th request returns false | Defined |
| QA-25 | Different rate-limit keys are independent | player-B not affected by player-A | Defined |
| QA-26 | Rate limiter reset clears limit | Allowed again after reset | Defined |

### Monetization (QA-27 to QA-44)

| ID | Test | Expected | Status |
|---|---|---|---|
| QA-27 | Coin wallet never goes negative | Balance stays at 10, spend fails | Defined |
| QA-28 | Earn and spend are idempotent | Correct arithmetic | Defined |
| QA-29 | Wallet persists across instances | Second instance reads same balance | Defined |
| QA-30 | Completed ad grants reward | Success=true, Reward!=null | Defined |
| QA-31 | Skipped ad grants no reward | Success=false, Reward=null | Defined |
| QA-32 | NoFill ad — no error, no reward | Graceful failure | Defined |
| QA-33 | Daily ad limit enforced | Cooldown blocks immediate retry | Defined |
| QA-34 | Locked item cannot be equipped | EquipAsync returns false | Defined |
| QA-35 | Classic Wood always owned | IsOwned("classic_wood")=true | Defined |
| QA-36 | Purchase grants entitlement after server verify | IsOwned=true | Defined |
| QA-37 | Cancelled purchase grants no entitlement | IsOwned=false | Defined |
| QA-38 | Revocation removes entitlement | IsOwned=false after revoke | Defined |
| QA-39 | Daily reward blocked on second claim | Second claim returns false | Defined |
| QA-40 | Streak increments on first claim | Streak=1 | Defined |

### Branding & Config (QA-41 to QA-50)

| ID | Test | Expected | Status |
|---|---|---|---|
| QA-41 | FeatureFlags: purchases OFF in initial release | GooglePlayPurchases=false | Defined |
| QA-42 | FeatureFlags: ads and wallet ON | RewardedAds=true, CoinWallet=true | Defined |
| QA-43 | Package ID is com.vigmate.chess | PackageId correct | Defined |
| QA-44 | Tagline is defined | AppTagline not empty | Defined |
| QA-45 | Auto-detect graphics returns valid preset | 0, 1, or 2 | Defined |
| QA-46 | AdMob test ID is official Google test ID | Exact match | Defined |
| QA-47 | Schedule reminder does not throw | No exception | Defined |
| QA-48 | Cancel reminder does not throw | No exception | Defined |
| QA-49 | All phase types still compile | Types not null | Defined |
| QA-50 | Chess engine has no ad/purchase dependency | No Ads/Purchases namespace | Defined |

---

## Manual QA Checklist (Device Testing)

### Android Device Tests

- [ ] App launches on Android 6.0 (SDK 23) — min supported
- [ ] App launches on Android 14 (SDK 34) — target
- [ ] Bootstrap scene loads in < 5 seconds (cold start)
- [ ] No ANR during gameplay on mid-range device
- [ ] FPS ≥ 30 on Low quality preset (< 3GB RAM device)
- [ ] FPS ≥ 60 on Medium quality preset (Snapdragon 665+)
- [ ] Offline play works with airplane mode ON
- [ ] Save/load: kill app mid-game → relaunch → game resumes
- [ ] Rewarded ad loads and plays on real device
- [ ] Reward granted after completing ad
- [ ] No reward granted when skipping ad
- [ ] Daily reward persists across app restarts
- [ ] Coin balance persists across app restarts
- [ ] App icon appears correctly on launcher
- [ ] No white/stretched icon on any launcher background

### Online Tests (requires backend)

- [ ] Google Sign-In flow completes
- [ ] Guest auto-start on fresh install
- [ ] Match found within 30s in matchmaking queue
- [ ] Both clients receive legal moves
- [ ] Illegal move rejected server-side
- [ ] Clock ticks down and snaps on each move
- [ ] Disconnect → opponent sees "disconnected"
- [ ] Reconnect within 30s restores game
- [ ] Resign ends match correctly

---

## Security Hardening Checklist

- [ ] No hardcoded API keys in codebase (`git log -p | grep -i "supabase\|firebase\|admob"`)
- [ ] `SUPABASE_SERVICE_ROLE_KEY` not in any client-side code
- [ ] `SupabaseAnonKey` is anon (not service role) in GameConfig.asset
- [ ] Input sanitizer applied to all user-supplied display names
- [ ] Rate limiter applied to rewarded ad requests (RewardedAdService)
- [ ] Rate limiter applied to match moves (matchSession.js — 2/second)
- [ ] RLS enabled on all Supabase tables (verified in SQL Editor)
- [ ] Admin dashboard requires `is_admin=true` on every request
- [ ] No SQL injection possible (parameterised queries via supabase-js)
- [ ] Purchase tokens never trusted client-side — server verifies via Google Play API

---

## Known Issues at Phase 18

| ID | Issue | Severity | Resolution |
|---|---|---|---|
| KI-050 | QA_SecurityMonetization references AdService.AdShowResult — verify namespace import | Low | Fix import in test file if needed |
| KI-051 | InputSanitizer uses System.Text.RegularExpressions — verify asmdef reference | Low | Already included in .NET Standard 2.1 |
| KI-052 | Manual device QA not yet run — real device required | High | Owner action |
| KI-053 | Online QA requires live backend — not yet deployed | High | Phase 19 prerequisite |
