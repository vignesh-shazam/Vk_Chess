using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Data;

namespace ChessRealms.Characters
{
    /// <summary>
    /// Component attached to each piece GameObject.
    /// Applies the correct URP Lit materials (body + detail) and handles
    /// board-theme material overrides from BoardThemeData.
    ///
    /// Also exposes selection highlight (emission boost) used by BoardController.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class PieceMaterialController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private Renderer _renderer;
        private Material _bodyMat;
        private Material _detailMat;
        private bool _isHighlighted;

        // Emission property IDs cached for performance
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionEnabled = Shader.PropertyToID("_EmissiveExposureWeight");

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(ChessPieceData data)
        {
            _renderer = GetComponent<Renderer>();
            ApplyMaterials(data.BodyMaterial, data.DetailMaterial);
        }

        // ------------------------------------------------------------------ //
        //  Material application
        // ------------------------------------------------------------------ //

        /// <summary>Apply standard piece materials from ChessPieceData.</summary>
        public void ApplyMaterials(Material body, Material detail)
        {
            if (_renderer == null) _renderer = GetComponent<Renderer>();

            _bodyMat   = body;
            _detailMat = detail;

            if (detail != null)
                _renderer.materials = new[] { body, detail };
            else
                _renderer.materials = new[] { body };
        }

        /// <summary>
        /// Override with theme-specific materials from a BoardThemeData.
        /// Pass null to restore the original ChessPieceData materials.
        /// </summary>
        public void ApplyThemeOverride(BoardThemeData theme, ChessColor pieceColor)
        {
            if (theme == null) return;

            var overrideMat = pieceColor == ChessColor.White
                ? theme.WhitePieceMaterial
                : theme.BlackPieceMaterial;

            if (overrideMat != null)
                ApplyMaterials(overrideMat, _detailMat);
        }

        public void ClearThemeOverride()
        {
            if (_bodyMat != null)
                ApplyMaterials(_bodyMat, _detailMat);
        }

        // ------------------------------------------------------------------ //
        //  Selection highlight
        // ------------------------------------------------------------------ //

        public void SetHighlight(bool highlighted)
        {
            if (_isHighlighted == highlighted) return;
            _isHighlighted = highlighted;

            // Create a material property block to avoid creating material instances.
            var block = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(block);
            block.SetColor(EmissionColor, highlighted
                ? new Color(0.3f, 0.3f, 0.1f)
                : Color.black);
            _renderer.SetPropertyBlock(block);
        }

        // ------------------------------------------------------------------ //
        //  Validation helpers (Editor use)
        // ------------------------------------------------------------------ //

#if UNITY_EDITOR
        [ContextMenu("Log Material Info")]
        private void LogMaterialInfo()
        {
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            Debug.Log($"[PieceMaterialController] {name} — materials: {string.Join(", ", (object[])_renderer.sharedMaterials)}");
        }
#endif
    }
}
