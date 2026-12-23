using UnityEngine;
using UnityEngine.InputSystem;
using Camera = UnityEngine.Camera;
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
        [SerializeField] private Transform deckRoot;

        [Header("Pilot State")]
        [SerializeField] private AirshipController airship;
        [SerializeField] private bool disableInputWhilePiloting = true;

        private CharacterController _controller;
        private InputAction _moveAction;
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
            if (deckPlatform == null) deckPlatform = FindObjectOfType<DeckPlatformHandler>();
            if (airship == null) airship = FindObjectOfType<AirshipController>();
            SetupInputActions();
        }

        private void SetupInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            _jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _runAction = new InputAction("Run", InputActionType.Button, "<Keyboard>/leftShift");

            _moveAction.Enable();
            _jumpAction.Enable();
            _runAction.Enable();

            _moveAction.performed += ctx => _moveInput = ctx.ReadValue<Vector2>();
            _moveAction.canceled += ctx => _moveInput = Vector2.zero;
            _jumpAction.performed += _ => _jumpPressed = true;
            _runAction.performed += _ => _runPressed = true;
            _runAction.canceled += _ => _runPressed = false;
        }

        private void OnDestroy()
        {
            _moveAction?.Dispose();
            _jumpAction?.Dispose();
            _runAction?.Dispose();
        }

        private void Update()
        {
            UpdatePilotInputState();

            if (_inputEnabled)
            {
                HandleRotation();
            }

            if (_jumpPressed && _controller.isGrounded)
            {
                _verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpPressed = false;
            }
        }

        private void FixedUpdate()
        {
            ApplyPlatformMovement();

            Vector3 move = Vector3.zero;
            if (_inputEnabled)
            {
                float currentSpeed = _runPressed ? runSpeed : walkSpeed;
                Vector3 direction = GetMovementDirection();
                move = direction * currentSpeed * Time.fixedDeltaTime;
            }

            _verticalVelocity.y += gravity * Time.fixedDeltaTime;
            move.y = _verticalVelocity.y * Time.fixedDeltaTime;

            _controller.Move(move);

            if (_controller.isGrounded && _verticalVelocity.y < 0f)
            {
                _verticalVelocity.y = -2f;
            }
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

            Camera camera = Camera.main;
            if (camera == null)
            {
                Vector3 fallback = transform.right * horizontal.x + transform.forward * horizontal.y;
                fallback.y = 0f;
                if (fallback.sqrMagnitude > 1e-6f) fallback.Normalize();
                return fallback;
            }

            Vector3 worldDirection = camera.transform.right * horizontal.x + camera.transform.forward * horizontal.y;
            worldDirection.y = 0f;
            if (worldDirection.sqrMagnitude > 1e-6f) worldDirection.Normalize();

            return worldDirection;
        }

        private void ApplyPlatformMovement()
        {
            if (deckPlatform == null || deckRoot == null) return;

            if (deckPlatform.HasDelta)
            {
                deckPlatform.ApplyToPlayer(deckRoot);
            }
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
        }

        public bool IsInputEnabled => _inputEnabled;
    }
}