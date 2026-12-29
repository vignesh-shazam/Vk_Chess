using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VKing.UI.Components
{
    /// <summary>
    /// Infinite looping game mode carousel for the Home Dashboard.
    /// - Binds card Button.onClick listeners at runtime (never relies on Editor AddListener).
    /// - Scales drag deltas by Canvas.scaleFactor for consistent behavior across resolutions.
    /// - Reorders sibling indices only when the centered card actually changes.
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

        private int   _selectedIndex;
        private int   _lastTopIndex = -1;
        private float _scrollOffset;
        private float _dragStartOffset;
        private bool  _isDragging;
        private bool  _dragMoved;
        private bool  _listenersBound;
        private Canvas _parentCanvas;
        private Button[] _cardButtons;
        private UnityEngine.Events.UnityAction[] _cardHandlers;

        public int SelectedIndex => _selectedIndex;
        public event Action<string> OnModeLaunched;

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();
            BindCardButtons();
            ApplyVisuals(immediate: true);
        }

        private void OnEnable()
        {
            if (_parentCanvas == null) _parentCanvas = GetComponentInParent<Canvas>();
            BindCardButtons();
            _scrollOffset = _selectedIndex;
            ApplyVisuals(immediate: true);
        }

        private void OnDestroy()
        {
            UnbindCardButtons();
            OnModeLaunched = null;
        }

        private void BindCardButtons()
        {
            if (_listenersBound || _cards == null || _cards.Length == 0) return;
            _listenersBound = true;
            _cardButtons = new Button[_cards.Length];
            _cardHandlers = new UnityEngine.Events.UnityAction[_cards.Length];

            for (int i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                if (card == null || card.Rect == null) continue;
                var btn = card.Rect.GetComponent<Button>();
                if (btn == null) continue;
                int capturedIdx = i;
                UnityEngine.Events.UnityAction handler = () =>
                {
                    if (_dragMoved) return;
                    OnCardTapped(capturedIdx);
                };
                _cardButtons[i] = btn;
                _cardHandlers[i] = handler;
                btn.onClick.RemoveListener(handler);
                btn.onClick.AddListener(handler);
            }
        }

        private void UnbindCardButtons()
        {
            if (!_listenersBound) return;
            _listenersBound = false;
            if (_cardButtons != null && _cardHandlers != null)
            {
                for (int i = 0; i < _cardButtons.Length; i++)
                    if (_cardButtons[i] != null && _cardHandlers[i] != null)
                        _cardButtons[i].onClick.RemoveListener(_cardHandlers[i]);
            }
            _cardButtons = null;
            _cardHandlers = null;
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
            _isDragging = true;
            _dragMoved = false;
            _dragStartOffset = _scrollOffset;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_cards == null || _cards.Length == 0) return;
            float scale = (_parentCanvas != null && _parentCanvas.scaleFactor > 0f)
                ? _parentCanvas.scaleFactor : 1f;
            float pxDelta = (eventData.position.x - eventData.pressPosition.x) / scale;
            if (Mathf.Abs(pxDelta) > 12f) _dragMoved = true;

            float deltaCards = -pxDelta / Mathf.Max(1f, _adjacentSpacing);
            _scrollOffset = _dragStartOffset + deltaCards;
            ApplyVisuals(immediate: false);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
            if (_cards == null || _cards.Length == 0) return;

            float scale = (_parentCanvas != null && _parentCanvas.scaleFactor > 0f)
                ? _parentCanvas.scaleFactor : 1f;
            float swipeDelta = (eventData.position.x - eventData.pressPosition.x) / scale;
            int count = _cards.Length;
            int rounded = Mathf.RoundToInt(_scrollOffset);

            if (rounded == _selectedIndex && Mathf.Abs(swipeDelta) > 55f)
                rounded += swipeDelta < 0 ? 1 : -1;

            _selectedIndex = ((rounded % count) + count) % count;
            UpdateDots();
            _dragMoved = false;
        }

        private void ApplyVisuals(bool immediate)
        {
            if (_cards == null || _cards.Length == 0) return;
            int n = _cards.Length;

            for (int i = 0; i < n; i++)
            {
                var card = _cards[i];
                if (card == null || card.Rect == null) continue;

                float d = (i - _scrollOffset) % n;
                while (d >  n * 0.5f) d -= n;
                while (d < -n * 0.5f) d += n;
                float absD = Mathf.Abs(d);

                float x = absD <= 1f
                    ? d * _adjacentSpacing
                    : Mathf.Sign(d) * (_adjacentSpacing + (absD - 1f) * (_farSpacing - _adjacentSpacing));
                card.Rect.anchoredPosition = new Vector2(x, 0f);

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

            int topIdx = ((Mathf.RoundToInt(_scrollOffset) % n) + n) % n;
            if (immediate || topIdx != _lastTopIndex)
            {
                _lastTopIndex = topIdx;
                for (int i = 0; i < n; i++)
                {
                    if (i == topIdx) continue;
                    _cards[i]?.Rect?.SetAsFirstSibling();
                }
                _cards[topIdx]?.Rect?.SetAsLastSibling();
            }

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
