using UnityEngine;
using ChessRealms.Chess;

namespace ChessRealms.Characters
{
    /// <summary>
    /// Editor utility that generates primitive-mesh proxy prefabs for all 12
    /// piece types. These are used in development until real 3D assets arrive.
    ///
    /// Each proxy is a colored capsule/cylinder with distinctive proportions
    /// so pieces are immediately distinguishable during board and rules testing.
    ///
    /// Run via the context menu on this component, or call BuildAll() from an
    /// Editor script.
    /// </summary>
    public class ProxyPieceBuilder : MonoBehaviour
    {
#if UNITY_EDITOR
        [Header("Output")]
        [SerializeField] private string _outputFolder = "Assets/_Project/Art/Characters/Proxies";

        [ContextMenu("Build All Proxy Prefabs")]
        public void BuildAll()
        {
            foreach (ChessColor color in System.Enum.GetValues(typeof(ChessColor)))
            {
                foreach (ChessPieceType type in System.Enum.GetValues(typeof(ChessPieceType)))
                {
                    if (type == ChessPieceType.None) continue;
                    BuildProxy(type, color);
                }
            }
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh();
            Debug.Log("[ProxyPieceBuilder] All 12 proxy prefabs built.");
        }

        private void BuildProxy(ChessPieceType type, ChessColor color)
        {
            var root = new GameObject($"Proxy_{color}_{type}");

            // Body
            var body = GameObject.CreatePrimitive(GetPrimitiveForType(type));
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0, GetHeightOffset(type), 0);
            body.transform.localScale    = GetScale(type);

            // Crown/distinctive marker for King/Queen
            if (type == ChessPieceType.King || type == ChessPieceType.Queen)
            {
                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.SetParent(root.transform);
                crown.transform.localPosition = new Vector3(0, GetHeight(type), 0);
                crown.transform.localScale    = new Vector3(0.25f, 0.25f, 0.25f);
                ApplyMaterial(crown, color, true);
            }

            ApplyMaterial(body, color, false);

            // Add PieceMaterialController
            body.AddComponent<PieceMaterialController>();

            // Add PieceViewController on root
            root.AddComponent<PieceViewController>();

            // Save as prefab
            var path = $"{_outputFolder}/Proxy_{color}_{type}.prefab";
            UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
            DestroyImmediate(root);
        }

        private PrimitiveType GetPrimitiveForType(ChessPieceType type) => type switch
        {
            ChessPieceType.King   => PrimitiveType.Cylinder,
            ChessPieceType.Queen  => PrimitiveType.Cylinder,
            ChessPieceType.Rook   => PrimitiveType.Cylinder,
            ChessPieceType.Bishop => PrimitiveType.Capsule,
            ChessPieceType.Knight => PrimitiveType.Cube,
            ChessPieceType.Pawn   => PrimitiveType.Capsule,
            _                     => PrimitiveType.Capsule
        };

        private Vector3 GetScale(ChessPieceType type) => type switch
        {
            ChessPieceType.King   => new Vector3(0.4f, 0.55f, 0.4f),
            ChessPieceType.Queen  => new Vector3(0.38f, 0.50f, 0.38f),
            ChessPieceType.Rook   => new Vector3(0.38f, 0.38f, 0.38f),
            ChessPieceType.Bishop => new Vector3(0.3f, 0.5f, 0.3f),
            ChessPieceType.Knight => new Vector3(0.35f, 0.42f, 0.35f),
            ChessPieceType.Pawn   => new Vector3(0.28f, 0.35f, 0.28f),
            _                     => Vector3.one * 0.3f
        };

        private float GetHeightOffset(ChessPieceType type) => type switch
        {
            ChessPieceType.King   => 0.55f,
            ChessPieceType.Queen  => 0.50f,
            ChessPieceType.Rook   => 0.38f,
            ChessPieceType.Bishop => 0.50f,
            ChessPieceType.Knight => 0.42f,
            ChessPieceType.Pawn   => 0.35f,
            _                     => 0.3f
        };

        private float GetHeight(ChessPieceType type) => type switch
        {
            ChessPieceType.King  => 1.1f,
            ChessPieceType.Queen => 1.0f,
            _                    => 0.8f
        };

        private void ApplyMaterial(GameObject go, ChessColor color, bool isAccent)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color == ChessColor.White
                ? (isAccent ? new Color(1f, 0.85f, 0.1f) : new Color(0.92f, 0.90f, 0.84f))
                : (isAccent ? new Color(1f, 0.4f,  0.0f) : new Color(0.18f, 0.16f, 0.14f));
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
#endif
    }
}
