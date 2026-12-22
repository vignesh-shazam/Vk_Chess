using UnityEngine;
using ChessRealms.Ads;
using ChessRealms.Core;
using ChessRealms.Data.Ads;
using ChessRealms.Economy;

namespace ChessRealms.UI.Screens.Rewards
{
    /// <summary>
    /// Reward Center screen controller.
    /// Shows the player their daily reward, ad options, board trial, and coin balance.
    ///
    /// Wire up in the RewardCenter scene or panel.
    /// Subscribe to AdManager events to refresh the display.
    /// </summary>
    public class RewardCenterController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  UI references (assign in Inspector)
        // ------------------------------------------------------------------ //
        [Header("Coin Balance")]
        [SerializeField] private TMPro.TMP_Text _coinBalanceLabel;

        [Header("Daily Reward")]
        [SerializeField] private UnityEngine.UI.Button  _claimFreeBtn;
        [SerializeField] private UnityEngine.UI.Button  _claimAdBonusBtn;
        [SerializeField] private TMPro.TMP_Text          _dailyStatusLabel;
        [SerializeField] private TMPro.TMP_Text          _streakLabel;

        [Header("Ad Coins")]
        [SerializeField] private UnityEngine.UI.Button  _watchAdCoinsBtn;
        [SerializeField] private TMPro.TMP_Text          _adCoinStatusLabel;

        [Header("Status Panel")]
        [SerializeField] private GameObject _loadingPanel;
        [SerializeField] private GameObject _successPanel;
        [SerializeField] private TMPro.TMP_Text _successMessage;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<CoinsEarnedEvent>(OnCoinsChanged);
            EventBus.Subscribe<CoinsSpentEvent>(OnCoinsChanged);
            EventBus.Subscribe<DailyRewardClaimedEvent>(OnDailyRewardClaimed);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CoinsEarnedEvent>(OnCoinsChanged);
            EventBus.Unsubscribe<CoinsSpentEvent>(OnCoinsChanged);
            EventBus.Unsubscribe<DailyRewardClaimedEvent>(OnDailyRewardClaimed);
        }

        // ------------------------------------------------------------------ //
        //  UI actions
        // ------------------------------------------------------------------ //

        public void OnClaimFreePressed()
        {
            if (AdManager.Instance?.Daily == null) return;
            var result = AdManager.Instance.Daily.ClaimFreeReward();
            ShowResult(result.Success
                ? $"+{result.CoinsEarned} coins! Streak: {result.Streak} days"
                : result.Reason);
            Refresh();
        }

        public async void OnClaimAdBonusPressed()
        {
            if (AdManager.Instance?.Daily == null) return;
            ShowLoading(true);
            var adResult = await AdManager.Instance.ShowDailyBonusAdAsync();
            ShowLoading(false);
            if (adResult.Success)
            {
                var claimResult = AdManager.Instance.Daily.ClaimAdBonus();
                ShowResult(claimResult.Success
                    ? $"Bonus! +{claimResult.CoinsEarned} coins!"
                    : claimResult.Reason);
            }
            else
            {
                ShowResult(adResult.Reason ?? "Ad not available. Try again later.");
            }
            Refresh();
        }

        public async void OnWatchAdForCoinsPressed()
        {
            if (AdManager.Instance?.Ads == null) return;
            var (can, reason) = AdManager.Instance.CanShowAd(RewardType.VirtualCoins);
            if (!can) { ShowResult(reason); return; }

            ShowLoading(true);
            var result = await AdManager.Instance.ShowCoinsAdAsync();
            ShowLoading(false);
            ShowResult(result.Success ? $"+{result.Reward?.Amount ?? 50} coins!" : result.Reason);
            Refresh();
        }

        // ------------------------------------------------------------------ //
        //  Refresh display
        // ------------------------------------------------------------------ //

        private void Refresh()
        {
            var wallet = AdManager.Instance?.Wallet;
            var daily  = AdManager.Instance?.Daily;
            var ads    = AdManager.Instance?.Ads;

            if (_coinBalanceLabel  != null)
                _coinBalanceLabel.text = $"{wallet?.Balance ?? 0}";

            if (daily != null)
            {
                bool canFree  = daily.CanClaimFreeToday();
                bool canBonus = daily.CanClaimBonusToday();
                double secs   = daily.SecondsUntilReset();

                if (_claimFreeBtn   != null) _claimFreeBtn.interactable  = canFree;
                if (_claimAdBonusBtn!= null) _claimAdBonusBtn.interactable = canBonus;

                if (_dailyStatusLabel != null)
                    _dailyStatusLabel.text = canFree
                        ? "Free daily reward available!"
                        : $"Next reward in {FormatTime(secs)}";

                if (_streakLabel != null)
                    _streakLabel.text = $"Streak: {daily.CurrentStreak} days";
            }

            if (ads != null && _watchAdCoinsBtn != null)
            {
                var (canWatch, reason) = ads.CanWatchAd(RewardType.VirtualCoins);
                _watchAdCoinsBtn.interactable = canWatch;
                if (_adCoinStatusLabel != null)
                    _adCoinStatusLabel.text = canWatch ? "Watch ad for 50 coins" : reason;
            }
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private void ShowLoading(bool show)
        {
            if (_loadingPanel != null) _loadingPanel.SetActive(show);
        }

        private void ShowResult(string message)
        {
            if (_successPanel  != null) _successPanel.SetActive(true);
            if (_successMessage != null) _successMessage.text = message;
            Invoke(nameof(HideResult), 2.5f);
        }

        private void HideResult()
        {
            if (_successPanel != null) _successPanel.SetActive(false);
        }

        private static string FormatTime(double secs)
        {
            int h = (int)secs / 3600;
            int m = ((int)secs % 3600) / 60;
            return h > 0 ? $"{h}h {m}m" : $"{m}m";
        }

        private void OnCoinsChanged(CoinsEarnedEvent _) => Refresh();
        private void OnCoinsChanged(CoinsSpentEvent _)  => Refresh();
        private void OnDailyRewardClaimed(DailyRewardClaimedEvent _) => Refresh();
    }
}
