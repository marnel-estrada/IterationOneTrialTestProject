using UnityEngine;

namespace I1.Utils.InputHelper
{
    public interface IDeviceInput
    {
        Vector3 CurrentPosition { get; }

        bool CheckPressed();

        bool CheckReleased();

        bool CheckHold();

        bool CheckZoom(out float zoomFactor);
    }
}