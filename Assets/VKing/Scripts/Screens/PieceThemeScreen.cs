using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 19 — Piece Theme selection.</summary>
    public class PieceThemeScreen : UIScreen
    {
        public void OnSelectPieceTheme(string themeId)
        {
            ToastNotification.Show($"Piece theme '{themeId}' selected.");
        }

        public void OnWatchAdForTrial(string themeId)
        {
            ToastNotification.Show($"Watch ad to try '{themeId}'...");
        }
    }
}
