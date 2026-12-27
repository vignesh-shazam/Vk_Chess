using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChessRealms.Core
{
    /// <summary>
    /// Type-safe publish/subscribe event bus. Use for loosely coupled cross-system
    /// communication (e.g. chess engine -> animation system).
    ///
    /// Usage:
    ///   EventBus.Subscribe<PieceMoveEvent>(OnPieceMove);
    ///   EventBus.Publish(new PieceMoveEvent(...));
    ///   EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMove);
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _handlers = new();
        private static readonly Stack<List<Delegate>> _listPool = new();

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>();
                _handlers[type] = list;
            }

            list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (_handlers.TryGetValue(type, out var list))
                list.Remove(handler);
        }

        public static void Publish<T>(T evt)
        {
            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var list) || list.Count == 0) return;

            // Borrow a pooled list to tolerate handler-triggered unsubscribes without GC churn.
            var copy = _listPool.Count > 0 ? _listPool.Pop() : new List<Delegate>(list.Count);
            copy.AddRange(list);
            try
            {
                for (int i = 0; i < copy.Count; i++)
                {
                    try
                    {
                        ((Action<T>)copy[i]).Invoke(evt);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[EventBus] Handler threw for {type.Name}: {ex}");
                    }
                }
            }
            finally
            {
                copy.Clear();
                _listPool.Push(copy);
            }
        }

        /// <summary>Remove all subscribers. Call between scenes to prevent leaks.</summary>
        public static void ClearAll() => _handlers.Clear();
    }
}
