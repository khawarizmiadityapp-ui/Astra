using Astra.Animation;
using Astra.Input;
using UnityEngine;

namespace Astra.Player
{
    /// <summary>
    /// Top-down 2D Rigidbody2D player movement controller for Project ASTRA.
    /// Supports four-directional movement with optional normalized diagonal movement
    /// and drives Animator parameters for Idle/Walk directional states.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovement2D : MonoBehaviour
    {
        [Header("Dependencies")]
        [Tooltip("Input reader supplying keyboard and virtual joystick movement vectors.")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("Optional Animator driven by MoveX, MoveY, and IsMoving parameters.")]
        [SerializeField] private Animator animator;

        [Header("Movement Settings")]
        [Tooltip("Maximum movement speed in Unity units per second.")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;

        [Tooltip("When enabled, diagonal input is allowed and normalized. When disabled, input snaps to 4 cardinal directions.")]
        [SerializeField] private bool allowDiagonalMovement = true;

        [Tooltip("Velocity change rate in units/sec^2 for smooth movement. Set to 0 for instant response.")]
        [SerializeField, Min(0f)] private float acceleration = 40f;

        [Header("Animation")]
        [Tooltip("Initial facing direction before the player moves (default: Down).")]
        [SerializeField] private Vector2 defaultFacingDirection = Vector2.down;

        private Rigidbody2D rb;
        private Vector2 moveDirection;
        private bool isMovementLocked;

        public Vector2 FacingDirection { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsMovementLocked => isMovementLocked;

        /// <summary>
        /// Locks or unlocks player movement (used during dialogue or cutscenes).
        /// </summary>
        public void SetMovementLocked(bool locked)
        {
            isMovementLocked = locked;
            if (locked)
            {
                moveDirection = Vector2.zero;
                IsMoving = false;
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                }
                UpdateAnimator();
            }
        }

        public float MoveSpeed
        {
            get => moveSpeed;
            set => moveSpeed = Mathf.Max(0f, value);
        }

        public bool AllowDiagonalMovement
        {
            get => allowDiagonalMovement;
            set => allowDiagonalMovement = value;
        }

        private void Reset()
        {
            ConfigureRigidbody();
            inputReader = GetComponent<PlayerInputReader>();
            animator = GetComponentInChildren<Animator>();
        }

        private void Awake()
        {
            ConfigureRigidbody();

            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            FacingDirection = defaultFacingDirection.sqrMagnitude > 0.001f
                ? GetCardinalDirection(defaultFacingDirection)
                : Vector2.down;
        }

        private void OnDisable()
        {
            moveDirection = Vector2.zero;
            IsMoving = false;

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            UpdateAnimator();
        }

        private void Update()
        {
            if (isMovementLocked)
            {
                moveDirection = Vector2.zero;
                IsMoving = false;
                UpdateAnimator();
                return;
            }

            Vector2 rawInput = inputReader != null ? inputReader.MoveInput : Vector2.zero;
            moveDirection = ProcessMovementInput(rawInput);

            IsMoving = moveDirection.sqrMagnitude > 0.0001f;
            if (IsMoving)
            {
                FacingDirection = GetCardinalDirection(moveDirection);
            }

            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            Vector2 targetVelocity = moveDirection * moveSpeed;

            if (acceleration > 0f)
            {
                rb.linearVelocity = Vector2.MoveTowards(
                    rb.linearVelocity,
                    targetVelocity,
                    acceleration * Time.fixedDeltaTime);
            }
            else
            {
                rb.linearVelocity = targetVelocity;
            }
        }

        private void ConfigureRigidbody()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                return;
            }

            rb.gravityScale = 0f;
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private Vector2 ProcessMovementInput(Vector2 input)
        {
            if (input.sqrMagnitude <= 0.0001f)
            {
                return Vector2.zero;
            }

            if (!allowDiagonalMovement)
            {
                float magnitude = Mathf.Clamp01(input.magnitude);
                return GetCardinalDirection(input) * magnitude;
            }

            // Normalize diagonal input so diagonal speed never exceeds cardinal speed,
            // while preserving analog joystick tilt below magnitude 1.
            return input.sqrMagnitude > 1f ? input.normalized : input;
        }

        private static Vector2 GetCardinalDirection(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
            {
                return direction.x >= 0f ? Vector2.right : Vector2.left;
            }

            return direction.y >= 0f ? Vector2.up : Vector2.down;
        }

        private void UpdateAnimator()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            animator.SetFloat(PlayerAnimatorParameters.MoveX, FacingDirection.x);
            animator.SetFloat(PlayerAnimatorParameters.MoveY, FacingDirection.y);
            animator.SetBool(PlayerAnimatorParameters.IsMoving, IsMoving);
        }
    }
}
