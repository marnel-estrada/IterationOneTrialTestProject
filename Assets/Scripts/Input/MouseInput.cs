using UnityEngine;
using UnityEngine.EventSystems;

namespace I1.Utils.InputHelper
{
    public class MouseInput : IDeviceInput
    {
        public Vector3 CurrentPosition => Input.mousePosition;

        public bool CheckPressed()
        {
            if (Input.GetMouseButtonDown(0))
            {
                return true;
            }

            return false;
        }

        public bool CheckReleased()
        {
            if (Input.GetMouseButtonUp(0))
            {
                return true;
            }

            return false;
        }

        public bool CheckHold()
        {
            if (Input.GetMouseButton(0))
            {
                return true;
            }

            return false;
        }

        public bool CheckZoom(out float zoomFactor)
        {
            zoomFactor = 1f;

            if (HandlePlusMinusZooming(out zoomFactor))
            {
                return true;
            }

            if (Input.mouseScrollDelta.y != 0f)
            {
                zoomFactor = 1f - .1f * Input.mouseScrollDelta.y;
                return true;
            }

            return false;
        }

        private bool HandlePlusMinusZooming(out float zoomFactor)
        {
            zoomFactor = 1f;
            if (Input.GetKey(KeyCode.KeypadPlus))
            {
                zoomFactor -= Time.deltaTime;
                return true;
            }

            if (Input.GetKey(KeyCode.KeypadMinus))
            {
                zoomFactor += Time.deltaTime;
                return true;
            }

            return false;
        }
    }
}