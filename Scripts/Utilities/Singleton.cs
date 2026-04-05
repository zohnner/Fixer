// ============================================================
// Singleton.cs
// Utilities/Singleton.cs
//
// Generic Singleton base class for manager objects.
// Inherit from this instead of MonoBehaviour for any manager
// that should have exactly one instance across scenes.
//
// USAGE:
//   public class GameManager : Singleton<GameManager> { }
//   Then access via: GameManager.Instance.DoThing();
//
// CLAUDE CODE NOTE:
//   All manager classes in this project extend Singleton<T>.
//   Do not add [RequireComponent] to Singleton subclasses —
//   attach components manually in the Inspector.
// ============================================================

using UnityEngine;

namespace Fixer.Utilities
{
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;
        private static readonly object _lock = new object();
        private static bool _applicationIsQuitting = false;

        public static T Instance
        {
            get
            {
                if (_applicationIsQuitting)
                {
                    Debug.LogWarning($"[Singleton] Instance of {typeof(T)} requested after application quit. Returning null.");
                    return null;
                }

                lock (_lock)
                {
                    if (_instance == null)
                    {
                        _instance = (T)FindObjectOfType(typeof(T));

                        if (FindObjectsOfType(typeof(T)).Length > 1)
                        {
                            Debug.LogError($"[Singleton] More than one instance of {typeof(T)} found. This should not happen.");
                            return _instance;
                        }

                        if (_instance == null)
                        {
                            GameObject singleton = new GameObject($"[Singleton] {typeof(T)}");
                            _instance = singleton.AddComponent<T>();
                            DontDestroyOnLoad(singleton);
                            Debug.Log($"[Singleton] Created new instance of {typeof(T)}.");
                        }
                    }

                    return _instance;
                }
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogWarning($"[Singleton] Duplicate instance of {typeof(T)} destroyed.");
                Destroy(gameObject);
                return;
            }

            _instance = this as T;
            DontDestroyOnLoad(gameObject);
        }

        protected virtual void OnApplicationQuit()
        {
            _applicationIsQuitting = true;
        }
    }
}
