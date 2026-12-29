using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Reusable styled panel container with optional gold border tint and visibility helpers.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class VKingPanel : MonoBehaviour
    {
        [SerializeField] private Image _background;
        [SerializeField] private Image _border;
        [SerializeField] private bool  _useGoldBorder;

        public bool IsVisible => gameObject.activeSelf;

        private void Awake()
        {
            if (_background == null) _background = GetComponent<Image>();
            ApplyStyle();
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        public void SetGoldBorder(bool gold)
        {
            _useGoldBorder = gold;
            ApplyStyle();
        }

        private void ApplyStyle()
        {
            if (_border != null)
                _border.color = _useGoldBorder ? DS.BorderGold : DS.Border;
        }
    }
}
