using System;
using System.Collections.Generic;
using UnityEngine;

namespace VKing.UI
{
    public class ScreenNavigator : MonoBehaviour
    {
        public static ScreenNavigator Instance { get; private set; }

        [Header("Root Panels")]
        [SerializeField] private UIScreen[] _allScreens;

        [Header("Modal Layer")]
        [SerializeField] private GameObject _modalBlocker;

        [Header("Startup")]
        [Tooltip("Screen ID shown automatically on Awake. SplashScreen by default.")]
        [SerializeField] private string _startScreenId = "SplashScreen";

        private readonly Dictionary<string, UIScreen> _registry = new();
        private readonly Stack<string> _history = new();
        private UIScreen _currentScreen;
        private UIScreen _currentModal;

        public string CurrentScreenId => _currentScreen != null ? _currentScreen.ScreenId : string.Empty;
        public event Action<string, string> OnScreenChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            RegisterAll();
            HideAll();
            ShowStartScreen();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void ShowStartScreen()
        {
            if (string.IsNullOrEmpty(_startScreenId)) return;
            if (!_registry.TryGetValue(_startScreenId, out UIScreen start) || start == null)
            {
                Debug.LogWarning("[ScreenNavigator] Start screen not found: " + _startScreenId);
                return;
            }
            _currentScreen = start;
            start.Show();
            Debug.Log("[ScreenNavigator] Start screen shown: " + _startScreenId);
        }

        public void Show(string screenId, bool pushHistory = true)
        {
            if (!_registry.TryGetValue(screenId, out UIScreen target))
            {
                Debug.LogWarning("[ScreenNavigator] Screen not found: " + screenId);
                return;
            }
            if (target == null)
            {
                Debug.LogWarning("[ScreenNavigator] Screen destroyed: " + screenId);
                _registry.Remove(screenId);
                return;
            }
            if (_currentScreen == target) return;
            string fromId = CurrentScreenId;
            if (pushHistory && _currentScreen != null) _history.Push(fromId);
            if (_currentScreen != null) _currentScreen.Hide();
            _currentScreen = target;
            _currentScreen.Show();
            OnScreenChanged?.Invoke(fromId, screenId);
            Debug.Log("[Nav] " + fromId + " -> " + screenId);
        }

        public void Back()
        {
            if (_history.Count == 0) { Debug.Log("[Nav] No history."); return; }
            Show(_history.Pop(), pushHistory: false);
        }

        public void GoToRoot(string rootScreenId)
        {
            _history.Clear();
            Show(rootScreenId, pushHistory: false);
        }

        public void ShowModal(string modalId)
        {
            if (!_registry.TryGetValue(modalId, out UIScreen modal) || modal == null)
            {
                Debug.LogWarning("[ScreenNavigator] Modal not found: " + modalId);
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

        public void Register(UIScreen screen)
        {
            if (screen == null || string.IsNullOrEmpty(screen.ScreenId)) return;
            _registry[screen.ScreenId] = screen;
        }

        private void RegisterAll()
        {
            if (_allScreens != null)
                foreach (var s in _allScreens)
                    if (s != null && !string.IsNullOrEmpty(s.ScreenId))
                        _registry[s.ScreenId] = s;
            foreach (var s in FindObjectsByType<UIScreen>(FindObjectsSortMode.None))
                if (s != null && !string.IsNullOrEmpty(s.ScreenId) && !_registry.ContainsKey(s.ScreenId))
                    _registry[s.ScreenId] = s;
        }

        private void HideAll()
        {
            var dead = new List<string>();
            foreach (var kv in _registry)
            {
                if (kv.Value == null) { dead.Add(kv.Key); continue; }
                kv.Value.ForceHide();
            }
            foreach (var k in dead) _registry.Remove(k);
            if (_modalBlocker != null) _modalBlocker.SetActive(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsModalOpen) CloseModal();
                else Back();
            }
        }
    }
}