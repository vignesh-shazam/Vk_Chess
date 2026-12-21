using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace ChessRealms.Board
{
    /// <summary>
    /// Owns the 8×8 grid of BoardSquareView objects. Translates between
    /// algebraic chess coordinates and Unity world-space positions.
    /// Highlights legal move destinations on square selection events.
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

        [Tooltip("World origin of square a1 (bottom-left from white's perspective)")]
        [SerializeField] private Vector3 _a1WorldPosition = Vector3.zero;

        [Header("Square Visuals")]
        [SerializeField] private BoardSquareView _squareViewPrefab;
        [SerializeField] private Material _lightSquareMaterial;
        [SerializeField] private Material _darkSquareMaterial;
        [SerializeField] private Material _highlightMoveMaterial;
        [SerializeField] private Material _highlightSelectMaterial;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private BoardSquareView[,] _squareViews = new BoardSquareView[BoardSize, BoardSize];
        private IChessEngine _engine;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void OnEnable()
        {
            EventBus.Subscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Subscribe<SquareDeselectedEvent>(OnSquareDeselected);
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMove);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SquareSelectedEvent>(OnSquareSelected);
            EventBus.Unsubscribe<SquareDeselectedEvent>(OnSquareDeselected);
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMove);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public void Initialize(IChessEngine engine)
        {
            _engine = engine;
            BuildBoard();
        }

        /// <summary>Convert algebraic square to world-space centre position.</summary>
        public Vector3 SquareToWorld(BoardSquare sq)
        {
            return _a1WorldPosition + new Vector3(sq.File * _squareSize, 0f, sq.Rank * _squareSize);
        }

        /// <summary>Find the nearest square to a world-space position.</summary>
        public BoardSquare WorldToSquare(Vector3 worldPos)
        {
            var local = worldPos - _a1WorldPosition;
            int file = Mathf.RoundToInt(local.x / _squareSize);
            int rank = Mathf.RoundToInt(local.z / _squareSize);
            return new BoardSquare(file, rank);
        }

        // ------------------------------------------------------------------ //
        //  Board construction
        // ------------------------------------------------------------------ //

        private void BuildBoard()
        {
            // Clear existing views if re-initializing.
            foreach (Transform child in transform)
                Destroy(child.gameObject);

            for (int file = 0; file < BoardSize; file++)
            {
                for (int rank = 0; rank < BoardSize; rank++)
                {
                    var sq = new BoardSquare(file, rank);
                    var view = Instantiate(_squareViewPrefab, SquareToWorld(sq), Quaternion.identity, transform);
                    view.name = sq.Algebraic;
                    view.Initialize(sq, (file + rank) % 2 == 0 ? _lightSquareMaterial : _darkSquareMaterial);
                    _squareViews[file, rank] = view;
                }
            }
        }

        // ------------------------------------------------------------------ //
        //  Highlight management
        // ------------------------------------------------------------------ //

        private void ClearAllHighlights()
        {
            for (int f = 0; f < BoardSize; f++)
                for (int r = 0; r < BoardSize; r++)
                    _squareViews[f, r].SetHighlight(HighlightType.None);
        }

        private void OnSquareSelected(SquareSelectedEvent evt)
        {
            if (_engine == null) return;
            ClearAllHighlights();

            var sq = evt.Square;
            if (!sq.IsValid) return;

            _squareViews[sq.File, sq.Rank].SetHighlight(HighlightType.Selected);

            var destinations = _engine.GetLegalDestinations(sq);
            foreach (var dest in destinations)
                _squareViews[dest.File, dest.Rank].SetHighlight(HighlightType.LegalMove);
        }

        private void OnSquareDeselected(SquareDeselectedEvent _) => ClearAllHighlights();

        private void OnPieceMove(PieceMoveEvent _) => ClearAllHighlights();
    }

    public enum HighlightType { None, Selected, LegalMove, LastMove, Check }
}
