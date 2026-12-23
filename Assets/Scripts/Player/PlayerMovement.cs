using UnityEngine;
using UnityEngine.InputSystem;
using KurirKepulauan.Airship;

namespace KurirKepulauan.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float runSpeed = 8f;
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -25f;
        [SerializeField] private float rotationSpeed = 360f;

        [Header("Platform Integration")]
        [SerializeField] private DeckPlatformHandler deckPlatform;

        [Header("Pilot State")]
        [SerializeField] private AirshipController airship;
        [SerializeField] private bool disableInputWhilePiloting = true;

        private CharacterController _controller;
        private InputAction _jumpAction;
        private InputAction _runAction;

        private Vector2 _moveInput;
        private bool _jumpPressed;
        private bool _runPressed;
        private Vector3 _verticalVelocity;
        private bool _inputEnabled = true;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (deckPlatform == null) deckPlatform = FindFirstObjectByType<DeckPlatformHandler>();
            if (airship == null) airship = FindFirstObjectByType<AirshipController>();
            SetupInputActions();
        }

        private void SetupInputActions()
        {
            _jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _runAction = new InputAction("Run", InputActionType.Button, "<Keyboard>/leftShift");

            _jumpAction.Enable();
            _runAction.Enable();

            _jumpAction.performed += _ => _jumpPressed = true;
            _runAction.performed += _ => _runPressed = true;
            _runAction.canceled += _ => _runPressed = false;
        }

        private void OnDestroy()
        {
            _jumpAction?.Dispose();
            _runAction?.Dispose();
        }

        private void Update()
        {
            UpdatePilotInputState();
            _moveInput = _inputEnabled ? ReadMoveInput() : Vector2.zero;

            if (!_inputEnabled)
            {
                _jumpPressed = false;
                return;
            }

            HandleRotation();

            if (_jumpPressed && _controller.enabled && _controller.isGrounded)
            {
                _verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpPressed = false;
            }
        }

        private void FixedUpdate()
        {
            if (_controller == null || !_controller.enabled)
            {
                _verticalVelocity = Vector3.zero;
                return;
            }

            Vector3 move = GetPlatformDelta();

            if (_inputEnabled)
            {
                float currentSpeed = _runPressed ? runSpeed : walkSpeed;
                Vector3 direction = GetMovementDirection();
                move += direction * currentSpeed * Time.fixedDeltaTime;
            }

            _verticalVelocity.y += gravity * Time.fixedDeltaTime;
            move.y += _verticalVelocity.y * Time.fixedDeltaTime;

            _controller.Move(move);

            if (_controller.isGrounded && _verticalVelocity.y < 0f)
            {
                _verticalVelocity.y = -2f;
            }
        }

        private Vector2 ReadMoveInput()
        {
            if (Keyboard.current == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;

            if (Keyboard.current.aKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.wKey.isPressed) y += 1f;
            if (Keyboard.current.sKey.isPressed) y -= 1f;

            return new Vector2(x, y);
        }

        private void UpdatePilotInputState()
        {
            if (disableInputWhilePiloting && airship != null)
            {
                _inputEnabled = !airship.IsPiloted;
            }
        }

        private void HandleRotation()
        {
            if (_moveInput.sqrMagnitude < 0.01f) return;

            Vector3 direction = GetMovementDirection();
            if (direction.sqrMagnitude < 1e-6f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        private Vector3 GetMovementDirection()
        {
            Vector3 horizontal = new Vector3(_moveInput.x, 0f, _moveInput.y);
            if (horizontal.sqrMagnitude < 0.01f) return Vector3.zero;

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            if (camera == null)
            {
                Vector3 fallback = transform.right * horizontal.x + transform.forward * horizontal.y;
                fallback.y = 0f;
                if (fallback.sqrMagnitude > 1e-6f) fallback.Normalize();
                return fallback;
            }

            Vector3 camForward = camera.transform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude < 1e-6f) camForward = transform.forward;
            camForward.Normalize();

            Vector3 camRight = camera.transform.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude < 1e-6f) camRight = transform.right;
            camRight.Normalize();

            Vector3 worldDirection = camRight * horizontal.x + camForward * horizontal.z;
            if (worldDirection.sqrMagnitude > 1e-6f) worldDirection.Normalize();

            return worldDirection;
        }

        private Vector3 GetPlatformDelta()
        {
            if (deckPlatform == null || !deckPlatform.HasDelta) return Vector3.zero;

            Vector3 delta = deckPlatform.GetDeltaForPlayer(transform);
            delta.y = 0f;
            return delta;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
        }

        public bool IsInputEnabled => _inputEnabled;
    }
}