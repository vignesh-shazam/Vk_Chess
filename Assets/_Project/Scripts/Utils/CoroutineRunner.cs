using System.Collections;
using UnityEngine;
using ChessRealms.Utils;

namespace ChessRealms.Utils
{
    /// <summary>
    /// Provides a persistent MonoBehaviour for running coroutines from
    /// non-MonoBehaviour classes (e.g. pure-C# services).
    /// </summary>
    public class CoroutineRunner : PersistentSingleton<CoroutineRunner>
    {
        public static Coroutine Run(IEnumerator routine)
        {
            if (Instance == null)
            {
                var go = new GameObject("[CoroutineRunner]");
                go.AddComponent<CoroutineRunner>();
            }
            return Instance.StartCoroutine(routine);
        }

        public static void Stop(Coroutine routine)
        {
            if (Instance != null && routine != null)
                Instance.StopCoroutine(routine);
        }
    }
}
