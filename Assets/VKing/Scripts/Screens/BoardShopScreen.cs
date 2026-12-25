using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 18 — Board Theme Shop.</summary>
    public class BoardShopScreen : UIScreen
    {
        public enum Tab { Boards, Pieces }

        [SerializeField] private Tab  _activeTab = Tab.Boards;
        [SerializeField] private TextMeshProUGUI _balanceText;

        protected override void OnScreenShow()
        {
            int balance = UnityEngine.PlayerPrefs.GetInt("coin_wallet_balance", 0);
            if (_balanceText != null) _balanceText.text = $"🪙 {balance:N0}";
        }

        public void OnBoardsTabPressed() { _activeTab = Tab.Boards; }
        public void OnPiecesTabPressed() { _activeTab = Tab.Pieces; }

        public void OnSelectTheme(string themeId)
        {
            // Real: InventoryService.EquipAsync(themeId)
            ToastNotification.Show($"Equipping {themeId}...");
        }

        public void OnWatchAdForTrial(string themeId)
        {
            // Real: RewardedAdService.ShowRewardedAdAsync(RewardType.BoardTrial, themeId)
            ToastNotification.Show($"Watch ad to try {themeId} for 1 hour...");
        }
    }
}
