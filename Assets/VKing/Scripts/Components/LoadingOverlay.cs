using TMPro;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Full-screen loading overlay with unscaled spinner rotation.
    /// Call LoadingOverlay.Show("message") / LoadingOverlay.Hide().
    /// </summary>
    public class LoadingOverlay : MonoBehaviour
    {
        public static LoadingOverlay Instance { get; private set; }

        [SerializeField] private GameObject      _panel;
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private GameObject      _spinner;
        [SerializeField] private float           _spinSpeedDegPerSec = 180f;

        public bool IsVisible => _panel != null ? _panel.activeSelf : gameObject.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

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

        private void Update()
        {
            if (_spinner == null || !IsVisible) return;
            _spinner.transform.Rotate(0f, 0f, -_spinSpeedDegPerSec * Time.unscaledDeltaTime);
        }

        public void ShowInstance(string message = "Loading...")
        {
            if (_messageText != null) _messageText.text = string.IsNullOrEmpty(message) ? "Loading..." : message;
            if (_panel != null) _panel.SetActive(true);
            else gameObject.SetActive(true);
        }

        public void HideInstance()
        {
            if (_panel != null) _panel.SetActive(false);
            else gameObject.SetActive(false);
        }

        public static void Show(string message = "Loading...")
        {
            if (Instance == null) return;
            Instance.ShowInstance(message);
        }

        public static void Hide()
        {
            if (Instance == null) return;
            Instance.HideInstance();
        }
    }
}
