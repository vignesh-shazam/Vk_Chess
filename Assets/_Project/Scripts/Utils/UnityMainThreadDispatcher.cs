using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using UnityEngine;

namespace ChessRealms.AI
{
    /// <summary>
    /// Queues callbacks from background threads and executes them
    /// on the Unity main thread during Update().
    ///
    /// Required because Unity API calls (transform, Instantiate, EventBus.Publish)
    /// must run on the main thread; Stockfish responses arrive on a Task thread.
    /// </summary>
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        private static UnityMainThreadDispatcher _instance;
        private readonly ConcurrentQueue<Action> _queue = new();

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            while (_queue.TryDequeue(out var action))
            {
                try { action(); }
                catch (Exception ex) { Debug.LogError($"[Dispatcher] {ex}"); }
            }
        }

        /// <summary>
        /// Execute <paramref name="action"/> on the Unity main thread.
        /// Returns a Task that completes when the action has run.
        /// </summary>
        public static Task RunAsync(Action action)
        {
            EnsureExists();
            var tcs = new TaskCompletionSource<bool>();
            _instance._queue.Enqueue(() =>
            {
                try   { action(); tcs.SetResult(true); }
                catch (Exception ex) { tcs.SetException(ex); }
            });
            return tcs.Task;
        }

        private static void EnsureExists()
        {
            if (_instance != null) return;
            var go = new GameObject("[MainThreadDispatcher]");
            go.AddComponent<UnityMainThreadDispatcher>();
        }
    }
}
