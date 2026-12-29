using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 19 — Piece Theme selection (deferred to Stage 5 marketplace sync).</summary>
    public class PieceThemeScreen : UIScreen
    {
        public void OnSelectPieceTheme(string themeId)
            => ToastNotification.Show($"Piece theme '{themeId}' requires Stage 5 marketplace sync.");

        public void OnWatchAdForTrial(string themeId)
            => ToastNotification.Show("Ad trials require Stage 5 AdMob integration.");
    }
}
