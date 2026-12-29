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
    /// Initialized on the main thread before the first scene loads so
    /// background threads can safely enqueue without calling Unity APIs.
    /// </summary>
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        private static UnityMainThreadDispatcher _instance;
        private static readonly ConcurrentQueue<Action> _queue = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            while (_queue.TryDequeue(out _)) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnMainThread()
        {
            if (_instance != null) return;
            var existing = FindAnyObjectByType<UnityMainThreadDispatcher>();
            if (existing != null)
            {
                _instance = existing;
                return;
            }
            var go = new GameObject("[MainThreadDispatcher]");
            go.AddComponent<UnityMainThreadDispatcher>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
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
        /// Safe to call from any thread once initialized before scene load.
        /// </summary>
        public static Task RunAsync(Action action)
        {
            if (action == null) return Task.CompletedTask;
            var tcs = new TaskCompletionSource<bool>();
            _queue.Enqueue(() =>
            {
                try   { action(); tcs.SetResult(true); }
                catch (Exception ex) { tcs.SetException(ex); }
            });
            return tcs.Task;
        }
    }
}
