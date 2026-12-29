using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 06 — Play Chess modes (Offline wired; online room actions deferred to Stage 5).</summary>
    public class PlayModesScreen : UIScreen
    {
        public void OnQuickMatchPressed() => ScreenNavigator.Instance?.Show(ScreenIds.Matchmaking);
        public void OnOfflineVsAIPressed() => ScreenNavigator.Instance?.Show(ScreenIds.Difficulty);

        public void OnCreateRoomPressed()
            => ToastNotification.Show("Private rooms require backend integration (Stage 5).");

        public void OnJoinRoomPressed()
            => ToastNotification.Show("Joining private rooms requires backend integration (Stage 5).");

        public void OnScheduledPlayPressed() => ScreenNavigator.Instance?.Show(ScreenIds.ScheduledPlay);
    }
}
