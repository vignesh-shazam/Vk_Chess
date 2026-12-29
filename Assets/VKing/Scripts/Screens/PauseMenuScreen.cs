using UnityEngine;
using UnityEngine.UI;
using ChessRealms.Core;
using ChessRealms.GameModes.Offline;

namespace VKing.UI.Screens
{
    /// <summary>
    /// Screen 10 — Pause Menu.
    /// Keeps the game paused while viewing sub-screens (Settings / Replay) and confirms
    /// destructive actions (Restart, Surrender, Exit to Home).
    /// </summary>
    public class PauseMenuScreen : UIScreen
    {
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _replayButton;
        [SerializeField] private Button _surrenderButton;
        [SerializeField] private Button _exitHomeButton;

        private OfflineGameController _offlineController;
        private bool _gameIsPaused;

        protected override void OnScreenInitialize()
        {
            _offlineController = FindAnyObjectByType<OfflineGameController>();
        }

        protected override void BindListeners()
        {
            BindBtn(_resumeButton,    OnResumePressed);
            BindBtn(_restartButton,   OnRestartPressed);
            BindBtn(_settingsButton,  OnGameSettingsPressed);
            BindBtn(_replayButton,    OnReplayPressed);
            BindBtn(_surrenderButton, OnSurrenderPressed);
            BindBtn(_exitHomeButton,  OnExitToHomePressed);
        }

        protected override void UnbindListeners()
        {
            UnbindBtn(_resumeButton,    OnResumePressed);
            UnbindBtn(_restartButton,   OnRestartPressed);
            UnbindBtn(_settingsButton,  OnGameSettingsPressed);
            UnbindBtn(_replayButton,    OnReplayPressed);
            UnbindBtn(_surrenderButton, OnSurrenderPressed);
            UnbindBtn(_exitHomeButton,  OnExitToHomePressed);
        }

        protected override void OnScreenOpen()
        {
            _gameIsPaused = true;
            Time.timeScale = 0f;
            if (_offlineController != null) _offlineController.Pause();
            else EventBus.Publish(new GamePausedEvent());
        }

        protected override void OnScreenClose()
        {
            // Keep paused if navigating to another screen via Show (which calls Hide, not Close).
            if (_gameIsPaused)
                ResumeInternal();
        }

        public void OnResumePressed()
        {
            ResumeInternal();
            ScreenNavigator.Instance?.Back();
        }

        public void OnRestartPressed()
        {
            ConfirmOrRun("Restart Match", "Restart the current game? Unsaved progress will be lost.", () =>
            {
                ResumeInternal();
                SceneController.Instance?.ReloadCurrentScene();
            });
        }

        public void OnGameSettingsPressed() => ScreenNavigator.Instance?.Show(ScreenIds.Settings);
        public void OnReplayPressed()       => ScreenNavigator.Instance?.Show(ScreenIds.Replay);

        public void OnSurrenderPressed()
        {
            ConfirmOrRun("Surrender Match", "Are you sure you want to resign this game?", () =>
            {
                ResumeInternal();
                _offlineController?.Resign();
            });
        }

        public void OnExitToHomePressed()
        {
            ConfirmOrRun("Exit to Home", "Leave the current match and return to Home?", () =>
            {
                ResumeInternal();
                if (SceneController.Instance != null)
                    SceneController.Instance.LoadScene(SceneName.MainMenu);
                else
                    ScreenNavigator.Instance?.GoToRoot(ScreenIds.Home);
            });
        }

        private void ResumeInternal()
        {
            if (!_gameIsPaused) return;
            _gameIsPaused = false;
            Time.timeScale = 1f;
            if (_offlineController != null) _offlineController.Resume();
            else EventBus.Publish(new GameResumedEvent());
        }

        private static void ConfirmOrRun(string title, string message, System.Action action)
        {
            if (ScreenNavigator.Instance != null &&
                ScreenNavigator.Instance.ShowConfirmModal(title, message, action))
            {
                return;
            }
            action?.Invoke();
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
