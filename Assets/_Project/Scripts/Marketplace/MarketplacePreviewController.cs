
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Board;
using ChessRealms.Core;
using ChessRealms.Data;
using ChessRealms.Data.Inventory;

namespace ChessRealms.Marketplace
{
    /// <summary>
    /// Drives the board preview in the Marketplace/BoardPreview scene.
    ///
    /// Features:
    ///   - Shows each catalog item with ownership badge (Free / Owned / Locked / Trial)
    ///   - Applies the theme live for orbit/zoom preview before purchase
    ///   - Equip button active only for owned items
    ///   - Purchase button routes to the Purchases system (Phase 13)
    ///   - Ad trial button routes to Rewarded Ads (Phase 12)
    ///
    /// Board cosmetics cannot affect gameplay — no chess state is accessible here.
    /// </summary>
    public class MarketplacePreviewController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        // Dependencies
        // ------------------------------------------------------------------ //

        [SerializeField] private BoardThemeController _themeController;
        [SerializeField] private BoardPreviewController _boardPreview;

        // ------------------------------------------------------------------ //
        // State
        // ------------------------------------------------------------------ //

        private List<CatalogEntry> _catalog = new();

        private int _currentIndex;

        private CatalogEntry Current =>
            _catalog.Count > 0 ? _catalog[_currentIndex] : null;

        public CatalogEntry CurrentEntry => Current;

        public string PreviewLabel =>
            Current != null
                ? $"{Current.Theme.DisplayName} [{OwnershipLabel(Current.Ownership)}]"
                : "—";

        // ------------------------------------------------------------------ //
        // Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<InventoryLoadedEvent>(OnInventoryLoaded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InventoryLoadedEvent>(OnInventoryLoaded);
        }

        private void Start()
        {
            if (MarketplaceManager.Instance?.IsLoaded == true)
            {
                RefreshCatalog();
            }
        }

        // ------------------------------------------------------------------ //
        // Navigation
        // ------------------------------------------------------------------ //

        public void ShowNext()
        {
            if (_catalog.Count == 0)
                return;

            _currentIndex = (_currentIndex + 1) % _catalog.Count;

            ShowCurrent();
        }

        public void ShowPrevious()
        {
            if (_catalog.Count == 0)
                return;

            _currentIndex = (_currentIndex - 1 + _catalog.Count) % _catalog.Count;

            ShowCurrent();
        }

        public void ShowByThemeId(string themeId)
        {
            if (string.IsNullOrEmpty(themeId))
                return;

            int index = _catalog.FindIndex(
                entry => entry.Theme.ThemeId == themeId
            );

            if (index >= 0)
            {
                _currentIndex = index;
                ShowCurrent();
            }
        }

        // ------------------------------------------------------------------ //
        // Actions (wired from UI buttons)
        // ------------------------------------------------------------------ //

        private bool _isBusy;

        public async void OnEquipPressed()
        {
            if (_isBusy || Current == null || !Current.CanUse)
                return;

            if (MarketplaceManager.Instance == null)
                return;

            _isBusy = true;
            try
            {
                await MarketplaceManager.Instance.EquipBoardAsync(
                    Current.Theme.ThemeId
                );
                if (this == null) return;

                RefreshCatalog();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[MarketplacePreview] Equip failed: {ex.Message}");
            }
            finally
            {
                _isBusy = false;
            }
        }

        /// <summary>
        /// Called by Rewarded Ads system (Phase 12)
        /// with a confirmed trial grant.
        /// </summary>
        public void OnAdTrialGranted(
            string themeId,
            System.TimeSpan duration
        )
        {
            MarketplaceManager.Instance?.GrantAdTrial(
                themeId,
                duration
            );

            RefreshCatalog();

            ShowByThemeId(themeId);
        }

        /// <summary>
        /// Called by Purchase system (Phase 13)
        /// after verified purchase.
        /// </summary>
        public async void OnPurchaseCompleted(
            string themeId,
            string purchaseToken
        )
        {
            if (MarketplaceManager.Instance == null)
                return;

            try
            {
                await MarketplaceManager.Instance.Inventory.GrantPurchaseAsync(
                    themeId,
                    purchaseToken
                );
                if (this == null) return;

                RefreshCatalog();
                ShowByThemeId(themeId);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[MarketplacePreview] Purchase grant failed: {ex.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        // Internals
        // ------------------------------------------------------------------ //

        private void RefreshCatalog()
        {
            _catalog = MarketplaceManager.Instance?.GetCatalog()
                ?? new List<CatalogEntry>();

            if (_catalog.Count == 0)
            {
                _currentIndex = 0;
                return;
            }

            _currentIndex = Mathf.Clamp(
                _currentIndex,
                0,
                _catalog.Count - 1
            );

            ShowCurrent();
        }

        private void ShowCurrent()
        {
            if (Current == null)
                return;

            _themeController?.ApplyTheme(Current.Theme);

            EventBus.Publish(
                new MarketplacePreviewChangedEvent(Current)
            );
        }

        private void OnInventoryLoaded(InventoryLoadedEvent _)
        {
            RefreshCatalog();
        }

        // ------------------------------------------------------------------ //
        // Ownership display
        // ------------------------------------------------------------------ //

        private static string OwnershipLabel(OwnershipState state)
        {
            return state switch
            {
                OwnershipState.Owned => "Owned",
                OwnershipState.Equipped => "Equipped",
                OwnershipState.TrialActive => "Trial",

                // Handles Free or other states not explicitly defined
                // in the current OwnershipState enum.
                _ => "Locked"
            };
        }
    }
}
