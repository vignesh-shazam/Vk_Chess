#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using ChessRealms.Chess;

namespace ChessRealms.Characters.Editor
{
    /// <summary>
    /// Editor utility that validates all ChessPieceData assets in the registry
    /// and reports missing or non-compliant entries.
    ///
    /// Run via Tools > Chess Realms > Validate Piece Registry.
    /// </summary>
    public static class PieceImportValidator
    {
        [MenuItem("Tools/Chess Realms/Validate Piece Registry")]
        public static void ValidateRegistry()
        {
            var registryGuids = AssetDatabase.FindAssets("t:PieceRegistry");
            if (registryGuids.Length == 0)
            {
                Debug.LogError("[PieceImportValidator] No PieceRegistry asset found. Create one at Assets/_Project/Config/Characters/PieceRegistry.asset");
                return;
            }

            var path     = AssetDatabase.GUIDToAssetPath(registryGuids[0]);
            var registry = AssetDatabase.LoadAssetAtPath<PieceRegistry>(path);

            int warnings = 0;
            int errors   = 0;

            foreach (ChessColor color in System.Enum.GetValues(typeof(ChessColor)))
            {
                foreach (ChessPieceType type in System.Enum.GetValues(typeof(ChessPieceType)))
                {
                    if (type == ChessPieceType.None) continue;

                    var data = registry.Get(type, color);

                    if (data == null)
                    {
                        Debug.LogError($"[PieceImportValidator] ❌ MISSING: {color} {type} — no ChessPieceData assigned");
                        errors++;
                        continue;
                    }

                    // Check prefab
                    if (data.PiecePrefab == null)
                    {
                        Debug.LogWarning($"[PieceImportValidator] ⚠️  {color} {type} — no real PiecePrefab (using proxy)");
                        warnings++;
                    }

                    if (data.ProxyPrefab == null && data.PiecePrefab == null)
                    {
                        Debug.LogError($"[PieceImportValidator] ❌ {color} {type} — no prefab at all (real or proxy)");
                        errors++;
                    }

                    // Check materials
                    if (data.BodyMaterial == null)
                    {
                        Debug.LogWarning($"[PieceImportValidator] ⚠️  {color} {type} — BodyMaterial not assigned");
                        warnings++;
                    }

                    // Check silhouette icon
                    if (data.SilhouetteIcon == null)
                    {
                        Debug.LogWarning($"[PieceImportValidator] ⚠️  {color} {type} — SilhouetteIcon not assigned (needed for UI)");
                        warnings++;
                    }

                    // If real prefab: check for Animator and LODGroup
                    if (data.PiecePrefab != null)
                    {
                        var animator = data.PiecePrefab.GetComponentInChildren<Animator>();
                        if (animator == null)
                            Debug.LogWarning($"[PieceImportValidator] ⚠️  {color} {type} — PiecePrefab has no Animator (needed Phase 04)");

                        var lodGroup = data.PiecePrefab.GetComponentInChildren<LODGroup>();
                        if (lodGroup == null)
                            Debug.LogWarning($"[PieceImportValidator] ⚠️  {color} {type} — PiecePrefab has no LODGroup (needed Phase 16)");

                        ValidateMeshReadability(data.PiecePrefab, color, type);
                    }
                }
            }

            Debug.Log($"[PieceImportValidator] Done — {errors} error(s), {warnings} warning(s).");

            if (errors == 0 && warnings == 0)
                Debug.Log("[PieceImportValidator] ✅ All 12 piece entries valid.");
        }

        [MenuItem("Tools/Chess Realms/Log All Piece Data Assets")]
        public static void LogAllPieceData()
        {
            var guids = AssetDatabase.FindAssets("t:ChessPieceData");
            Debug.Log($"[PieceImportValidator] Found {guids.Length} ChessPieceData asset(s):");
            foreach (var guid in guids)
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                var d = AssetDatabase.LoadAssetAtPath<ChessPieceData>(p);
                Debug.Log($"  {p} — {d.DisplayName} | realPrefab={d.HasRealAsset}");
            }
        }

        private static void ValidateMeshReadability(GameObject prefab, ChessColor color, ChessPieceType type)
        {
            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var smr in renderers)
            {
                if (smr.sharedMesh == null)
                {
                    Debug.LogError($"[PieceImportValidator] ❌ {color} {type} — SkinnedMeshRenderer '{smr.name}' has null mesh");
                }
            }
        }
    }
}
#endif
