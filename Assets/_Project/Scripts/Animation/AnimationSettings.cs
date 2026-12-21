using UnityEngine;

namespace ChessRealms.Animation
{
    /// <summary>
    /// ScriptableObject holding all tunable animation parameters.
    /// Create one asset at Assets/_Project/Config/Animation/AnimationSettings.asset
    /// and reference it from AnimationSystem via the Inspector.
    ///
    /// All timing values apply at 1× speed; the runtime speed multiplier
    /// (from AppSettings.AnimationSpeed) scales them uniformly.
    /// </summary>
    [CreateAssetMenu(menuName = "ChessRealms/Animation Settings", fileName = "AnimationSettings")]
    public class AnimationSettings : ScriptableObject
    {
        [Header("Move Arc")]
        [Tooltip("Duration of the travel arc at 1x speed (seconds)")]
        public float MoveDuration       = 0.45f;

        [Tooltip("Height of the travel arc above the board (world units)")]
        public float MoveArcHeight      = 1.2f;

        [Tooltip("Additional arc height multiplier for the Knight's L-shape hop")]
        public float KnightArcMultiplier = 1.6f;

        [Header("Capture")]
        [Tooltip("Duration of capture animation at 1x speed")]
        public float CaptureDuration    = 0.55f;

        [Tooltip("How far the attacker overshoots the target square before snapping (world units)")]
        public float CaptureOvershoot   = 0.15f;

        [Header("Castling")]
        [Tooltip("Duration of King travel during castling")]
        public float CastleKingDuration = 0.5f;

        [Tooltip("Duration of Rook travel during castling")]
        public float CastleRookDuration = 0.4f;

        [Header("Promotion")]
        [Tooltip("Duration of pawn-to-piece transformation clip")]
        public float PromotionDuration  = 1.5f;

        [Header("Check / Checkmate")]
        public float CheckReactionDuration  = 0.5f;
        public float CheckmateDuration      = 2.0f;
        public float VictoryDuration        = 2.0f;

        [Header("Selection Hover")]
        [Tooltip("Vertical bob height when a piece is selected (world units)")]
        public float SelectHoverHeight  = 0.12f;

        [Tooltip("Bob cycle period in seconds")]
        public float SelectHoverPeriod  = 1.0f;

        [Header("Fallback (no Animator)")]
        [Tooltip("Used when piece has no Animator — pure transform lerp")]
        public float FallbackMoveDuration = 0.35f;

        [Header("Skip threshold")]
        [Tooltip("If AnimationSpeed exceeds this multiplier, skip to end-state instantly")]
        public float SkipSpeedThreshold = 8f;

        // ------------------------------------------------------------------ //
        //  Runtime helpers
        // ------------------------------------------------------------------ //

        /// <summary>Scaled move duration based on current app speed setting.</summary>
        public float ScaledMoveDuration(float speedMultiplier) =>
            speedMultiplier >= SkipSpeedThreshold
                ? 0f
                : MoveDuration / Mathf.Max(0.1f, speedMultiplier);

        public float ScaledCaptureDuration(float speedMultiplier) =>
            speedMultiplier >= SkipSpeedThreshold
                ? 0f
                : CaptureDuration / Mathf.Max(0.1f, speedMultiplier);
    }
}
