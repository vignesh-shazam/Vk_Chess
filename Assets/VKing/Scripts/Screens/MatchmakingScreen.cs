using TMPro;
using UnityEngine;

namespace VKing.UI.Screens
{
    /// <summary>Screen 08 — Matchmaking / Finding Opponent (honest unavailable state until Stage 5).</summary>
    public class MatchmakingScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _statusText;
        [SerializeField] private GameObject      _spinner;

        protected override void OnScreenShow()
        {
            if (_spinner != null) _spinner.SetActive(false);
            SetStatus("Online matchmaking is not connected yet (Stage 5).");
        }

        protected override void OnScreenHide()
        {
            if (_spinner != null) _spinner.SetActive(false);
        }

        public void OnCancelPressed()
        {
            SetStatus("Cancelled.");
            NavigateBack();
        }

        private void SetStatus(string msg)
        {
            if (_statusText != null) _statusText.text = msg;
        }
    }
}
