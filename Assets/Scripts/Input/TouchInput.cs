using UnityEngine;
using UnityEngine.EventSystems;

namespace I1.Utils.InputHelper
{
    public class TouchInput : IDeviceInput
    {
        public Vector3 CurrentPosition
        {
            get
            {
                if (Input.touches.Length == 0)
                {
                    Debug.LogWarning("No touches found!");
                    return default;
                }

                return Input.touches[0].position;
            }
        }

        public bool CheckPressed()
        {
            if (Input.touchCount == 1 && (Input.touches[0].phase == TouchPhase.Began))
            {
                return true;
            }

            return false;
        }

        public bool CheckReleased()
        {
            if (Input.touchCount == 1 && Input.touches[0].phase == TouchPhase.Ended)
            {
                return true;
            }

            return false;
        }

        public bool CheckHold()
        {
            if (Input.touchCount == 1 && (Input.touches[0].phase == TouchPhase.Moved || Input.touches[0].phase == TouchPhase.Stationary))
            {
                return true;
            }

            return false;
        }

        public bool CheckZoom(out float zoomFactor)
        {
            zoomFactor = 1f;

            if (Input.touchCount == 2)
            {
                var touchPosA = Input.touches[0].position;
                var touchPosB = Input.touches[1].position;
                var distanceA = Vector3.Distance(touchPosA, touchPosB);

                var touchPosADelta = Input.touches[0].position - Input.touches[0].deltaPosition;
                var touchPosBDelta = Input.touches[1].position - Input.touches[1].deltaPosition;
                var distanceB = Vector3.Distance(touchPosADelta, touchPosBDelta);

                zoomFactor = distanceB / distanceA;
                return true;
            }

            return false;
        }
    }
}