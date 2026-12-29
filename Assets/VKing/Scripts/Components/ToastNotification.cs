using System.Collections;
using TMPro;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Displays a brief toast notification using unscaled time so it still dismisses while paused.
    /// Call ToastNotification.Show("message") from anywhere.
    /// </summary>
    public class ToastNotification : MonoBehaviour
    {
        public static ToastNotification Instance { get; private set; }

        [SerializeField] private GameObject      _panel;
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private float           _displaySeconds = 2.5f;

        private Coroutine _hideCoroutine;

        public bool IsVisible => _panel != null && _panel.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _panel?.SetActive(false);
        }

        private void OnDisable()
        {
            StopHideCoroutine();
        }

        private void OnDestroy()
        {
            StopHideCoroutine();
            if (Instance == this) Instance = null;
        }

        public static void Show(string message)
        {
            if (Instance == null) { Debug.LogWarning($"[Toast] No ToastNotification in scene. Msg: {message}"); return; }
            Instance.DisplayToast(message);
        }

        public static void Dismiss()
        {
            if (Instance == null) return;
            Instance.DismissInstance();
        }

        public void DisplayToast(string message)
        {
            if (_messageText != null) _messageText.text = message ?? string.Empty;
            if (_panel != null) _panel.SetActive(true);

            StopHideCoroutine();
            if (isActiveAndEnabled)
                _hideCoroutine = StartCoroutine(HideAfterDelay());
        }

        public void DismissInstance()
        {
            StopHideCoroutine();
            if (_panel != null) _panel.SetActive(false);
        }

        private void StopHideCoroutine()
        {
            if (_hideCoroutine != null)
            {
                StopCoroutine(_hideCoroutine);
                _hideCoroutine = null;
            }
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSecondsRealtime(_displaySeconds);
            _hideCoroutine = null;
            if (_panel != null) _panel.SetActive(false);
        }
    }
}
