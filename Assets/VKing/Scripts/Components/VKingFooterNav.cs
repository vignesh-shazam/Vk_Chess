using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable footer / bottom navigation bar routing tabs through ScreenNavigator.
    /// Cleans up all listeners on destroy to avoid duplicate callbacks.
    /// </summary>
    public class VKingFooterNav : MonoBehaviour
    {
        [Serializable]
        public class NavItem
        {
            public string    ScreenId;
            public Button    Button;
            public Image     Indicator;
            public Image     Icon;
        }

        [SerializeField] private NavItem[] _items;
        [SerializeField] private Color     _activeColor   = new Color(0.95f, 0.76f, 0.29f, 1f);
        [SerializeField] private Color     _inactiveColor = new Color(0.60f, 0.65f, 0.72f, 0.8f);

        private UnityAction[] _handlers;
        private bool _bound;

        private void Awake() => Bind();

        private void OnEnable()
        {
            Bind();
            if (ScreenNavigator.Instance != null)
            {
                ScreenNavigator.Instance.OnScreenChanged -= HandleScreenChanged;
                ScreenNavigator.Instance.OnScreenChanged += HandleScreenChanged;
                SetActiveScreen(ScreenNavigator.Instance.CurrentScreenId);
            }
        }

        private void OnDisable()
        {
            if (ScreenNavigator.Instance != null)
                ScreenNavigator.Instance.OnScreenChanged -= HandleScreenChanged;
        }

        private void OnDestroy() => Unbind();

        public void Configure(NavItem[] items)
        {
            Unbind();
            _items = items;
            Bind();
        }

        public void SetActiveScreen(string screenId)
        {
            if (_items == null) return;
            for (int i = 0; i < _items.Length; i++)
            {
                var item = _items[i];
                if (item == null) continue;
                bool active = !string.IsNullOrEmpty(screenId) && item.ScreenId == screenId;
                if (item.Indicator != null) item.Indicator.gameObject.SetActive(active);
                if (item.Icon != null) item.Icon.color = active ? _activeColor : _inactiveColor;
            }
        }

        private void Bind()
        {
            if (_bound || _items == null || _items.Length == 0) return;
            _bound = true;
            _handlers = new UnityAction[_items.Length];
            for (int i = 0; i < _items.Length; i++)
            {
                var item = _items[i];
                if (item == null || item.Button == null) continue;
                string targetId = item.ScreenId;
                UnityAction handler = () =>
                {
                    if (!string.IsNullOrEmpty(targetId))
                        ScreenNavigator.Instance?.Show(targetId);
                };
                _handlers[i] = handler;
                item.Button.onClick.RemoveListener(handler);
                item.Button.onClick.AddListener(handler);
            }
        }

        private void Unbind()
        {
            if (!_bound) return;
            _bound = false;
            if (_items != null && _handlers != null)
            {
                for (int i = 0; i < _items.Length; i++)
                    if (_items[i]?.Button != null && _handlers[i] != null)
                        _items[i].Button.onClick.RemoveListener(_handlers[i]);
            }
            _handlers = null;
        }

        private void HandleScreenChanged(string _, string toId) => SetActiveScreen(toId);
    }
}
