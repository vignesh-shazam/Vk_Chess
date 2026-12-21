using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;

namespace ChessRealms.Networking
{
    /// <summary>
    /// Client-side clock display.
    ///
    /// The server is authoritative for all clock values.
    /// This component interpolates locally between server updates so the
    /// clock display ticks smoothly, but always snaps to server values
    /// on ClockUpdateEvent or MoveConfirmedEvent.
    ///
    /// Never used to enforce timeouts — that is the server's job.
    /// </summary>
    public class MatchClock : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public float WhiteSecs { get; private set; }
        public float BlackSecs { get; private set; }
        public bool  IsRunning { get; private set; }
        public ChessColor ActiveSide { get; private set; } = ChessColor.White;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<ClockUpdateEvent>(OnClockUpdate);
            EventBus.Subscribe<MatchStartedEvent>(OnMatchStarted);
            EventBus.Subscribe<ServerMoveConfirmedEvent>(OnMoveConfirmed);
            EventBus.Subscribe<OpponentMoveReceivedEvent>(OnOpponentMove);
            EventBus.Subscribe<OnlineGameOverEvent>(OnGameOver);
            EventBus.Subscribe<GamePausedEvent>(OnPaused);
            EventBus.Subscribe<GameResumedEvent>(OnResumed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ClockUpdateEvent>(OnClockUpdate);
            EventBus.Unsubscribe<MatchStartedEvent>(OnMatchStarted);
            EventBus.Unsubscribe<ServerMoveConfirmedEvent>(OnMoveConfirmed);
            EventBus.Unsubscribe<OpponentMoveReceivedEvent>(OnOpponentMove);
            EventBus.Unsubscribe<OnlineGameOverEvent>(OnGameOver);
            EventBus.Unsubscribe<GamePausedEvent>(OnPaused);
            EventBus.Unsubscribe<GameResumedEvent>(OnResumed);
        }

        private void Update()
        {
            if (!IsRunning) return;

            if (ActiveSide == ChessColor.White)
                WhiteSecs = Mathf.Max(0f, WhiteSecs - Time.deltaTime);
            else
                BlackSecs = Mathf.Max(0f, BlackSecs - Time.deltaTime);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public void SetClocks(float whiteSecs, float blackSecs)
        {
            WhiteSecs = whiteSecs;
            BlackSecs = blackSecs;
        }

        public void StartClock(ChessColor activeSide)
        {
            ActiveSide = activeSide;
            IsRunning  = true;
        }

        public void StopClock() => IsRunning = false;

        /// <summary>Returns "M:SS" formatted string for the given side.</summary>
        public string GetDisplay(ChessColor side)
        {
            float secs  = side == ChessColor.White ? WhiteSecs : BlackSecs;
            int   m     = (int)secs / 60;
            int   s     = (int)secs % 60;
            return $"{m}:{s:D2}";
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnMatchStarted(MatchStartedEvent evt)
        {
            SetClocks(evt.Message.whiteClockSecs, evt.Message.blackClockSecs);
            StartClock(ChessColor.White);
        }

        private void OnClockUpdate(ClockUpdateEvent evt)
        {
            SetClocks(evt.Message.whiteClockSecs, evt.Message.blackClockSecs);
        }

        private void OnMoveConfirmed(ServerMoveConfirmedEvent evt)
        {
            SetClocks(evt.Message.whiteClockSecs, evt.Message.blackClockSecs);
            // Switch active side after our move
            ActiveSide = ActiveSide == ChessColor.White ? ChessColor.Black : ChessColor.White;
        }

        private void OnOpponentMove(OpponentMoveReceivedEvent evt)
        {
            SetClocks(evt.Message.whiteClockSecs, evt.Message.blackClockSecs);
            ActiveSide = ActiveSide == ChessColor.White ? ChessColor.Black : ChessColor.White;
        }

        private void OnGameOver(OnlineGameOverEvent _) => StopClock();
        private void OnPaused(GamePausedEvent _)       => StopClock();
        private void OnResumed(GameResumedEvent _)     => IsRunning = true;
    }
}
