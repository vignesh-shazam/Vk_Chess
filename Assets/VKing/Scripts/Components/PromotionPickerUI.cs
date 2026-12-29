using System;
using UnityEngine;
using UnityEngine.UI;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace VKing.UI
{
    /// <summary>
    /// Reusable 4-choice pawn promotion dialog (Queen, Rook, Bishop, Knight).
    /// Subscribes to PromotionRequestedEvent and routes selection through GameStateManager.
    /// Does not modify chess engine internal state directly.
    /// </summary>
    public class PromotionPickerUI : MonoBehaviour
    {
        [SerializeField] private GameObject       _panel;
        [SerializeField] private Button           _queenButton;
        [SerializeField] private Button           _rookButton;
        [SerializeField] private Button           _bishopButton;
        [SerializeField] private Button           _knightButton;
        [SerializeField] private Button           _cancelButton;
        [SerializeField] private GameStateManager _gameStateManager;

        private Action<ChessPieceType> _onPieceSelected;

        public bool IsOpen => _panel != null ? _panel.activeSelf : gameObject.activeSelf;

        private void Awake()
        {
            if (_gameStateManager == null)
                _gameStateManager = FindAnyObjectByType<GameStateManager>();
            Bind();
            SetPanelActive(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PromotionRequestedEvent>(OnPromotionRequested);
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PromotionRequestedEvent>(OnPromotionRequested);
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
        }

        private void OnDestroy()
        {
            Unbind();
            _onPieceSelected = null;
        }

        public void Open(Action<ChessPieceType> onSelected = null)
        {
            _onPieceSelected = onSelected;
            Bind();
            SetPanelActive(true);
        }

        public void Close()
        {
            _onPieceSelected = null;
            SetPanelActive(false);
        }

        public void ChoosePiece(ChessPieceType piece)
        {
            if (piece != ChessPieceType.Queen &&
                piece != ChessPieceType.Rook &&
                piece != ChessPieceType.Bishop &&
                piece != ChessPieceType.Knight)
            {
                Debug.LogWarning($"[PromotionPickerUI] Invalid promotion piece: {piece}");
                return;
            }

            var callback = _onPieceSelected;
            Close();

            if (callback != null)
            {
                callback.Invoke(piece);
                return;
            }

            _gameStateManager?.SelectPromotion(piece);
        }

        public void Cancel()
        {
            Close();
            _gameStateManager?.CancelPromotion();
        }

        private void OnPromotionRequested(PromotionRequestedEvent _) => Open(null);
        private void OnGameEnded(GameEndedEvent _) => Close();

        private void ChooseQueen()  => ChoosePiece(ChessPieceType.Queen);
        private void ChooseRook()   => ChoosePiece(ChessPieceType.Rook);
        private void ChooseBishop() => ChoosePiece(ChessPieceType.Bishop);
        private void ChooseKnight() => ChoosePiece(ChessPieceType.Knight);

        private void Bind()
        {
            BindBtn(_queenButton,  ChooseQueen);
            BindBtn(_rookButton,   ChooseRook);
            BindBtn(_bishopButton, ChooseBishop);
            BindBtn(_knightButton, ChooseKnight);
            BindBtn(_cancelButton, Cancel);
        }

        private void Unbind()
        {
            UnbindBtn(_queenButton,  ChooseQueen);
            UnbindBtn(_rookButton,   ChooseRook);
            UnbindBtn(_bishopButton, ChooseBishop);
            UnbindBtn(_knightButton, ChooseKnight);
            UnbindBtn(_cancelButton, Cancel);
        }

        private static void BindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b == null) return;
            b.onClick.RemoveListener(a);
            b.onClick.AddListener(a);
        }

        private static void UnbindBtn(Button b, UnityEngine.Events.UnityAction a)
        {
            if (b == null) return;
            b.onClick.RemoveListener(a);
        }

        private void SetPanelActive(bool active)
        {
            if (_panel != null) _panel.SetActive(active);
            else gameObject.SetActive(active);
        }
    }
}
