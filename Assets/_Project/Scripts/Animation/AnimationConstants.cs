namespace ChessRealms.Animation
{
    /// <summary>
    /// All Animator parameter names and state names used across piece controllers.
    /// Centralised here so a typo in one place does not silently break a transition.
    /// Every string must match the Animator Controller asset exactly.
    /// </summary>
    public static class AnimParam
    {
        // ------------------------------------------------------------------ //
        //  Trigger parameters  (SetTrigger)
        // ------------------------------------------------------------------ //
        public const string Move            = "Move";
        public const string Capture         = "Capture";
        public const string CheckReaction   = "CheckReaction";
        public const string Checkmate       = "Checkmate";
        public const string Victory         = "Victory";
        public const string Arrive          = "Arrive";
        public const string PromotionStart  = "PromotionStart";
        public const string PromotionEnd    = "PromotionEnd";

        // ------------------------------------------------------------------ //
        //  Bool parameters  (SetBool)
        // ------------------------------------------------------------------ //
        public const string IsSelected      = "IsSelected";
        public const string IsMoving        = "IsMoving";

        // ------------------------------------------------------------------ //
        //  Float parameters  (SetFloat)
        // ------------------------------------------------------------------ //
        public const string MoveSpeed       = "MoveSpeed";   // multiplier fed into animation speed

        // ------------------------------------------------------------------ //
        //  Animator state names (used with animator.Play())
        // ------------------------------------------------------------------ //
        public static class State
        {
            public const string Idle            = "Idle";
            public const string Walk            = "Walk";
            public const string Capture         = "Capture";
            public const string CheckReaction   = "CheckReaction";
            public const string Checkmate       = "Checkmate";
            public const string Victory         = "Victory";
            public const string SelectHover     = "SelectHover";
            public const string Arrive          = "Arrive";
            public const string PromotionTransform = "PromotionTransform";
        }
    }

    /// <summary>
    /// Animation clip durations in seconds at 1× speed.
    /// Used by the movement system to synchronise arc timing with clip length.
    /// Values must be kept in sync with actual clip lengths in the Animator.
    /// </summary>
    public static class AnimDuration
    {
        public const float Idle             = 2.5f;
        public const float Walk             = 0.6f;
        public const float Capture          = 0.8f;
        public const float CheckReaction    = 0.5f;
        public const float Checkmate        = 2.0f;
        public const float Victory          = 2.0f;
        public const float Arrive           = 0.3f;
        public const float PromotionTransform = 1.5f;
        public const float SelectHover      = 1.0f;
    }
}
