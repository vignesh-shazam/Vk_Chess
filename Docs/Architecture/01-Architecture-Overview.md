# Chess Realms 3D — Architecture Overview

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
├── Assets/
│   ├── _Project/               ← All project-specific content
│   │   ├── Art/
│   │   │   ├── Characters/     ← Piece models, rigs, materials, animations
│   │   │   ├── Boards/         ← Board theme assets per theme
│   │   │   ├── Environments/   ← Skyboxes, environment prefabs
│   │   │   ├── UI/             ← UI sprites, fonts
│   │   │   ├── VFX/            ← Particle systems, shaders
│   │   │   ├── Audio/          ← Music, SFX
│   │   │   └── Shaders/        ← Custom shader graph assets
│   │   ├── Scripts/
│   │   │   ├── Core/           ← GameManager, ServiceLocator, SceneController, EventBus
│   │   │   ├── Chess/          ← ChessTypes, IChessEngine, GameStateManager
│   │   │   ├── AI/             ← Stockfish bridge (Phase 06)
│   │   │   ├── Animation/      ← Animation controller system (Phase 04)
│   │   │   ├── Board/          ← BoardController, BoardSquareView
│   │   │   ├── Camera/         ← Camera rig (Phase 03)
│   │   │   ├── GameModes/      ← Offline, Online, PrivateRoom, Scheduled controllers
│   │   │   ├── UI/             ← Screens, components, HUD
│   │   │   ├── Networking/     ← WebSocket client (Phase 08)
│   │   │   ├── Auth/           ← Guest + Google sign-in (Phase 07)
│   │   │   ├── Profile/        ← Player profile, stats (Phase 07)
│   │   │   ├── Marketplace/    ← Board catalog, inventory (Phase 11)
│   │   │   ├── Ads/            ← AdMob integration (Phase 12)
│   │   │   ├── Purchases/      ← Google Play Billing (Phase 13)
│   │   │   ├── Notifications/  ← FCM client (Phase 10)
│   │   │   ├── Social/         ← Friends, chat, block/report (Phase 15)
│   │   │   ├── Data/           ← ScriptableObjects, AppSettings, models
│   │   │   ├── Services/       ← HTTP/REST clients, Supabase wrapper
│   │   │   ├── Utils/          ← Singleton, CoroutineRunner, CR logger
│   │   │   └── Debug/          ← In-game debug overlay (dev builds only)
│   │   ├── Scenes/             ← Bootstrap, MainMenu, GameplayOffline, GameplayOnline…
│   │   ├── Config/             ← GameConfig.asset, BoardTheme assets
│   │   ├── Resources/          ← Assets loaded at runtime via Resources.Load
│   │   ├── AddressableAssets/  ← Addressable asset group definitions
│   │   └── Tests/
│   │       ├── EditMode/       ← Chess rules unit tests, type tests
│   │       └── PlayMode/       ← Integration/play-mode tests
│   ├── Plugins/
│   │   ├── Android/            ← .aar / .jar files, Gradle config
│   │   ├── iOS/                ← (future)
│   │   └── WebGL/              ← JS interop templates
│   └── ThirdParty/             ← Imported SDK packages (AdMob, Play Billing, etc.)
├── Packages/                   ← Unity Package Manager manifest
├── ProjectSettings/            ← Unity project settings (versioned)
├── Backend/
│   ├── MatchService/           ← Authoritative WebSocket match server (Node.js)
│   ├── SupabaseSchema/         ← SQL migrations
│   ├── AdminDashboard/         ← Next.js admin panel
│   └── Scripts/                ← Deployment, CI scripts
├── Docs/
│   ├── Architecture/           ← This file and related architecture docs
│   ├── Phases/                 ← Per-phase completion reports
│   └── QA/                     ← Test plans, bug reports
└── Builds/                     ← Build output (gitignored)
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
        │
        ▼
  BoardSquareView.OnMouseDown()
        │  EventBus.Publish(SquareSelectedEvent)
        ▼
  GameStateManager.OnSquareSelected()
        │  Calls IChessEngine.IsLegalMove()
        │  Calls IChessEngine.TryMakeMove()
        │  EventBus.Publish(PieceMoveEvent)
        ▼
  AnimationSystem (Phase 04) ─── plays move animation
  BoardController            ─── updates highlights
  HUDController              ─── updates clocks, captured pieces
        │
        ▼
  Post-move: check/checkmate/draw detection
        │  EventBus.Publish(CheckEvent / CheckmateEvent / …)
        ▼
  GameStateManager.EndGame() → GameEndedEvent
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
