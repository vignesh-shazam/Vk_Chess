using System;
using System.Collections.Generic;
using UnityEngine;

namespace VKing.UI
{
    /// <summary>
    /// Manages in-scene panel navigation for VKing.
    ///
    /// Screens are registered by name. Only one screen is visible at a time.
    /// A history stack supports back navigation.
    ///
    /// Usage:
    ///   ScreenNavigator.Instance.Show("HomeScreen");
    ///   ScreenNavigator.Instance.Back();
    ///   ScreenNavigator.Instance.ShowModal("ConfirmModal");
    /// </summary>
    public class ScreenNavigator : MonoBehaviour
    {
        public static ScreenNavigator Instance { get; private set; }

        [Header("Root Panels")]
        [Tooltip("All registered UIScreen components in this scene")]
        [SerializeField] private UIScreen[] _allScreens;

        [Header("Modal Layer")]
        [SerializeField] private GameObject _modalBlocker;   // dark overlay behind modals

        // ── State ────────────────────────────────────────────────────────────

        private readonly Dictionary<string, UIScreen> _registry = new();
        private readonly Stack<string> _history = new();

        private UIScreen _currentScreen;
        private UIScreen _currentModal;

        public string CurrentScreenId => _currentScreen != null ? _currentScreen.ScreenId : string.Empty;

        // ── Events ───────────────────────────────────────────────────────────

        public event Action<string, string> OnScreenChanged;  // (fromId, toId)

        // ── Lifecycle ────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            RegisterAll();
            HideAll();
        }

        // ── Public API ───────────────────────────────────────────────────────

        /// <summary>Navigate to a screen by ID, pushing current to history.</summary>
        public void Show(string screenId, bool pushHistory = true)
        {
            if (!_registry.TryGetValue(screenId, out UIScreen target))
            {
                Debug.LogWarning($"[ScreenNavigator] Screen not found: '{screenId}'");
                return;
            }

            if (_currentScreen == target) return;  // already visible

            string fromId = CurrentScreenId;

            // Push current to history before switching
            if (pushHistory && _currentScreen != null)
                _history.Push(fromId);

            // Hide current
            _currentScreen?.Hide();

            // Show target
            _currentScreen = target;
            _currentScreen.Show();

            OnScreenChanged?.Invoke(fromId, screenId);
            Debug.Log($"[Nav] {fromId} → {screenId}");
        }

        /// <summary>Navigate back to the previous screen.</summary>
        public void Back()
        {
            if (_history.Count == 0)
            {
                Debug.Log("[Nav] No history — at root screen.");
                return;
            }

            string previous = _history.Pop();
            Show(previous, pushHistory: false);
        }

        /// <summary>Clear history and go to root without animation.</summary>
        public void GoToRoot(string rootScreenId)
        {
            _history.Clear();
            Show(rootScreenId, pushHistory: false);
        }

        // ── Modal API ────────────────────────────────────────────────────────

        /// <summary>Show a modal overlay. Modals do not affect the screen history.</summary>
        public void ShowModal(string modalId)
        {
            if (!_registry.TryGetValue(modalId, out UIScreen modal))
            {
                Debug.LogWarning($"[ScreenNavigator] Modal not found: '{modalId}'");
                return;
            }

            _currentModal = modal;
            if (_modalBlocker != null) _modalBlocker.SetActive(true);
            _currentModal.Show();
        }

        /// <summary>Close the currently open modal.</summary>
        public void CloseModal()
        {
            _currentModal?.Hide();
            _currentModal = null;
            if (_modalBlocker != null) _modalBlocker.SetActive(false);
        }

        /// <summary>Returns true if any modal is currently open.</summary>
        public bool IsModalOpen => _currentModal != null;

        // ── Registration ─────────────────────────────────────────────────────

        /// <summary>Register a screen at runtime (called by UIScreen.OnEnable).</summary>
        public void Register(UIScreen screen)
        {
            if (string.IsNullOrEmpty(screen.ScreenId)) return;
            _registry[screen.ScreenId] = screen;
        }

        // ── Internals ────────────────────────────────────────────────────────

        private void RegisterAll()
        {
            foreach (var s in _allScreens)
                if (s != null) _registry[s.ScreenId] = s;

            // Also pick up any screens already in scene not in the array
            foreach (var s in FindObjectsByType<UIScreen>(FindObjectsSortMode.None))
                if (!_registry.ContainsKey(s.ScreenId)) _registry[s.ScreenId] = s;
        }

        private void HideAll()
        {
            foreach (var s in _registry.Values)
                s.ForceHide();

            if (_modalBlocker != null) _modalBlocker.SetActive(false);
        }

        // ── Android Back Button ──────────────────────────────────────────────

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsModalOpen)
                    CloseModal();
                else
                    Back();
            }
        }
    }
}
