using UnityEngine;
using ChessRealms.Chess;

namespace ChessRealms.Characters
{
    /// <summary>
    /// ScriptableObject descriptor for one chess piece type + color variant.
    /// One asset per piece-color combination (12 total: 6 types × 2 colors).
    /// Create via Assets > Create > ChessRealms > Chess Piece Data.
    ///
    /// Phase 02: populated with proxy meshes.
    /// Phase 04: AnimatorController assigned.
    /// </summary>
    [CreateAssetMenu(menuName = "ChessRealms/Chess Piece Data", fileName = "PieceData_New")]
    public class ChessPieceData : ScriptableObject
    {
        [Header("Identity")]
        public ChessPieceType PieceType;
        public ChessColor Color;

        [Header("Prefab")]
        [Tooltip("Root prefab containing the mesh, rig, materials and animator")]
        public GameObject PiecePrefab;

        [Tooltip("Fallback proxy prefab used when real asset is not yet assigned")]
        public GameObject ProxyPrefab;

        [Header("Materials — PBR")]
        [Tooltip("Primary body material (URP Lit)")]
        public Material BodyMaterial;

        [Tooltip("Optional emissive or detail material (eyes, crown gems, etc.)")]
        public Material DetailMaterial;

        [Header("Visuals")]
        [Tooltip("Approximate height in world units (used for camera framing and hover offset)")]
        public float ApproximateHeightUnits = 1f;

        [Tooltip("Scale applied on instantiation. 1 = authored scale.")]
        public float UniformScale = 1f;

        [Header("LOD")]
        [Tooltip("LOD0 (full detail) mesh — assigned on import")]
        public Mesh LOD0Mesh;
        [Tooltip("LOD1 (medium) mesh")]
        public Mesh LOD1Mesh;
        [Tooltip("LOD2 (low / shadow) mesh")]
        public Mesh LOD2Mesh;

        [Header("Silhouette")]
        [Tooltip("2D icon used in captured pieces tray and promotion UI")]
        public Sprite SilhouetteIcon;

        // ------------------------------------------------------------------ //
        //  Runtime helpers
        // ------------------------------------------------------------------ //

        /// <summary>Returns PiecePrefab if assigned, else ProxyPrefab. Never null if proxy is set.</summary>
        public GameObject GetActivePrefab() =>
            PiecePrefab != null ? PiecePrefab : ProxyPrefab;

        public bool HasRealAsset => PiecePrefab != null;

        public string DisplayName =>
            $"{Color} {PieceType}";
    }
}
