using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 17 — Coins and Rewards overview (no emojis; honest Stage 5 messages).</summary>
    public class CoinsRewardsScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _totalCoinsText;
        [SerializeField] private TextMeshProUGUI _todayEarnedText;

        protected override void OnScreenShow() => RefreshBalance();

        private void RefreshBalance()
        {
            int balance = PlayerPrefs.GetInt("coin_wallet_balance", 0);
            if (_totalCoinsText  != null) _totalCoinsText.text  = $"{balance:N0}";
            if (_todayEarnedText != null) _todayEarnedText.text = "Today: +0";
        }

        public void OnWatchAdPressed()      => ToastNotification.Show("Rewarded ads require Stage 5 integration.");
        public void OnDailyRewardPressed()  => ScreenNavigator.Instance?.Show(ScreenIds.DailyRewards);
        public void OnInviteFriendPressed() => ToastNotification.Show("Invite rewards require Stage 5 integration.");
    }
}
