using TMPro;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 09 — Game Result (Win / Lose / Draw).</summary>
    public class GameResultScreen : UIScreen
    {
        [Header("Result Display")]
        [SerializeField] private TextMeshProUGUI _resultHeading;
        [SerializeField] private TextMeshProUGUI _resultSubtitle;
        [SerializeField] private TextMeshProUGUI _coinsEarnedText;
        [SerializeField] private TextMeshProUGUI _movesText;
        [SerializeField] private TextMeshProUGUI _accuracyText;
        [SerializeField] private TextMeshProUGUI _timeText;

        [Header("Ad Bonus")]
        [SerializeField] private GameObject _adBonusPanel;

        private GameResult _result;

        protected override void OnEnable()
        {
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
        }

        protected override void OnDisable()
        {
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
        }

        // ── Button handlers ──────────────────────────────────────────────────

        public void OnRematchPressed()   => ScreenNavigator.Instance?.Show(ScreenIds.PlayModes);
        public void OnReplayPressed()    => ScreenNavigator.Instance?.Show(ScreenIds.Replay);
        public void OnHomePressed()      => ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
        public void OnWatchAdPressed()
        {
            // Trigger ad via AdManager — placeholder
            ToastNotification.Show("Loading ad...");
        }

        // ── Event handlers ───────────────────────────────────────────────────

        private void OnGameEnded(GameEndedEvent evt)
        {
            _result = evt.Result;
            Populate(evt.Result);
        }

        private void Populate(GameResult result)
        {
            if (_resultHeading != null)
                _resultHeading.text = result switch {
                    GameResult.WhiteWins => "You Won! 🏆",
                    GameResult.BlackWins => "Defeat",
                    GameResult.Draw      => "Draw",
                    GameResult.Stalemate => "Stalemate",
                    _                   => "Game Over"
                };

            if (_coinsEarnedText != null) _coinsEarnedText.text = "🪙 +10 Coins Earned";
            if (_adBonusPanel    != null) _adBonusPanel.SetActive(true);
        }
    }
}
