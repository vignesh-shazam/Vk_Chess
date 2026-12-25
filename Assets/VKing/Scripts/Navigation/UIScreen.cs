using System;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Base class for every screen panel in VKing.
    ///
    /// Attach to the root GameObject of each screen panel.
    /// Set ScreenId to a unique string (e.g. "HomeScreen", "SettingsScreen").
    ///
    /// Override hooks in order of preference:
    ///   OnScreenShow()  — called when screen becomes visible
    ///   OnScreenHide()  — called just before screen hides
    ///   OnEnable()      — Unity lifecycle (subscribe to events here)
    ///   OnDisable()     — Unity lifecycle (unsubscribe from events here)
    ///   Awake()         — Unity lifecycle (early init)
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

        // ── Unity Lifecycle (all marked virtual so subclasses can override) ──

        protected virtual void Awake()
        {
            if (ScreenNavigator.Instance != null)
                ScreenNavigator.Instance.Register(this);
        }

        /// <summary>
        /// Override in subclasses to subscribe to EventBus events.
        /// Called by Unity whenever this GameObject becomes active.
        /// </summary>
        protected virtual void OnEnable()  { }

        /// <summary>
        /// Override in subclasses to unsubscribe from EventBus events.
        /// Called by Unity whenever this GameObject becomes inactive.
        /// </summary>
        protected virtual void OnDisable() { }

        // ── Public API (called by ScreenNavigator) ───────────────────────────

        public void Show()
        {
            gameObject.SetActive(true);   // triggers OnEnable on subclasses
            IsVisible = true;
            OnScreenShow();
            OnShown?.Invoke();
        }

        public void Hide()
        {
            OnScreenHide();
            gameObject.SetActive(false);  // triggers OnDisable on subclasses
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

        /// <summary>Called when this screen becomes visible. Good for refreshing data.</summary>
        protected virtual void OnScreenShow() { }

        /// <summary>Called just before this screen hides. Good for cleanup.</summary>
        protected virtual void OnScreenHide() { }
    }
}
