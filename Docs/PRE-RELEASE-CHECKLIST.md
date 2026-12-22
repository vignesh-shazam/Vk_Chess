# VigMate — Pre-Release Master Checklist

**Game:** VigMate — Think Smart. Play Legendary.
**Package ID:** com.vigmate.chess
**Target:** Google Play Store (Android ARM64)
**Last Updated:** 2026-12-22

> **HOW TO USE THIS DOCUMENT**
> Work through each section top to bottom before submitting to Play Store.
> Mark each item [ ] -> [x] as you complete it.
> Items marked BLOCKER must be resolved. Others are strongly recommended.

---

## LEGEND

| Symbol | Meaning |
|---|---|
| 🔴 BLOCKER | Cannot ship without this. App will crash, be rejected, or violate policy. |
| 🟡 IMPORTANT | Strongly recommended before release. Serious user-facing issues if skipped. |
| 🟢 NICE TO HAVE | Polish / future. Can ship without, but should be noted. |
| ⚙️ OWNER ACTION | Requires a credential, account, or external service from the project owner. |
| 🧪 VERIFY IN UNITY | Must be checked inside the Unity Editor. |
| 📱 VERIFY ON DEVICE | Must be tested on a real Android device. |

---

# SECTION 1 — UNITY PROJECT SETUP

## 1.1 Player Settings

- [ ] 🔴 **Product Name** = `VigMate` *(set in ProjectSettings — already done)*
- [ ] 🔴 **Package ID** = `com.vigmate.chess` *(set in ProjectSettings — already done)*
- [ ] 🔴 **Company Name** = `VigMate` *(set — already done)*
- [ ] 🔴 **Bundle Version** = final release version (e.g. `1.0.0`) — currently `0.1.0`
- [ ] 🔴 **Bundle Version Code** = integer, increment on every Play Store upload (e.g. `1`)
- [ ] 🟡 **Min SDK** = 23 (Android 6.0) — already set, verify no APIs below 23 are used
- [ ] 🟡 **Target SDK** = 34 — already set, required for Play Store 2024+
- [ ] 🔴 **Architecture** = ARM64 only — already set
- [ ] 🟡 **Graphics API** = Vulkan + OpenGL ES 3.0 fallback — verify in Build Settings
- [ ] 🟡 **Active Input Handling** = Input System (New) only — verify no legacy Input calls remain
- [ ] 🟡 **Scripting Backend** = IL2CPP (required for ARM64 AAB)
- [ ] 🟡 **API Compatibility Level** = .NET Standard 2.1

## 1.2 Icon & Splash

- [ ] 🔴 🧪 **Run `VigMate → Apply Branding Icons`** in Unity Editor to wire icon into PlayerSettings
- [ ] 🔴 🧪 Assign `VigMate_APK_Icon.png` to all Android icon slots (`Edit → Project Settings → Player → Android → Icon`)
- [ ] 🔴 🧪 Verify icon shows correctly in Play Store Asset Delivery preview
- [ ] 🟡 🧪 Configure Unity splash screen: dark background, `VigMate_Logo.png` centred, tagline
- [ ] 🟡 🧪 Set splash screen background colour to `#0D0D0D`
- [ ] 🟡 🧪 Disable Unity logo from splash screen (`Edit → Project Settings → Player → Splash Image`)

## 1.3 Scenes in Build

- [ ] 🔴 🧪 **Bootstrap** must be scene index 0 in Build Settings
- [ ] 🔴 🧪 **MainMenu** = index 1
- [ ] 🔴 🧪 **GameplayOffline** = index 2
- [ ] 🔴 🧪 **GameplayOnline** = index 3
- [ ] 🔴 🧪 **BoardPreview** = index 4
- [ ] 🟡 🧪 Each scene has at least one Camera (empty scenes will show black)

## 1.4 ScriptableObject Assets (must exist before first build)

- [ ] 🔴 🧪 **GameConfig.asset** at `Assets/_Project/Config/GameConfig.asset`
- [ ] 🔴 🧪 **AdConfig.asset** at `Assets/_Project/Config/AdConfig.asset`
- [ ] 🔴 🧪 **FeatureFlags.asset** at `Assets/_Project/Resources/FeatureFlags.asset`
- [ ] 🟡 🧪 **AnimationSettings.asset** at `Assets/_Project/Config/Animation/AnimationSettings.asset`
- [ ] 🟡 🧪 **PieceRegistry.asset** at `Assets/_Project/Config/Characters/PieceRegistry.asset`
- [ ] 🟡 🧪 **BoardCatalog.asset** at `Assets/_Project/Config/Boards/BoardCatalog.asset`

## 1.5 Bootstrap Scene Wiring

- [ ] 🔴 🧪 `[GameManager]` has `GameManager.cs` component
- [ ] 🔴 🧪 `[ServiceLocator]` has `ServiceLocator.cs` component
- [ ] 🔴 🧪 `[SceneController]` has `SceneController.cs` component
- [ ] 🔴 🧪 `[MainThreadDispatcher]` has `UnityMainThreadDispatcher.cs` component
- [ ] 🔴 🧪 `[AdManager]` GameObject added with `AdManager.cs`, `AdConfig.asset` assigned
- [ ] 🟡 🧪 `[AdAnalytics]` GameObject added with `AdAnalytics.cs`

---

# SECTION 2 — ADMOB & ADVERTISING

## 2.1 SDK Installation

- [ ] 🔴 ⚙️ Create **Google AdMob account** at https://admob.google.com
- [ ] 🔴 ⚙️ Create **Android app** in AdMob → note your real **App ID** (`ca-app-pub-XXXXXXXX~XXXXXXXXXX`)
- [ ] 🔴 ⚙️ Create **Rewarded Ad unit** for each reward type → note real ad unit IDs
- [ ] 🔴 Download **Google Mobile Ads Unity Plugin v9.x+** from https://github.com/googleads/googleads-mobile-unity/releases
- [ ] 🔴 Import plugin into `Assets/ThirdParty/GoogleMobileAds/`
- [ ] 🔴 Add `ADMOB_ENABLED` to `Edit → Project Settings → Player → Scripting Define Symbols`

## 2.2 Replace Test IDs with Real IDs

- [ ] 🔴 ⚙️ In **`Assets/_Project/Config/AdConfig.asset`** (Inspector):
  - `Android App ID` → your real App ID
  - `Rewarded Ad Unit ID (BoardTrial)` → real unit ID
  - `Rewarded Ad Unit ID (Coins)` → real unit ID
  - `Rewarded Ad Unit ID (DailyBonus)` → real unit ID
  - `Rewarded Ad Unit ID (PostMatch)` → real unit ID
- [ ] 🔴 In **`Assets/Plugins/Android/AndroidManifest.xml`**:
  - Replace `ca-app-pub-3940256099942544~3347511713` with your real App ID

## 2.3 GDPR / Consent (required for EEA)

- [ ] 🟡 ⚙️ Install **UMP (User Messaging Platform) SDK** if targeting EU users
- [ ] 🟡 Set `DELAY_APP_MEASUREMENT_INIT = true` in AndroidManifest.xml if using UMP
- [ ] 🟡 Implement consent flow before `MobileAds.Initialize()`
- [ ] 🟡 Declare ad use in Play Store **Data Safety** section

## 2.4 Ad Policy Verification

- [ ] 🔴 📱 Rewarded ads shown ONLY on player tap — never automatic
- [ ] 🔴 📱 Ads NEVER show during active chess match
- [ ] 🔴 📱 "No Thanks" / close path always available
- [ ] 🔴 📱 Reward shown to player BEFORE they tap "Watch Ad"
- [ ] 🔴 Reward granted ONLY after `AdResult.Completed` — verify in code (already done)
- [ ] 🔴 Daily limit enforced (max 5 reward-bearing ads per day) — verify `AdConfig.asset`
- [ ] 🟡 Add "Advertisement" label before showing ad (AdMob policy)
- [ ] 🟡 No ads in kids / under-13 category — set `tag_for_child_directed_treatment` if needed

## 2.5 Testing

- [ ] 🔴 📱 Test with **AdMob test ad unit IDs** before switching to real IDs
- [ ] 🔴 📱 Rewarded ad loads, plays, and completes on a real Android device
- [ ] 🔴 📱 Reward granted on completion
- [ ] 🔴 📱 No reward on skip
- [ ] 🔴 📱 Graceful handling when no-fill (no crash)
- [ ] 🟡 📱 Test with airplane mode — no crash, clean "not available" message

---

# SECTION 3 — BACKEND & DATABASE

## 3.1 Supabase Setup

- [ ] 🔴 ⚙️ Create **Supabase project** at https://supabase.com
- [ ] 🔴 ⚙️ Set `SupabaseUrl` and `SupabaseAnonKey` in `GameConfig.asset` (do NOT commit real values)
- [ ] 🔴 ⚙️ Apply all SQL migrations in order:
  - `Backend/SupabaseSchema/003_match_records.sql`
  - `Backend/SupabaseSchema/004_scheduled_invites.sql`
  - `Backend/SupabaseSchema/005_inventory.sql`
  - `Backend/SupabaseSchema/006_ad_ledger.sql`
  - `Backend/SupabaseSchema/007_purchase_records.sql`
  - `Backend/SupabaseSchema/008_competitive.sql`
  - `Backend/SupabaseSchema/009_social.sql`
- [ ] 🔴 ⚙️ Enable **Google OAuth** provider in Supabase Authentication settings
- [ ] 🔴 ⚙️ Create **`profiles` table** (from migration 001 — verify it exists)
- [ ] 🟡 Verify all **Row Level Security (RLS)** policies are active
- [ ] 🟡 Verify `update_updated_at()` trigger function exists (from migration 004)

## 3.2 Google Sign-In

- [ ] 🔴 ⚙️ Create **Google Cloud Project** at https://console.cloud.google.com
- [ ] 🔴 ⚙️ Enable **Google Sign-In API**
- [ ] 🔴 ⚙️ Create **OAuth 2.0 Client ID** (Android type, package = `com.vigmate.chess`)
- [ ] 🔴 ⚙️ Add SHA-1 fingerprint of your debug and release keystores
- [ ] 🔴 ⚙️ Add OAuth client ID to Supabase → Authentication → Providers → Google
- [ ] 🔴 Install **Google Sign-In Unity Plugin**
- [ ] 🔴 Replace TODO block in `AuthService.SignInWithGoogleAsync()`

## 3.3 Match Service Backend

- [ ] 🔴 ⚙️ Deploy `Backend/MatchService/` to a Node.js host (Railway / Render / Fly.io)
- [ ] 🔴 ⚙️ Set environment variables: `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY`, `GOOGLE_PACKAGE_NAME`
- [ ] 🔴 Run `npm install` in `Backend/MatchService/` (installs chess.js, googleapis, ws)
- [ ] 🔴 Set real WebSocket URL in `GameConfig.asset` → `Match Service URL`
- [ ] 🟡 Wire `eloCalculator.applyRatingUpdate` into `matchSession.js._endGame()` (replace stub ratings)
- [ ] 🟡 Wire `verifyPurchase.js` as Express route: `app.post("/verify-purchase", verifyPurchase)`
- [ ] 🟡 Set `GOOGLE_SERVICE_ACCOUNT_JSON` for purchase verification
- [ ] 🟡 Run `npm test` — all 11 ELO Jest tests must pass

## 3.4 Firebase (Notifications + Analytics)

- [ ] 🟡 ⚙️ Create **Firebase project** at https://console.firebase.google.com
- [ ] 🟡 ⚙️ Add Android app (package = `com.vigmate.chess`), download `google-services.json`
- [ ] 🟡 Place `google-services.json` in `Assets/` (required for FCM)
- [ ] 🟡 Install **Firebase Unity SDK** (Messaging + Analytics)
- [ ] 🟡 Add `FIREBASE_ENABLED` to Scripting Define Symbols to activate `AdAnalytics.cs`
- [ ] 🟡 Wire FCM push notifications in `NotificationService.cs` (currently stubbed)

---

# SECTION 4 — STOCKFISH & AI

- [ ] 🔴 ⚙️ Download **Stockfish 16 ARM64** binary for Android from https://stockfishchess.org/download/
- [ ] 🔴 Place binary at `Assets/Plugins/Android/Stockfish/stockfish` (no extension)
- [ ] 🔴 Mark as Android ARM64 plugin in Unity Inspector (CPU: ARM64, Platform: Android)
- [ ] 🔴 Add a `StockfishInstaller` MonoBehaviour that copies binary to `persistentDataPath` on first launch and sets executable bit
- [ ] 🔴 ⚙️ **GPL-3.0 Compliance** (mandatory for shipping):
  - Include full GPL-3.0 license text in app About/Legal screen
  - Add link to Stockfish source: https://github.com/official-stockfish/Stockfish
  - Keep offer valid for 3 years
  - Record in `Docs/Architecture/03-Asset-Licensing-Log.md`
- [ ] 🟡 Verify AI makes legal moves at all 6 difficulty levels on device
- [ ] 🟡 Verify AI responds in < 5 seconds at Expert difficulty

---

# SECTION 5 — 3D ASSETS

- [ ] 🔴 ⚙️ Source **licensed 3D chess piece assets** (King, Queen, Rook, Bishop, Knight, Pawn × White + Black = 12 total)
  - Must have commercial distribution rights
  - Must permit modification (rig, texture editing)
  - See specs: `Docs/Architecture/04-Character-Asset-Spec.md`
- [ ] 🔴 Record all asset sources and licenses in `Docs/Architecture/03-Asset-Licensing-Log.md`
- [ ] 🔴 Run `Tools → Chess Realms → Validate Piece Registry` — expect 0 errors
- [ ] 🟡 Create proxy pieces via `ProxyPieceBuilder` editor utility (dev testing)
- [ ] 🟡 Assign real pieces to `PieceRegistry.asset` once sourced
- [ ] 🟡 Create **AnimatorController** assets in `Art/Characters/AnimatorControllers/` per Phase 04 spec
- [ ] 🟡 Create **board materials** (Classic Wood light/dark, Royal Gold light/dark)
- [ ] 🟡 Create `BoardThemeData` assets and assign to `BoardCatalog.asset`

---

# SECTION 6 — CHESS RULES & GAMEPLAY

- [ ] 🔴 🧪 Run all **95 Edit Mode tests** (Window → General → Test Runner → EditMode → Run All)
- [ ] 🔴 Specific critical tests: `Phase05_ChessRulesTests` — Fool's Mate, Scholar's Mate, all castling, en passant, promotion
- [ ] 🔴 📱 Play a complete game offline vs AI — verify win/loss/draw detection
- [ ] 🔴 📱 Verify undo works in local pass-and-play
- [ ] 🔴 📱 Verify save/load — kill app mid-game, relaunch, resume
- [ ] 🟡 📱 Verify AI plays legal moves at Beginner and Master difficulty
- [ ] 🟡 📱 Verify 50-move rule and threefold repetition draw detection

---

# SECTION 7 — ONLINE MULTIPLAYER

- [ ] 🔴 📱 Two clients connect, join queue, match starts
- [ ] 🔴 📱 Legal move → confirmed both sides
- [ ] 🔴 📱 Illegal move → rejected, board unchanged
- [ ] 🔴 📱 Clock ticks down on active side, snaps on each move
- [ ] 🔴 📱 Disconnect → opponent sees "disconnected" message
- [ ] 🔴 📱 Reconnect within 30s → state restored via `state_sync`
- [ ] 🔴 📱 Reconnect after 30s → forfeit, opponent wins
- [ ] 🟡 📱 Private room: create code, guest joins, match plays
- [ ] 🟡 📱 Scheduled match: invite accepted, lobby opens 10 min before time

---

# SECTION 8 — AUTHENTICATION

- [ ] 🔴 📱 App launches → guest session starts automatically, offline play works
- [ ] 🔴 📱 "Sign in with Google" opens consent screen (after SDK integration)
- [ ] 🔴 📱 After Google sign-in, profile loads with correct username
- [ ] 🟡 📱 Sign out → returns to guest, offline play still works
- [ ] 🟡 📱 Kill app, relaunch → session restored (token or guest)
- [ ] 🟡 📱 Guest play → Sign in with Google → no data lost

---

# SECTION 9 — PURCHASES (DISABLED FOR INITIAL RELEASE)

> These are **deferred**. `FeatureFlags.GooglePlayPurchases = false`. Verify they compile but do not activate.

- [ ] 🟡 `PurchaseService` and `GooglePlayBillingProvider` compile without errors
- [ ] 🟡 `FeatureFlags.GooglePlayPurchases` is `false` in `FeatureFlags.asset`
- [ ] 🟡 No purchase UI is visible to users in this release
- [ ] 🟢 ⚙️ When ready to enable: install Google Play Billing Unity Plugin, set `GOOGLE_PLAY_BILLING`, set `FeatureFlags.GooglePlayPurchases = true`

---

# SECTION 10 — PERFORMANCE

- [ ] 🔴 📱 App maintains **30 FPS** on a mid-range Android device (e.g. Snapdragon 665)
- [ ] 🔴 📱 No ANR (Application Not Responding) during gameplay
- [ ] 🔴 📱 Memory usage < 1.5 GB peak
- [ ] 🟡 📱 Enable **Low quality preset** on devices < 3 GB RAM (verify `QualitySettings.asset`)
- [ ] 🟡 📱 Load time from cold start to Bootstrap scene < 5 seconds
- [ ] 🟡 Use **Android Profiler** to verify no GC spikes during gameplay
- [ ] 🟡 Verify no texture over-budget (use Frame Debugger)

---

# SECTION 11 — ANDROID BUILD

## 11.1 Keystore (CRITICAL — cannot change after first Play Store upload)

- [ ] 🔴 ⚙️ Create a **release keystore** using Android Studio or keytool:
  ```
  keytool -genkey -v -keystore vigmate-release.keystore
    -alias vigmate -keyalg RSA -keysize 2048 -validity 10000
  ```
- [ ] 🔴 ⚙️ Store keystore file and passwords in a secure password manager — **do NOT commit to git**
- [ ] 🔴 ⚙️ Set keystore in Unity: `Edit → Project Settings → Player → Android → Publishing Settings`
- [ ] 🔴 ⚙️ Back up keystore to at least 2 secure locations

## 11.2 Build verification

- [ ] 🔴 Build **Debug APK** via `Build VigMate → Android Debug APK`
- [ ] 🔴 📱 Install debug APK: `adb install -r VigMate_v1.0.0_debug.apk`
- [ ] 🔴 📱 App launches, Bootstrap scene runs, no crash
- [ ] 🔴 Build **Release AAB** via `Build VigMate → Android AAB (Play Store upload)`
- [ ] 🟡 Verify AAB with **Google Play's pre-launch report** (upload to Internal track first)
- [ ] 🟡 Check logcat for errors: `adb logcat -s Unity`

---

# SECTION 12 — PLAY STORE LISTING

## 12.1 Console setup

- [ ] 🔴 ⚙️ Create **Google Play Console** developer account ($25 one-time fee)
- [ ] 🔴 ⚙️ Create new app → package = `com.vigmate.chess`
- [ ] 🔴 ⚙️ Complete **App content** questionnaire

## 12.2 Store listing assets

- [ ] 🔴 ⚙️ **App icon**: 512 × 512 PNG (use `VigMate_APK_Icon.png` — resize to 512×512)
- [ ] 🔴 ⚙️ **Feature graphic**: 1024 × 500 PNG/JPG (create a banner with VigMate logo)
- [ ] 🔴 ⚙️ **Screenshots**: minimum 2, max 8, phone (16:9 or 9:16)
  - Main menu screenshot
  - Gameplay screenshot
  - Board selection screenshot
- [ ] 🔴 ⚙️ **Short description** (80 chars max):
  > 3D Chess with AI, online multiplayer & stunning boards. Think Smart. Play Legendary.
- [ ] 🔴 ⚙️ **Full description** (4000 chars max) — write and add to listing
- [ ] 🟡 **Promo video** (YouTube link) — optional but increases downloads

## 12.3 Ratings & compliance

- [ ] 🔴 ⚙️ Complete **Content rating questionnaire** (IARC) — Chess = Everyone 3+
- [ ] 🔴 ⚙️ Complete **Data Safety** section — declare:
  - Approximate location: No
  - Precise location: No
  - Name: Yes (display name, optional)
  - Email: Yes (Google sign-in)
  - Gameplay activity: Yes (match results)
  - Financial info: No (initial release, no purchases)
  - Ads: Yes (AdMob rewarded ads)
- [ ] 🔴 ⚙️ Set **Target audience**: Everyone 13+ (or 18+ if rating warrants)
- [ ] 🔴 ⚙️ **Ads declaration**: Yes — contains ads (rewarded ads)
- [ ] 🔴 ⚙️ **Sensitive permissions** declaration: Internet, Network State (AdMob)

## 12.4 Privacy & legal

- [ ] 🔴 ⚙️ Create **Privacy Policy** (required by Play Store and AdMob)
  - Must mention: data collected, AdMob, Google Sign-In, match data
  - Host on a public URL (GitHub Pages, simple website, or free privacy policy generator)
  - Minimum required: https://app.termly.io or similar
- [ ] 🔴 ⚙️ Add Privacy Policy URL to Play Console listing
- [ ] 🔴 ⚙️ Create **Terms of Service** URL
- [ ] 🔴 Add both URLs to the app About/Settings screen

---

# SECTION 13 — SECURITY HARDENING

- [ ] 🔴 Search codebase for any committed API keys: `git log -p | grep -i "supabase\|firebase\|admob\|secret"`
- [ ] 🔴 Verify `GameConfig.asset` only has placeholder URLs in git (real values injected at build time)
- [ ] 🔴 Verify `SupabaseAnonKey` is the anon (public) key — service role key must NEVER be in the client
- [ ] 🟡 Enable **ProGuard/R8** code shrinking in Unity Android build settings
- [ ] 🟡 Verify AdMob token cannot be replayed (server-side `ad_ledger` idempotency — already implemented)
- [ ] 🟡 Verify purchase token cannot be replayed (`transaction_id` UNIQUE constraint — already in schema)

---

# SECTION 14 — DEFERRED FEATURES (do not ship, do not delete)

These are implemented but intentionally disabled for the initial release.
Verify they compile and are gated by FeatureFlags.

| Feature | Flag | Activation Steps |
|---|---|---|
| Google Play Billing (boards/bundles) | `GooglePlayPurchases` | Install Play Billing SDK, set `GOOGLE_PLAY_BILLING`, set flag = true |
| Remove-Ads product | `RemoveAdsProduct` | Add product in Play Console, enable flag |
| Subscriptions | `Subscriptions` | Design subscription tiers, enable flag |
| Battle Pass | `BattlePass` | Design seasons, enable flag |
| UPI / Card payments | `UpiPayments` | Research payment gateway, enable flag |
| Coin-based board purchases | `CoinPurchaseBoards` | Balance coin economy, enable flag |
| Paid Tournaments | `PaidTournaments` | Design entry fee flow, enable flag |
| Admin Dashboard (Phase 17) | — | Build Next.js dashboard |
| WebGL build (Phase 16+) | — | Test WebGL compatibility, reduce graphics |

---

# SECTION 15 — FINAL SIGN-OFF CHECKLIST

Run this last before uploading AAB to Play Console.

- [ ] 🔴 All 95+ Edit Mode tests pass
- [ ] 🔴 Release AAB builds without errors
- [ ] 🔴 App installs and runs on a real device without crash
- [ ] 🔴 Chess gameplay works (move, capture, checkmate, resign)
- [ ] 🔴 Rewarded ads load, play, and grant rewards correctly
- [ ] 🔴 Daily reward claims and persists
- [ ] 🔴 Offline play works without internet (airplane mode)
- [ ] 🔴 App name shows as **VigMate** on Android launcher
- [ ] 🔴 App icon shows correctly (no stretching, no white background)
- [ ] 🔴 Privacy policy URL is live and accessible
- [ ] 🔴 Content rating completed in Play Console
- [ ] 🔴 Data Safety section completed in Play Console
- [ ] 🔴 Keystore backed up securely
- [ ] 🔴 Stockfish GPL-3.0 compliance fulfilled (license text in app)
- [ ] 🔴 No hardcoded API keys or secrets in codebase
- [ ] 🔴 Test real AdMob ads with real ad unit IDs on a real device
- [ ] 🔴 Submit to **Internal Testing** track first — not production directly

---

# QUICK REFERENCE — PLACEHOLDER VALUES TO REPLACE

| File | Placeholder | Replace With |
|---|---|---|
| `GameConfig.asset` | `https://PLACEHOLDER.supabase.co` | Real Supabase URL |
| `GameConfig.asset` | `PLACEHOLDER_ANON_KEY` | Real Supabase anon key |
| `GameConfig.asset` | `wss://PLACEHOLDER.yourdomain.com/match` | Real match service WebSocket URL |
| `AdConfig.asset` | `ca-app-pub-3940256099942544/5224354917` (×4) | Real rewarded ad unit IDs |
| `AdConfig.asset` | `ca-app-pub-3940256099942544~3347511713` | Real AdMob App ID |
| `AndroidManifest.xml` | `ca-app-pub-3940256099942544~3347511713` | Real AdMob App ID |
| `AuthService.cs` | `// TODO: SignInWithGoogleAsync` | Real Google Sign-In SDK calls |
| `matchSession.js` | stub ratings `1200` | Wire `eloCalculator.applyRatingUpdate` |
| `matchSession.js` | `verifyPurchase` route | Mount at `app.post("/verify-purchase", ...)` |
| `Backend/.env` | `PLACEHOLDER` values | Real Supabase + Google credentials |

---

# PHASE STATUS SUMMARY (at time of this document)

| Phase | Feature | Status |
|---|---|---|
| 01 | Foundation | ✅ Code complete |
| 02 | 3D Characters | 🟡 Pipeline built — real assets NEEDED |
| 03 | Board & Environment | 🟡 Code complete — materials needed in Editor |
| 04 | Animation System | 🟡 Code complete — AnimatorControllers needed |
| 05 | Chess Rules | ✅ Complete — 42 tests |
| 06 | Offline AI | 🟡 Code complete — Stockfish binary NEEDED |
| 07 | Authentication | 🟡 Code complete — Google SDK NEEDED |
| 08 | Online Matchmaking | 🟡 Code complete — backend deploy NEEDED |
| 09 | Private Rooms | 🟡 Code complete — backend deploy NEEDED |
| 10 | Scheduled Matches | 🟡 Code complete — Supabase table NEEDED |
| 11 | Board Marketplace | 🟡 Code complete — Supabase table NEEDED |
| 12 | Rewarded Ads | ✅ Code complete — AdMob SDK NEEDED |
| 13 | In-App Purchases | ⏸ Disabled for initial release |
| 14 | Competitive | 🟡 Code complete — Supabase tables NEEDED |
| 15 | Social Features | 🟡 Code complete — Supabase tables NEEDED |
| 16 | Performance | ⬜ Not started |
| 17 | Admin Dashboard | ⬜ Not started |
| 18 | QA & Security | ⬜ Not started |
| 19 | Beta & Release Candidate | ⬜ Not started |
| 20 | Play Store Launch | ⬜ Not started |

---

*VigMate Pre-Release Checklist — keep this document updated as items are completed.*
