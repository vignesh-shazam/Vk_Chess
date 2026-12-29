using UnityEngine;
using UnityEngine.UI;

namespace VKing.UI
{
    /// <summary>
    /// Full-bleed screen background container meant to sit outside SafeAreaFitter
    /// so dark/art backdrops fill notched and ultra-wide landscape displays cleanly.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class VKingBackgroundContainer : MonoBehaviour
    {
        [SerializeField] private Image            _backgroundImage;
        [SerializeField] private AspectRatioFitter _aspectFitter;

        private void Awake()
        {
            StretchFullScreen();
            if (_backgroundImage == null) _backgroundImage = GetComponent<Image>();
            if (_backgroundImage != null) _backgroundImage.raycastTarget = false;
        }

        public void SetBackground(Sprite sprite, Color tint, float aspectRatio = 0f)
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.sprite = sprite;
                _backgroundImage.color = tint;
                _backgroundImage.raycastTarget = false;
            }
            if (_aspectFitter != null && aspectRatio > 0f)
            {
                _aspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                _aspectFitter.aspectRatio = aspectRatio;
            }
        }

        private void StretchFullScreen()
        {
            var rt = GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }
    }
}
