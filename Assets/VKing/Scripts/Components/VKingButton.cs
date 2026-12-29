using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable VKing button supporting Primary, Secondary, Danger, Ghost, and Icon variants.
    /// Uses IPointerClickHandler + IPointerExitHandler so dragging off cancels the click
    /// and press scale always resets cleanly.
    /// </summary>
    public class VKingButton : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        public enum Variant { Primary, Secondary, Danger, Ghost }

        [Header("Variant")]
        [SerializeField] private Variant _variant = Variant.Primary;

        [Header("References")]
        [SerializeField] private Image           _background;
        [SerializeField] private Image           _outline;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Image           _icon;
        [SerializeField] private GameObject      _loadingIndicator;

        [Header("Content")]
        [SerializeField] private string _text = "Button";

        [Header("Interaction")]
        [SerializeField] private bool _interactable = true;

        private bool _isLoading;
        private bool _isPressed;

        public bool IsInteractable => _interactable && !_isLoading;
        public bool IsLoading      => _isLoading;
        public string Text         => _text;

        public event Action OnClick;

        // ── Unity ────────────────────────────────────────────────────────────

        private void Awake()     => ApplyVariant();
        private void OnValidate() => ApplyVariant();

        private void OnDisable()
        {
            _isPressed = false;
            transform.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            OnClick = null;
        }

        // ── Public API ───────────────────────────────────────────────────────

        public void SetText(string text)
        {
            _text = text ?? string.Empty;
            if (_label != null) _label.text = _text;
        }

        public void SetIcon(Sprite sprite)
        {
            if (_icon == null) return;
            _icon.sprite = sprite;
            _icon.gameObject.SetActive(sprite != null);
        }

        public void SetInteractable(bool value)
        {
            _interactable = value;
            if (!_interactable)
            {
                _isPressed = false;
                transform.localScale = Vector3.one;
            }
            ApplyVariant();
        }

        public void SetLoading(bool loading, string loadingText = null)
        {
            _isLoading = loading;
            if (_loadingIndicator != null) _loadingIndicator.SetActive(loading);
            if (_label != null)
                _label.text = loading && !string.IsNullOrEmpty(loadingText) ? loadingText : _text;
            ApplyVariant();
        }

        public void ClearListeners() => OnClick = null;

        public void Click()
        {
            if (IsInteractable) OnClick?.Invoke();
        }

        // ── Pointer events ───────────────────────────────────────────────────

        public void OnPointerDown(PointerEventData _)
        {
            if (!IsInteractable) return;
            _isPressed = true;
            transform.localScale = Vector3.one * 0.96f;
        }

        public void OnPointerUp(PointerEventData _)
        {
            _isPressed = false;
            transform.localScale = Vector3.one;
        }

        public void OnPointerExit(PointerEventData _)
        {
            if (!_isPressed) return;
            _isPressed = false;
            transform.localScale = Vector3.one;
        }

        public void OnPointerClick(PointerEventData _)
        {
            if (!IsInteractable) return;
            transform.localScale = Vector3.one;
            OnClick?.Invoke();
        }

        // ── Styling ──────────────────────────────────────────────────────────

        private void ApplyVariant()
        {
            if (_label != null && !_isLoading) _label.text = _text;

            float alpha = IsInteractable ? 1f : 0.45f;

            switch (_variant)
            {
                case Variant.Primary:
                    SetBg(DS.WithAlpha(DS.Gold, alpha));
                    SetOutline(Color.clear);
                    if (_label != null) _label.color = DS.WithAlpha(DS.BgPrimary, alpha);
                    if (_icon  != null) _icon.color  = DS.WithAlpha(DS.BgPrimary, alpha);
                    break;

                case Variant.Secondary:
                    SetBg(Color.clear);
                    SetOutline(DS.WithAlpha(DS.Gold, alpha));
                    if (_label != null) _label.color = DS.WithAlpha(DS.Gold, alpha);
                    if (_icon  != null) _icon.color  = DS.WithAlpha(DS.Gold, alpha);
                    break;

                case Variant.Danger:
                    SetBg(DS.WithAlpha(DS.Error, alpha));
                    SetOutline(Color.clear);
                    if (_label != null) _label.color = DS.WithAlpha(Color.white, alpha);
                    if (_icon  != null) _icon.color  = DS.WithAlpha(Color.white, alpha);
                    break;

                case Variant.Ghost:
                    SetBg(Color.clear);
                    SetOutline(Color.clear);
                    if (_label != null) _label.color = DS.WithAlpha(DS.TextSecondary, alpha);
                    if (_icon  != null) _icon.color  = DS.WithAlpha(DS.TextSecondary, alpha);
                    break;
            }
        }

        private void SetBg(Color c)      { if (_background != null) _background.color = c; }
        private void SetOutline(Color c) { if (_outline != null) _outline.color = c; }
    }
}
