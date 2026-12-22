# VigMate â€” Architecture Overview

**Version:** 0.1.0 | **Phase:** 01 Foundation | **Date:** 2026-12-21

---

## 1. Technology Stack

| Layer | Technology | Rationale |
|---|---|---|
| Game engine | Unity 6 LTS | Long-term support, Android ARM64, WebGL export |
| Render pipeline | URP (Universal Render Pipeline) | Mobile-optimised, supports shader graph, good WebGL compat |
| Language | C# 10 (.NET Standard 2.1) | Unity default; broad library support |
| Input | Unity Input System (new) | Action-map driven, touch + pointer unified |
| Asset streaming | Unity Addressables | On-demand board/skin loading without APK bloat |
| UI | Unity UI Toolkit + TMP | Scalable UI; TMP for high-quality text |
| Cinemachine | Cinemachine 3.x | Gameplay camera rigs, board orbit |
| Chess rules | Custom engine (Phase 05) | Full control, testable, no external license risk |
| Chess AI | Stockfish (GPL-3.0) | Best open-source engine; must comply with GPL distribution |
| Backend DB | Supabase (PostgreSQL) | Managed Postgres, Auth, Realtime presence |
| Match service | Custom Node.js WebSocket server | Authoritative move/clock validation |
| Admin panel | Next.js | React-based, server-rendered, type-safe |
| Notifications | Firebase Cloud Messaging | Cross-platform push |
| Ads | Google AdMob | Rewarded ads only; no forced mid-game ads |
| Purchases | Google Play Billing v6+ | Server-side receipt verification required |
| Analytics | Firebase Analytics (privacy-aware) | Crash + funnel reporting |

---

## 2. Project Folder Structure

```
Vk_Chess/
â”œâ”€â”€ Assets/
â”‚   â”œâ”€â”€ _Project/               â† All project-specific content
â”‚   â”‚   â”œâ”€â”€ Art/
â”‚   â”‚   â”‚   â”œâ”€â”€ Characters/     â† Piece models, rigs, materials, animations
â”‚   â”‚   â”‚   â”œâ”€â”€ Boards/         â† Board theme assets per theme
â”‚   â”‚   â”‚   â”œâ”€â”€ Environments/   â† Skyboxes, environment prefabs
â”‚   â”‚   â”‚   â”œâ”€â”€ UI/             â† UI sprites, fonts
â”‚   â”‚   â”‚   â”œâ”€â”€ VFX/            â† Particle systems, shaders
â”‚   â”‚   â”‚   â”œâ”€â”€ Audio/          â† Music, SFX
â”‚   â”‚   â”‚   â””â”€â”€ Shaders/        â† Custom shader graph assets
â”‚   â”‚   â”œâ”€â”€ Scripts/
â”‚   â”‚   â”‚   â”œâ”€â”€ Core/           â† GameManager, ServiceLocator, SceneController, EventBus
â”‚   â”‚   â”‚   â”œâ”€â”€ Chess/          â† ChessTypes, IChessEngine, GameStateManager
â”‚   â”‚   â”‚   â”œâ”€â”€ AI/             â† Stockfish bridge (Phase 06)
â”‚   â”‚   â”‚   â”œâ”€â”€ Animation/      â† Animation controller system (Phase 04)
â”‚   â”‚   â”‚   â”œâ”€â”€ Board/          â† BoardController, BoardSquareView
â”‚   â”‚   â”‚   â”œâ”€â”€ Camera/         â† Camera rig (Phase 03)
â”‚   â”‚   â”‚   â”œâ”€â”€ GameModes/      â† Offline, Online, PrivateRoom, Scheduled controllers
â”‚   â”‚   â”‚   â”œâ”€â”€ UI/             â† Screens, components, HUD
â”‚   â”‚   â”‚   â”œâ”€â”€ Networking/     â† WebSocket client (Phase 08)
â”‚   â”‚   â”‚   â”œâ”€â”€ Auth/           â† Guest + Google sign-in (Phase 07)
â”‚   â”‚   â”‚   â”œâ”€â”€ Profile/        â† Player profile, stats (Phase 07)
â”‚   â”‚   â”‚   â”œâ”€â”€ Marketplace/    â† Board catalog, inventory (Phase 11)
â”‚   â”‚   â”‚   â”œâ”€â”€ Ads/            â† AdMob integration (Phase 12)
â”‚   â”‚   â”‚   â”œâ”€â”€ Purchases/      â† Google Play Billing (Phase 13)
â”‚   â”‚   â”‚   â”œâ”€â”€ Notifications/  â† FCM client (Phase 10)
â”‚   â”‚   â”‚   â”œâ”€â”€ Social/         â† Friends, chat, block/report (Phase 15)
â”‚   â”‚   â”‚   â”œâ”€â”€ Data/           â† ScriptableObjects, AppSettings, models
â”‚   â”‚   â”‚   â”œâ”€â”€ Services/       â† HTTP/REST clients, Supabase wrapper
â”‚   â”‚   â”‚   â”œâ”€â”€ Utils/          â† Singleton, CoroutineRunner, CR logger
â”‚   â”‚   â”‚   â””â”€â”€ Debug/          â† In-game debug overlay (dev builds only)
â”‚   â”‚   â”œâ”€â”€ Scenes/             â† Bootstrap, MainMenu, GameplayOffline, GameplayOnlineâ€¦
â”‚   â”‚   â”œâ”€â”€ Config/             â† GameConfig.asset, BoardTheme assets
â”‚   â”‚   â”œâ”€â”€ Resources/          â† Assets loaded at runtime via Resources.Load
â”‚   â”‚   â”œâ”€â”€ AddressableAssets/  â† Addressable asset group definitions
â”‚   â”‚   â””â”€â”€ Tests/
â”‚   â”‚       â”œâ”€â”€ EditMode/       â† Chess rules unit tests, type tests
â”‚   â”‚       â””â”€â”€ PlayMode/       â† Integration/play-mode tests
â”‚   â”œâ”€â”€ Plugins/
â”‚   â”‚   â”œâ”€â”€ Android/            â† .aar / .jar files, Gradle config
â”‚   â”‚   â”œâ”€â”€ iOS/                â† (future)
â”‚   â”‚   â””â”€â”€ WebGL/              â† JS interop templates
â”‚   â””â”€â”€ ThirdParty/             â† Imported SDK packages (AdMob, Play Billing, etc.)
â”œâ”€â”€ Packages/                   â† Unity Package Manager manifest
â”œâ”€â”€ ProjectSettings/            â† Unity project settings (versioned)
â”œâ”€â”€ Backend/
â”‚   â”œâ”€â”€ MatchService/           â† Authoritative WebSocket match server (Node.js)
â”‚   â”œâ”€â”€ SupabaseSchema/         â† SQL migrations
â”‚   â”œâ”€â”€ AdminDashboard/         â† Next.js admin panel
â”‚   â””â”€â”€ Scripts/                â† Deployment, CI scripts
â”œâ”€â”€ Docs/
â”‚   â”œâ”€â”€ Architecture/           â† This file and related architecture docs
â”‚   â”œâ”€â”€ Phases/                 â† Per-phase completion reports
â”‚   â””â”€â”€ QA/                     â† Test plans, bug reports
â””â”€â”€ Builds/                     â† Build output (gitignored)
```

---

## 3. Scene Architecture

| Scene | Purpose | Loaded By |
|---|---|---|
| Bootstrap | First scene (index 0). Creates persistent singletons, loads settings, routes to MainMenu | Auto on launch |
| MainMenu | Home dashboard, mode selection, auth UI | Bootstrap |
| GameplayOffline | Offline AI and local pass-and-play | MainMenu |
| GameplayOnline | Online matchmaking and private rooms | MainMenu |
| BoardPreview | Orbit preview of board themes (Addressable sub-scene) | Marketplace |

**Loading strategy:** Single-scene loads via `SceneController`. Additive loading used only for UI overlays and board preview. The Bootstrap scene persists for the app lifetime.

---

## 4. Core Systems and Data Flow

```
Player Input (touch/mouse)
        â”‚
        â–¼
  BoardSquareView.OnMouseDown()
        â”‚  EventBus.Publish(SquareSelectedEvent)
        â–¼
  GameStateManager.OnSquareSelected()
        â”‚  Calls IChessEngine.IsLegalMove()
        â”‚  Calls IChessEngine.TryMakeMove()
        â”‚  EventBus.Publish(PieceMoveEvent)
        â–¼
  AnimationSystem (Phase 04) â”€â”€â”€ plays move animation
  BoardController            â”€â”€â”€ updates highlights
  HUDController              â”€â”€â”€ updates clocks, captured pieces
        â”‚
        â–¼
  Post-move: check/checkmate/draw detection
        â”‚  EventBus.Publish(CheckEvent / CheckmateEvent / â€¦)
        â–¼
  GameStateManager.EndGame() â†’ GameEndedEvent
```

**Key rule:** `IChessEngine` is the single source of truth for legality. No other system accepts or rejects moves.

---

## 5. Naming and Coding Conventions

| Item | Convention | Example |
|---|---|---|
| Namespace | `ChessRealms.<Module>` | `ChessRealms.Chess` |
| Class | PascalCase | `GameStateManager` |
| Interface | IPascalCase | `IChessEngine` |
| Private field | `_camelCase` | `_engine` |
| Property | PascalCase | `IsGameOver` |
| Method | PascalCase | `TryMakeMove()` |
| Event struct | PascalCase + Event suffix | `PieceMoveEvent` |
| ScriptableObject | PascalCase + Data suffix | `BoardThemeData` |
| Constant | UPPER_SNAKE | `MAX_RECONNECT_ATTEMPTS` |
| Test class | Phase##_DescriptionTests | `Phase01_FoundationTests` |
| Prefab | PascalCase prefix by type | `Piece_WhiteKing`, `Board_ClassicWood` |
| Scene | PascalCase | `GameplayOffline` |

**One class per file. File name matches class name exactly.**

---

## 6. Security Decisions

- Never trust client-reported move results, ad rewards, or purchase tokens.
- Server validates: online moves, clocks, results, ad completion, purchase receipts.
- Secrets (Supabase keys, FCM config) are NOT committed to the repository. Use `GameConfig.asset` placeholders and supply real values via environment / secrets manager on the build machine.
- Offline save files are stored in `Application.persistentDataPath`. They do not affect ranked online results.
- Rate limiting enforced at the backend for all online endpoints.

---

## 7. Build Targets

| Target | Unity Platform | Notes |
|---|---|---|
| Android | Android ARM64 | Primary commercial release; Google Play AAB |
| WebGL | WebGL | Secondary; reduced graphics preset; no Play Billing |

**Minimum Android SDK:** 23 (Android 6.0)  
**Target Android SDK:** 34  
**WebGL:** tested on Chrome, Firefox, Edge (latest stable)

---

## 8. Known Issues / Decisions Log

| ID | Decision | Rationale | Date |
|---|---|---|---|
| DEC-001 | Custom chess rules engine over third-party | Avoids licensing uncertainty; full test coverage | 2026-12-21 |
| DEC-002 | Stockfish via native plugin (GPL-3.0) | Must ship GPL notice and source offer | 2026-12-21 |
| DEC-003 | Supabase over Firebase for DB | Postgres familiarity; row-level security built-in | 2026-12-21 |
| DEC-004 | Separate authoritative match service | Supabase Realtime insufficient for server-side clock/move validation | 2026-12-21 |
| DEC-005 | Unity Input System (new) only | Old Input Manager disabled in PlayerSettings | 2026-12-21 |
| DEC-006 | No Visual Scripting | C# only; better source control diffs | 2026-12-21 |

---

*Last updated: Phase 01 scaffold generation*

