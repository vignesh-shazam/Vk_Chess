using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable error dialog overlay with optional Retry and Dismiss actions.
    /// Safe against missing UI references and clears callbacks on dismiss.
    /// </summary>
    public class ErrorDialog : MonoBehaviour
    {
        public static ErrorDialog Instance { get; private set; }

        [SerializeField] private GameObject      _panel;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private Button          _retryButton;
        [SerializeField] private Button          _dismissButton;

        private Action _onRetry;
        private Action _onDismiss;

        public bool   IsVisible => _panel != null ? _panel.activeSelf : gameObject.activeSelf;
        public string Title     => _titleText != null ? _titleText.text : string.Empty;
        public string Message   => _messageText != null ? _messageText.text : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Bind();
            HidePanel();
        }

        private void OnDestroy()
        {
            if (_retryButton != null) _retryButton.onClick.RemoveListener(HandleRetry);
            if (_dismissButton != null) _dismissButton.onClick.RemoveListener(HandleDismiss);
            _onRetry = null;
            _onDismiss = null;
            if (Instance == this) Instance = null;
        }

        public static void Show(string title, string message, Action onRetry = null, Action onDismiss = null)
        {
            if (Instance == null)
            {
                Debug.LogError($"[ErrorDialog] {title}: {message}");
                ToastNotification.Show(string.IsNullOrEmpty(message) ? title : message);
                return;
            }
            Instance.ShowInstance(title, message, onRetry, onDismiss);
        }

        public static void Dismiss()
        {
            if (Instance != null) Instance.DismissInstance();
        }

        public void ShowInstance(string title, string message, Action onRetry = null, Action onDismiss = null)
        {
            Bind();
            _onRetry = onRetry;
            _onDismiss = onDismiss;

            if (_titleText != null) _titleText.text = string.IsNullOrEmpty(title) ? "Error" : title;
            if (_messageText != null) _messageText.text = message ?? string.Empty;
            if (_retryButton != null) _retryButton.gameObject.SetActive(onRetry != null);
            if (_panel != null) _panel.SetActive(true);
            else gameObject.SetActive(true);
        }

        public void DismissInstance()
        {
            _onRetry = null;
            _onDismiss = null;
            HidePanel();
        }

        private void HidePanel()
        {
            if (_panel != null) _panel.SetActive(false);
            else gameObject.SetActive(false);
        }

        private void Bind()
        {
            if (_retryButton != null)
            {
                _retryButton.onClick.RemoveListener(HandleRetry);
                _retryButton.onClick.AddListener(HandleRetry);
            }
            if (_dismissButton != null)
            {
                _dismissButton.onClick.RemoveListener(HandleDismiss);
                _dismissButton.onClick.AddListener(HandleDismiss);
            }
        }

        private void HandleRetry()
        {
            var cb = _onRetry;
            DismissInstance();
            cb?.Invoke();
        }

        private void HandleDismiss()
        {
            var cb = _onDismiss;
            DismissInstance();
            cb?.Invoke();
        }
    }
}
