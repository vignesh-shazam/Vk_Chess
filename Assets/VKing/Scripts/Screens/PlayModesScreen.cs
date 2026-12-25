using UnityEngine;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 06 — Play Chess modes (Quick Match, Create Room, Join Room, Scheduled).</summary>
    public class PlayModesScreen : UIScreen
    {
        public void OnQuickMatchPressed()
        {
            // Online quick match → goes to Matchmaking
            ScreenNavigator.Instance?.Show(ScreenIds.Matchmaking);
        }

        public void OnOfflineVsAIPressed()
        {
            // Choose difficulty first
            ScreenNavigator.Instance?.Show(ScreenIds.Difficulty);
        }

        public void OnCreateRoomPressed()
        {
            // Create private room (placeholder — real implementation in networking system)
            ToastNotification.Show("Creating private room...");
            ScreenNavigator.Instance?.Show(ScreenIds.Matchmaking);
        }

        public void OnJoinRoomPressed()
        {
            // Enter room code (placeholder)
            ToastNotification.Show("Enter room code to join.");
        }

        public void OnScheduledPlayPressed()
        {
            ScreenNavigator.Instance?.Show(ScreenIds.ScheduledPlay);
        }
    }
}
