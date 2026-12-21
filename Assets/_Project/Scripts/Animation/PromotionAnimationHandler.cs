using System.Collections;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;
using ChessRealms.Characters;
using ChessRealms.Data;

namespace ChessRealms.Animation
{
    /// <summary>
    /// Handles the pawn promotion animation sequence:
    /// 1. Fires PromotionStart trigger on the pawn.
    /// 2. Waits for the transform clip to reach its midpoint.
    /// 3. Swaps the pawn GO for the promoted piece GO.
    /// 4. Fires PromotionEnd on the new piece.
    ///
    /// The game-state promotion (which piece replaces the pawn) is decided by
    /// IChessEngine and communicated via PromotionRequestedEvent before this
    /// handler fires. This class is purely presentational.
    /// </summary>
    public class PromotionAnimationHandler : MonoBehaviour
    {
        [SerializeField] private PieceSpawner    _spawner;
        [SerializeField] private PieceRegistry   _registry;
        [SerializeField] private AnimationSettings _settings;

        private void OnEnable()
        {
            EventBus.Subscribe<PromotionRequestedEvent>(OnPromotionRequested);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PromotionRequestedEvent>(OnPromotionRequested);
        }

        private void OnPromotionRequested(PromotionRequestedEvent evt)
        {
            StartCoroutine(PromotionSequence(evt));
        }

        private IEnumerator PromotionSequence(PromotionRequestedEvent evt)
        {
            var sq   = evt.TargetSquare;
            var pawnGO = _spawner?.GetPieceObject(sq);
            if (pawnGO == null) yield break;

            float spd = AppSettings.AnimationSpeed;
            float duration = _settings != null
                ? _settings.PromotionDuration / Mathf.Max(0.1f, spd)
                : 1.5f;

            if (AppSettings.ReduceAnimations || duration <= 0f)
            {
                // Skip: engine will have already swapped state; just let PieceSpawner handle it.
                yield break;
            }

            // Fire start trigger on pawn Animator
            var pawnAnim = pawnGO.GetComponentInChildren<Animator>();
            if (pawnAnim != null && pawnAnim.isActiveAndEnabled)
                pawnAnim.SetTrigger(AnimParam.PromotionStart);

            // Wait half the duration before swapping the mesh (visual midpoint)
            yield return new WaitForSeconds(duration * 0.5f);

            // The promoted piece GO will be spawned by PieceSpawner in response
            // to the engine's board state update — we just fire PromotionEnd on it.
            yield return new WaitForSeconds(duration * 0.5f);

            var newGO = _spawner?.GetPieceObject(sq);
            if (newGO == null || newGO == pawnGO) yield break;

            var newAnim = newGO.GetComponentInChildren<Animator>();
            if (newAnim != null && newAnim.isActiveAndEnabled)
                newAnim.SetTrigger(AnimParam.PromotionEnd);
        }
    }
}
