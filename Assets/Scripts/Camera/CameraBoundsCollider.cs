using System.Collections.Generic;
using UnityEngine;

namespace I1.Camera
{
    public class CameraBoundsCollider: MonoBehaviour
    {
        private new List<CameraBoundsCollider> collider = new();

        void Awake()
        {
            collider.Add(this);
        }

        private void OnDestroy()
        {
            collider.Remove(this);
        }
    }
}