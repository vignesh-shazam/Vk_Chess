using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable toggle button with explicit listener registration/cleanup and visual state.
    /// </summary>
    public class VKingToggleButton : MonoBehaviour
    {
        [SerializeField] private Button          _button;
        [SerializeField] private Image           _trackImage;
        [SerializeField] private Image           _knobImage;
        [SerializeField] private TextMeshProUGUI _stateLabel;
        [SerializeField] private bool            _isOn;
        [SerializeField] private bool            _interactable = true;

        public bool IsOn         => _isOn;
        public bool Interactable => _interactable;

        public event Action<bool> OnValueChanged;

        private void Awake()
        {
            if (_button == null) _button = GetComponent<Button>();
            Bind();
            ApplyVisuals();
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(Toggle);
            OnValueChanged = null;
        }

        public void SetValue(bool isOn, bool notify = false)
        {
            if (_isOn == isOn) { ApplyVisuals(); return; }
            _isOn = isOn;
            ApplyVisuals();
            if (notify) OnValueChanged?.Invoke(_isOn);
        }

        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            if (_button != null) _button.interactable = interactable;
            ApplyVisuals();
        }

        public void Toggle()
        {
            if (!_interactable) return;
            _isOn = !_isOn;
            ApplyVisuals();
            OnValueChanged?.Invoke(_isOn);
        }

        private void Bind()
        {
            if (_button == null) return;
            _button.onClick.RemoveListener(Toggle);
            _button.onClick.AddListener(Toggle);
        }

        private void ApplyVisuals()
        {
            float alpha = _interactable ? 1f : 0.45f;
            if (_trackImage != null)
                _trackImage.color = DS.WithAlpha(_isOn ? DS.Gold : DS.BgElevated, alpha);
            if (_knobImage != null)
                _knobImage.color = DS.WithAlpha(_isOn ? DS.BgPrimary : DS.TextSecondary, alpha);
            if (_stateLabel != null)
            {
                _stateLabel.text = _isOn ? "ON" : "OFF";
                _stateLabel.color = DS.WithAlpha(_isOn ? DS.Gold : DS.TextSecondary, alpha);
            }
        }
    }
}
