# VKing Chess — Runtime Code Quality Audit & Optimization Report

## 1. Audit Scope
- **Assemblies**: `ChessRealms` (`Assets/_Project/Scripts/`), `VKing.UI` (`Assets/VKing/Scripts/`), `ChessRealms.Tests.EditMode` (`Assets/_Project/Tests/EditMode/`).
- **Systems Audited**: `EventBus`, `PerformanceMonitor`, `AdaptiveQualityController`, `PerformanceDebugOverlay`, `GameplayHUDScreen`, `MatchmakingScreen`, `SplashScreen`, `SplashScreenAnimator`, `HomeScreen`, `HomeModeCarousel`, `AdManager`, `AuthManager`, `MarketplaceManager`, `MarketplacePreviewController`, `MatchNetworkClient`, `RemoteConfigService`, `AdAnalytics`, `ToastNotification`, `GameplayCamera`, `BootstrapLoader`, `SceneController`.
- **Static Checks**: `Update`/`FixedUpdate`/`LateUpdate` loops, `System.Linq` in runtime, `Find*`/`GameObject.Find`, `async void` & `CancellationToken` lifecycle, event subscription balance (`+=` vs `-=`), and per-frame GC allocations.

---

## 2. Findings by Severity

### Critical Issues
- None found that cause immediate crashes in core chess rules (`ChessEngine`, `MoveGenerator` are allocation-clean and deterministic).

### High-Priority Issues
1. **Uncancelled reconnect & uncleaned WebSocket events on disposal** (`Assets/_Project/Scripts/Networking/MatchNetworkClient.cs`):
   - `ConnectAsync()` created a new `CancellationTokenSource` without cancelling/disposing a prior `_cts`.
   - `ReconnectAsync()` did not pass `_cts.Token` to `Task.Delay` or `_ws.ConnectAsync`, allowing reconnect attempts to fire after `DisconnectAsync()` or `Dispose()`.
   - `Dispose()` did not unsubscribe `_ws.OnConnected/OnMessage/OnError/OnDisconnected` or cancel/dispose `_cts`.
   - **Status**: Fixed.
2. **Unhandled exceptions in `async void` lifecycle & UI handlers**:
   - `AdManager.Start()`, `AuthManager.Start()`, `MarketplaceManager.OnAuthReady()`, and `MarketplacePreviewController.OnEquipPressed()` / `OnPurchaseCompleted()` lacked `try/catch` and post-`await` destroyed checks (`if (this == null) return;`).
   - `MarketplacePreviewController.OnEquipPressed()` lacked a re-entrancy guard (`_isBusy`) against rapid double-taps.
   - **Status**: Fixed.

### Medium-Priority Issues
3. **Per-frame string allocations & TMP mesh rebuilds in UI `Update()` loops**:
   - `GameplayHUDScreen.Update()` formatted both player and opponent clocks (`FormatTime`) every frame (120 string allocations/sec at 60 FPS).
   - `MatchmakingScreen.Update()` formatted `$"Finding opponent... {_searchTime:F0}s"` every frame.
   - **Status**: Fixed (cached last displayed integer second).
4. **Per-publish `List<Delegate>` heap allocation in `EventBus.Publish<T>`** (`Assets/_Project/Scripts/Core/EventBus.cs`):
   - Every `Publish<T>` allocated `new List<Delegate>(list)`.
   - **Status**: Fixed (early-out on empty list + pooled `Stack<List<Delegate>>` snapshot list).
5. **Constructor-time array allocation before Inspector deserialization & coroutine yield allocation** (`Assets/_Project/Scripts/Performance/PerformanceMonitor.cs`):
   - `_fpsSamples` was allocated in the constructor before Unity deserialized `_fpsSampleCount`.
   - `HeavySampleLoop()` allocated `new WaitForSecondsRealtime(...)` every 2 seconds.
   - **Status**: Fixed (allocated `_fpsSamples` in `Awake()`, cached `WaitForSecondsRealtime`).
6. **Splash coroutine lifecycle** (`SplashScreen.cs`, `SplashScreenAnimator.cs`):
   - `SplashScreen.OnScreenShow()` did not track/stop a prior `AnimateAndAdvance()` coroutine; `SplashScreenAnimator` did not stop coroutines on `OnDisable()`.
   - **Status**: Fixed.

### Low-Priority Issues
7. **Unused `SerializedField` / private fields (compiler warnings)**:
   - `BoardShopScreen._activeTab` and `LeaderboardScreen._activeTab` trigger `CS0414` in `VKing.UI.csproj`. Left untouched to preserve serialized fields.
8. **Obsolete TMP property (`CS0618`)**:
   - `TMP_Text.enableWordWrapping` in Editor UIBuilder scripts (Editor-only, does not affect runtime).

---

## 3. Performance, Memory, Gameplay, Security & Reliability Risks

| Category | Risk Identified | Mitigation / Status |
|---|---|---|
| **Performance / GC** | Per-frame `TMP_Text` string formatting in `GameplayHUDScreen` & `MatchmakingScreen`; per-publish `List<Delegate>` in `EventBus` | Fixed via integer-second caching and `EventBus` list pooling |
| **Memory** | `PerformanceMonitor.HeavySampleLoop` allocating `WaitForSecondsRealtime` every 2s; `_ws` event delegates retained after `MatchNetworkClient.Dispose` | Fixed via cached yield instruction and explicit `-=` unsubscription |
| **Gameplay / Reliability** | Double-tap on `MarketplacePreviewController.OnEquipPressed` triggering concurrent equip requests | Fixed via `_isBusy` guard |
| **Async / Lifecycle** | `MatchNetworkClient.ReconnectAsync` running after `Dispose()`, `async void` exceptions crashing silently | Fixed via `CancellationToken` propagation, `try/catch`, and `this == null` guards |
| **Runtime `Find*` / `Linq`** | Verified: **0** `System.Linq` usages and **0** `GameObject.Find` calls in runtime scripts; only 2 `Find*` calls exist and both are startup-only (`BootstrapLoader`, `ScreenNavigator.RegisterAll`) | No changes needed |

---

## 4. Files Changed (Phase 4 Safe Fixes)
- `Assets/_Project/Scripts/Core/EventBus.cs` — pooled snapshot list in `Publish<T>` + empty-list fast path
- `Assets/VKing/Scripts/Screens/GameplayHUDScreen.cs` — cached integer seconds before updating clock `TMP_Text`
- `Assets/VKing/Scripts/Screens/MatchmakingScreen.cs` — cached integer second before updating status `TMP_Text`
- `Assets/_Project/Scripts/Performance/PerformanceMonitor.cs` — moved `_fpsSamples` init to `Awake()`, cached `WaitForSecondsRealtime`
- `Assets/_Project/Scripts/Ads/AdManager.cs` — `try/catch` + `this == null` guard in `async void Start()`
- `Assets/_Project/Scripts/Auth/AuthManager.cs` — `try/catch` in `async void Start()`
- `Assets/_Project/Scripts/Marketplace/MarketplaceManager.cs` — `try/catch` in `async void OnAuthReady`
- `Assets/_Project/Scripts/Marketplace/MarketplacePreviewController.cs` — `_isBusy` double-tap guard, `try/catch`, `this == null` guard
- `Assets/_Project/Scripts/Networking/MatchNetworkClient.cs` — `_cts` disposal, cancellation-aware `ReconnectAsync`, `_ws` event unsubscription in `Dispose()`
- `Assets/VKing/Scripts/Screens/SplashScreen.cs` — tracked `_splashCoroutine` and stopped on hide/re-show
- `Assets/VKing/Scripts/Screens/SplashScreenAnimator.cs` — `OnDisable()` coroutine cleanup

---

## 5. Fixes Deferred (High Architectural / Scope Risk)
- **Stubbed `RemoteConfigService.FetchAsync` & `MatchmakingScreen` wiring**: Left untouched per Rule 1 & Rule 3 (do not alter matchmaking/backend contracts).
- **Removing unused `BoardShopScreen._activeTab` / `LeaderboardScreen._activeTab`**: Deferred to preserve serialized layout fields.

---

## 6. Test & Compilation Results
- **Unity C# Compilation (`dotnet build` via Unity 6000.3.29f1 toolchain)**:
  - `ChessRealms.csproj`: **Passed (0 errors, 0 warnings)**
  - `VKing.UI.csproj`: **Passed (0 errors, 2 pre-existing CS0414 warnings)**
  - `VKing.Editor.UIBuilder.csproj`: **Passed (0 errors, 3 pre-existing CS0618 warnings)**
  - `Assembly-CSharp.csproj`: **Passed (0 errors)**
  - `Assembly-CSharp-Editor.csproj`: **Passed (0 errors, 6 pre-existing CS0618 warnings)**
  - `ChessRealms.Tests.EditMode.csproj`: **Passed (0 errors, 0 warnings)**
- **EditMode & PlayMode Test Runner Execution**:
  - Not executed in this sandbox because Unity batchmode LicensingClient IPC is blocked in the restricted environment.

---

## 7. Remaining Recommendations
1. Open Unity Editor `6000.3.29f1`, run **Window → General → Test Runner** (EditMode & PlayMode suites) to verify all runtime tests pass.
2. Profile a Development Android build on device using Unity Profiler (`CPU` + `GC.Alloc`) to measure frame times during active gameplay and menu transitions.
3. Review `git status` and commit the restructuring, Phase 7 refactoring, and runtime quality fixes when ready.
