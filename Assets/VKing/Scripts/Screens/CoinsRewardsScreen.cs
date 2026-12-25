using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 17 — Coins and Rewards overview.</summary>
    public class CoinsRewardsScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _totalCoinsText;
        [SerializeField] private TextMeshProUGUI _todayEarnedText;

        protected override void OnScreenShow() => RefreshBalance();

        private void RefreshBalance()
        {
            int balance = UnityEngine.PlayerPrefs.GetInt("coin_wallet_balance", 0);
            if (_totalCoinsText  != null) _totalCoinsText.text  = $"🪙 {balance:N0}";
            if (_todayEarnedText != null) _todayEarnedText.text = "Today: +0";
        }

        public void OnWatchAdPressed()     => ToastNotification.Show("Loading rewarded ad...");
        public void OnDailyRewardPressed() => ScreenNavigator.Instance?.Show(ScreenIds.DailyRewards);
        public void OnInviteFriendPressed()=> ToastNotification.Show("Share invite link — coming soon.");
    }
}
