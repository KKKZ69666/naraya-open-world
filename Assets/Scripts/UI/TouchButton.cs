using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Naraya.UI
{
    /// <summary>
    /// Reliable press/hold/release touch button for mobile sprint, gas, brake, steer, jump, etc.
    /// </summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsHeld { get; private set; }
        public event Action OnPressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            IsHeld = true;
            OnPressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsHeld = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsHeld = false;
        }
    }

    /// <summary>
    /// Transparent drag area allowing camera rotation while simultaneously using the left joystick.
    /// </summary>
    public class CameraDragZone : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData eventData)
        {
            if (Naraya.Player.ThirdPersonCamera.Instance != null)
            {
                Naraya.Player.ThirdPersonCamera.Instance.AddLookDelta(eventData.delta);
            }
        }
    }
}
