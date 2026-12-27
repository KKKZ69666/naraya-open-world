using UnityEngine;
using UnityEngine.EventSystems;

namespace Naraya.UI
{
    /// <summary>
    /// Smooth multi-touch virtual movement joystick for Android.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Background;
        public RectTransform Handle;
        public float MaxRadius = 56f;

        public Vector2 InputValue { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Background == null || Handle == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                Background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint);

            Vector2 clamped = Vector2.ClampMagnitude(localPoint, MaxRadius);
            Handle.anchoredPosition = clamped;
            InputValue = clamped / MaxRadius;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            InputValue = Vector2.zero;
            if (Handle != null) Handle.anchoredPosition = Vector2.zero;
        }
    }
}
