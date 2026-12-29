using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;
using ChessRealms.Data;

namespace ChessRealms.Board
{
    /// <summary>
    /// Owns the 8×8 grid of BoardSquareView objects.
    /// - Translates between algebraic chess coordinates and Unity world-space.
    /// - Manages square highlight state (selected, legal move, last move, check).
    /// - Applies board theme materials at runtime.
    /// - Publishes SquareSelectedEvent on tap/click via child BoardSquareView.
    ///
    /// Phase 03: full board geometry, theme switching, last-move and check highlights.
    /// Phase 04: animation system will read SquareToWorld() for arc destinations.
    /// </summary>
    public class BoardController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Constants
        // ------------------------------------------------------------------ //
        public const int BoardSize = 8;

        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [Header("Board Geometry")]
        [Tooltip("Distance between square centres in world units")]
        [SerializeField] private float _squareSize = 1f;

        [Tooltip("World-space position of square a1 centre (white's bottom-left)")]
        [SerializeField] private Vector3 _a1WorldPosition = new(-3.5f, 0f, -3.5f);

        [Header("Prefab")]
        [SerializeField] private BoardSquareView _squareViewPrefab;

        [Header("Default Materials (overridden by theme)")]
        [SerializeField] private Material _defaultLightMaterial;
        [SerializeField] private Material _defaultDarkMaterial;

        [Header("Highlight Materials")]
        [SerializeField] private Material _highlightSelectMaterial;
        [SerializeField] private Material _highlightLegalMoveMaterial;
        [SerializeField] private Material _highlightLastMoveMaterial;
        [SerializeField] private Material _highlightCheckMaterial;

        [Header("Board Border")]
        [Tooltip("Optional border/frame mesh around the 8x8 grid")]
        [SerializeField] private GameObject _boardBorderObject;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private readonly BoardSquareView[,] _squareViews =
            new BoardSquareView[BoardSize, BoardSize];
        private IChessEngine _engine;

        private BoardSquare _lastMoveFrom = BoardSquare.Invalid;
        private BoardSquare _lastMoveTo   = BoardSquare.Invalid;
        private BoardSquare _checkSquare  = BoardSquare.Invalid;

        // Flip: when true the board is rotated so Black plays from bottom.
        private bool _isFlipped;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void OnEnable()
        {
            EventBus.Subscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Subscribe<SquareDeselectedEvent>(OnSquareDeselected);
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMove);
            EventBus.Subscribe<CheckEvent>(OnCheck);
            EventBus.Subscribe<GameStartedEvent>(OnGameStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Unsubscribe<SquareDeselectedEvent>(OnSquareDeselected);
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMove);
            EventBus.Unsubscribe<CheckEvent>(OnCheck);
            EventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
        }

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(IChessEngine engine)
        {
            _engine = engine;
            BuildBoard(_defaultLightMaterial, _defaultDarkMaterial);
        }

        // ------------------------------------------------------------------ //
        //  Coordinate mapping
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Convert a chess square to its world-space centre.
        /// Accounts for board flip when black is playing from bottom.
        /// </summary>
        public Vector3 SquareToWorld(BoardSquare sq)
        {
            int f = _isFlipped ? (7 - sq.File) : sq.File;
            int r = _isFlipped ? (7 - sq.Rank) : sq.Rank;
            return _a1WorldPosition + new Vector3(f * _squareSize, 0f, r * _squareSize);
        }

        /// <summary>Convert a world-space position to the nearest chess square.</summary>
        public BoardSquare WorldToSquare(Vector3 worldPos)
        {
            var local = worldPos - _a1WorldPosition;
            int f = Mathf.RoundToInt(local.x / _squareSize);
            int r = Mathf.RoundToInt(local.z / _squareSize);
            if (_isFlipped) { f = 7 - f; r = 7 - r; }
            return new BoardSquare(f, r);
        }

        /// <summary>
        /// Centre of the entire board in world space (used for camera framing).
        /// </summary>
        public Vector3 BoardCentre =>
            _a1WorldPosition + new Vector3(3.5f * _squareSize, 0f, 3.5f * _squareSize);

        // ------------------------------------------------------------------ //
        //  Board flip
        // ------------------------------------------------------------------ //

        public void SetFlipped(bool flipped)
        {
            if (_isFlipped == flipped) return;
            _isFlipped = flipped;
            // Reposition all existing square views to reflect the new orientation.
            for (int file = 0; file < BoardSize; file++)
                for (int rank = 0; rank < BoardSize; rank++)
                    _squareViews[file, rank].transform.position =
                        SquareToWorld(new BoardSquare(file, rank));
        }

        // ------------------------------------------------------------------ //
        //  Theme application
        // ------------------------------------------------------------------ //

        public void ApplyTheme(BoardThemeData theme)
        {
            if (theme == null) return;

            var light = theme.LightSquareMaterial != null ? theme.LightSquareMaterial : _defaultLightMaterial;
            var dark  = theme.DarkSquareMaterial  != null ? theme.DarkSquareMaterial  : _defaultDarkMaterial;

            for (int f = 0; f < BoardSize; f++)
            {
                for (int r = 0; r < BoardSize; r++)
                {
                    bool isLight = ChessRealms.Chess.Engine.ChessBoard.IsLightSquare(f, r);
                    _squareViews[f, r].SetBaseMaterial(isLight ? light : dark);
                }
            }

            if (_boardBorderObject != null && theme.BorderMaterial != null)
            {
                var br = _boardBorderObject.GetComponent<Renderer>();
                if (br != null) br.material = theme.BorderMaterial;
            }

            // Re-apply any active highlights on top of new base materials.
            RefreshHighlights();
        }

        // ------------------------------------------------------------------ //
        //  Highlight queries
        // ------------------------------------------------------------------ //

        public BoardSquare LastMoveFrom => _lastMoveFrom;
        public BoardSquare LastMoveTo   => _lastMoveTo;

        // ------------------------------------------------------------------ //
        //  Board construction
        // ------------------------------------------------------------------ //

        private void BuildBoard(Material lightMat, Material darkMat)
        {
            foreach (Transform child in transform)
                Destroy(child.gameObject);

            for (int file = 0; file < BoardSize; file++)
            {
                for (int rank = 0; rank < BoardSize; rank++)
                {
                    var sq  = new BoardSquare(file, rank);
                    bool isLight = ChessRealms.Chess.Engine.ChessBoard.IsLightSquare(file, rank);

                    var view = Instantiate(
                        _squareViewPrefab,
                        SquareToWorld(sq),
                        Quaternion.identity,
                        transform);

                    view.name = sq.Algebraic;
                    view.Initialize(sq, isLight ? lightMat : darkMat);
                    view.SetHighlightMaterials(
                        _highlightSelectMaterial,
                        _highlightLegalMoveMaterial,
                        _highlightLastMoveMaterial,
                        _highlightCheckMaterial);

                    _squareViews[file, rank] = view;
                }
            }
        }

        // ------------------------------------------------------------------ //
        //  Highlight management
        // ------------------------------------------------------------------ //

        private void ClearSelectionHighlights()
        {
            for (int f = 0; f < BoardSize; f++)
                for (int r = 0; r < BoardSize; r++)
                {
                    var h = _squareViews[f, r].CurrentHighlight;
                    if (h == HighlightType.Selected || h == HighlightType.LegalMove)
                        _squareViews[f, r].SetHighlight(HighlightType.None);
                }
            RefreshPersistentHighlights();
        }

        private void RefreshPersistentHighlights()
        {
            if (_lastMoveFrom.IsValid)
                _squareViews[_lastMoveFrom.File, _lastMoveFrom.Rank]
                    .SetHighlight(HighlightType.LastMove);
            if (_lastMoveTo.IsValid)
                _squareViews[_lastMoveTo.File, _lastMoveTo.Rank]
                    .SetHighlight(HighlightType.LastMove);
            if (_checkSquare.IsValid)
                _squareViews[_checkSquare.File, _checkSquare.Rank]
                    .SetHighlight(HighlightType.Check);
        }

        private void RefreshHighlights()
        {
            ClearSelectionHighlights();
        }

        private void ClearAllHighlights()
        {
            for (int f = 0; f < BoardSize; f++)
                for (int r = 0; r < BoardSize; r++)
                    _squareViews[f, r].SetHighlight(HighlightType.None);
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnGameStarted(GameStartedEvent _)
        {
            _lastMoveFrom = BoardSquare.Invalid;
            _lastMoveTo   = BoardSquare.Invalid;
            _checkSquare  = BoardSquare.Invalid;
            ClearAllHighlights();
        }

        private void OnSquareSelected(SquareSelectedEvent evt)
        {
            if (_engine == null) return;
            ClearSelectionHighlights();

            var sq = evt.Square;
            if (!sq.IsValid) return;

            _squareViews[sq.File, sq.Rank].SetHighlight(HighlightType.Selected);

            var destinations = _engine.GetLegalDestinations(sq);
            foreach (var dest in destinations)
                _squareViews[dest.File, dest.Rank].SetHighlight(HighlightType.LegalMove);
        }

        private void OnSquareDeselected(SquareDeselectedEvent _) => ClearSelectionHighlights();

        private void OnPieceMove(PieceMoveEvent evt)
        {
            ClearAllHighlights();
            _lastMoveFrom = evt.Move.From;
            _lastMoveTo   = evt.Move.To;
            _checkSquare  = BoardSquare.Invalid;
            RefreshPersistentHighlights();
        }

        private void OnCheck(CheckEvent evt)
        {
            if (_engine == null) return;
            // Find the king square for the player in check.
            for (int f = 0; f < BoardSize; f++)
            {
                for (int r = 0; r < BoardSize; r++)
                {
                    var sq    = new BoardSquare(f, r);
                    var piece = _engine.GetPiece(sq);
                    if (piece.Type == ChessPieceType.King && piece.Color == evt.PlayerInCheck)
                    {
                        _checkSquare = sq;
                        _squareViews[f, r].SetHighlight(HighlightType.Check);
                        return;
                    }
                }
            }
        }
    }

    public enum HighlightType { None, Selected, LegalMove, LastMove, Check }
}
