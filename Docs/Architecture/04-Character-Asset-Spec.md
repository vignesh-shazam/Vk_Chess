# Chess Realms 3D — Character Asset Technical Specification

**Version:** 1.0 | **Phase:** 02 | **Date:** 2026-12-21

---

## 1. Piece Types Required

Six piece classes, each with White and Black material variants = **12 assets**.

| Piece | Height Target (world units) | Silhouette Priority | Animation Complexity |
|---|---|---|---|
| King | 1.1 | Critical — must be unmistakable | Idle, check reaction, checkmate |
| Queen | 1.0 | High | Idle, capture, victory |
| Rook | 0.75 | Medium | Idle, move |
| Bishop | 0.85 | Medium | Idle, move |
| Knight | 0.80 | High — unique shape required | Idle, riding/gallop |
| Pawn | 0.65 | Low | Idle, promotion transform |

---

## 2. Art Direction

- **Style:** Realistic and cinematic, not cartoon. Think high-fantasy chess sets rendered in PBR.
- **White pieces:** Warm ivory / bone white with subtle gold trim.
- **Black pieces:** Dark obsidian / ebony with subtle silver or red trim.
- **Readable silhouettes:** Every piece must be instantly identifiable from the gameplay camera angle (approximately 55° overhead).
- **Scale consistency:** All pieces must share the same base diameter (≈ 0.35 world units) so they sit cleanly on 1.0 × 1.0 squares.

---

## 3. Technical Requirements

### Mesh
- Manifold (watertight) meshes with no flipped normals.
- Vertex count targets (LOD0): King/Queen ≤ 8 000 tris, minor pieces ≤ 5 000 tris, Pawn ≤ 3 000 tris.
- LOD1: 50 % of LOD0. LOD2: 25 % of LOD0 (used for shadow casting).
- UV channel 0: diffuse/PBR. UV channel 1: lightmap UV (for baked scenes).

### Rig
- Humanoid or Generic rig (Generic preferred for chess pieces — not fully humanoid).
- Root bone at world origin, Y-up.
- Maximum 40 bones per piece (mobile skinning budget).
- Bind pose with piece in upright default position.

### Materials — URP Lit (PBR)
- Albedo / Base Color map: **1024 × 1024** (mobile), **2048 × 2048** (high quality).
- Normal map: same resolution.
- Mask map (Metallic R, AO G, unused B, Smoothness A): same resolution.
- No separate Roughness map — pack into Mask map Alpha as `1 - roughness`.
- Texture format: **ASTC 6×6** on Android, **DXT5** on desktop/WebGL.
- Color space: all textures in sRGB except Normal and Mask maps (Linear).

### Import Settings (Unity)
- Model: **Read/Write Disabled** (runtime), Normals: Import, Tangents: Calculate Mikktspace.
- Animation: separate clips per action (see Phase 04 list). Loop: idle only.
- Rig: Generic. Avatar Definition: Create From This Model.
- Textures: Generate Mip Maps On, Max Size 1024 (Android), 2048 (Standalone/WebGL).
- Compression: ASTC 6×6 (Android), Normal map compression (Normal maps).

---

## 4. Animation Clip List (Phase 04 target)

Clips must be authored in the source file and separable in Unity's Model Importer.

| Clip Name | Loop | Approx Duration | Notes |
|---|---|---|---|
| Idle | Yes | 2–4 s | Subtle breathing/sway |
| Walk | Yes | 0.6 s | Used for piece move travel |
| Capture | No | 0.8 s | Attack/strike motion |
| CheckReaction | No | 0.5 s | Flinch/shield |
| Checkmate | No | 2.0 s | Collapse/defeat |
| Victory | No | 2.0 s | Celebration |
| Castling | No | 1.2 s | Coordinated King+Rook |
| PromotionTransform | No | 1.5 s | Pawn only: transform sequence |
| SelectHover | Yes | 1.0 s | Gentle bob when selected |
| Arrive | No | 0.3 s | Land/settle after move |

---

## 5. LOD Group Setup (Unity)

```
LODGroup
  LOD 0 — screen height > 15% — full mesh + full materials
  LOD 1 — screen height > 5%  — reduced mesh, same materials
  LOD 2 — screen height > 1%  — low mesh, simplified material (shadow only)
  Culled  — screen height < 1%
```

---

## 6. Proxy Mesh Specification (Phase 02 stand-in)

Until real assets arrive, the pipeline uses Unity primitive GameObjects:

| Piece | Primitive | Colour (White) | Colour (Black) | Distinctive Marker |
|---|---|---|---|---|
| King | Cylinder (tall) | Ivory | Ebony | Gold sphere on top |
| Queen | Cylinder (medium) | Ivory | Ebony | Smaller gold sphere |
| Rook | Cylinder (squat) | Ivory | Ebony | Flat cylinder cap |
| Bishop | Capsule | Ivory | Ebony | Pointed top |
| Knight | Cube (angled) | Ivory | Ebony | Small cube on front face |
| Pawn | Capsule (small) | Ivory | Ebony | No marker |

Proxy prefabs are built by `ProxyPieceBuilder` editor utility (run from Inspector context menu).

---

## 7. Asset Sourcing Checklist

Before any real asset is committed, verify all of the following:

- [ ] License explicitly permits commercial use and distribution in mobile apps
- [ ] License permits modification (rig, texture editing, LOD generation)
- [ ] License does not require attribution in a way incompatible with app store listings (or attribution plan is documented)
- [ ] Asset source and license version recorded in `Docs/Architecture/03-Asset-Licensing-Log.md`
- [ ] All 6 piece types exist in both White and Black variants
- [ ] Silhouettes are readable from the gameplay camera (55° overhead, 7 units away from board centre)
- [ ] LOD0 tri count within budget
- [ ] Rig validated (no broken weights, no flipped normals)
- [ ] Textures in correct color space (sRGB / Linear)
- [ ] `PieceImportValidator` runs with 0 errors in Unity Editor

---

## 8. Recommended Free / Commercial Sources (verify license before use)

| Source | Notes |
|---|---|
| Unity Asset Store | Filter by "Extension Asset" license; check "Editorial Extensions" flag |
| Sketchfab | Filter: Downloadable + Commercial use. Check individual model license. |
| Poly Pizza | CC0 / CC-BY. Mostly low-poly; may need remeshing for PBR targets. |
| TurboSquid | "Royalty Free" license — check distribution terms for game builds. |
| CGTrader | "Royalty Free" — verify "Editorial" is NOT selected. |
| Custom commission | Full rights assignment contract required; record in licensing log. |

**Do not use assets marked "Editorial only", "Personal use only", or any Creative Commons license with NoDerivatives (ND) or NonCommercial (NC) if commercial distribution is planned.**
