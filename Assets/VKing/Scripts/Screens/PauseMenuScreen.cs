using UnityEngine;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 10 — Pause Menu (shown over gameplay).</summary>
    public class PauseMenuScreen : UIScreen
    {
        public void OnResumePressed()
        {
            Time.timeScale = 1f;
            ScreenNavigator.Instance?.Back();
        }

        public void OnRestartPressed()
        {
            Time.timeScale = 1f;
            SceneController.Instance?.ReloadCurrentScene();
        }

        public void OnGameSettingsPressed() => ScreenNavigator.Instance?.Show(ScreenIds.Settings);
        public void OnReplayPressed()       => ScreenNavigator.Instance?.Show(ScreenIds.Replay);

        public void OnSurrenderPressed()
            => ScreenNavigator.Instance?.ShowModal(ScreenIds.ConfirmModal);

        public void OnExitToHomePressed()
        {
            Time.timeScale = 1f;
            SceneController.Instance?.LoadScene(SceneName.MainMenu);
        }

        protected override void OnScreenShow() => Time.timeScale = 0f;
        protected override void OnScreenHide() => Time.timeScale = 1f;
    }
}
