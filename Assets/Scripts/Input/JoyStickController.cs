using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace I1.Utils.InputHelper
{ 
    public class JoyStickController : MonoBehaviourSingletonBase<JoyStickController>
    {
        [SerializeField] private Image[] Focus;
        [SerializeField] private Transform JoyStickStartTm;
        [SerializeField] private Transform JoyStickTm;
        [SerializeField] private float joyStickMaxDistance;

        private bool isPressing;

        protected override bool MarkAsDontDestroyOnLoad => false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ResetInstance();
        }

        public Vector3 GetMovementVector()
        {
            var direction = Vector3.zero;
            if (Input.GetKey(KeyCode.W))
            {
                direction += Vector3.up;
            }
            if (Input.GetKey(KeyCode.S))
            {
                direction -= Vector3.up;
            }
            if (Input.GetKey(KeyCode.A))
            {
                direction -= Vector3.right;
            }
            if (Input.GetKey(KeyCode.D))
            {
                direction += Vector3.right;
            }
            if (direction != Vector3.zero)
            {
                return direction;
            }

            if (!isPressing)
            {
                return Vector3.zero;
            }
            return Vector3.ClampMagnitude(Input.mousePosition - JoyStickStartTm.position, joyStickMaxDistance) / joyStickMaxDistance;
        }
        void Update()
        {
            isPressing = false;
            if (EventSystem.current != null && IsPointerOverUIObject())
            {
                return;
            }
            
            if (Input.GetMouseButtonDown(0))
            {
                JoyStickStartTm.position = Input.mousePosition;
            }
            if (Input.GetMouseButton(0))
            {
                isPressing = true;
                JoyStickTm.position = JoyStickStartTm.position + Vector3.ClampMagnitude(Input.mousePosition - JoyStickStartTm.position, joyStickMaxDistance);
            }
            else
            {
                JoyStickTm.position = JoyStickStartTm.position;
            }
        }
        void LateUpdate()
        {
            UpdateHighlight();
        }

        private void UpdateHighlight()
        {
            var vector = GetMovementVector();
            Focus[0].color = new Color(1,1,1, vector.x / -2 + vector.y / 2);
            Focus[1].color = new Color(1,1,1, vector.x / 2 + vector.y / 2);
            Focus[2].color = new Color(1,1,1, vector.x / 2 + vector.y / -2);
            Focus[3].color = new Color(1,1,1, vector.x / -2 + vector.y / -2);
        }

        private bool IsPointerOverUIObject()
        {
            PointerEventData eventDataCurrentPosition = new PointerEventData(EventSystem.current);
            eventDataCurrentPosition.position = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventDataCurrentPosition, results);
            return results.Count > 0;
        }
    }
}