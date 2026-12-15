using UnityEngine;
using UnityEngine.EventSystems;

namespace Astra.UI
{
    /// <summary>
    /// Touch-friendly virtual joystick built on Unity UI pointer interfaces.
    /// Designed for Screen Space Overlay canvases on Android in landscape orientation.
    /// </summary>
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("UI References")]
        [Tooltip("Outer joystick ring RectTransform. Defaults to this object's RectTransform.")]
        [SerializeField] private RectTransform background;

        [Tooltip("Inner movable thumb knob RectTransform.")]
        [SerializeField] private RectTransform handle;

        [Header("Behavior")]
        [Tooltip("Minimum normalized stick deflection required before outputting movement.")]
        [SerializeField, Range(0f, 0.9f)] private float deadZone = 0.1f;

        [Tooltip("Maximum handle travel distance as a multiplier of the background radius.")]
        [SerializeField, Range(0.25f, 1.5f)] private float handleRange = 1f;

        /// <summary>
        /// Current joystick direction vector with magnitude in [0, 1].
        /// </summary>
        public Vector2 Direction { get; private set; }

        /// <summary>
        /// True while a pointer/finger is actively holding the joystick.
        /// </summary>
        public bool IsActive { get; private set; }

        private void Awake()
        {
            if (background == null)
            {
                background = transform as RectTransform;
            }

            ResetJoystick();
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsActive = true;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                return;
            }

            Vector2 radius = background.sizeDelta * 0.5f;
            if (radius.x <= 0f || radius.y <= 0f)
            {
                return;
            }

            Vector2 normalized = new Vector2(localPoint.x / radius.x, localPoint.y / radius.y);
            float magnitude = normalized.magnitude;

            if (magnitude > 1f)
            {
                normalized /= magnitude;
                magnitude = 1f;
            }

            if (magnitude < deadZone)
            {
                Direction = Vector2.zero;
            }
            else
            {
                float remappedMagnitude = (magnitude - deadZone) / (1f - deadZone);
                Direction = normalized.normalized * Mathf.Clamp01(remappedMagnitude);
            }

            if (handle != null)
            {
                handle.anchoredPosition = normalized * radius * handleRange;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetJoystick();
        }

        private void ResetJoystick()
        {
            IsActive = false;
            Direction = Vector2.zero;

            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }
    }
}
