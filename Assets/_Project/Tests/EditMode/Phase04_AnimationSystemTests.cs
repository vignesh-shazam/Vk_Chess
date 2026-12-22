using NUnit.Framework;
using UnityEngine;
using ChessRealms.Animation;
using ChessRealms.Chess;
using ChessRealms.Data;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 04 — Animation System acceptance tests.
    /// All run in Edit Mode.
    ///
    /// Tests verify:
    /// - AnimationSettings ScriptableObject values and helpers
    /// - AnimParam constants exist and are non-empty
    /// - AnimDuration constants are positive
    /// - PieceMoveAnimator snap-to (no coroutine required in Edit Mode)
    /// - Speed-multiplier scaling math
    /// - ReduceAnimations flag logic (no scene required)
    ///
    /// Full integration (arc coroutines, Animator triggers) is covered
    /// by Play Mode tests once real animated prefabs exist.
    /// </summary>
    public class Phase04_AnimationSystemTests
    {
        // ------------------------------------------------------------------ //
        //  AnimationSettings
        // ------------------------------------------------------------------ //

        [Test]
        public void AnimationSettings_DefaultValues_ArePositive()
        {
            var s = ScriptableObject.CreateInstance<AnimationSettings>();
            Assert.Greater(s.MoveDuration,         0f);
            Assert.Greater(s.MoveArcHeight,        0f);
            Assert.Greater(s.CaptureDuration,       0f);
            Assert.Greater(s.PromotionDuration,     0f);
            Assert.Greater(s.CheckReactionDuration, 0f);
            Assert.Greater(s.SkipSpeedThreshold,    1f);
            Object.DestroyImmediate(s);
        }

        [Test]
        public void AnimationSettings_ScaledMoveDuration_HalvesAtDoubleSpeed()
        {
            var s = ScriptableObject.CreateInstance<AnimationSettings>();
            s.MoveDuration      = 0.4f;
            s.SkipSpeedThreshold = 10f;

            float at1x = s.ScaledMoveDuration(1f);
            float at2x = s.ScaledMoveDuration(2f);

            Assert.That(at1x, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(at2x, Is.EqualTo(0.2f).Within(0.001f));
            Object.DestroyImmediate(s);
        }

        [Test]
        public void AnimationSettings_ScaledMoveDuration_ReturnsZeroAtSkipThreshold()
        {
            var s = ScriptableObject.CreateInstance<AnimationSettings>();
            s.SkipSpeedThreshold = 8f;

            Assert.AreEqual(0f, s.ScaledMoveDuration(8f));
            Assert.AreEqual(0f, s.ScaledMoveDuration(100f));
            Object.DestroyImmediate(s);
        }

        [Test]
        public void AnimationSettings_ScaledCaptureDuration_ScalesWithSpeed()
        {
            var s = ScriptableObject.CreateInstance<AnimationSettings>();
            s.CaptureDuration    = 0.6f;
            s.SkipSpeedThreshold = 10f;

            float at1x = s.ScaledCaptureDuration(1f);
            float at3x = s.ScaledCaptureDuration(3f);

            Assert.That(at1x, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(at3x, Is.EqualTo(0.2f).Within(0.001f));
            Object.DestroyImmediate(s);
        }

        // ------------------------------------------------------------------ //
        //  AnimParam constants
        // ------------------------------------------------------------------ //

        [Test]
        public void AnimParam_TriggerConstants_AreNonEmpty()
        {
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.Move));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.Capture));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.CheckReaction));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.Checkmate));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.Victory));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.Arrive));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.PromotionStart));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.PromotionEnd));
        }

        [Test]
        public void AnimParam_BoolConstants_AreNonEmpty()
        {
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.IsSelected));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.IsMoving));
        }

        [Test]
        public void AnimParam_StateNames_AreNonEmpty()
        {
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.State.Idle));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.State.Walk));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.State.Capture));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.State.Checkmate));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.State.Victory));
            Assert.IsFalse(string.IsNullOrEmpty(AnimParam.State.PromotionTransform));
        }

        // ------------------------------------------------------------------ //
        //  AnimDuration constants
        // ------------------------------------------------------------------ //

        [Test]
        public void AnimDuration_AllConstants_ArePositive()
        {
            Assert.Greater(AnimDuration.Idle,              0f);
            Assert.Greater(AnimDuration.Walk,              0f);
            Assert.Greater(AnimDuration.Capture,           0f);
            Assert.Greater(AnimDuration.CheckReaction,     0f);
            Assert.Greater(AnimDuration.Checkmate,         0f);
            Assert.Greater(AnimDuration.Victory,           0f);
            Assert.Greater(AnimDuration.Arrive,            0f);
            Assert.Greater(AnimDuration.PromotionTransform,0f);
        }

        // ------------------------------------------------------------------ //
        //  PieceMoveAnimator — snap-to (synchronous, no coroutine)
        // ------------------------------------------------------------------ //

        [Test]
        public void PieceMoveAnimator_SnapTo_SetsPosition()
        {
            var go   = new GameObject("TestPiece");
            var anim = go.AddComponent<PieceMoveAnimator>();
            anim.Initialize(null, null);

            var target = new Vector3(3f, 0f, 5f);
            anim.SnapTo(target);

            Assert.AreEqual(target, go.transform.position);
            Assert.IsFalse(anim.IsAnimating);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void PieceMoveAnimator_SnapTo_CancelsActiveState()
        {
            var go   = new GameObject("TestPiece");
            var anim = go.AddComponent<PieceMoveAnimator>();
            anim.Initialize(null, null);

            anim.SnapTo(new Vector3(1, 0, 1));
            Assert.IsFalse(anim.IsAnimating, "IsAnimating should be false after SnapTo");

            Object.DestroyImmediate(go);
        }

        [Test]
        public void PieceMoveAnimator_PlayMove_AtSkipThreshold_SnapsImmediately()
        {
            var go       = new GameObject("TestPiece");
            var anim     = go.AddComponent<PieceMoveAnimator>();
            var settings = ScriptableObject.CreateInstance<AnimationSettings>();
            settings.MoveDuration      = 0.4f;
            settings.SkipSpeedThreshold = 1f;  // Any speed >= 1 skips

            anim.Initialize(null, settings);

            var dest = new Vector3(4f, 0f, 4f);
            bool completed = false;
            anim.PlayMove(dest, ChessPieceType.Pawn, 1f, () => completed = true);

            Assert.AreEqual(dest, go.transform.position, "Should snap to destination");
            Assert.IsTrue(completed, "onComplete should have been called synchronously");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(settings);
        }

        // ------------------------------------------------------------------ //
        //  Arc height: knight vs normal piece
        // ------------------------------------------------------------------ //

        [Test]
        public void AnimationSettings_KnightArcMultiplier_IsGreaterThanOne()
        {
            var s = ScriptableObject.CreateInstance<AnimationSettings>();
            Assert.Greater(s.KnightArcMultiplier, 1f,
                "Knight arc should be higher than standard pieces");
            Object.DestroyImmediate(s);
        }

        // ------------------------------------------------------------------ //
        //  ReduceAnimations flag
        // ------------------------------------------------------------------ //

        [Test]
        public void AppSettings_ReduceAnimations_DefaultIsFalse()
        {
            // ReduceAnimations defaults to 0 (false) in PlayerPrefs.
            // We clear the key to get a clean state.
            PlayerPrefs.DeleteKey("settings_reduce_anim");
            Assert.IsFalse(ChessRealms.Data.AppSettings.ReduceAnimations);
        }

        [Test]
        public void AppSettings_AnimationSpeed_DefaultIsOne()
        {
            PlayerPrefs.DeleteKey("settings_anim_speed");
            Assert.That(ChessRealms.Data.AppSettings.AnimationSpeed, Is.EqualTo(1f).Within(0.001f));
        }
    }
}
