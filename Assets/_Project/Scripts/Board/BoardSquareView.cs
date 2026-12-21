using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace ChessRealms.Board
{
    /// <summary>
    /// Visual representation of one board square.
    /// - Owns its base material and all highlight material slots.
    /// - Uses MaterialPropertyBlock for highlight tinting (no extra material instances).
    /// - Routes pointer input to the EventBus.
    ///
    /// Phase 03: full highlight set, base-material swap API, property block tinting.
    /// Phase 04: animation system will hover a piece over this square during moves.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(Collider))]
    public class BoardSquareView : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public BoardSquare  Square           { get; private set; }
        public HighlightType CurrentHighlight { get; private set; } = HighlightType.None;

        private MeshRenderer _renderer;
        private Material _baseMaterial;

        // Highlight materials (assigned from BoardController)
        private Material _selectMat;
        private Material _legalMoveMat;
        private Material _lastMoveMat;
        private Material _checkMat;

        // Property block for tint overlay — avoids creating material instances.
        private static MaterialPropertyBlock _propBlock;
        private static readonly int TintColor = Shader.PropertyToID("_BaseColor");

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(BoardSquare square, Material baseMat)
        {
            Square    = square;
            _renderer = GetComponent<MeshRenderer>();
            SetBaseMaterial(baseMat);
            _propBlock ??= new MaterialPropertyBlock();
        }

        public void SetHighlightMaterials(
            Material selectMat,
            Material legalMoveMat,
            Material lastMoveMat,
            Material checkMat)
        {
            _selectMat    = selectMat;
            _legalMoveMat = legalMoveMat;
            _lastMoveMat  = lastMoveMat;
            _checkMat     = checkMat;
        }

        // ------------------------------------------------------------------ //
        //  Base material swap (called by BoardController.ApplyTheme)
        // ------------------------------------------------------------------ //

        public void SetBaseMaterial(Material mat)
        {
            _baseMaterial = mat;
            if (_renderer == null) _renderer = GetComponent<MeshRenderer>();
            // Only apply immediately if no highlight is active
            if (CurrentHighlight == HighlightType.None)
                _renderer.sharedMaterial = mat;
        }

        // ------------------------------------------------------------------ //
        //  Highlight
        // ------------------------------------------------------------------ //

        public void SetHighlight(HighlightType type)
        {
            CurrentHighlight = type;

            switch (type)
            {
                case HighlightType.None:
                    _renderer.sharedMaterial = _baseMaterial;
                    ClearPropertyBlock();
                    break;

                case HighlightType.Selected:
                    ApplyMaterialOrTint(_selectMat, new Color(0.9f, 0.85f, 0.2f, 0.6f));
                    break;

                case HighlightType.LegalMove:
                    ApplyMaterialOrTint(_legalMoveMat, new Color(0.2f, 0.75f, 0.2f, 0.5f));
                    break;

                case HighlightType.LastMove:
                    ApplyMaterialOrTint(_lastMoveMat, new Color(0.3f, 0.5f, 0.9f, 0.4f));
                    break;

                case HighlightType.Check:
                    ApplyMaterialOrTint(_checkMat, new Color(0.9f, 0.1f, 0.1f, 0.6f));
                    break;
            }
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        /// <summary>Use an explicit material if supplied, otherwise tint the base via PropertyBlock.</summary>
        private void ApplyMaterialOrTint(Material mat, Color fallbackTint)
        {
            if (mat != null)
            {
                _renderer.sharedMaterial = mat;
                ClearPropertyBlock();
            }
            else
            {
                _renderer.sharedMaterial = _baseMaterial;
                _propBlock ??= new MaterialPropertyBlock();
                _renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(TintColor, fallbackTint);
                _renderer.SetPropertyBlock(_propBlock);
            }
        }

        private void ClearPropertyBlock()
        {
            _propBlock ??= new MaterialPropertyBlock();
            _renderer.SetPropertyBlock(null);
        }

        // ------------------------------------------------------------------ //
        //  Pointer input (routed via EventBus)
        // ------------------------------------------------------------------ //

        private void OnMouseDown()
        {
            EventBus.Publish(new SquareSelectedEvent(Square));
        }
    }
}
