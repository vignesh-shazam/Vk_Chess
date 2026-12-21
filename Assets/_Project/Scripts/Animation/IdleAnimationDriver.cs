using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Characters;
using ChessRealms.Data;

namespace ChessRealms.Animation
{
    /// <summary>
    /// Starts the Idle animation on every piece Animator once the board is set up,
    /// and randomises the starting offset so all pieces don't breathe in unison.
    ///
    /// Also disables idle animation when ReduceAnimations is on (accessibility).
    /// </summary>
    public class IdleAnimationDriver : MonoBehaviour
    {
        [SerializeField] private PieceSpawner _spawner;

        private void OnEnable()
        {
            EventBus.Subscribe<GameStartedEvent>(OnGameStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
        }

        private void OnGameStarted(GameStartedEvent _)
        {
            if (AppSettings.ReduceAnimations) return;
            StartCoroutine(InitIdlesNextFrame());
        }

        private IEnumerator InitIdlesNextFrame()
        {
            // Wait one frame so PieceSpawner has finished instantiating.
            yield return null;

            for (int f = 0; f < 8; f++)
            {
                for (int r = 0; r < 8; r++)
                {
                    var sq = new ChessRealms.Chess.BoardSquare(f, r);
                    var go = _spawner?.GetPieceObject(sq);
                    if (go == null) continue;

                    var anim = go.GetComponentInChildren<Animator>();
                    if (anim == null || !anim.isActiveAndEnabled) continue;

                    // Random offset within the idle clip length to desynchronise.
                    float offset = Random.value;
                    anim.Play(AnimParam.State.Idle, 0, offset);
                }
            }
        }
    }
}
