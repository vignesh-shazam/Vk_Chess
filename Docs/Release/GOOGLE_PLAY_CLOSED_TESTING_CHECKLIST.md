# VKing Chess — Google Play Closed Testing Checklist

**Package Name:** `com.vigmate.chess`  
**Product Name:** `VKing`  
**Engine:** Unity 6 LTS (`6000.3.29f1`)  
**Current Project Version:** `0.3.0` (`AndroidBundleVersionCode: 12`)

---

## 1. Application Identity & Versioning
- [x] **Package Name:** `com.vigmate.chess` matches across `ProjectSettings.asset`, `AndroidManifest.xml`, `BuildScript.cs`, and `ReleasePipeline.cs`.
- [x] **Product Name:** `VKing`.
- [ ] **Production Version Bump:** Bump `bundleVersion` to `1.0.0` (or `0.4.0` for closed beta) and increment `AndroidBundleVersionCode` (> `12`) before uploading AAB.
- [ ] **Unique Version Code:** Ensure every Play Console upload uses a strictly higher `AndroidBundleVersionCode`.

## 2. Signing & AAB Generation
- [ ] **Release Keystore:** Generate or link a dedicated release `.keystore` / `.jks` file in `Project Settings > Player > Publishing Settings` (`useCustomKeystore = true`). Back up the keystore and passwords securely outside Git.
- [ ] **Play App Signing:** Enroll in Google Play App Signing when creating the release in Play Console and upload the `.aab` signed by your upload key.
- [ ] **Target Architecture:** `ARM64` (`arm64-v8a`) with `IL2CPP` backend (`scriptingBackend = 1`) — verified in `ProjectSettings.asset`.
- [ ] **Build Type:** Build `.aab` using `Build VKing > Release Candidate AAB (Play Store)` (`BuildOptions.None`, Development Build **OFF**, Script Debugging **OFF**).
- [ ] **Native Debug Symbols:** Export and upload IL2CPP symbols zip to Play Console for crash deobfuscation.

## 3. Google Play SDK & Manifest Requirements
- [ ] **Target SDK Level:** Update `AndroidTargetSdkVersion` from `34` to `35` (Android 15) in `Project Settings > Player > Other Settings` (or `36` if required by Play Console policy at submission time).
- [x] **Minimum SDK Level:** `23` (Android 6.0).
- [x] **Activity `android:exported="true"`:** Configured on launcher activity in [AndroidManifest.xml](file:///E:/User%20V/Projects/Vk_Chess/Assets/Plugins/Android/AndroidManifest.xml).
- [x] **Orientation:** Locked to `portrait` in `AndroidManifest.xml` and `BootstrapLoader.cs`.
- [x] **Permissions Review:** Only `INTERNET` and `ACCESS_NETWORK_STATE` are declared; `android:allowBackup="false"` is set.

## 4. Google Sign-In Configuration
- [ ] **OAuth 2.0 Client IDs:** Register Android OAuth client IDs in Google Cloud Console for both the **Upload Key SHA-1** and the **Play App Signing Key SHA-1**.
- [ ] **Supabase Auth:** Enable Google OAuth provider in Supabase Dashboard with the Web Client ID/Secret.
- [ ] **Unity GameConfig:** Create `Assets/_Project/Resources/GameConfig.asset` with real `SupabaseUrl`, `SupabaseAnonKey`, and `MatchServiceUrl`.

## 5. AdMob Configuration & Billing Verification
- [ ] **AdMob App ID:** Replace test ID `ca-app-pub-3940256099942544~3347511713` in [AndroidManifest.xml](file:///E:/User%20V/Projects/Vk_Chess/Assets/Plugins/Android/AndroidManifest.xml) and `AdConfig.asset` with your production AdMob App ID.
- [ ] **AdMob SDK & Define:** Install Google Mobile Ads Unity Plugin and add `ADMOB_ENABLED` to Scripting Define Symbols.
- [ ] **AdMob SSV:** Configure Server-Side Verification (SSV) callback URL in AdMob Console to prevent client-side reward replay.
- [ ] **UMP Consent (EEA/UK):** Enable User Messaging Platform consent if distributing in EEA/UK (`DELAY_APP_MEASUREMENT_INIT`).
- [ ] **Google Play Billing:** Install Google Play Billing plugin, add `GOOGLE_PLAY_BILLING` define, create matching product IDs in Play Console, and deploy `MatchService` with `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` and `NODE_ENV=production`.

## 6. Privacy, Data Safety, & Account Deletion
- [ ] **Privacy Policy URL:** Host [privacy-policy.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/privacy-policy.md) on a public HTTPS URL and enter it in Play Console > App Content > Privacy Policy.
- [ ] **Terms of Service:** Provide a public Terms of Service URL (referenced alongside in-app legal/GPL-3.0 Stockfish notice if Stockfish is bundled).
- [ ] **Data Safety Declaration:** Declare collected data (Google account email/profile for auth, device/advertising ID for AdMob, purchase history for IAP, match/gameplay telemetry), encryption in transit (HTTPS/WSS), and deletion request path.
- [ ] **Account Deletion:** Verify the in-app **Delete Account** screen is wired to a live backend deletion endpoint and provide the Play Console web deletion URL.

## 7. Crash Reporting & Asset Readiness
- [ ] **Crash Reporting:** Integrate Firebase Crashlytics or Unity Cloud Diagnostics before Closed Testing, or monitor Play Console Android Vitals closely during testing.
- [ ] **Stockfish ARM64 Binary:** Place the Android ARM64 `stockfish` binary at `Assets/Plugins/Android/Stockfish/stockfish` (and include GPL-3.0 notice/source offer) so AI Bot mode functions on device.

## 8. Production Backend Deployment Checklist
- [ ] Apply [012_security_rls_hardening.sql](file:///E:/User%20V/Projects/Vk_Chess/Backend/SupabaseSchema/012_security_rls_hardening.sql) in Supabase SQL Editor.
- [ ] Deploy `Backend/MatchService` with `npm install`, `NODE_ENV=production`, `SUPABASE_URL`, `SUPABASE_SERVICE_ROLE_KEY`, and `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.
- [ ] Deploy `Backend/AdminDashboard` (`vigmate-admin`) with production environment variables.

## 9. Closed Testing Track & Store Listing
- [ ] **Closed Testing Track:** Create a Closed Testing release in Play Console; add at least 12–20 tester emails (for personal developer accounts, 12 testers opted-in for 14 days is required by Google Play).
- [ ] **Tester Accounts:** Add tester Google accounts to Play Console License Testing (for IAP testing) and AdMob Test Devices.
- [ ] **Store Listing:** Prepare title (`VKing Chess`), short/full descriptions (see [play-store-listing.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/play-store-listing.md)), 512×512 app icon, 1024×500 feature graphic, and portrait 1080×1920 phone screenshots.
- [ ] **Release Notes:** Update [release-notes.md](file:///E:/User%20V/Projects/Vk_Chess/Docs/Release/release-notes.md) for the closed testing build.
