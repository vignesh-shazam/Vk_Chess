using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>
    /// Screen 09 — Game Result (Win / Lose / Draw / Stalemate / Resigned / Timeout).
    /// Stores pending match results statically so inactive screens never miss GameEndedEvent.
    /// Does not grant or display fabricated coin rewards.
    /// </summary>
    public class GameResultScreen : UIScreen
    {
        [Header("Result Display")]
        [SerializeField] private TextMeshProUGUI _resultHeading;
        [SerializeField] private TextMeshProUGUI _resultSubtitle;
        [SerializeField] private TextMeshProUGUI _coinsEarnedText;
        [SerializeField] private TextMeshProUGUI _movesText;
        [SerializeField] private TextMeshProUGUI _accuracyText;
        [SerializeField] private TextMeshProUGUI _timeText;

        [Header("Buttons")]
        [SerializeField] private Button _rematchButton;
        [SerializeField] private Button _replayButton;
        [SerializeField] private Button _homeButton;
        [SerializeField] private Button _watchAdButton;

        [Header("Ad Bonus")]
        [SerializeField] private GameObject _adBonusPanel;

        private static bool       _hasPending;
        private static GameResult _pendingResult;
        private static ChessColor _pendingLocalColor = ChessColor.White;
        private static int        _pendingMoves;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _hasPending = false;
            _pendingResult = GameResult.None;
            _pendingLocalColor = ChessColor.White;
            _pendingMoves = 0;
        }

        public static void SetPendingResult(GameResult result, ChessColor localColor, int moveCount = 0)
        {
            _hasPending = true;
            _pendingResult = result;
            _pendingLocalColor = localColor;
            _pendingMoves = moveCount;
        }

        protected override void OnScreenInitialize()
        {
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
        }

        protected override void OnScreenDispose()
        {
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
        }

        protected override void BindListeners()
        {
            BindBtn(_rematchButton, OnRematchPressed);
            BindBtn(_replayButton,  OnReplayPressed);
            BindBtn(_homeButton,    OnHomePressed);
            BindBtn(_watchAdButton, OnWatchAdPressed);
        }

        protected override void UnbindListeners()
        {
            UnbindBtn(_rematchButton, OnRematchPressed);
            UnbindBtn(_replayButton,  OnReplayPressed);
            UnbindBtn(_homeButton,    OnHomePressed);
            UnbindBtn(_watchAdButton, OnWatchAdPressed);
        }

        protected override void OnScreenShow()
        {
            if (_hasPending)
                Populate(_pendingResult, _pendingLocalColor, _pendingMoves);
        }

        // ── Button handlers ──────────────────────────────────────────────────

        public void OnRematchPressed() => ScreenNavigator.Instance?.Show(ScreenIds.PlayModes);
        public void OnReplayPressed()  => ScreenNavigator.Instance?.Show(ScreenIds.Replay);
        public void OnHomePressed()    => ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);

        public void OnWatchAdPressed()
        {
            ToastNotification.Show("Rewarded ads are unavailable until Stage 5 integration.");
        }

        // ── Event handlers ───────────────────────────────────────────────────

        private void OnGameEnded(GameEndedEvent evt)
        {
            SetPendingResult(evt.Result, _pendingLocalColor, _pendingMoves);
            if (IsVisible) Populate(_pendingResult, _pendingLocalColor, _pendingMoves);
        }

        public void Populate(GameResult result, ChessColor localColor, int moves)
        {
            bool localWon =
                (result == GameResult.WhiteWins && localColor == ChessColor.White) ||
                (result == GameResult.BlackWins && localColor == ChessColor.Black);
            bool localLost =
                (result == GameResult.WhiteWins && localColor == ChessColor.Black) ||
                (result == GameResult.BlackWins && localColor == ChessColor.White);

            if (_resultHeading != null)
            {
                _resultHeading.text = result switch
                {
                    GameResult.Draw      => "Draw",
                    GameResult.Stalemate => "Stalemate",
                    GameResult.Resigned  => "Match Resigned",
                    GameResult.Timeout   => "Time Out",
                    GameResult.Abandoned => "Match Abandoned",
                    _ when localWon      => "Victory",
                    _ when localLost     => "Defeat",
                    _                    => "Game Over"
                };
            }

            if (_resultSubtitle != null)
                _resultSubtitle.text = result == GameResult.None ? string.Empty : result.ToString();
            if (_movesText != null)
                _movesText.text = moves > 0 ? $"{moves} moves" : "-";
            if (_coinsEarnedText != null)
                _coinsEarnedText.text = "Server rewards pending";
            if (_adBonusPanel != null)
                _adBonusPanel.SetActive(false);
        }

        private static void BindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b == null) return;
            b.onClick.RemoveListener(a);
            b.onClick.AddListener(a);
        }

        private static void UnbindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b != null) b.onClick.RemoveListener(a);
        }
    }
}
