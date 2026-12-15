using Astra.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Astra.Input
{
    /// <summary>
    /// Reads player movement input from Unity's Input System (keyboard/gamepad)
    /// and an optional <see cref="VirtualJoystick"/> for Android touch controls.
    /// Keeps all input acquisition decoupled from <see cref="Astra.Player.PlayerMovement2D"/>.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [Header("Unity Input System")]
        [Tooltip("Optional Move InputActionReference (e.g., InputSystem_Actions -> Player/Move). " +
                 "If left unassigned, a built-in WASD + Arrow Keys action is created automatically.")]
        [SerializeField] private InputActionReference moveActionReference;

        [Header("Mobile Touch Input")]
        [Tooltip("Optional on-screen VirtualJoystick for Android touch movement.")]
        [SerializeField] private VirtualJoystick virtualJoystick;

        [Header("Filtering")]
        [Tooltip("Minimum input magnitude required to register movement.")]
        [SerializeField, Range(0f, 0.5f)] private float inputDeadZone = 0.05f;

        private InputAction fallbackMoveAction;
        private InputAction activeMoveAction;
        private bool ownsActionLifetime;

        /// <summary>
        /// Combined movement input vector clamped to a maximum magnitude of 1.
        /// </summary>
        public Vector2 MoveInput { get; private set; }

        /// <summary>
        /// True when MoveInput exceeds the configured dead zone.
        /// </summary>
        public bool HasMoveInput => MoveInput.sqrMagnitude > 0f;

        private void Awake()
        {
            if (moveActionReference != null && moveActionReference.action != null)
            {
                activeMoveAction = moveActionReference.action;
                ownsActionLifetime = false;
            }
            else
            {
                fallbackMoveAction = CreateFallbackKeyboardMoveAction();
                activeMoveAction = fallbackMoveAction;
                ownsActionLifetime = true;
            }
        }

        private void OnEnable()
        {
            activeMoveAction?.Enable();
        }

        private void OnDisable()
        {
            if (ownsActionLifetime)
            {
                activeMoveAction?.Disable();
            }

            MoveInput = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (fallbackMoveAction != null)
            {
                fallbackMoveAction.Disable();
                fallbackMoveAction.Dispose();
                fallbackMoveAction = null;
            }
        }

        private void Update()
        {
            Vector2 actionInput = activeMoveAction != null
                ? activeMoveAction.ReadValue<Vector2>()
                : Vector2.zero;

            Vector2 joystickInput = virtualJoystick != null
                ? virtualJoystick.Direction
                : Vector2.zero;

            // Prioritize touch joystick while actively used; otherwise use keyboard/gamepad input.
            Vector2 rawInput = (virtualJoystick != null && virtualJoystick.IsActive && joystickInput.sqrMagnitude > 0f)
                ? joystickInput
                : actionInput;

            if (rawInput.sqrMagnitude < inputDeadZone * inputDeadZone)
            {
                MoveInput = Vector2.zero;
                return;
            }

            MoveInput = Vector2.ClampMagnitude(rawInput, 1f);
        }

        /// <summary>
        /// Allows binding a VirtualJoystick instance at runtime (e.g., from a HUD prefab).
        /// </summary>
        public void SetVirtualJoystick(VirtualJoystick joystick)
        {
            virtualJoystick = joystick;
        }

        private static InputAction CreateFallbackKeyboardMoveAction()
        {
            var action = new InputAction(
                name: "Move",
                type: InputActionType.Value,
                expectedControlType: "Vector2");

            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            return action;
        }
    }
}
