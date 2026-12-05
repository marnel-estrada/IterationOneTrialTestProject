using UnityEngine;

namespace I1.Utils
{
    public abstract class MonoBehaviourSingletonAutoCreate<T> : MonoBehaviour where T : MonoBehaviourSingletonAutoCreate<T>
    {
        private static T instance;

        public static T Get
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject(typeof(T).ToString());
                    instance = go.AddComponent<T>();
                }

                return instance;
            }
        }

        public static bool Exists => instance != null;

        // Generic types can't use [RuntimeInitializeOnLoadMethod]. Each concrete subclass calls this
        // from its own SubsystemRegistration method so the instance is cleared when domain reload is disabled.
        protected static void ResetInstance()
        {
            instance = null;
        }

        protected void Awake()
        {
            if (instance != null && instance.GetInstanceID() != GetInstanceID())
            {
                Destroy(gameObject);
                return;
            }

            if (MarkAsDontDestroyOnLoad)
            {
                DontDestroyOnLoad(this);
            }

            instance = (T)this;
        }

        protected void OnDestroy()
        {
            if (instance != null && instance.GetInstanceID() == GetInstanceID())
            {
                instance = null;
            }
        }

        protected abstract bool MarkAsDontDestroyOnLoad { get; }
    }
}