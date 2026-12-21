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

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!_handlers.ContainsKey(type))
                _handlers[type] = new List<Delegate>();

            _handlers[type].Add(handler);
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
            if (!_handlers.TryGetValue(type, out var list)) return;

            // Iterate a copy to tolerate handler-triggered unsubscribes.
            var copy = new List<Delegate>(list);
            foreach (var d in copy)
            {
                try
                {
                    ((Action<T>)d).Invoke(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventBus] Handler threw for {type.Name}: {ex}");
                }
            }
        }

        /// <summary>Remove all subscribers. Call between scenes to prevent leaks.</summary>
        public static void ClearAll() => _handlers.Clear();
    }
}
