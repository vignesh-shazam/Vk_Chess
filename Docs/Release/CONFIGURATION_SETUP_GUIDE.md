# VKing Chess — Production Configuration & Release Signing Guide

This guide documents all manual production configuration steps required before building a Google Play Closed Testing AAB (`com.vigmate.chess`). **Never commit keystores, passwords, `service_role` keys, or private credentials to Git.**

---

## 1. GameConfig (`Assets/_Project/Resources/GameConfig.asset`)
Created with safe development defaults (`PLACEHOLDER` URLs/keys). Before building for Closed Testing:
1. Open `Assets/_Project/Resources/GameConfig.asset` in the Unity Inspector.
2. Set **`SupabaseUrl`** to your production Supabase project URL (`https://<project-ref>.supabase.co`).
3. Set **`SupabaseAnonKey`** to your Supabase **anon/public** key only (never the `service_role` key).
4. Set **`MatchServiceUrl`** to your deployed MatchService WebSocket URL (`wss://<match-domain>/match`).
5. Verify `PackageId` = `com.vigmate.chess` and `AppName` = `VKing`.

> **Safety behavior:** In Unity Editor and Development Builds, `PLACEHOLDER` values allow offline/guest testing. In Release builds (`!UNITY_EDITOR && !DEVELOPMENT_BUILD`), `AuthManager` disables guest fallback and `MatchNetworkClient` refuses to connect to placeholder URLs.

---

## 2. Google Sign-In Configuration
1. In **Google Cloud Console > APIs & Services > Credentials**, create:
   - A **Web Application** OAuth 2.0 Client ID (used by Supabase Auth).
   - **Android** OAuth 2.0 Client IDs for `com.vigmate.chess` using both your **Upload Key SHA-1** and your **Google Play App Signing SHA-1**.
2. In **Supabase Dashboard > Authentication > Providers > Google**, enable Google and configure the Web Client ID and Secret.
3. Integrate the Supabase C# / Google OAuth PKCE flow into the `TODO` sections of [AuthService.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Auth/AuthService.cs).

---

## 3. AdMob SDK & Production IDs
1. Download the official **Google Mobile Ads Unity Plugin** (`GoogleMobileAds-v9.x.unitypackage` or UPM) from `github.com/googleads/googleads-mobile-unity/releases` and import it into `Assets/ThirdParty/GoogleMobileAds/`.
2. Add `ADMOB_ENABLED` to `Project Settings > Player > Android > Scripting Define Symbols`.
3. Replace the test App ID (`ca-app-pub-3940256099942544~3347511713`) in:
   - [AndroidManifest.xml](file:///E:/User%20V/Projects/Vk_Chess/Assets/Plugins/Android/AndroidManifest.xml) (`com.google.android.gms.ads.APPLICATION_ID`)
   - [AdConfig.asset](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Config/AdConfig.asset) (`AndroidAppId` + all 4 `RewardedAdUnitId_*` fields)
4. **AdMob Server-Side Verification (SSV):** Configure your AdMob Rewarded Ad Unit SSV callback URL in the AdMob Console to point to a server-side endpoint that verifies AdMob ECDSA signatures before crediting `ad_ledger` and player coins.

---

## 4. Google Play Billing
`com.unity.purchasing` (`4.15.1`) is installed in `Packages/manifest.json`. [GooglePlayBillingProvider.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/Purchases/GooglePlayBillingProvider.cs) expects the `GOOGLE_PLAY_BILLING` scripting define:
1. Install the **Google Play Billing Unity Plugin** into `Assets/ThirdParty/GooglePlayBilling/` (or adapt `GooglePlayBillingProvider.cs` to `UnityEngine.Purchasing` `4.15.1`).
2. Add `GOOGLE_PLAY_BILLING` to `Project Settings > Player > Android > Scripting Define Symbols`.
3. Create matching product IDs in **Google Play Console > Monetize > Products > In-app products**.
4. Deploy `Backend/MatchService` with `NODE_ENV=production`, `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY`, and `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` so [verifyPurchase.js](file:///E:/User%20V/Projects/Vk_Chess/Backend/MatchService/src/billing/verifyPurchase.js) validates purchase tokens with Google Play Developer API.

---

## 5. Stockfish Android Binary (GPL-3.0)
1. Download an authentic **Stockfish 16+ Android ARM64** binary from `https://stockfishchess.org/download/`.
2. Place it at `Assets/Plugins/Android/Stockfish/stockfish` (or package as `libstockfish.so` in `jniLibs/arm64-v8a/` for Android 10+ `noexec` compliance).
3. Include the **GPL-3.0** license notice and source-code offer in the app's About/Legal screen (see [03-Asset-Licensing-Log.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Architecture/03-Asset-Licensing-Log.md)).
4. Note: If the binary is absent, [OfflineGameController.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/GameModes/Offline/OfflineGameController.cs) automatically falls back to [FallbackChessAI.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/_Project/Scripts/AI/FallbackChessAI.cs) so AI Bot matches remain playable.

---

## 6. Release Keystore Setup (Outside Git)
1. Store your keystore **outside** the repository (e.g., `C:\Users\<You>\Keystores\vking-upload.jks`) or in a gitignored path.
2. Create a release keystore via Unity (`Project Settings > Player > Publishing Settings > Keystore Manager > Create New`) or `keytool`:
   ```powershell
   keytool -genkey -v -keystore "C:\Users\<You>\Keystores\vking-upload.jks" -alias vking_upload -keyalg RSA -keysize 2048 -validity 10000
   ```
3. In Unity **Project Settings > Player > Publishing Settings**:
   - Check **Custom Keystore**
   - Select the `.jks` file, enter the Keystore password, select the Alias, and enter the Alias password.
4. Both [BuildScript.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/BuildScript.cs) and [ReleasePipeline.cs](file:///E:/User%20V/Projects/Vk_Chess/Assets/Editor/Tools/ReleasePipeline.cs) will block non-debug Release APK / Play Store AAB builds if Custom Keystore is not configured.
