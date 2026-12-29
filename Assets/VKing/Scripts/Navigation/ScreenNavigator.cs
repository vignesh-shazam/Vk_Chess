using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Centralized screen navigation controller backed by ScreenRegistry.
    /// Handles screen history, replace, return-to-home, modal deduplication,
    /// re-entrancy protection, and Android back-button routing.
    /// </summary>
    public class ScreenNavigator : MonoBehaviour
    {
        public static ScreenNavigator Instance { get; private set; }

        [Header("Root Panels")]
        [SerializeField] private UIScreen[] _allScreens;

        [Header("Modal Layer")]
        [SerializeField] private GameObject _modalBlocker;

        [Header("Startup")]
        [Tooltip("Screen ID shown automatically on Awake. SplashScreen by default.")]
        [SerializeField] private string _startScreenId = ScreenIds.Splash;

        private readonly ScreenRegistry _registry = new ScreenRegistry();
        private readonly Stack<string>  _history  = new Stack<string>();
        private readonly Stack<UIScreen> _modalStack = new Stack<UIScreen>();

        private UIScreen _currentScreen;
        private Button   _modalBlockerButton;
        private bool     _isNavigating;
        private bool     _initialized;

        public ScreenRegistry Registry       => _registry;
        public string         CurrentScreenId => _currentScreen != null ? _currentScreen.ScreenId : string.Empty;
        public string         CurrentModalId  => IsModalOpen ? _modalStack.Peek().ScreenId : string.Empty;
        public int            HistoryCount    => _history.Count;
        public bool           IsModalOpen     => _modalStack.Count > 0 && _modalStack.Peek() != null && _modalStack.Peek().IsOpen;
        public bool           IsNavigating    => _isNavigating;

        public event Action<string, string> OnScreenChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeNavigator(showStartScreen: true);
        }

        private void OnDestroy()
        {
            UnbindModalBlocker();
            if (Instance == this) Instance = null;
        }

        /// <summary>Explicit initialization entry point (also useful in EditMode tests).</summary>
        public void InitializeNavigator(bool showStartScreen = false)
        {
            if (_initialized) return;
            _initialized = true;
            BindModalBlocker();
            RegisterAll();
            HideAll();
            if (showStartScreen)
                ShowStartScreen();
        }

        private void BindModalBlocker()
        {
            if (_modalBlocker == null) return;
            _modalBlockerButton = _modalBlocker.GetComponent<Button>();
            if (_modalBlockerButton != null)
            {
                _modalBlockerButton.onClick.RemoveListener(CloseModal);
                _modalBlockerButton.onClick.AddListener(CloseModal);
            }
        }

        private void UnbindModalBlocker()
        {
            if (_modalBlockerButton != null)
                _modalBlockerButton.onClick.RemoveListener(CloseModal);
            _modalBlockerButton = null;
        }

        private void ShowStartScreen()
        {
            if (string.IsNullOrEmpty(_startScreenId)) return;
            if (!_registry.TryGet(_startScreenId, out UIScreen start))
            {
                Debug.LogError($"[ScreenNavigator] Start screen not found: '{_startScreenId}'.");
                return;
            }
            _currentScreen = start;
            start.Open();
            Debug.Log($"[ScreenNavigator] Start screen shown: {_startScreenId}");
        }

        // ── Screen Navigation ────────────────────────────────────────────────

        public bool Open(string screenId, bool pushHistory = true) => Show(screenId, pushHistory);

        public bool Show(string screenId, bool pushHistory = true)
        {
            if (_isNavigating)
            {
                Debug.LogWarning($"[ScreenNavigator] Ignored re-entrant navigation request to '{screenId}'.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(screenId))
            {
                Debug.LogError("[ScreenNavigator] Cannot navigate to an empty ScreenId.");
                return false;
            }

            if (!_registry.TryGet(screenId, out UIScreen target))
            {
                Debug.LogError($"[ScreenNavigator] Unknown ScreenId: '{screenId}'.");
                return false;
            }

            if (_currentScreen == target && target.IsVisible)
                return true;

            _isNavigating = true;
            try
            {
                string fromId = CurrentScreenId;
                if (pushHistory && _currentScreen != null && !string.IsNullOrEmpty(fromId))
                    _history.Push(fromId);

                if (_currentScreen != null)
                {
                    if (pushHistory) _currentScreen.Hide();
                    else _currentScreen.Close();
                }

                _currentScreen = target;
                _currentScreen.Open();
                OnScreenChanged?.Invoke(fromId, screenId);
                Debug.Log($"[Nav] {fromId} -> {screenId}");
                return true;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>Replaces the current screen without pushing it to navigation history.</summary>
        public bool Replace(string screenId) => Show(screenId, pushHistory: false);

        /// <summary>Closes the current screen and returns to the previous one if available.</summary>
        public bool CloseCurrent()
        {
            if (_history.Count > 0)
                return Back();

            if (_currentScreen == null) return false;
            _currentScreen.Close();
            _currentScreen = null;
            return true;
        }

        public bool Back()
        {
            if (_isNavigating) return false;

            while (_history.Count > 0)
            {
                string prevId = _history.Pop();
                if (_registry.Contains(prevId))
                    return Show(prevId, pushHistory: false);
                Debug.LogWarning($"[Nav] Skipping missing history entry: '{prevId}'.");
            }

            Debug.Log("[Nav] No history.");
            return false;
        }

        public bool ReturnToHome() => GoToRoot(ScreenIds.Home);

        public bool GoToRoot(string rootScreenId)
        {
            CloseAllModals();
            _history.Clear();
            return Show(rootScreenId, pushHistory: false);
        }

        public void ClearHistory() => _history.Clear();

        // ── Modals ───────────────────────────────────────────────────────────

        public bool ShowModal(string modalId)
        {
            if (string.IsNullOrWhiteSpace(modalId))
            {
                Debug.LogError("[ScreenNavigator] Cannot open modal with empty ID.");
                return false;
            }

            if (!_registry.TryGet(modalId, out UIScreen modal))
            {
                Debug.LogError($"[ScreenNavigator] Unknown modal ID: '{modalId}'.");
                return false;
            }

            // Prune destroyed or directly-closed modals and prevent duplicate copies of an open modal.
            PruneClosedModals();
            foreach (var open in _modalStack)
            {
                if (ReferenceEquals(open, modal))
                {
                    Debug.LogWarning($"[ScreenNavigator] Modal '{modalId}' is already open.");
                    return false;
                }
            }

            if (modal is VKingModal vkingModal)
                vkingModal.SetOwnerNavigator(this);

            _modalStack.Push(modal);
            if (_modalBlocker != null) _modalBlocker.SetActive(true);
            modal.Open();
            return true;
        }

        public void CloseModal()
        {
            while (_modalStack.Count > 0)
            {
                var top = _modalStack.Pop();
                if (top != null)
                {
                    top.Close();
                    break;
                }
            }

            PruneClosedModals();
            if (_modalBlocker != null)
                _modalBlocker.SetActive(IsModalOpen);
        }

        /// <summary>Closes a specific modal instance and removes it from the stack without affecting other modals.</summary>
        public void CloseModal(UIScreen modal)
        {
            if (modal == null)
            {
                CloseModal();
                return;
            }

            if (_modalStack.Count > 0 && ReferenceEquals(_modalStack.Peek(), modal))
            {
                _modalStack.Pop();
                modal.Close();
            }
            else if (_modalStack.Count > 0)
            {
                var remaining = new List<UIScreen>(_modalStack.Count);
                while (_modalStack.Count > 0)
                {
                    var item = _modalStack.Pop();
                    if (!ReferenceEquals(item, modal))
                        remaining.Add(item);
                }
                for (int i = remaining.Count - 1; i >= 0; i--)
                    _modalStack.Push(remaining[i]);
                modal.Close();
            }
            else
            {
                modal.Close();
            }

            PruneClosedModals();
            if (_modalBlocker != null)
                _modalBlocker.SetActive(IsModalOpen);
        }

        private void PruneClosedModals()
        {
            if (_modalStack.Count == 0) return;
            var live = new List<UIScreen>(_modalStack.Count);
            while (_modalStack.Count > 0)
            {
                var m = _modalStack.Pop();
                if (m != null && m.IsOpen)
                    live.Add(m);
            }
            for (int i = live.Count - 1; i >= 0; i--)
                _modalStack.Push(live[i]);
        }

        public void CloseAllModals()
        {
            while (_modalStack.Count > 0)
            {
                var modal = _modalStack.Pop();
                if (modal != null) modal.Close();
            }
            if (_modalBlocker != null) _modalBlocker.SetActive(false);
        }

        /// <summary>Configures and opens the shared confirmation modal safely.</summary>
        public bool ShowConfirmModal(
            string title,
            string message,
            Action onConfirm,
            Action onCancel = null,
            string confirmLabel = "Confirm",
            string cancelLabel = "Cancel",
            bool showCancel = true)
        {
            if (!_registry.TryGet(ScreenIds.ConfirmModal, out var screen) || screen is not VKingModal modal)
            {
                Debug.LogError("[ScreenNavigator] Shared ConfirmModal is missing or not a VKingModal.");
                return false;
            }

            modal.Configure(title, message, confirmLabel, cancelLabel, showCancel, onConfirm, onCancel);
            return ShowModal(ScreenIds.ConfirmModal);
        }

        // ── Registration ─────────────────────────────────────────────────────

        public bool Register(UIScreen screen) => _registry.Register(screen);

        public List<string> ValidateRegistry(IEnumerable<string> expectedIds = null)
            => _registry.Validate(expectedIds);

        private void RegisterAll()
        {
            if (_allScreens != null)
            {
                foreach (var s in _allScreens)
                {
                    if (s == null) continue;
                    if (!_registry.TryRegister(s, out string err))
                        Debug.LogError($"[ScreenNavigator] {err}");
                }
            }

            foreach (var s in FindObjectsByType<UIScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s == null || string.IsNullOrEmpty(s.ScreenId)) continue;
                if (!_registry.Contains(s.ScreenId))
                    _registry.TryRegister(s, out _);
            }
        }

        private void HideAll()
        {
            _registry.PruneDestroyed();
            foreach (var kv in _registry.Entries)
                kv.Value.ForceHide();
            if (_modalBlocker != null) _modalBlocker.SetActive(false);
            _modalStack.Clear();
        }

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsModalOpen) CloseModal();
                else Back();
            }
#endif
        }
    }
}
