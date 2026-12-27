using TMPro;
using UnityEngine;
using ChessRealms.Core;

namespace VKing.UI.Screens
{
    /// <summary>Screen 08 — Matchmaking / Finding Opponent.</summary>
    public class MatchmakingScreen : UIScreen
    {
        [SerializeField] private TextMeshProUGUI _statusText;
        [SerializeField] private GameObject      _spinner;

        private float _searchTime;
        private int   _lastDisplayedSecond = -1;

        protected override void OnScreenShow()
        {
            _searchTime = 0f;
            _lastDisplayedSecond = 0;
            SetStatus("Finding opponent...");
            if (_spinner != null) _spinner.SetActive(true);
            // Real implementation: EventBus.Publish(new MatchmakingQueuedEvent(...))
        }

        protected override void OnScreenHide()
        {
            if (_spinner != null) _spinner.SetActive(false);
        }

        private void Update()
        {
            if (!IsVisible) return;
            _searchTime += Time.deltaTime;
            int sec = Mathf.FloorToInt(_searchTime);
            if (sec != _lastDisplayedSecond)
            {
                _lastDisplayedSecond = sec;
                SetStatus($"Finding opponent... {sec}s");
            }
        }

        public void OnCancelPressed()
        {
            // Real implementation: cancel matchmaking
            SetStatus("Cancelled.");
            ScreenNavigator.Instance?.Back();
        }

        private void SetStatus(string msg)
        {
            if (_statusText != null) _statusText.text = msg;
        }
    }
}
