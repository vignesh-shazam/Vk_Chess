using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable VKing button with Primary (gold), Secondary (outline), and Danger (red) variants.
    /// Handles press feedback, disabled state, and optional icon+label layout.
    /// </summary>
    public class VKingButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum Variant { Primary, Secondary, Danger, Ghost }

        [Header("Variant")]
        [SerializeField] private Variant _variant = Variant.Primary;

        [Header("References")]
        [SerializeField] private Image          _background;
        [SerializeField] private Image          _outline;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Image          _icon;

        [Header("Content")]
        [SerializeField] private string _text = "Button";

        [Header("Interaction")]
        [SerializeField] private bool _interactable = true;

        public event Action OnClick;

        // ── Unity ────────────────────────────────────────────────────────────

        private void Awake() => ApplyVariant();

        private void OnValidate() => ApplyVariant();

        // ── Public API ───────────────────────────────────────────────────────

        public void SetText(string text)
        {
            _text = text;
            if (_label != null) _label.text = text;
        }

        public void SetInteractable(bool value)
        {
            _interactable = value;
            ApplyVariant();
        }

        public void Click()
        {
            if (_interactable) OnClick?.Invoke();
        }

        // ── Pointer events ───────────────────────────────────────────────────

        public void OnPointerDown(PointerEventData _)
        {
            if (!_interactable) return;
            transform.localScale = Vector3.one * 0.96f;
        }

        public void OnPointerUp(PointerEventData _)
        {
            if (!_interactable) return;
            transform.localScale = Vector3.one;
            OnClick?.Invoke();
        }

        // ── Styling ──────────────────────────────────────────────────────────

        private void ApplyVariant()
        {
            if (_label != null) _label.text = _text;

            float alpha = _interactable ? 1f : 0.4f;

            switch (_variant)
            {
                case Variant.Primary:
                    SetBg(DS.WithAlpha(DS.Gold, alpha));
                    SetOutline(Color.clear);
                    if (_label != null) _label.color = DS.WithAlpha(DS.BgPrimary, alpha);
                    break;

                case Variant.Secondary:
                    SetBg(Color.clear);
                    SetOutline(DS.WithAlpha(DS.Gold, alpha));
                    if (_label != null) _label.color = DS.WithAlpha(DS.Gold, alpha);
                    break;

                case Variant.Danger:
                    SetBg(DS.WithAlpha(DS.Error, alpha));
                    SetOutline(Color.clear);
                    if (_label != null) _label.color = DS.WithAlpha(Color.white, alpha);
                    break;

                case Variant.Ghost:
                    SetBg(Color.clear);
                    SetOutline(Color.clear);
                    if (_label != null) _label.color = DS.WithAlpha(DS.TextSecondary, alpha);
                    break;
            }
        }

        private void SetBg(Color c)    { if (_background != null) _background.color = c; }
        private void SetOutline(Color c) { if (_outline != null) _outline.color = c; }
    }
}
