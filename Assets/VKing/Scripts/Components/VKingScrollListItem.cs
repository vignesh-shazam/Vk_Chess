using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable list item for ScrollRects (History, Leaderboard, Friends, Achievements, Notifications).
    /// Handles missing optional icon/subtitle/right label gracefully and cleans up click listeners.
    /// </summary>
    public class VKingScrollListItem : MonoBehaviour
    {
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _subtitleText;
        [SerializeField] private TextMeshProUGUI _trailingText;
        [SerializeField] private Button          _button;

        private Action _onClick;

        private void Awake()
        {
            if (_button == null) _button = GetComponent<Button>();
            Bind();
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(HandleClick);
            _onClick = null;
        }

        public void Bind(string title, string subtitle = null, string trailing = null,
                         Sprite icon = null, Color? trailingColor = null, Action onClick = null)
        {
            if (_titleText != null) _titleText.text = title ?? string.Empty;
            if (_subtitleText != null)
            {
                _subtitleText.text = subtitle ?? string.Empty;
                _subtitleText.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            }
            if (_trailingText != null)
            {
                _trailingText.text = trailing ?? string.Empty;
                if (trailingColor.HasValue) _trailingText.color = trailingColor.Value;
                _trailingText.gameObject.SetActive(!string.IsNullOrEmpty(trailing));
            }
            if (_icon != null)
            {
                _icon.sprite = icon;
                _icon.gameObject.SetActive(icon != null);
            }

            _onClick = onClick;
            if (_button != null) _button.interactable = onClick != null;
            Bind();
        }

        private void Bind()
        {
            if (_button == null) return;
            _button.onClick.RemoveListener(HandleClick);
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick() => _onClick?.Invoke();
    }
}
