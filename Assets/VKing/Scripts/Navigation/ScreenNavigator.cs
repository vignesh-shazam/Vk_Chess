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
        [SerializeField] private GameObject _modalBlocker;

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
            // Singleton deduplication: if another instance already exists, destroy
            // THIS gameObject (not the other one) so the first one's data survives.
            // We only destroy 'this' component's GO, never the whole scene root.
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            RegisterAll();
            HideAll();
        }

        private void OnDestroy()
        {
            // Clear static reference when this instance is destroyed so a later
            // instance can register itself without stale-reference exceptions.
            if (Instance == this) Instance = null;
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

            // Guard: target may have been destroyed between registration and Show()
            if (target == null)
            {
                Debug.LogWarning($"[ScreenNavigator] Screen '{screenId}' has been destroyed.");
                _registry.Remove(screenId);
                return;
            }

            if (_currentScreen == target) return;

            string fromId = CurrentScreenId;

            if (pushHistory && _currentScreen != null)
                _history.Push(fromId);

            // Guard: current screen may have been destroyed
            if (_currentScreen != null) _currentScreen.Hide();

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

        public void ShowModal(string modalId)
        {
            if (!_registry.TryGetValue(modalId, out UIScreen modal) || modal == null)
            {
                Debug.LogWarning($"[ScreenNavigator] Modal not found or destroyed: '{modalId}'");
                return;
            }

            _currentModal = modal;
            if (_modalBlocker != null) _modalBlocker.SetActive(true);
            _currentModal.Show();
        }

        public void CloseModal()
        {
            if (_currentModal != null) _currentModal.Hide();
            _currentModal = null;
            if (_modalBlocker != null) _modalBlocker.SetActive(false);
        }

        public bool IsModalOpen => _currentModal != null;

        // ── Registration ─────────────────────────────────────────────────────

        /// <summary>Register a screen at runtime (called by UIScreen.Awake).</summary>
        public void Register(UIScreen screen)
        {
            if (screen == null || string.IsNullOrEmpty(screen.ScreenId)) return;
            _registry[screen.ScreenId] = screen;
        }

        // ── Internals ────────────────────────────────────────────────────────

        private void RegisterAll()
        {
            if (_allScreens != null)
            {
                foreach (var s in _allScreens)
                    if (s != null && !string.IsNullOrEmpty(s.ScreenId))
                        _registry[s.ScreenId] = s;
            }

            // Pick up any screens already in scene not in the array
            foreach (var s in FindObjectsByType<UIScreen>(FindObjectsSortMode.None))
                if (s != null && !string.IsNullOrEmpty(s.ScreenId) && !_registry.ContainsKey(s.ScreenId))
                    _registry[s.ScreenId] = s;
        }

        private void HideAll()
        {
            var deadKeys = new List<string>();
            foreach (var kv in _registry)
            {
                if (kv.Value == null) { deadKeys.Add(kv.Key); continue; }
                kv.Value.ForceHide();
            }
            // Prune destroyed entries
            foreach (var k in deadKeys) _registry.Remove(k);

            if (_modalBlocker != null) _modalBlocker.SetActive(false);
        }

        // ── Android Back Button ──────────────────────────────────────────────

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsModalOpen) CloseModal();
                else             Back();
            }
        }
    }
}
