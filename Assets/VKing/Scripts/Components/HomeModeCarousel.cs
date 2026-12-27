using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VKing.UI.Components
{
    /// <summary>
    /// Infinite looping 5-card game mode carousel for the Home Dashboard.
    /// - Initially centered on index 0 (Online Chess).
    /// - Supports swipe left/right and tap-to-center / tap-to-launch.
    /// - No left/right arrow buttons.
    /// - Animates scale, position, alpha, and pagination dots smoothly.
    /// </summary>
    public class HomeModeCarousel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Serializable]
        public class ModeCardEntry
        {
            public string        ModeId;
            public RectTransform Rect;
            public CanvasGroup   CanvasGroup;
            public Image         Background;
            public GameObject    PopularBadge;
            public GameObject    DescriptionObj;
        }

        [Header("Cards & Dots (wired by VKChessScreenFactory)")]
        [SerializeField] private ModeCardEntry[] _cards;
        [SerializeField] private Image[]         _dots;

        [Header("Sprites")]
        [SerializeField] private Sprite _selectedCardSprite;
        [SerializeField] private Sprite _unselectedCardSprite;

        [Header("Colors")]
        [SerializeField] private Color _dotActiveColor   = new Color(0.95f, 0.76f, 0.29f, 1f);
        [SerializeField] private Color _dotInactiveColor = new Color(0.45f, 0.48f, 0.58f, 0.65f);

        [Header("Layout")]
        [SerializeField] private float _adjacentSpacing = 365f;
        [SerializeField] private float _farSpacing      = 660f;
        [SerializeField] private float _snapSpeed       = 10f;

        private int   _selectedIndex = 0;   // Online Chess initially centered
        private float _scrollOffset  = 0f;  // continuous index offset
        private float _dragStartOffset;
        private bool  _isDragging;

        public int SelectedIndex => _selectedIndex;
        public event Action<string> OnModeLaunched;

        private void OnEnable()
        {
            _selectedIndex = 0;
            _scrollOffset  = 0f;
            ApplyVisuals(immediate: true);
        }

        private void Update()
        {
            if (_cards == null || _cards.Length == 0 || _isDragging) return;

            float target = _selectedIndex;
            float diff = Mathf.DeltaAngle(_scrollOffset * (360f / _cards.Length),
                                          target * (360f / _cards.Length)) / (360f / _cards.Length);

            if (Mathf.Abs(diff) > 0.001f)
            {
                _scrollOffset += diff * Mathf.Min(1f, Time.unscaledDeltaTime * _snapSpeed);
                ApplyVisuals(immediate: false);
            }
            else if (!Mathf.Approximately(_scrollOffset, target))
            {
                _scrollOffset = target;
                ApplyVisuals(immediate: true);
            }
        }

        public void OnCardTapped(int index)
        {
            if (_cards == null || index < 0 || index >= _cards.Length) return;

            if (index == _selectedIndex)
            {
                OnModeLaunched?.Invoke(_cards[index].ModeId);
            }
            else
            {
                _selectedIndex = index;
                UpdateDots();
            }
        }

        public void SelectIndex(int index)
        {
            if (_cards == null || _cards.Length == 0) return;
            _selectedIndex = ((index % _cards.Length) + _cards.Length) % _cards.Length;
            UpdateDots();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _isDragging      = true;
            _dragStartOffset = _scrollOffset;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_cards == null || _cards.Length == 0) return;
            float deltaCards = -(eventData.position.x - eventData.pressPosition.x) / _adjacentSpacing;
            _scrollOffset = _dragStartOffset + deltaCards;
            ApplyVisuals(immediate: false);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            if (_cards == null || _cards.Length == 0) return;

            float swipeDelta = eventData.position.x - eventData.pressPosition.x;
            int count = _cards.Length;
            int rounded = Mathf.RoundToInt(_scrollOffset);

            // Assist quick flicks
            if (rounded == _selectedIndex && Mathf.Abs(swipeDelta) > 55f)
                rounded += swipeDelta < 0 ? 1 : -1;

            _selectedIndex = ((rounded % count) + count) % count;
            UpdateDots();
        }

        private void ApplyVisuals(bool immediate)
        {
            if (_cards == null || _cards.Length == 0) return;
            int n = _cards.Length;

            for (int i = 0; i < n; i++)
            {
                var card = _cards[i];
                if (card == null || card.Rect == null) continue;

                // Wrap shortest circular distance into [-n/2, +n/2]
                float d = (i - _scrollOffset) % n;
                if (d >  n * 0.5f) d -= n;
                if (d < -n * 0.5f) d += n;
                float absD = Mathf.Abs(d);

                // Position X
                float x = absD <= 1f
                    ? d * _adjacentSpacing
                    : Mathf.Sign(d) * (_adjacentSpacing + (absD - 1f) * (_farSpacing - _adjacentSpacing));
                card.Rect.anchoredPosition = new Vector2(x, 0f);

                // Scale & Alpha
                float scale = absD <= 1f
                    ? Mathf.Lerp(1.0f, 0.78f, absD)
                    : Mathf.Lerp(0.78f, 0.62f, Mathf.Clamp01(absD - 1f));
                card.Rect.localScale = Vector3.one * scale;

                if (card.CanvasGroup != null)
                {
                    card.CanvasGroup.alpha = absD <= 1f
                        ? Mathf.Lerp(1.0f, 0.88f, absD)
                        : Mathf.Lerp(0.88f, 0.40f, Mathf.Clamp01(absD - 1f));
                }

                bool isCenter = absD < 0.45f;
                if (card.Background != null)
                {
                    Sprite targetSprite = isCenter ? _selectedCardSprite : _unselectedCardSprite;
                    if (targetSprite != null) card.Background.sprite = targetSprite;
                }
                if (card.PopularBadge != null)   card.PopularBadge.SetActive(isCenter);
                if (card.DescriptionObj != null) card.DescriptionObj.SetActive(isCenter);
            }

            // Ensure center card renders on top of side cards
            int topIdx = ((Mathf.RoundToInt(_scrollOffset) % n) + n) % n;
            for (int i = 0; i < n; i++)
            {
                if (i == topIdx) continue;
                _cards[i]?.Rect?.SetAsFirstSibling();
            }
            _cards[topIdx]?.Rect?.SetAsLastSibling();

            if (immediate) UpdateDots();
        }

        private void UpdateDots()
        {
            if (_dots == null) return;
            for (int i = 0; i < _dots.Length; i++)
            {
                if (_dots[i] == null) continue;
                bool active = i == _selectedIndex;
                _dots[i].color = active ? _dotActiveColor : _dotInactiveColor;
                _dots[i].rectTransform.localScale = active ? new Vector3(1.25f, 1.25f, 1f) : Vector3.one;
            }
        }
    }
}
