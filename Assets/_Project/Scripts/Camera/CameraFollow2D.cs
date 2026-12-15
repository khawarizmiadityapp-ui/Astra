using UnityEngine;

namespace Astra.Camera
{
    /// <summary>
    /// Lightweight orthographic 2D camera follow controller with smooth damping
    /// and locked zero rotation, suitable for mobile Android performance.
    /// </summary>
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("Transform to follow (typically the Player).")]
        [SerializeField] private Transform target;

        [Header("Follow Settings")]
        [Tooltip("World-space offset from the target. Keep Z negative (e.g., -10) for 2D orthographic cameras.")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

        [Tooltip("Approximate time in seconds for the camera to catch up to the target. Set to 0 for instant follow.")]
        [SerializeField, Min(0f)] private float smoothTime = 0.15f;

        [Tooltip("If enabled, snaps immediately to the target on Start.")]
        [SerializeField] private bool snapOnStart = true;

        [Header("World Bounds (Optional)")]
        [Tooltip("Clamps camera position within minBounds and maxBounds so empty space outside the map is never shown.")]
        [SerializeField] private bool useBounds;
        [SerializeField] private Vector2 minBounds = new Vector2(-20f, -15f);
        [SerializeField] private Vector2 maxBounds = new Vector2(20f, 15f);

        private Vector3 currentVelocity;
        private UnityEngine.Camera cachedCamera;

        private void Awake()
        {
            cachedCamera = GetComponent<UnityEngine.Camera>();
            transform.rotation = Quaternion.identity;
        }

        private void Start()
        {
            if (snapOnStart && target != null)
            {
                SnapToTarget();
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = ClampToBounds(target.position + offset);

            if (smoothTime <= 0f)
            {
                transform.position = desiredPosition;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(
                    transform.position,
                    desiredPosition,
                    ref currentVelocity,
                    smoothTime);
            }

            transform.rotation = Quaternion.identity;
        }

        /// <summary>
        /// Assigns a new follow target at runtime.
        /// </summary>
        public void SetTarget(Transform newTarget, bool snapImmediately = false)
        {
            target = newTarget;
            if (snapImmediately && target != null)
            {
                SnapToTarget();
            }
        }

        /// <summary>
        /// Immediately positions the camera at the target plus offset and resets smoothing velocity.
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            currentVelocity = Vector3.zero;
            transform.position = ClampToBounds(target.position + offset);
            transform.rotation = Quaternion.identity;
        }

        private Vector3 ClampToBounds(Vector3 position)
        {
            if (!useBounds)
            {
                return position;
            }

            float halfHeight = (cachedCamera != null && cachedCamera.orthographic)
                ? cachedCamera.orthographicSize
                : 0f;
            float halfWidth = (cachedCamera != null && cachedCamera.orthographic)
                ? halfHeight * cachedCamera.aspect
                : 0f;

            float minX = minBounds.x + halfWidth;
            float maxX = maxBounds.x - halfWidth;
            float minY = minBounds.y + halfHeight;
            float maxY = maxBounds.y - halfHeight;

            position.x = minX <= maxX ? Mathf.Clamp(position.x, minX, maxX) : (minBounds.x + maxBounds.x) * 0.5f;
            position.y = minY <= maxY ? Mathf.Clamp(position.y, minY, maxY) : (minBounds.y + maxBounds.y) * 0.5f;
            return position;
        }
    }
}
