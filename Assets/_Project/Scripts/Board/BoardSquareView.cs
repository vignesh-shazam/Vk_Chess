using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace ChessRealms.Board
{
    /// <summary>
    /// Visual representation of a single board square.
    /// Handles material swapping for highlights and input detection.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(Collider))]
    public class BoardSquareView : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public BoardSquare Square { get; private set; }

        private MeshRenderer _renderer;
        private Material _baseMaterial;
        private Material _highlightMoveMat;
        private Material _highlightSelectMat;
        private HighlightType _currentHighlight = HighlightType.None;

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(BoardSquare square, Material baseMat)
        {
            Square = square;
            _renderer = GetComponent<MeshRenderer>();
            _baseMaterial = baseMat;
            _renderer.material = baseMat;
        }

        public void SetHighlightMaterials(Material moveMat, Material selectMat)
        {
            _highlightMoveMat = moveMat;
            _highlightSelectMat = selectMat;
        }

        // ------------------------------------------------------------------ //
        //  Highlight
        // ------------------------------------------------------------------ //

        public void SetHighlight(HighlightType type)
        {
            _currentHighlight = type;
            _renderer.material = type switch
            {
                HighlightType.Selected  => _highlightSelectMat != null ? _highlightSelectMat : _baseMaterial,
                HighlightType.LegalMove => _highlightMoveMat   != null ? _highlightMoveMat   : _baseMaterial,
                _                       => _baseMaterial
            };
        }

        // ------------------------------------------------------------------ //
        //  Input
        // ------------------------------------------------------------------ //

        private void OnMouseDown()
        {
            EventBus.Publish(new SquareSelectedEvent(Square));
        }
    }
}
