using UnityEngine;
using ChessRealms.Ads;
using ChessRealms.Core;
using ChessRealms.Data.Ads;
using ChessRealms.Economy;

namespace ChessRealms.Analytics
{
    /// <summary>
    /// Ad analytics tracker for VigMate.
    ///
    /// Tracks all 15 events required by the monetization brief via EventBus.
    /// Uses Firebase Analytics when FIREBASE_ENABLED is set.
    /// Without Firebase, logs to Unity Console (useful for QA).
    ///
    /// SETUP: Install Firebase Unity SDK, add FIREBASE_ENABLED to Scripting Define Symbols.
    /// </summary>
    public class AdAnalytics : MonoBehaviour
    {
        private void OnEnable()
        {
            EventBus.Subscribe<AdStartedEvent>(OnAdStarted);
            EventBus.Subscribe<AdRewardGrantedEvent>(OnAdRewardGranted);
            EventBus.Subscribe<AdSkippedOrFailedEvent>(OnAdSkippedOrFailed);
            EventBus.Subscribe<CoinsEarnedEvent>(OnCoinsEarned);
            EventBus.Subscribe<CoinsSpentEvent>(OnCoinsSpent);
            EventBus.Subscribe<DailyRewardClaimedEvent>(OnDailyRewardClaimed);
            EventBus.Subscribe<PostMatchRewardReadyEvent>(OnPostMatchRewardReady);
            EventBus.Subscribe<PostMatchAdBonusGrantedEvent>(OnPostMatchBonusGranted);
            EventBus.Subscribe<BoardEquippedEvent>(OnBoardEquipped);
            EventBus.Subscribe<ItemTrialGrantedEvent>(OnBoardTrialGranted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<AdStartedEvent>(OnAdStarted);
            EventBus.Unsubscribe<AdRewardGrantedEvent>(OnAdRewardGranted);
            EventBus.Unsubscribe<AdSkippedOrFailedEvent>(OnAdSkippedOrFailed);
            EventBus.Unsubscribe<CoinsEarnedEvent>(OnCoinsEarned);
            EventBus.Unsubscribe<CoinsSpentEvent>(OnCoinsSpent);
            EventBus.Unsubscribe<DailyRewardClaimedEvent>(OnDailyRewardClaimed);
            EventBus.Unsubscribe<PostMatchRewardReadyEvent>(OnPostMatchRewardReady);
            EventBus.Unsubscribe<PostMatchAdBonusGrantedEvent>(OnPostMatchBonusGranted);
            EventBus.Unsubscribe<BoardEquippedEvent>(OnBoardEquipped);
            EventBus.Unsubscribe<ItemTrialGrantedEvent>(OnBoardTrialGranted);
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnAdStarted(AdStartedEvent e)              => Track("rewarded_ad_started",         "type", e.RewardType.ToString());
        private void OnAdRewardGranted(AdRewardGrantedEvent e)  => Track("rewarded_ad_completed",        "type", e.Reward.Type.ToString(), "amount", e.Reward.Amount.ToString());
        private void OnAdSkippedOrFailed(AdSkippedOrFailedEvent e) => Track("rewarded_ad_failed",        "type", e.RewardType.ToString(), "result", e.Result.ToString());
        private void OnCoinsEarned(CoinsEarnedEvent e)          => Track("coins_earned",                 "amount", e.Amount.ToString(), "reason", e.Reason);
        private void OnCoinsSpent(CoinsSpentEvent e)            => Track("coins_spent",                  "amount", e.Amount.ToString(), "reason", e.Reason);
        private void OnDailyRewardClaimed(DailyRewardClaimedEvent e) => Track("daily_reward_claimed",    "is_ad_bonus", e.Result.IsAdBonus.ToString(), "streak", e.Result.Streak.ToString());
        private void OnPostMatchRewardReady(PostMatchRewardReadyEvent e) => Track("post_match_reward_shown", "ad_available", e.State.AdAvailable.ToString());
        private void OnPostMatchBonusGranted(PostMatchAdBonusGrantedEvent e) => Track("post_match_ad_bonus", "coins", e.CoinsGranted.ToString());
        private void OnBoardEquipped(BoardEquippedEvent e)      => Track("board_equipped",               "theme", e.ThemeId);
        private void OnBoardTrialGranted(ItemTrialGrantedEvent e) => Track("board_trial_unlocked",       "theme", e.ItemId);

        // ------------------------------------------------------------------ //
        //  Tracking
        // ------------------------------------------------------------------ //

        private static void Track(string eventName, params string[] keyValues)
        {
#if FIREBASE_ENABLED
            var parameters = new Firebase.Analytics.Parameter[keyValues.Length / 2];
            for (int i = 0; i < keyValues.Length - 1; i += 2)
                parameters[i / 2] = new Firebase.Analytics.Parameter(keyValues[i], keyValues[i + 1]);
            Firebase.Analytics.FirebaseAnalytics.LogEvent(eventName, parameters);
#else
            var sb = new System.Text.StringBuilder();
            sb.Append($"[Analytics] {eventName}");
            for (int i = 0; i < keyValues.Length - 1; i += 2)
                sb.Append($"  {keyValues[i]}={keyValues[i + 1]}");
            Debug.Log(sb.ToString());
#endif
        }
    }
}
