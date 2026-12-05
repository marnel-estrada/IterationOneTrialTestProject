using UnityEngine;

namespace I1.Utils
{
    public abstract class MonoBehaviourSingletonBase<T> : MonoBehaviour where T : MonoBehaviourSingletonBase<T>
    {
        private static T instance = null;
        public static T Get => instance;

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