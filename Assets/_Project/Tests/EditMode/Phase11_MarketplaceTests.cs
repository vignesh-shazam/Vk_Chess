using System;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Inventory;
using ChessRealms.Marketplace;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 11 — Board Marketplace and Inventory acceptance tests.
    /// All run in Edit Mode (no server or scene required).
    /// </summary>
    public class Phase11_MarketplaceTests
    {
        [TearDown]
        public void TearDown()
        {
            // Clear InventoryService PlayerPrefs cache keys to prevent test pollution.
            // MockAuthService signs in as "test-user-id" / guest as "test-guest-id".
            PlayerPrefs.DeleteKey("inventory_cache_json_test-user-id");
            PlayerPrefs.DeleteKey("inventory_cache_json_test-guest-id");
            PlayerPrefs.DeleteKey("inventory_cache_json_guest");
            PlayerPrefs.DeleteKey("equipped_board_id");
            EventBus.ClearAll();
        }

        // ================================================================== //
        //  OwnershipState / UnlockType enums
        // ================================================================== //

        [Test]
        public void OwnershipState_AllValuesExist()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(OwnershipState), "Locked"));
            Assert.IsTrue(Enum.IsDefined(typeof(OwnershipState), "TrialActive"));
            Assert.IsTrue(Enum.IsDefined(typeof(OwnershipState), "Owned"));
            Assert.IsTrue(Enum.IsDefined(typeof(OwnershipState), "Equipped"));
        }

        [Test]
        public void UnlockType_AllValuesExist()
        {
            Assert.IsTrue(Enum.IsDefined(typeof(UnlockType), "Free"));
            Assert.IsTrue(Enum.IsDefined(typeof(UnlockType), "Purchase"));
            Assert.IsTrue(Enum.IsDefined(typeof(UnlockType), "Coins"));
            Assert.IsTrue(Enum.IsDefined(typeof(UnlockType), "Ad"));
            Assert.IsTrue(Enum.IsDefined(typeof(UnlockType), "Achievement"));
            Assert.IsTrue(Enum.IsDefined(typeof(UnlockType), "Seasonal"));
        }

        // ================================================================== //
        //  InventoryItem
        // ================================================================== //

        [Test]
        public void InventoryItem_IsOwned_TrueForOwnedAndEquipped()
        {
            var owned    = new InventoryItem { ItemId = "x", State = OwnershipState.Owned };
            var equipped = new InventoryItem { ItemId = "x", State = OwnershipState.Equipped };
            var locked   = new InventoryItem { ItemId = "x", State = OwnershipState.Locked };

            Assert.IsTrue(owned.IsOwned);
            Assert.IsTrue(equipped.IsOwned);
            Assert.IsFalse(locked.IsOwned);
        }

        [Test]
        public void InventoryItem_IsEquipped_OnlyForEquippedState()
        {
            Assert.IsTrue(new InventoryItem { State = OwnershipState.Equipped }.IsEquipped);
            Assert.IsFalse(new InventoryItem { State = OwnershipState.Owned }.IsEquipped);
        }

        [Test]
        public void InventoryItem_IsTrialActive_TrueWhenFutureExpiry()
        {
            var item = new InventoryItem
            {
                State          = OwnershipState.TrialActive,
                TrialExpiresAt = DateTime.UtcNow.AddHours(1).ToString("o")
            };
            Assert.IsTrue(item.IsTrialActive);
        }

        [Test]
        public void InventoryItem_IsTrialActive_FalseWhenExpired()
        {
            var item = new InventoryItem
            {
                State          = OwnershipState.TrialActive,
                TrialExpiresAt = DateTime.UtcNow.AddHours(-1).ToString("o")
            };
            Assert.IsFalse(item.IsTrialActive);
        }

        [Test]
        public void InventoryItem_IsTrialActive_FalseWhenNoExpiry()
        {
            var item = new InventoryItem
            {
                State          = OwnershipState.TrialActive,
                TrialExpiresAt = null
            };
            Assert.IsFalse(item.IsTrialActive);
        }

        // ================================================================== //
        //  PlayerInventory
        // ================================================================== //

        [Test]
        public void PlayerInventory_IsOwned_TrueForOwnedItem()
        {
            var inv = new PlayerInventory();
            inv.Items.Add(new InventoryItem { ItemId = "board_a", State = OwnershipState.Owned });
            Assert.IsTrue(inv.IsOwned("board_a"));
            Assert.IsFalse(inv.IsOwned("board_b"));
        }

        [Test]
        public void PlayerInventory_EquippedBoardId_ReturnsEquippedItem()
        {
            var inv = new PlayerInventory();
            inv.Items.Add(new InventoryItem { ItemId = "classic_wood", State = OwnershipState.Equipped });
            inv.Items.Add(new InventoryItem { ItemId = "royal_gold",   State = OwnershipState.Owned });
            Assert.AreEqual("classic_wood", inv.EquippedBoardId);
        }

        [Test]
        public void PlayerInventory_EquippedBoardId_NullWhenNothingEquipped()
        {
            var inv = new PlayerInventory();
            inv.Items.Add(new InventoryItem { ItemId = "classic_wood", State = OwnershipState.Owned });
            Assert.IsNull(inv.EquippedBoardId);
        }

        [Test]
        public void PlayerInventory_CanUse_TrueForOwnedOrTrial()
        {
            var inv = new PlayerInventory();
            inv.Items.Add(new InventoryItem { ItemId = "a", State = OwnershipState.Owned });
            inv.Items.Add(new InventoryItem
            {
                ItemId         = "b",
                State          = OwnershipState.TrialActive,
                TrialExpiresAt = DateTime.UtcNow.AddHours(1).ToString("o")
            });
            inv.Items.Add(new InventoryItem { ItemId = "c", State = OwnershipState.Locked });

            Assert.IsTrue(inv.CanUse("a"));
            Assert.IsTrue(inv.CanUse("b"));
            Assert.IsFalse(inv.CanUse("c"));
            Assert.IsFalse(inv.CanUse("nonexistent"));
        }

        [Test]
        public void PlayerInventory_JsonRoundTrip_PreservesItems()
        {
            var inv = new PlayerInventory { PlayerId = "uid-1" };
            inv.Items.Add(new InventoryItem
            {
                ItemId     = "classic_wood",
                State      = OwnershipState.Equipped,
                AcquiredAt = "2026-12-21T00:00:00Z"
            });
            inv.Items.Add(new InventoryItem
            {
                ItemId     = "royal_gold",
                State      = OwnershipState.Owned,
                AcquiredAt = "2026-12-21T01:00:00Z"
            });

            var json     = JsonUtility.ToJson(inv);
            var restored = JsonUtility.FromJson<PlayerInventory>(json);

            Assert.AreEqual(2, restored.Items.Count);
            Assert.AreEqual("classic_wood",          restored.Items[0].ItemId);
            Assert.AreEqual(OwnershipState.Equipped,  restored.Items[0].State);
        }

        // ================================================================== //
        //  InventoryService
        // ================================================================== //

        private InventoryService CreateService(bool signedIn = true)
        {
            var mock = new MockAuthService();
            if (signedIn) mock.SignInWithGoogleAsync().GetAwaiter().GetResult();
            return new InventoryService(mock);
        }

        [Test]
        public async Task InventoryService_Load_GuestAlwaysHasClassicWood()
        {
            var mock = new MockAuthService();
            await mock.SignInAsGuestAsync();
            var svc = new InventoryService(mock);
            var inv = await svc.LoadAsync();

            Assert.IsNotNull(inv);
            Assert.IsTrue(inv.IsOwned("classic_wood"),
                "Guest should always have Classic Wood");
        }

        [Test]
        public async Task InventoryService_Load_AuthedPlayerHasClassicWood()
        {
            var svc = CreateService();
            var inv = await svc.LoadAsync();

            Assert.IsNotNull(inv);
            Assert.IsTrue(inv.IsOwned("classic_wood"),
                "Authenticated player should always have Classic Wood");
        }

        [Test]
        public async Task InventoryService_Equip_OwnedItem_Succeeds()
        {
            var svc = CreateService();
            await svc.LoadAsync();
            svc.GrantFree("royal_gold"); // simulate owning it

            var ok = await svc.EquipAsync("royal_gold");
            Assert.IsTrue(ok);
            Assert.AreEqual("royal_gold", svc.Inventory.EquippedBoardId);
        }

        [Test]
        public async Task InventoryService_Equip_LockedItem_Fails()
        {
            var svc = CreateService();
            await svc.LoadAsync();

            var ok = await svc.EquipAsync("royal_gold"); // not granted
            Assert.IsFalse(ok);
        }

        [Test]
        public async Task InventoryService_Equip_SwitchesActiveItem()
        {
            var svc = CreateService();
            await svc.LoadAsync();

            svc.GrantFree("royal_gold");
            svc.GrantFree("marble_palace");

            await svc.EquipAsync("royal_gold");
            Assert.AreEqual("royal_gold", svc.Inventory.EquippedBoardId);

            await svc.EquipAsync("marble_palace");
            Assert.AreEqual("marble_palace", svc.Inventory.EquippedBoardId);

            // royal_gold should now be Owned (not Equipped)
            var prev = svc.Inventory.GetItem("royal_gold");
            Assert.AreEqual(OwnershipState.Owned, prev.State);
        }

        [Test]
        public async Task InventoryService_GrantFree_Idempotent()
        {
            var svc = CreateService();
            await svc.LoadAsync();

            svc.GrantFree("royal_gold");
            svc.GrantFree("royal_gold"); // second call

            int count = svc.Inventory.Items.FindAll(i => i.ItemId == "royal_gold").Count;
            Assert.AreEqual(1, count, "Granting free item twice should not duplicate it");
        }

        [Test]
        public async Task InventoryService_GrantTrial_SetsTrialState()
        {
            var svc = CreateService();
            await svc.LoadAsync();

            svc.GrantTrial("royal_gold", TimeSpan.FromHours(1));

            var item = svc.Inventory.GetItem("royal_gold");
            Assert.IsNotNull(item);
            Assert.AreEqual(OwnershipState.TrialActive, item.State);
            Assert.IsTrue(item.IsTrialActive);
        }

        [Test]
        public async Task InventoryService_GrantTrial_DoesNotOverrideOwned()
        {
            var svc = CreateService();
            await svc.LoadAsync();
            svc.GrantFree("royal_gold"); // owned

            svc.GrantTrial("royal_gold", TimeSpan.FromHours(1)); // trial attempt

            var item = svc.Inventory.GetItem("royal_gold");
            Assert.AreEqual(OwnershipState.Owned, item.State,
                "Trial should not downgrade an already-owned item");
        }

        [Test]
        public async Task InventoryService_EquipTrial_DoesNotPromoteToOwned()
        {
            var svc = CreateService();
            await svc.LoadAsync();

            svc.GrantTrial("royal_gold", TimeSpan.FromHours(1));
            var okEquip = await svc.EquipAsync("royal_gold");
            Assert.IsTrue(okEquip, "Active trial item should be equippable");

            var trialItem = svc.Inventory.GetItem("royal_gold");
            Assert.AreEqual(OwnershipState.TrialActive, trialItem.State,
                "Equipping a TrialActive item must NOT promote State to Equipped/Owned");
            Assert.IsFalse(trialItem.IsOwned, "TrialActive item must never report IsOwned while equipped");
            Assert.IsTrue(trialItem.IsEquipped, "TrialActive item should report IsEquipped while active and equipped");
            Assert.AreEqual("royal_gold", svc.Inventory.EquippedBoardId);

            // Switch back to classic_wood — trial item must remain TrialActive, never Owned
            await svc.EquipAsync("classic_wood");
            Assert.AreEqual(OwnershipState.TrialActive, trialItem.State,
                "Unequipping a TrialActive item must NOT promote State to Owned");
            Assert.IsFalse(trialItem.IsOwned);
            Assert.IsFalse(trialItem.IsEquipped);
        }

        [Test]
        public async Task InventoryService_RevokeItem_RemovesFromInventory()
        {
            var svc = CreateService();
            await svc.LoadAsync();
            svc.GrantFree("royal_gold");

            svc.RevokeItem("royal_gold");

            Assert.IsNull(svc.Inventory.GetItem("royal_gold"));
        }

        [Test]
        public async Task InventoryService_GrantPurchase_MarksOwned()
        {
            var svc = CreateService();
            await svc.LoadAsync();

            var ok = await svc.GrantPurchaseAsync("royal_gold", "fake-token-123");
            Assert.IsTrue(ok);
            Assert.IsTrue(svc.Inventory.IsOwned("royal_gold"));
        }

        [Test]
        public async Task InventoryService_GrantPurchase_Idempotent()
        {
            var svc = CreateService();
            await svc.LoadAsync();

            await svc.GrantPurchaseAsync("royal_gold", "tok-1");
            var ok2 = await svc.GrantPurchaseAsync("royal_gold", "tok-2");

            Assert.IsTrue(ok2, "Second grant should succeed (idempotent)");
            int count = svc.Inventory.Items.FindAll(i => i.ItemId == "royal_gold").Count;
            Assert.AreEqual(1, count, "Should not duplicate the inventory row");
        }

        // ================================================================== //
        //  CatalogEntry
        // ================================================================== //

        [Test]
        public void CatalogEntry_CanUse_TrueForOwnedEquippedTrial()
        {
            AssertCanUse(OwnershipState.Owned,       expected: true);
            AssertCanUse(OwnershipState.Equipped,    expected: true);
            AssertCanUse(OwnershipState.TrialActive, expected: true);
            AssertCanUse(OwnershipState.Locked,      expected: false);
        }

        private static void AssertCanUse(OwnershipState state, bool expected)
        {
            var entry = new CatalogEntry { Ownership = state };
            Assert.AreEqual(expected, entry.CanUse,
                $"CanUse should be {expected} for {state}");
        }
    }
}
