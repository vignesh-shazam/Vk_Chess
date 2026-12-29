using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChessRealms.Core
{
    /// <summary>
    /// Lightweight service locator. Services register themselves at Awake;
    /// consumers resolve at Start or later. Prefer injection via Inspector
    /// references where possible; use this only for truly global services.
    /// </summary>
    public class ServiceLocator : MonoBehaviour
    {
        public static ServiceLocator Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        private readonly Dictionary<Type, object> _services = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>Register a service. Overwrites any existing registration for that type.</summary>
        public void Register<T>(T service) where T : class
        {
            _services[typeof(T)] = service;
            Debug.Log($"[ServiceLocator] Registered: {typeof(T).Name}");
        }

        /// <summary>Resolve a service. Returns null and logs a warning if not found.</summary>
        public T Get<T>() where T : class
        {
            if (_services.TryGetValue(typeof(T), out var service))
                return service as T;

            Debug.LogWarning($"[ServiceLocator] Service not found: {typeof(T).Name}");
            return null;
        }

        /// <summary>Returns true if a service is registered.</summary>
        public bool IsRegistered<T>() where T : class => _services.ContainsKey(typeof(T));

        /// <summary>Remove a service registration (e.g. on scene unload).</summary>
        public void Unregister<T>() where T : class => _services.Remove(typeof(T));
    }
}
