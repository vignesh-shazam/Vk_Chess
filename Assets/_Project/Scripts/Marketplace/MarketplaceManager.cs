using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Board;
using ChessRealms.Core;
using ChessRealms.Data;
using ChessRealms.Data.Inventory;

namespace ChessRealms.Marketplace
{
    /// <summary>
    /// Central singleton for the board marketplace.
    ///
    /// Owns InventoryService; exposes the catalog + ownership state to UI.
    /// Applies the equipped theme on game start and after any equip change.
    ///
    /// Board cosmetics NEVER affect chess rules — enforced by this class
    /// (EquipBoard checks InventoryService.CanUse before applying the theme).
    /// </summary>
    public class MarketplaceManager : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton
        // ------------------------------------------------------------------ //
        public static MarketplaceManager Instance { get; private set; }

        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        [SerializeField] private BoardCatalog        _catalog;
        [SerializeField] private BoardThemeController _themeController;

        // ------------------------------------------------------------------ //
        //  Services
        // ------------------------------------------------------------------ //
        public InventoryService Inventory { get; private set; }

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool   IsLoaded     { get; private set; }
        public string ActiveThemeId => Inventory?.Inventory?.EquippedBoardId;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<AuthReadyEvent>(OnAuthReady);
            EventBus.Subscribe<BoardEquippedEvent>(OnBoardEquipped);
            EventBus.Subscribe<GameStartedEvent>(OnGameStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<AuthReadyEvent>(OnAuthReady);
            EventBus.Unsubscribe<BoardEquippedEvent>(OnBoardEquipped);
            EventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
        }

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public async Task InitializeAsync(IAuthService auth)
        {
            Inventory = new InventoryService(auth);
            await Inventory.LoadAsync();
            IsLoaded = true;
            ApplyEquippedTheme();
            Debug.Log($"[Marketplace] Ready. Equipped: {ActiveThemeId}");
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// All catalog items enriched with the player's current ownership state.
        /// </summary>
        public List<CatalogEntry> GetCatalog()
        {
            var entries = new List<CatalogEntry>();
            if (_catalog == null) return entries;

            foreach (var theme in _catalog.Themes)
            {
                if (theme == null) continue;
                var state = GetOwnershipState(theme.ThemeId);
                entries.Add(new CatalogEntry
                {
                    Theme       = theme,
                    Ownership   = state,
                    IsEquipped  = theme.ThemeId == ActiveThemeId
                });
            }
            return entries;
        }

        /// <summary>Returns the ownership state of a specific item for the current player.</summary>
        public OwnershipState GetOwnershipState(string itemId)
        {
            if (Inventory?.Inventory == null) return OwnershipState.Locked;

            var item = Inventory.Inventory.GetItem(itemId);
            if (item == null)
            {
                // Check if it's the free default
                var theme = _catalog?.GetById(itemId);
                return (theme != null && theme.IsFreeDefault)
                    ? OwnershipState.Owned
                    : OwnershipState.Locked;
            }
            return item.State;
        }

        /// <summary>
        /// Equip a board theme. Fails silently if the item is locked.
        /// Board cosmetics have no effect on chess legality.
        /// </summary>
        public async Task<bool> EquipBoardAsync(string themeId)
        {
            var ok = await Inventory.EquipAsync(themeId);
            if (ok) ApplyEquippedTheme();
            return ok;
        }

        /// <summary>Grant a one-match ad trial for the given theme.</summary>
        public void GrantAdTrial(string themeId, System.TimeSpan duration)
        {
            Inventory.GrantTrial(themeId, duration);
            ApplyEquippedTheme();
        }

        // ------------------------------------------------------------------ //
        //  Theme application
        // ------------------------------------------------------------------ //

        private void ApplyEquippedTheme()
        {
            if (_themeController == null || _catalog == null) return;

            var equippedId = ActiveThemeId ?? "classic_wood";
            var theme      = _catalog.GetById(equippedId)
                          ?? _catalog.GetDefault();

            if (theme != null)
                _themeController.ApplyTheme(theme);
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private async void OnAuthReady(AuthReadyEvent _)
        {
            try
            {
                await InitializeAsync(Auth.AuthManager.Instance?.Auth);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[MarketplaceManager] Failed to initialize on auth ready: {ex.Message}");
            }
        }

        private void OnBoardEquipped(BoardEquippedEvent _) => ApplyEquippedTheme();

        private void OnGameStarted(GameStartedEvent _) => ApplyEquippedTheme();
    }

    /// <summary>Catalog entry enriched with the current player's ownership state.</summary>
    public sealed class CatalogEntry
    {
        public ChessRealms.Data.BoardThemeData Theme;
        public OwnershipState                  Ownership;
        public bool                            IsEquipped;

        public bool CanUse => Ownership == OwnershipState.Owned
                           || Ownership == OwnershipState.Equipped
                           || Ownership == OwnershipState.TrialActive;
    }
}
