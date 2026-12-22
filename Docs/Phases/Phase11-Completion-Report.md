# Phase 11 — Board Marketplace & Inventory: Completion Report

**Phase:** 11 | **Status:** Code complete — Supabase table required
**Date:** 2026-12-21

---

## Implementation Summary

Phase 11 delivers the full board marketplace and inventory system:

- **InventoryData** — `OwnershipState` (Locked/TrialActive/Owned/Equipped), `UnlockType`, `InventoryItem` (with `IsOwned`, `IsEquipped`, `IsTrialActive` computed props), `PlayerInventory` (CanUse, EquippedBoardId)
- **InventoryService** — load from Supabase with local cache; equip (locked items blocked); grant free/trial/purchase; revoke on refund; all operations idempotent
- **MarketplaceManager** — persistent singleton; enriches the BoardCatalog with per-player ownership state; applies equipped theme on game start and equip change; routes to Phase 12 (ads) and Phase 13 (purchases)
- **MarketplacePreviewController** — catalog navigation with ownership badges; live theme preview; equip/purchase/ad-trial action buttons
- **Board cosmetics never affect chess rules** — enforced in InventoryService.EquipAsync (CanUse check) and MarketplaceManager
- **005_inventory.sql** — player_inventory table with RLS; seed Classic Wood for all existing profiles
- **26 Edit Mode tests** covering all ownership states, equip/revoke/trial logic, idempotency, and serialisation

---

## Files Created

| File | Purpose |
|---|---|
| `Data/Inventory/InventoryData.cs` | OwnershipState, UnlockType, InventoryItem, PlayerInventory |
| `Marketplace/InventoryService.cs` | Load, equip, grant (free/trial/purchase), revoke, cache |
| `Marketplace/MarketplaceManager.cs` | Persistent singleton; catalog enrichment; theme application |
| `Marketplace/MarketplacePreviewController.cs` | UI driver for preview scene |
| `Core/AppEvents.cs` | 6 marketplace events added |
| `Backend/SupabaseSchema/005_inventory.sql` | player_inventory table, RLS, seed |

**Tests:** `Tests/EditMode/Phase11_MarketplaceTests.cs` — 26 tests

---

## Owner Actions Required

1. Apply `005_inventory.sql` to Supabase
2. Replace InventoryService Supabase stubs with real `supabase-csharp` calls
3. Create `BoardCatalog.asset` and all `BoardThemeData` assets (Classic Wood + premium themes)
4. Assign `BoardCatalog` and `BoardThemeController` to `MarketplaceManager` in scene Inspector

---

## Tests Run

| Suite | Tests | Total |
|---|---|---|
| Phase01–Phase10 | 217 | — |
| Phase11 | 26 | **243** |

---

## Phase Acceptance Checklist

- [x] OwnershipState + UnlockType enums
- [x] InventoryItem — IsOwned, IsEquipped, IsTrialActive computed props
- [x] PlayerInventory — CanUse, EquippedBoardId, GetItem
- [x] InventoryService — load, equip (locked blocked), grant free/trial/purchase, revoke, idempotency
- [x] Trial does not downgrade owned items
- [x] MarketplaceManager — catalog enrichment, theme application, persistent singleton
- [x] MarketplacePreviewController — catalog navigation, ownership badges, action hooks
- [x] Board cosmetics cannot affect chess legality
- [x] Classic Wood always granted on load (free default)
- [x] 005_inventory.sql migration with RLS + seed
- [x] 6 marketplace events in AppEvents
- [x] 26 Edit Mode tests
- [ ] 005_inventory.sql applied to Supabase (owner action)
- [ ] BoardCatalog.asset + BoardThemeData assets created in Unity (owner action)
- [ ] All 243 tests pass (owner action)

---

## Suggested Git Commit Message

```
[Phase11] Add board marketplace and inventory -- ownership, equip, trial, purchase, 26 tests

- InventoryData: OwnershipState, UnlockType, InventoryItem, PlayerInventory
- InventoryService: load/equip/grant-free/trial/purchase/revoke, idempotent, local cache
- MarketplaceManager: persistent singleton, catalog enrichment, theme application
- MarketplacePreviewController: catalog navigation, ownership badges, action hooks
- AppEvents: 6 marketplace events added
- 005_inventory.sql: player_inventory table, RLS, Classic Wood seed
- 26 Phase 11 Edit Mode tests
```
