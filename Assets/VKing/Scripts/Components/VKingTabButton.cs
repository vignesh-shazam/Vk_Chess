using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable tab button with active/inactive styling and safe listener cleanup.
    /// </summary>
    public class VKingTabButton : MonoBehaviour
    {
        [SerializeField] private Button          _button;
        [SerializeField] private Image           _background;
        [SerializeField] private Image           _activeUnderline;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private int             _tabIndex;
        [SerializeField] private bool            _isSelected;

        public int  TabIndex   => _tabIndex;
        public bool IsSelected => _isSelected;

        public event Action<int> OnSelected;

        private void Awake()
        {
            if (_button == null) _button = GetComponent<Button>();
            Bind();
            ApplyVisuals();
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(HandleClick);
            OnSelected = null;
        }

        public void Configure(int index, string text, bool selected, Action<int> onSelected = null)
        {
            _tabIndex = index;
            if (_label != null) _label.text = text ?? string.Empty;
            OnSelected = null;
            if (onSelected != null) OnSelected += onSelected;
            SetSelected(selected);
            Bind();
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            ApplyVisuals();
        }

        public void Select() => HandleClick();

        private void Bind()
        {
            if (_button == null) return;
            _button.onClick.RemoveListener(HandleClick);
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick() => OnSelected?.Invoke(_tabIndex);

        private void ApplyVisuals()
        {
            if (_background != null)
                _background.color = _isSelected ? DS.WithAlpha(DS.Gold, 0.16f) : Color.clear;
            if (_activeUnderline != null)
                _activeUnderline.gameObject.SetActive(_isSelected);
            if (_label != null)
                _label.color = _isSelected ? DS.Gold : DS.TextSecondary;
        }
    }
}
