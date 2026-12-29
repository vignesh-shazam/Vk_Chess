using UnityEngine;

namespace VKing.UI.Components
{
    /// <summary>
    /// Adjusts a RectTransform's anchors to stay within Screen.safeArea
    /// (notches, rounded corners, and gesture bars on Android devices).
    /// Full-bleed background images should live outside this fitted container.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool _applyLeft   = true;
        [SerializeField] private bool _applyRight  = true;
        [SerializeField] private bool _applyTop    = true;
        [SerializeField] private bool _applyBottom = true;

        private RectTransform _rectTransform;
        private Rect          _lastSafeArea;
        private Vector2Int    _lastScreenSize;
        private ScreenOrientation _lastOrientation;

        public Vector2 AppliedAnchorMin => _rectTransform != null ? _rectTransform.anchorMin : Vector2.zero;
        public Vector2 AppliedAnchorMax => _rectTransform != null ? _rectTransform.anchorMax : Vector2.one;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplyIfChanged(force: true);
        }

        private void OnEnable()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            ApplyIfChanged(force: true);
        }

        private void Update()
        {
            ApplyIfChanged(force: false);
        }

        public void ApplyIfChanged(bool force)
        {
            if (_rectTransform == null) return;

            var safeArea = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            var orientation = Screen.orientation;

            if (!force &&
                safeArea == _lastSafeArea &&
                screenSize == _lastScreenSize &&
                orientation == _lastOrientation)
            {
                return;
            }

            _lastSafeArea = safeArea;
            _lastScreenSize = screenSize;
            _lastOrientation = orientation;

            ApplyRect(safeArea, screenSize.x, screenSize.y);
        }

        public void ApplyRect(Rect safeArea, int screenWidth, int screenHeight)
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            ComputeNormalizedAnchors(safeArea, screenWidth, screenHeight, out var min, out var max);

            if (!_applyLeft)   min.x = 0f;
            if (!_applyBottom) min.y = 0f;
            if (!_applyRight)  max.x = 1f;
            if (!_applyTop)    max.y = 1f;

            _rectTransform.anchorMin = min;
            _rectTransform.anchorMax = max;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Pure, device-independent calculation converting pixel safe area into normalized anchors.
        /// Safe to unit test directly in EditMode.
        /// </summary>
        public static void ComputeNormalizedAnchors(
            Rect safeArea, int screenWidth, int screenHeight,
            out Vector2 anchorMin, out Vector2 anchorMax)
        {
            if (screenWidth <= 0 || screenHeight <= 0 || safeArea.width <= 0f || safeArea.height <= 0f)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
                return;
            }

            float minX = Mathf.Clamp01(safeArea.xMin / screenWidth);
            float minY = Mathf.Clamp01(safeArea.yMin / screenHeight);
            float maxX = Mathf.Clamp01(safeArea.xMax / screenWidth);
            float maxY = Mathf.Clamp01(safeArea.yMax / screenHeight);

            if (maxX <= minX || maxY <= minY)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
                return;
            }

            anchorMin = new Vector2(minX, minY);
            anchorMax = new Vector2(maxX, maxY);
        }
    }
}
