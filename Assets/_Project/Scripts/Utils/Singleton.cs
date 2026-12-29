using UnityEngine;

namespace ChessRealms.Utils
{
    /// <summary>
    /// Generic MonoBehaviour singleton base. Inherit and use Instance.
    /// Does NOT call DontDestroyOnLoad — override Awake if you need persistence.
    /// </summary>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;
        private static bool _isQuitting;

        public static T Instance
        {
            get
            {
                if (_isQuitting) return null;
                if (_instance == null)
                    _instance = FindFirstObjectByType<T>();
                return _instance;
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this as T;
            _isQuitting = false;
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        protected virtual void OnApplicationQuit()
        {
            _isQuitting = true;
        }
    }

    /// <summary>
    /// Persistent singleton that survives scene loads.
    /// </summary>
    public abstract class PersistentSingleton<T> : Singleton<T> where T : MonoBehaviour
    {
        protected override void Awake()
        {
            base.Awake();
            if (this == Instance)
                DontDestroyOnLoad(gameObject);
        }
    }
}
