using System;
using System.Collections;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Utils;

namespace ChessRealms.Animation
{
    /// <summary>
    /// Drives the physical movement of a single piece GameObject along a
    /// parabolic arc from one board square to another.
    ///
    /// Design rules:
    /// - This class moves the transform. It does NOT touch game state.
    /// - If the piece has an Animator, it fires the Move trigger and sets
    ///   MoveSpeed so the walk cycle syncs with travel time.
    /// - If there is no Animator (proxy meshes), it falls back to pure
    ///   transform lerp — the game still works, just without clip animation.
    /// - Calls onComplete when the piece reaches its destination.
    /// - Supports instant-snap when speed multiplier exceeds SkipThreshold.
    /// </summary>
    public class PieceMoveAnimator : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private Animator         _animator;
        private AnimationSettings _settings;
        private Coroutine        _activeCoroutine;

        public bool IsAnimating { get; private set; }

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        public void Initialize(Animator animator, AnimationSettings settings)
        {
            _animator = animator;
            _settings = settings;
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Move this piece from its current position to <paramref name="destination"/>
        /// over a parabolic arc. Calls <paramref name="onComplete"/> when done.
        /// </summary>
        public void PlayMove(
            Vector3       destination,
            ChessPieceType pieceType,
            float          speedMultiplier,
            Action         onComplete = null)
        {
            StopActive();

            float duration = _settings != null
                ? _settings.ScaledMoveDuration(speedMultiplier)
                : 0.35f / Mathf.Max(0.1f, speedMultiplier);

            if (duration <= 0f)
            {
                SnapTo(destination);
                onComplete?.Invoke();
                return;
            }

            float arcHeight = _settings != null
                ? _settings.MoveArcHeight * (pieceType == ChessPieceType.Knight
                    ? _settings.KnightArcMultiplier : 1f)
                : 1.2f;

            _activeCoroutine = CoroutineRunner.Run(
                ArcCoroutine(transform.position, destination, arcHeight, duration, onComplete));
        }

        /// <summary>
        /// Play capture motion: arc toward target with slight overshoot, then snap.
        /// </summary>
        public void PlayCapture(
            Vector3 targetPos,
            float   speedMultiplier,
            Action  onComplete = null)
        {
            StopActive();

            float duration = _settings != null
                ? _settings.ScaledCaptureDuration(speedMultiplier)
                : 0.55f / Mathf.Max(0.1f, speedMultiplier);

            if (duration <= 0f)
            {
                SnapTo(targetPos);
                onComplete?.Invoke();
                return;
            }

            float overshoot = _settings?.CaptureOvershoot ?? 0.15f;
            _activeCoroutine = CoroutineRunner.Run(
                CaptureCoroutine(transform.position, targetPos, overshoot, duration, onComplete));
        }

        /// <summary>Fire the named Animator trigger if an Animator is present.</summary>
        public void PlayTrigger(string paramName)
        {
            if (_animator != null && _animator.isActiveAndEnabled)
                _animator.SetTrigger(paramName);
        }

        /// <summary>Set a bool on the Animator if present.</summary>
        public void SetBool(string paramName, bool value)
        {
            if (_animator != null && _animator.isActiveAndEnabled)
                _animator.SetBool(paramName, value);
        }

        /// <summary>Snap immediately to position, cancel any running coroutine.</summary>
        public void SnapTo(Vector3 position)
        {
            StopActive();
            transform.position = position;
            IsAnimating = false;
        }

        public void StopActive()
        {
            if (_activeCoroutine != null)
            {
                CoroutineRunner.Stop(_activeCoroutine);
                _activeCoroutine = null;
            }
            IsAnimating = false;
        }

        /// <summary>Returns the current value of the IsSelected bool on the Animator.</summary>
        public bool GetBool_IsSelected() =>
            _animator != null && _animator.isActiveAndEnabled
                ? _animator.GetBool(AnimParam.IsSelected)
                : false;

        // ------------------------------------------------------------------ //
        //  Coroutines
        // ------------------------------------------------------------------ //

        private IEnumerator ArcCoroutine(
            Vector3 from,
            Vector3 to,
            float   arcHeight,
            float   duration,
            Action  onComplete)
        {
            IsAnimating = true;
            SetBool(AnimParam.IsMoving, true);
            if (_animator != null) _animator.SetTrigger(AnimParam.Move);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Smooth-step t for ease-in/out
                float smooth = t * t * (3f - 2f * t);

                Vector3 pos = Vector3.Lerp(from, to, smooth);
                // Add arc: sin curve peaks at t=0.5
                pos.y += arcHeight * Mathf.Sin(Mathf.PI * t);
                transform.position = pos;

                yield return null;
            }

            transform.position = to;
            SetBool(AnimParam.IsMoving, false);
            if (_animator != null) _animator.SetTrigger(AnimParam.Arrive);
            IsAnimating = false;
            onComplete?.Invoke();
        }

        private IEnumerator CaptureCoroutine(
            Vector3 from,
            Vector3 target,
            float   overshoot,
            float   duration,
            Action  onComplete)
        {
            IsAnimating = true;
            SetBool(AnimParam.IsMoving, true);
            if (_animator != null) _animator.SetTrigger(AnimParam.Capture);

            // Overshoot point: slightly past target in the approach direction
            Vector3 dir           = (target - from).normalized;
            Vector3 overshootPos  = target + dir * overshoot;

            float phase1 = duration * 0.75f;
            float phase2 = duration * 0.25f;

            // Phase 1: arc to overshoot
            float elapsed = 0f;
            while (elapsed < phase1)
            {
                elapsed += Time.deltaTime;
                float t      = Mathf.Clamp01(elapsed / phase1);
                float smooth = t * t * (3f - 2f * t);
                Vector3 pos  = Vector3.Lerp(from, overshootPos, smooth);
                pos.y       += 0.6f * Mathf.Sin(Mathf.PI * t);
                transform.position = pos;
                yield return null;
            }

            // Phase 2: snap back to target
            elapsed = 0f;
            while (elapsed < phase2)
            {
                elapsed += Time.deltaTime;
                float t  = Mathf.Clamp01(elapsed / phase2);
                transform.position = Vector3.Lerp(overshootPos, target, t);
                yield return null;
            }

            transform.position = target;
            SetBool(AnimParam.IsMoving, false);
            IsAnimating = false;
            onComplete?.Invoke();
        }
    }
}
