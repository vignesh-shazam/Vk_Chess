using UnityEngine;
using ChessRealms.Chess;

namespace ChessRealms.Characters
{
    /// <summary>
    /// Root component on every instantiated piece GameObject.
    /// Aggregates identity, material control, and LOD group.
    /// The Animation system (Phase 04) will also store Animator reference here.
    /// </summary>
    public class PieceViewController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Identity
        // ------------------------------------------------------------------ //
        public ChessPieceType PieceType  { get; private set; }
        public ChessColor     PieceColor { get; private set; }
        public BoardSquare    CurrentSquare { get; private set; }

        // ------------------------------------------------------------------ //
        //  Component references
        // ------------------------------------------------------------------ //
        public PieceMaterialController MaterialController { get; private set; }
        public Animator                PieceAnimator      { get; private set; }  // Phase 04
        public LODGroup                LodGroup           { get; private set; }

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(ChessPieceData data, BoardSquare startSquare)
        {
            PieceType     = data.PieceType;
            PieceColor    = data.Color;
            CurrentSquare = startSquare;

            MaterialController = GetComponentInChildren<PieceMaterialController>();
            if (MaterialController != null)
                MaterialController.Initialize(data);

            PieceAnimator = GetComponentInChildren<Animator>();
            LodGroup      = GetComponentInChildren<LODGroup>();

            ApplyLODSettings();
        }

        // ------------------------------------------------------------------ //
        //  State updates
        // ------------------------------------------------------------------ //

        public void SetSquare(BoardSquare sq)
        {
            CurrentSquare = sq;
        }

        // ------------------------------------------------------------------ //
        //  Selection
        // ------------------------------------------------------------------ //

        public void SetSelected(bool selected)
        {
            MaterialController?.SetHighlight(selected);
        }

        // ------------------------------------------------------------------ //
        //  LOD
        // ------------------------------------------------------------------ //

        private void ApplyLODSettings()
        {
            if (LodGroup == null) return;

            // Mobile-tuned LOD distances: switch at 10m and 20m from camera.
            var lods = LodGroup.GetLODs();
            if (lods.Length > 0) lods[0].screenRelativeTransitionHeight = 0.15f;
            if (lods.Length > 1) lods[1].screenRelativeTransitionHeight = 0.05f;
            if (lods.Length > 2) lods[2].screenRelativeTransitionHeight = 0.01f;
            LodGroup.SetLODs(lods);
            LodGroup.RecalculateBounds();
        }

        // ------------------------------------------------------------------ //
        //  Debug
        // ------------------------------------------------------------------ //

        public override string ToString() =>
            $"{PieceColor} {PieceType} @ {CurrentSquare.Algebraic}";
    }
}
