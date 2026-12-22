# Chess Realms 3D — Asset Licensing Log

**Version:** 1.0 | **Phase:** 01 | **Last Updated:** 2026-12-21

---

> **Rule:** Every third-party asset, model, texture, animation, audio clip, font, shader, library, or SDK used in this project must have an entry here before it is committed. Do not use any asset without confirmed commercial-use rights. When in doubt, do not include it.

---

## Software Libraries

| Package | Version | License | Commercial Use | Distribution Allowed | Notes |
|---|---|---|---|---|---|
| Unity 6 LTS | 6.x | Unity EULA | Yes (revenue threshold applies) | N/A | Check Unity plan limits |
| Universal Render Pipeline | 17.x | Unity Companion License | Yes | Bundled | Part of Unity |
| Unity Input System | 1.8.x | Unity Companion License | Yes | Bundled | |
| Unity Addressables | 2.2.x | Unity Companion License | Yes | Bundled | |
| TextMeshPro | 3.0.x | Unity Companion License | Yes | Bundled | |
| Cinemachine | 3.1.x | Unity Companion License | Yes | Bundled | |
| Unity Test Framework | 1.4.x | Unity Companion License | Yes | Bundled | Dev/editor only |
| Newtonsoft Json.NET | 3.2.x | MIT | Yes | Yes | |
| Unity Mobile Notifications | 2.3.x | Unity Companion License | Yes | Bundled | |
| **Stockfish** | TBD | GPL-3.0 | Yes (with obligations) | Yes (source offer required) | ⚠️ Must include GPL notice, offer source code. Review plugin wrapper license separately. |

---

## 3D Models, Rigs & Animations

| Asset | Source | License | Commercial Use | Rights Verified By | Notes |
|---|---|---|---|---|---|
| Chess piece characters (King, Queen, Rook, Bishop, Knight, Pawn × White/Black) | **REQUIRED — not yet sourced** | — | — | — | See `Docs/Architecture/04-Character-Asset-Spec.md` for full requirements. Must be verified before Phase 02 is marked complete. |
| Proxy piece meshes | Unity primitives (built-in) | Unity EULA | Yes | Phase 02 scaffold | Cylinder, Capsule, Cube primitives — dev stand-ins only |

---

## Textures & Materials

| Asset | Source | License | Commercial Use | Rights Verified By | Notes |
|---|---|---|---|---|---|
| Board materials | **PLACEHOLDER** | — | — | — | Phase 03 |

---

## Audio

| Asset | Source | License | Commercial Use | Rights Verified By | Notes |
|---|---|---|---|---|---|
| Move SFX | **PLACEHOLDER** | — | — | — | Phase 03/04 |
| Ambient music | **PLACEHOLDER** | — | — | — | Phase 03 |

---

## Fonts

| Font | Source | License | Commercial Use | Notes |
|---|---|---|---|---|
| (None yet) | — | — | — | Phase 03 UI |

---

## SDKs (to be added when integrated)

| SDK | Phase | License | Notes |
|---|---|---|---|
| Google AdMob Unity Plugin | 12 | Google Mobile Ads SDK ToS | Review consent/GDPR requirements |
| Google Play Billing Unity Plugin | 13 | Apache 2.0 | Server-side verification required |
| Firebase Unity SDK (FCM) | 10 | Apache 2.0 | Privacy policy must reference Firebase |
| Supabase C# client | 07 | MIT | |

---

## Stockfish Distribution Obligations (GPL-3.0)

Stockfish is licensed under GPL-3.0. If you distribute a binary that links or bundles Stockfish:

1. Include the full GPL-3.0 license text in the app (About / Legal screen).
2. Provide a written offer (or direct link) to obtain the Stockfish source code.
3. The Stockfish source offer must remain valid for at least 3 years.
4. The Unity wrapper / bridge plugin used to call Stockfish may carry its own license — verify before use.

**Action required (Phase 06):** Select and document the specific Stockfish version and native plugin wrapper, confirm GPL compliance plan.

---

*All entries must be verified before the asset is committed to the repository.*
