using System.Collections.Generic;
using UnityEngine;

namespace ChessRealms.Performance
{
    /// <summary>
    /// GPU draw call reduction strategies for VigMate's chess board.
    ///
    /// Two approaches for the 32 chess pieces:
    ///
    ///   1. Static Batching — enabled on board squares (they never move).
    ///      Call MarkBoardSquaresStatic() after the board is built.
    ///
    ///   2. GPU Instancing — enabled on piece materials so identical meshes
    ///      (e.g. 8 white pawns) are drawn in a single draw call.
    ///      Call EnableGPUInstancingOnMaterials() after pieces are spawned.
    ///
    /// Neither technique affects chess logic or animation.
    ///
    /// Performance target: < 50 draw calls during active gameplay on Low preset.
    /// </summary>
    public static class DrawCallOptimizer
    {
        // ------------------------------------------------------------------ //
        //  Static batching for board squares
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Mark all board square GameObjects as static so Unity can batch them.
        /// Call once after BoardController.Initialize() completes.
        /// </summary>
        public static void MarkBoardSquaresStatic(Transform boardRoot)
        {
            if (boardRoot == null) return;

            int count = 0;
            foreach (Transform child in boardRoot)
            {
                // Only mark squares, not pieces
                var renderers = child.GetComponentsInChildren<MeshRenderer>();
                foreach (var r in renderers)
                {
                    r.gameObject.isStatic = true;
                    count++;
                }
            }

            StaticBatchingUtility.Combine(boardRoot.gameObject);
            Debug.Log($"[DrawCall] Static batching applied to {count} board renderers.");
        }

        // ------------------------------------------------------------------ //
        //  GPU instancing for piece materials
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Enable GPU instancing on all materials used by chess pieces.
        /// Call after PieceSpawner.SpawnFromEngine() completes.
        /// Only applies to materials that support instancing (URP Lit does).
        /// </summary>
        public static void EnableGPUInstancingOnMaterials(Transform piecesRoot)
        {
            if (piecesRoot == null) return;

            var seen = new HashSet<Material>();
            int count = 0;

            var renderers = piecesRoot.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null || seen.Contains(mat)) continue;
                    if (!mat.enableInstancing)
                    {
                        mat.enableInstancing = true;
                        count++;
                    }
                    seen.Add(mat);
                }
            }

            Debug.Log($"[DrawCall] GPU instancing enabled on {count} piece materials.");
        }

        // ------------------------------------------------------------------ //
        //  LOD distance scaling by quality preset
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Scale LOD distances based on the current quality preset.
        /// Lower quality = tighter LOD transitions = simpler meshes sooner.
        /// </summary>
        public static void ApplyLODDistances(Transform piecesRoot, int qualityLevel)
        {
            if (piecesRoot == null) return;

            // Multiplier: Low=0.5, Medium=1.0, High=1.5
            float multiplier = qualityLevel switch
            {
                0 => 0.5f,
                2 => 1.5f,
                _ => 1.0f
            };

            var lodGroups = piecesRoot.GetComponentsInChildren<LODGroup>();
            foreach (var group in lodGroups)
            {
                var lods = group.GetLODs();
                for (int i = 0; i < lods.Length; i++)
                {
                    // Scale screen relative height thresholds inversely
                    // (higher multiplier = switch to simpler mesh later)
                    lods[i].screenRelativeTransitionHeight =
                        Mathf.Clamp(lods[i].screenRelativeTransitionHeight / multiplier, 0.001f, 0.5f);
                }
                group.SetLODs(lods);
                group.RecalculateBounds();
            }

            Debug.Log($"[DrawCall] LOD distances scaled x{multiplier:F1} for quality {qualityLevel}");
        }
    }
}
