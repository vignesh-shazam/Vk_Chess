using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable confirmation/info modal dialog.
    /// Configure title, message, and button labels at runtime.
    /// Extend for custom modals by subclassing UIScreen.
    /// </summary>
    public class VKingModal : UIScreen
    {
        [Header("Modal UI")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _messageText;
        [SerializeField] private VKingButton     _confirmButton;
        [SerializeField] private VKingButton     _cancelButton;
        [SerializeField] private Image           _iconImage;

        public event Action OnConfirm;
        public event Action OnCancel;

        protected override void Awake()
        {
            base.Awake();
            _confirmButton?.OnClick.Equals(null);  // subscribe in Configure()
            _cancelButton?.OnClick.Equals(null);
        }

        /// <summary>Configure and show the modal in one call.</summary>
        public void Configure(string title, string message,
                              string confirmLabel = "Confirm",
                              string cancelLabel  = "Cancel",
                              bool   showCancel   = true)
        {
            if (_titleText   != null) _titleText.text   = title;
            if (_messageText != null) _messageText.text = message;

            _confirmButton?.SetText(confirmLabel);
            _cancelButton?.SetText(cancelLabel);
            if (_cancelButton != null) _cancelButton.gameObject.SetActive(showCancel);

            // Wire buttons fresh each time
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
        }

        private void HandleConfirm()
        {
            OnConfirm?.Invoke();
            ScreenNavigator.Instance?.CloseModal();
        }

        private void HandleCancel()
        {
            OnCancel?.Invoke();
            ScreenNavigator.Instance?.CloseModal();
        }
    }
}
