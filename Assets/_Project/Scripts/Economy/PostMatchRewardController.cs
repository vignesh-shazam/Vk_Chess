using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Ads;
using ChessRealms.Core;
using ChessRealms.Data.Ads;
using ChessRealms.Economy;

namespace ChessRealms.Economy
{
    /// <summary>
    /// Post-match optional ad reward for VigMate.
    ///
    /// After a match ends, the player sees their result and may choose to
    /// watch a rewarded ad for a bonus coin reward.
    ///
    /// Rules:
    ///   - Triggered by GameEndedEvent only.
    ///   - NEVER shown mid-game or automatically.
    ///   - The ad button is opt-in; a "No thanks" path is always present.
    ///   - Respects the PostMatchAdMaxPerDay limit from AdConfig.
    ///   - Grants free base coins regardless of ad (never zero reward on match end).
    /// </summary>
    public class PostMatchRewardController : UnityEngine.MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies (assign in Inspector or via code)
        // ------------------------------------------------------------------ //
        private RewardedAdService  _ads;
        private CoinWallet         _wallet;

        // ------------------------------------------------------------------ //
        //  Config
        // ------------------------------------------------------------------ //
        [UnityEngine.SerializeField] private int _baseCoinReward  = 10;
        [UnityEngine.SerializeField] private int _adBonusCoinReward = 40;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool IsWaitingForPlayerChoice { get; private set; }
        public ChessRealms.Chess.GameResult LastResult { get; private set; }

        public event System.Action<PostMatchRewardState> OnStateChanged;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()  => EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
        private void OnDisable() => EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(RewardedAdService ads, CoinWallet wallet)
        {
            _ads    = ads;
            _wallet = wallet;
        }

        // ------------------------------------------------------------------ //
        //  Game ended -> grant base reward + offer ad bonus
        // ------------------------------------------------------------------ //

        private void OnGameEnded(GameEndedEvent evt)
        {
            LastResult = evt.Result;

            // Grant free base coins for completing the match
            if (_wallet != null)
                _wallet.Earn(_baseCoinReward, "match_complete");

            // Check if ad bonus is available
            if (_ads == null) return;
            var (canWatch, reason) = _ads.CanWatchAd(RewardType.VirtualCoins);

            IsWaitingForPlayerChoice = canWatch;
            var state = new PostMatchRewardState
            {
                BaseCoinsEarned  = _baseCoinReward,
                BonusCoinsIfAd   = _adBonusCoinReward,
                AdAvailable      = canWatch,
                AdUnavailableReason = reason,
                GameResult       = evt.Result
            };

            OnStateChanged?.Invoke(state);
            EventBus.Publish(new PostMatchRewardReadyEvent(state));
        }

        // ------------------------------------------------------------------ //
        //  Player actions (called from UI)
        // ------------------------------------------------------------------ //

        /// <summary>Player chose to watch the ad for bonus coins.</summary>
        public async Task WatchAdForBonusAsync()
        {
            if (!IsWaitingForPlayerChoice || _ads == null) return;
            IsWaitingForPlayerChoice = false;

            var result = await _ads.ShowRewardedAdAsync(RewardType.VirtualCoins);
            if (result.Success)
            {
                _wallet?.Earn(_adBonusCoinReward, "post_match_ad_bonus");
                EventBus.Publish(new PostMatchAdBonusGrantedEvent(_adBonusCoinReward));
            }
        }

        /// <summary>Player declined the ad. No penalty.</summary>
        public void DeclineAdBonus()
        {
            IsWaitingForPlayerChoice = false;
            EventBus.Publish(new PostMatchAdDeclinedEvent());
        }
    }

    /// <summary>Snapshot of post-match reward state passed to UI.</summary>
    public sealed class PostMatchRewardState
    {
        public int    BaseCoinsEarned;
        public int    BonusCoinsIfAd;
        public bool   AdAvailable;
        public string AdUnavailableReason;
        public ChessRealms.Chess.GameResult GameResult;
    }
}
