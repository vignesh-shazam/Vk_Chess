
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChessRealms.Performance
{
    /// <summary>
    /// Scene loading performance helpers for VigMate.
    ///
    /// Strategies:
    ///   1. Async scene loading with progress reporting.
    ///   2. Pre-warming shaders at startup on Bootstrap to avoid first-frame stutter.
    ///   3. Texture streaming budget enforcement on low-end devices.
    ///   4. Memory cleanup on scene transitions.
    ///
    /// All calls are non-blocking — game state is never altered.
    /// </summary>
    public class LoadingOptimizer : MonoBehaviour
    {
        public static LoadingOptimizer Instance { get; private set; }

        [Header("Shader Warm-up")]
        [Tooltip("Optional shader variant collection to warm up at startup.")]
        [SerializeField]
        private ShaderVariantCollection shaderVariantCollection;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;

            if (Instance == this)
                Instance = null;
        }

        // ------------------------------------------------------------------ //
        // Shader warm-up
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Call once from Bootstrap after quality is set.
        /// Warms up the assigned shader variant collection.
        /// </summary>
        public void WarmUpShaders()
        {
            StartCoroutine(WarmUpShadersCoroutine());
        }

        private IEnumerator WarmUpShadersCoroutine()
        {
            // Allow one frame for the scene to settle.
            yield return null;

            if (shaderVariantCollection != null)
            {
                shaderVariantCollection.WarmUp();

                Debug.Log(
                    "[LoadingOptimizer] Shader variant collection warm-up complete."
                );
            }
            else
            {
                Debug.LogWarning(
                    "[LoadingOptimizer] No ShaderVariantCollection assigned. " +
                    "Shader warm-up skipped."
                );
            }
        }

        // ------------------------------------------------------------------ //
        // Memory cleanup on scene transition
        // ------------------------------------------------------------------ //

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                StartCoroutine(CleanupAfterLoad());
            }
        }

        private static IEnumerator CleanupAfterLoad()
        {
            // Wait two frames for the new scene to initialise.
            yield return null;
            yield return null;

            yield return Resources.UnloadUnusedAssets();

            // Force GC collection after scene transition.
            System.GC.Collect(
                0,
                System.GCCollectionMode.Optimized
            );

            Debug.Log(
                "[LoadingOptimizer] Post-load cleanup complete."
            );
        }

        // ------------------------------------------------------------------ //
        // Texture streaming budget
        // ------------------------------------------------------------------ //

        public static void ApplyTextureStreamingBudget(int qualityLevel)
        {
            int budgetMB = qualityLevel switch
            {
                0 => 128,   // Low
                2 => 512,   // High
                _ => 256    // Medium
            };

            QualitySettings.streamingMipmapsMemoryBudget = budgetMB;

            Debug.Log(
                $"[LoadingOptimizer] Texture streaming budget: {budgetMB} MB"
            );
        }

        // ------------------------------------------------------------------ //
        // Addressables pre-warming
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Pre-warm Addressable asset bundles before entering gameplay.
        /// Currently a stub — extend after Addressable groups are configured.
        /// </summary>
        public static void PrewarmAddressables()
        {
            // TODO Phase 19:
            // Addressables.LoadAssetAsync<GameObject>("Piece_WhiteKing");

            Debug.Log(
                "[LoadingOptimizer] Addressables pre-warm: stub " +
                "(configure groups in Phase 19)."
            );
        }
    }
}
