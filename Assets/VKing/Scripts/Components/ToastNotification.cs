using System.Collections;
using TMPro;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Displays a brief toast notification at the bottom of the screen.
    /// Call ToastNotification.Show("message") from anywhere.
    /// </summary>
    public class ToastNotification : MonoBehaviour
    {
        public static ToastNotification Instance { get; private set; }

        [SerializeField] private GameObject         _panel;
        [SerializeField] private TextMeshProUGUI    _messageText;
        [SerializeField] private float              _displaySeconds = 2.5f;

        private Coroutine _hideCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _panel?.SetActive(false);
        }

        /// <summary>Show a toast message. Replaces any currently visible toast.</summary>
        public static void Show(string message)
        {
            if (Instance == null) { Debug.LogWarning("[Toast] No ToastNotification in scene."); return; }
            Instance.DisplayToast(message);
        }

        private void DisplayToast(string message)
        {
            if (_messageText != null) _messageText.text = message;
            _panel?.SetActive(true);

            if (_hideCoroutine != null) StopCoroutine(_hideCoroutine);
            _hideCoroutine = StartCoroutine(HideAfterDelay());
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(_displaySeconds);
            _panel?.SetActive(false);
        }
    }
}
