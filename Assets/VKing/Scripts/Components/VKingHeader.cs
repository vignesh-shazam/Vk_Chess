using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable screen header bar with title, Back button, and optional right action button.
    /// Automatically routes Back clicks through the owning UIScreen.NavigateBack() and cleans up listeners.
    /// </summary>
    public class VKingHeader : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private Button          _backButton;
        [SerializeField] private Button          _actionButton;
        [SerializeField] private Image           _actionIcon;
        [SerializeField] private UIScreen        _ownerScreen;

        private Action _customBackAction;
        private Action _actionCallback;

        public string Title => _titleText != null ? _titleText.text : string.Empty;

        private void Awake()
        {
            if (_ownerScreen == null) _ownerScreen = GetComponentInParent<UIScreen>();
            BindListeners();
        }

        private void OnDestroy()
        {
            UnbindListeners();
            _customBackAction = null;
            _actionCallback = null;
        }

        public void Configure(string title, bool showBack = true, Action onBack = null,
                              Sprite actionIcon = null, Action onAction = null)
        {
            if (_titleText != null) _titleText.text = title ?? string.Empty;
            _customBackAction = onBack;
            _actionCallback = onAction;

            if (_backButton != null) _backButton.gameObject.SetActive(showBack);
            if (_actionButton != null) _actionButton.gameObject.SetActive(onAction != null);
            if (_actionIcon != null)
            {
                _actionIcon.sprite = actionIcon;
                _actionIcon.gameObject.SetActive(actionIcon != null);
            }

            BindListeners();
        }

        public void SetTitle(string title)
        {
            if (_titleText != null) _titleText.text = title ?? string.Empty;
        }

        private void BindListeners()
        {
            if (_backButton != null)
            {
                _backButton.onClick.RemoveListener(HandleBackClicked);
                _backButton.onClick.AddListener(HandleBackClicked);
            }
            if (_actionButton != null)
            {
                _actionButton.onClick.RemoveListener(HandleActionClicked);
                _actionButton.onClick.AddListener(HandleActionClicked);
            }
        }

        private void UnbindListeners()
        {
            if (_backButton != null) _backButton.onClick.RemoveListener(HandleBackClicked);
            if (_actionButton != null) _actionButton.onClick.RemoveListener(HandleActionClicked);
        }

        private void HandleBackClicked()
        {
            if (_customBackAction != null)
            {
                _customBackAction.Invoke();
                return;
            }
            if (_ownerScreen != null) _ownerScreen.NavigateBack();
            else ScreenNavigator.Instance?.Back();
        }

        private void HandleActionClicked() => _actionCallback?.Invoke();
    }
}
