using System;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Base class for every screen panel in VKing.
    ///
    /// Lifecycle order:
    ///   Initialize (once) -> Open -> Show -> Hide -> Close -> Dispose (on destroy)
    ///
    /// Attach to the root GameObject of each screen panel and assign a unique ScreenId.
    /// </summary>
    public class UIScreen : MonoBehaviour
    {
        [Header("Screen Identity")]
        [Tooltip("Unique string identifier used by ScreenNavigator")]
        [SerializeField] private string _screenId;

        [Header("Navigation")]
        [Tooltip("Screen to navigate back to. Leave empty to use navigator history.")]
        [SerializeField] private string _backTargetOverride;

        private Button _autoHeaderBackButton;
        private bool   _listenersBound;

        public string ScreenId           => _screenId;
        public string BackTargetOverride => _backTargetOverride;
        public bool   IsInitialized      { get; private set; }
        public bool   IsOpen             { get; private set; }
        public bool   IsVisible          { get; private set; }
        public bool   IsDisposed         { get; private set; }

        public event Action OnShown;
        public event Action OnHidden;
        public event Action OnOpened;
        public event Action OnClosed;

        // ── Unity Lifecycle ──────────────────────────────────────────────────

        protected virtual void Awake()
        {
            Initialize();
            if (ScreenNavigator.Instance != null)
                ScreenNavigator.Instance.Register(this);
        }

        protected virtual void OnEnable()  { }
        protected virtual void OnDisable() { }

        protected virtual void OnDestroy()
        {
            Dispose();
        }

        // ── Lifecycle API ────────────────────────────────────────────────────

        /// <summary>Idempotent one-time initialization (safe to call before Show).</summary>
        public void Initialize()
        {
            if (IsInitialized || IsDisposed) return;
            IsInitialized = true;
            BindHeaderBackButtonIfPresent();
            BindListeners();
            _listenersBound = true;
            OnScreenInitialize();
        }

        /// <summary>Marks the screen open and displays it.</summary>
        public void Open()
        {
            if (IsDisposed) return;
            Initialize();
            bool wasOpen = IsOpen;
            IsOpen = true;
            if (!wasOpen)
            {
                OnScreenOpen();
                OnOpened?.Invoke();
            }
            Show();
        }

        public void Show()
        {
            if (IsDisposed) return;
            Initialize();
            if (!IsOpen)
            {
                IsOpen = true;
                OnScreenOpen();
                OnOpened?.Invoke();
            }
            gameObject.SetActive(true);
            IsVisible = true;
            OnScreenShow();
            OnShown?.Invoke();
        }

        public void Hide()
        {
            if (IsDisposed) return;
            if (!IsVisible && !gameObject.activeSelf) return;
            OnScreenHide();
            gameObject.SetActive(false);
            IsVisible = false;
            OnHidden?.Invoke();
        }

        /// <summary>Hides the screen and marks it closed so reopening starts cleanly.</summary>
        public void Close()
        {
            if (IsDisposed) return;
            if (IsVisible || gameObject.activeSelf)
                Hide();
            if (IsOpen)
            {
                IsOpen = false;
                OnScreenClose();
                OnClosed?.Invoke();
            }
        }

        /// <summary>Hide without calling OnScreenHide (used during initialization).</summary>
        public void ForceHide()
        {
            gameObject.SetActive(false);
            IsVisible = false;
            IsOpen = false;
        }

        /// <summary>Releases listeners, subscriptions, and temporary state.</summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            StopAllCoroutines();
            UnbindHeaderBackButton();
            if (_listenersBound)
            {
                UnbindListeners();
                _listenersBound = false;
            }
            OnScreenDispose();
            IsVisible = false;
            IsOpen = false;
            OnShown = null;
            OnHidden = null;
            OnOpened = null;
            OnClosed = null;
        }

        // ── Back button ──────────────────────────────────────────────────────

        public virtual void NavigateBack()
        {
            if (!string.IsNullOrEmpty(_backTargetOverride))
                ScreenNavigator.Instance?.Show(_backTargetOverride, pushHistory: false);
            else
                ScreenNavigator.Instance?.Back();
        }

        // ── Utility helpers ──────────────────────────────────────────────────

        public void SetScreenIdForTesting(string screenId)
        {
            _screenId = screenId;
        }

        protected static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }
        }

        private void BindHeaderBackButtonIfPresent()
        {
            // Skip if a dedicated VKingHeader component already manages the back button.
            var headerTransform = transform.Find("Header");
            if (headerTransform == null) return;
            if (headerTransform.GetComponent<VKingHeader>() != null) return;

            var backTransform = headerTransform.Find("BackButton");
            if (backTransform == null) return;

            var btn = backTransform.GetComponent<Button>();
            if (btn == null) return;

            _autoHeaderBackButton = btn;
            _autoHeaderBackButton.onClick.RemoveListener(NavigateBack);
            _autoHeaderBackButton.onClick.AddListener(NavigateBack);
        }

        private void UnbindHeaderBackButton()
        {
            if (_autoHeaderBackButton != null)
                _autoHeaderBackButton.onClick.RemoveListener(NavigateBack);
            _autoHeaderBackButton = null;
        }

        // ── Overridable screen hooks ─────────────────────────────────────────

        protected virtual void OnScreenInitialize() { }
        protected virtual void BindListeners()      { }
        protected virtual void UnbindListeners()    { }
        protected virtual void OnScreenOpen()       { }
        protected virtual void OnScreenShow()       { }
        protected virtual void OnScreenHide()       { }
        protected virtual void OnScreenClose()      { }
        protected virtual void OnScreenDispose()    { }
    }
}
