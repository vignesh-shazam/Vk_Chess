using TMPro;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Full-screen loading overlay. Call LoadingOverlay.Show("message") / Hide().
    /// </summary>
    public class LoadingOverlay : MonoBehaviour
    {
        public static LoadingOverlay Instance { get; private set; }

        [SerializeField] private GameObject         _panel;
        [SerializeField] private TextMeshProUGUI    _messageText;
        [SerializeField] private GameObject         _spinner;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _panel?.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Show(string message = "Loading...")
        {
            if (Instance == null) return;
            if (Instance._messageText != null) Instance._messageText.text = message;
            Instance._panel?.SetActive(true);
        }

        public static void Hide()
        {
            if (Instance == null) return;
            Instance._panel?.SetActive(false);
        }
    }
}
