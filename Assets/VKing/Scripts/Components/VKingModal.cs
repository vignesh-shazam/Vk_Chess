using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable confirmation / info modal dialog.
    /// Clears button callbacks and event subscribers automatically on close to prevent leaks
    /// or stale callbacks firing on subsequent opens.
    /// </summary>
    public class VKingModal : UIScreen
    {
        [Header("Modal UI")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private VKingButton     _confirmButton;
        [SerializeField] private VKingButton     _cancelButton;
        [SerializeField] private Button          _confirmUnityButton;
        [SerializeField] private Button          _cancelUnityButton;
        [SerializeField] private Image           _iconImage;

        public event Action OnConfirm;
        public event Action OnCancel;

        private ScreenNavigator _ownerNavigator;

        public string Title   => _titleText != null ? _titleText.text : string.Empty;
        public string Message => _messageText != null ? _messageText.text : string.Empty;

        internal void SetOwnerNavigator(ScreenNavigator navigator) => _ownerNavigator = navigator;

        protected override void BindListeners()
        {
            if (_confirmButton != null)
            {
                _confirmButton.OnClick -= HandleConfirm;
                _confirmButton.OnClick += HandleConfirm;
            }
            if (_cancelButton != null)
            {
                _cancelButton.OnClick -= HandleCancel;
                _cancelButton.OnClick += HandleCancel;
            }
            if (_confirmUnityButton != null)
            {
                _confirmUnityButton.onClick.RemoveListener(HandleConfirm);
                _confirmUnityButton.onClick.AddListener(HandleConfirm);
            }
            if (_cancelUnityButton != null)
            {
                _cancelUnityButton.onClick.RemoveListener(HandleCancel);
                _cancelUnityButton.onClick.AddListener(HandleCancel);
            }
        }

        protected override void UnbindListeners()
        {
            if (_confirmButton != null) _confirmButton.OnClick -= HandleConfirm;
            if (_cancelButton != null)  _cancelButton.OnClick -= HandleCancel;
            if (_confirmUnityButton != null) _confirmUnityButton.onClick.RemoveListener(HandleConfirm);
            if (_cancelUnityButton != null)  _cancelUnityButton.onClick.RemoveListener(HandleCancel);
        }

        /// <summary>Configure modal content and optional callbacks before showing.</summary>
        public void Configure(
            string title,
            string message,
            string confirmLabel = "Confirm",
            string cancelLabel  = "Cancel",
            bool   showCancel   = true,
            Action onConfirm    = null,
            Action onCancel     = null,
            Sprite icon         = null)
        {
            Initialize();

            // Clear stale callbacks before registering new ones.
            OnConfirm = null;
            OnCancel  = null;
            if (onConfirm != null) OnConfirm += onConfirm;
            if (onCancel  != null) OnCancel  += onCancel;

            if (_titleText   != null) _titleText.text   = title ?? string.Empty;
            if (_messageText != null) _messageText.text = message ?? string.Empty;

            if (_iconImage != null)
            {
                _iconImage.sprite = icon;
                _iconImage.gameObject.SetActive(icon != null);
            }

            _confirmButton?.SetText(confirmLabel);
            _cancelButton?.SetText(cancelLabel);
            SetButtonLabel(_confirmUnityButton, confirmLabel);
            SetButtonLabel(_cancelUnityButton, cancelLabel);

            if (_cancelButton != null) _cancelButton.gameObject.SetActive(showCancel);
            if (_cancelUnityButton != null) _cancelUnityButton.gameObject.SetActive(showCancel);
        }

        public void InvokeConfirmForTesting() => HandleConfirm();
        public void InvokeCancelForTesting()  => HandleCancel();

        protected override void OnScreenClose()
        {
            OnConfirm = null;
            OnCancel  = null;
            _ownerNavigator = null;
        }

        protected override void OnScreenDispose()
        {
            OnConfirm = null;
            OnCancel  = null;
            _ownerNavigator = null;
        }

        private void HandleConfirm()
        {
            var cb  = OnConfirm;
            var nav = _ownerNavigator ?? ScreenNavigator.Instance;
            OnConfirm = null;
            OnCancel  = null;
            _ownerNavigator = null;

            // Close through the owning navigator before invoking callback (supports chained modals).
            if (nav != null && nav.IsModalOpen)
                nav.CloseModal(this);
            else
                Close();

            cb?.Invoke();
        }

        private void HandleCancel()
        {
            var cb  = OnCancel;
            var nav = _ownerNavigator ?? ScreenNavigator.Instance;
            OnConfirm = null;
            OnCancel  = null;
            _ownerNavigator = null;

            if (nav != null && nav.IsModalOpen)
                nav.CloseModal(this);
            else
                Close();

            cb?.Invoke();
        }

        private static void SetButtonLabel(Button btn, string text)
        {
            if (btn == null) return;
            var label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = text;
        }
    }
}
