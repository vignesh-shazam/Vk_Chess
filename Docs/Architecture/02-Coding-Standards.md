# Chess Realms 3D — Coding Standards

**Version:** 1.0 | **Phase:** 01

---

## C# Style

- Target C# 10 / .NET Standard 2.1 (Unity 6 default).
- One public type per file. File name matches the type name.
- Namespaces mirror the folder path under `Scripts/`: `ChessRealms.Core`, `ChessRealms.Chess`, `ChessRealms.Board`, etc.
- Private fields: `_camelCase`. Public properties: `PascalCase`. Methods: `PascalCase`.
- Use `readonly` structs for value types that cross system boundaries (events, board squares, moves).
- Prefer `readonly` fields and `get`-only properties. Mutate state through explicit methods, not public setters.
- Never use `FindObjectOfType` in Update or any hot path. Cache references in Awake/Start.
- Avoid `string` magic constants for scene names, PlayerPrefs keys, or product IDs. Use enums or `const string` in the owning class.
- Use `[System.Diagnostics.Conditional]` to strip debug-only code from release builds rather than `#if`.

## Unity-specific rules

- All MonoBehaviours register with the EventBus in `OnEnable` and unregister in `OnDisable`.
- `DontDestroyOnLoad` only for the Bootstrap scene's persistent objects (GameManager, ServiceLocator, SceneController, CoroutineRunner, AudioManager).
- Do not access `transform`, `GetComponent`, or other Unity API calls in constructors. Use `Awake`.
- Prefer `SerializeField` with private backing fields over public fields.
- `[Header]` attributes on every logical group of Inspector fields.
- ScriptableObjects for all static/config data. No magic numbers in MonoBehaviours.

## Chess system rules

- `IChessEngine` is the authority. No move is accepted by any other system without passing through it.
- Animation, UI, and networking layers are presentation only. They observe the game state via events; they do not drive it.
- Online move validation: the client sends a move request to the server. The server validates against its own engine instance and broadcasts the result. The client applies only server-confirmed moves.

## Testing

- All chess logic lives in Edit Mode tests (`ChessRealms.Tests.EditMode`).
- Play Mode tests cover end-to-end game flows (scene loads, coroutine-driven sequences).
- Test method names: `MethodOrScenario_Condition_ExpectedOutcome`.
- Never commit code that causes test failures. Never mark a phase complete without running and capturing all test results.

## Git

- Commit message format: `[PhaseNN] Short imperative description`  
  Example: `[Phase01] Add foundation scaffold and architecture docs`
- Branch strategy: `main` is always buildable. Feature branches per phase: `phase/01-foundation`.
- Do not commit secrets, build outputs, or Library folder.
- Tag each phase completion: `phase-01-complete`.

## Security

- No hardcoded API keys, passwords, or tokens in source files.
- Use `GameConfig.asset` for placeholder URLs and keys; inject real values at build time.
- All server responses validated before trusting any field. Never trust the client's reported move, result, or purchase status.
