using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 18 — Board Theme Shop (Boards, Pieces, Themes tabs; honest Stage 5 notice).</summary>
    public class BoardShopScreen : UIScreen
    {
        public enum Tab { Boards, Pieces, Themes }

        [SerializeField] private Tab             _activeTab = Tab.Boards;
        [SerializeField] private TextMeshProUGUI _balanceText;

        public Tab ActiveTab => _activeTab;

        protected override void OnScreenShow()
        {
            int balance = PlayerPrefs.GetInt("coin_wallet_balance", 0);
            if (_balanceText != null) _balanceText.text = $"{balance:N0}";
        }

        public void OnBoardsTabPressed() { _activeTab = Tab.Boards; }
        public void OnPiecesTabPressed() { _activeTab = Tab.Pieces; }
        public void OnThemesTabPressed() { _activeTab = Tab.Themes; }

        public void OnSelectTheme(string themeId)
            => ToastNotification.Show($"Theme selection for '{themeId}' requires Stage 5 marketplace sync.");

        public void OnWatchAdForTrial(string themeId)
            => ToastNotification.Show("Ad trials require Stage 5 AdMob integration.");
    }
}
