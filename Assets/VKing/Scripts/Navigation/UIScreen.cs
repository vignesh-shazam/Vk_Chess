using System;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Base class for every screen panel in VKing.
    ///
    /// Attach to the root GameObject of each screen panel.
    /// Set ScreenId to a unique string (e.g. "HomeScreen", "SettingsScreen").
    /// </summary>
    public class UIScreen : MonoBehaviour
    {
        [Header("Screen Identity")]
        [Tooltip("Unique string identifier used by ScreenNavigator")]
        [SerializeField] private string _screenId;

        [Header("Navigation")]
        [Tooltip("Screen to navigate back to. Leave empty to use navigator history.")]
        [SerializeField] private string _backTargetOverride;

        public string ScreenId  => _screenId;
        public bool   IsVisible { get; private set; }

        public event Action OnShown;
        public event Action OnHidden;

        // ── Unity Lifecycle ──────────────────────────────────────────────────

        protected virtual void Awake()
        {
            if (ScreenNavigator.Instance != null)
                ScreenNavigator.Instance.Register(this);
        }

        protected virtual void OnEnable()  { }
        protected virtual void OnDisable() { }

        // ── Public API ───────────────────────────────────────────────────────

        public void Show()
        {
            gameObject.SetActive(true);
            IsVisible = true;
            OnScreenShow();
            OnShown?.Invoke();
        }

        public void Hide()
        {
            OnScreenHide();
            gameObject.SetActive(false);
            IsVisible = false;
            OnHidden?.Invoke();
        }

        /// <summary>Hide without calling OnScreenHide (used during initialization).</summary>
        public void ForceHide()
        {
            gameObject.SetActive(false);
            IsVisible = false;
        }

        // ── Back button ──────────────────────────────────────────────────────

        public void NavigateBack()
        {
            if (!string.IsNullOrEmpty(_backTargetOverride))
                ScreenNavigator.Instance?.Show(_backTargetOverride);
            else
                ScreenNavigator.Instance?.Back();
        }

        // ── Overridable screen hooks ──────────────────────────────────────────

        protected virtual void OnScreenShow() { }
        protected virtual void OnScreenHide() { }
    }
}
