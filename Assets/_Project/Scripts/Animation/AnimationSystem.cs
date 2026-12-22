using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;
using ChessRealms.Board;
using ChessRealms.Characters;
using ChessRealms.Data;

namespace ChessRealms.Animation
{
    /// <summary>
    /// Central coordinator for all piece animations.
    ///
    /// Responsibilities:
    /// - Intercepts PieceMoveEvent and drives arc movement via PieceMoveAnimator.
    /// - Queues concurrent moves so castling (King + Rook) plays simultaneously.
    /// - Fires check, checkmate, and victory animations on the correct pieces.
    /// - Respects AnimationSpeed (AppSettings) and ReduceAnimations accessibility flag.
    /// - Game state is NEVER altered here — animations are purely presentational.
    ///   The chess engine is authoritative; we only respond to its published events.
    ///
    /// Phase 04: full event-driven animation pipeline with speed/skip support.
    /// Phase 06: Stockfish AI moves routed through here automatically.
    /// </summary>
    public class AnimationSystem : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies (assign in Inspector)
        // ------------------------------------------------------------------ //
        [SerializeField] private AnimationSettings _settings;
        [SerializeField] private PieceSpawner      _spawner;
        [SerializeField] private BoardController   _board;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //

        // Per-piece animators keyed by square; rebuilt when pieces are spawned.
        private readonly Dictionary<BoardSquare, PieceMoveAnimator> _animators = new();

        // Count of moves currently animating — used to gate input if desired.
        private int _animatingCount;
        public bool IsAnimating => _animatingCount > 0;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMove);
            EventBus.Subscribe<CheckEvent>(OnCheck);
            EventBus.Subscribe<CheckmateEvent>(OnCheckmate);
            EventBus.Subscribe<GameEndedEvent>(OnGameEnded);
            EventBus.Subscribe<PromotionRequestedEvent>(OnPromotionRequested);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMove);
            EventBus.Unsubscribe<CheckEvent>(OnCheck);
            EventBus.Unsubscribe<CheckmateEvent>(OnCheckmate);
            EventBus.Unsubscribe<GameEndedEvent>(OnGameEnded);
            EventBus.Unsubscribe<PromotionRequestedEvent>(OnPromotionRequested);
        }

        // ------------------------------------------------------------------ //
        //  Registration — called by PieceSpawner after spawning each piece
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Register a newly spawned piece so the AnimationSystem can drive it.
        /// PieceSpawner calls this after Instantiate.
        /// </summary>
        public void RegisterPiece(BoardSquare sq, GameObject pieceGO)
        {
            if (pieceGO == null) return;

            var anim = pieceGO.GetComponent<PieceMoveAnimator>();
            if (anim == null)
                anim = pieceGO.AddComponent<PieceMoveAnimator>();

            var animator = pieceGO.GetComponentInChildren<Animator>();
            anim.Initialize(animator, _settings);

            _animators[sq] = anim;
        }

        public void UnregisterPiece(BoardSquare sq) => _animators.Remove(sq);

        public void ClearAll() => _animators.Clear();

        // ------------------------------------------------------------------ //
        //  Idle / hover animations
        // ------------------------------------------------------------------ //

        /// <summary>Start the selection-hover bob on the piece at the given square.</summary>
        public void PlaySelectHover(BoardSquare sq, bool selected)
        {
            if (!_animators.TryGetValue(sq, out var anim)) return;
            anim.SetBool(AnimParam.IsSelected, selected);

            if (selected && !AppSettings.ReduceAnimations)
                StartCoroutine(HoverBobCoroutine(anim, sq));
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnPieceMove(PieceMoveEvent evt)
        {
            var move  = evt.Move;
            float spd = AppSettings.AnimationSpeed;

            // ---- Capture: despawn target first (or en passant target) ----
            var captureSquare = move.IsEnPassant
                ? new BoardSquare(move.To.File, move.From.Rank)
                : move.To;

            if (_animators.TryGetValue(captureSquare, out var capturedAnim))
            {
                _animators.Remove(captureSquare);
                // The PieceSpawner already destroys the captured GO;
                // we just clean up our reference.
            }

            // ---- Animate the main piece ----
            AnimatePieceTravel(move.From, move.To, move.Special, evt.Move.From, spd,
                isCaptureMove: !move.IsEnPassant && _spawner?.GetPieceObject(move.To) != null);

            // ---- Castling: also animate the rook ----
            if (move.IsCastle)
            {
                bool kingside = move.Special == SpecialMoveType.CastleKingside;
                int rank      = move.From.Rank;
                var rookFrom  = new BoardSquare(kingside ? 7 : 0, rank);
                var rookTo    = new BoardSquare(kingside ? 5 : 3, rank);

                float rookDuration = _settings != null
                    ? _settings.CastleRookDuration / Mathf.Max(0.1f, spd)
                    : 0.4f;
                AnimatePieceTravel(rookFrom, rookTo, SpecialMoveType.None, rookFrom, spd,
                    isCaptureMove: false);
            }
        }

        private void OnCheck(CheckEvent evt)
        {
            // Find king of the player in check and fire the reaction trigger.
            foreach (var kv in _animators)
            {
                var go = _spawner?.GetPieceObject(kv.Key);
                if (go == null) continue;
                var pvc = go.GetComponent<PieceViewController>();
                if (pvc != null && pvc.PieceType == ChessPieceType.King
                                && pvc.PieceColor == evt.PlayerInCheck)
                {
                    kv.Value.PlayTrigger(AnimParam.CheckReaction);
                    break;
                }
            }
        }

        private void OnCheckmate(CheckmateEvent evt)
        {
            // Losing king plays defeat; all winning-side pieces play victory.
            foreach (var kv in _animators)
            {
                var go = _spawner?.GetPieceObject(kv.Key);
                if (go == null) continue;
                var pvc = go.GetComponent<PieceViewController>();
                if (pvc == null) continue;

                if (pvc.PieceColor == evt.LosingColor)
                    kv.Value.PlayTrigger(AnimParam.Checkmate);
                else
                    kv.Value.PlayTrigger(AnimParam.Victory);
            }
        }

        private void OnGameEnded(GameEndedEvent evt)
        {
            // If the game ended without checkmate (resign, timeout, draw),
            // stop all move animations immediately.
            if (evt.Result == GameResult.Resigned  ||
                evt.Result == GameResult.Timeout   ||
                evt.Result == GameResult.Draw       ||
                evt.Result == GameResult.Stalemate)
            {
                foreach (var anim in _animators.Values)
                    anim.StopActive();
            }
        }

        private void OnPromotionRequested(PromotionRequestedEvent evt)
        {
            if (!_animators.TryGetValue(evt.TargetSquare, out var anim)) return;
            anim.PlayTrigger(AnimParam.PromotionStart);
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private void AnimatePieceTravel(
            BoardSquare    from,
            BoardSquare    to,
            SpecialMoveType special,
            BoardSquare    logicalFrom,
            float          speedMult,
            bool           isCaptureMove)
        {
            if (!_animators.TryGetValue(from, out var anim)) return;

            // Re-key the animator from -> to
            _animators.Remove(from);
            _animators[to] = anim;

            Vector3 dest = _board != null
                ? _board.SquareToWorld(to)
                : new Vector3(to.File, 0f, to.Rank);

            var go  = _spawner?.GetPieceObject(to);
            var pvc = go?.GetComponent<PieceViewController>();
            var pieceType = pvc?.PieceType ?? ChessPieceType.Pawn;

            if (AppSettings.ReduceAnimations)
            {
                anim.SnapTo(dest);
                return;
            }

            _animatingCount++;

            if (isCaptureMove)
            {
                anim.PlayCapture(dest, speedMult, () => _animatingCount--);
            }
            else
            {
                anim.PlayMove(dest, pieceType, speedMult, () => _animatingCount--);
            }
        }

        private IEnumerator HoverBobCoroutine(PieceMoveAnimator anim, BoardSquare sq)
        {
            if (_settings == null) yield break;

            float height = _settings.SelectHoverHeight;
            float period = _settings.SelectHoverPeriod;
            Vector3 basePos = anim.transform.position;

            while (anim != null && anim.GetBool_IsSelected())
            {
                float y = basePos.y + height * Mathf.Sin(Time.time * (2f * Mathf.PI / period));
                anim.transform.position = new Vector3(basePos.x, y, basePos.z);
                yield return null;
            }

            // Restore base Y when deselected
            if (anim != null)
                anim.transform.position = basePos;
        }
    }
}
