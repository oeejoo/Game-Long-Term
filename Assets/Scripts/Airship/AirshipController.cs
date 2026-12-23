using UnityEngine;
using UnityEngine.InputSystem;

namespace KurirKepulauan.Airship
{
    [RequireComponent(typeof(Rigidbody))]
    public class AirshipController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float forwardAcceleration = 50f;
        [SerializeField] private float backwardAcceleration = 30f;
        [SerializeField] private float turnTorque = 100f;
        [SerializeField] private float verticalAcceleration = 40f;
        [SerializeField] private float maxForwardSpeed = 25f;
        [SerializeField] private float maxBackwardSpeed = 12f;
        [SerializeField] private float maxVerticalSpeed = 15f;

        [Header("Pilot State")]
        [SerializeField] private bool isPiloted = false;

        private Rigidbody _rb;
        private InputAction _moveAction;
        private InputAction _verticalAction;
        private InputAction _turnAction;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = false;
            _rb.useGravity = false;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            SetupInputActions();
        }

        private void SetupInputActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("1DAxis")
                .With("Positive", "<Keyboard>/w")
                .With("Negative", "<Keyboard>/s");

            _turnAction = new InputAction("Turn", InputActionType.Value);
            _turnAction.AddCompositeBinding("1DAxis")
                .With("Positive", "<Keyboard>/d")
                .With("Negative", "<Keyboard>/a");

            _verticalAction = new InputAction("Vertical", InputActionType.Value);
            _verticalAction.AddCompositeBinding("1DAxis")
                .With("Positive", "<Keyboard>/space")
                .With("Negative", "<Keyboard>/leftShift");

            _moveAction.Enable();
            _turnAction.Enable();
            _verticalAction.Enable();
        }

        private void OnDestroy()
        {
            _moveAction?.Dispose();
            _turnAction?.Dispose();
            _verticalAction?.Dispose();
        }

        private void FixedUpdate()
        {
            if (!isPiloted) return;

            float moveInput = _moveAction.ReadValue<float>();
            float turnInput = _turnAction.ReadValue<float>();
            float verticalInput = _verticalAction.ReadValue<float>();

            Vector3 localVelocity = transform.InverseTransformDirection(_rb.linearVelocity);
            float currentForwardSpeed = localVelocity.z;

            if (moveInput > 0f)
            {
                if (currentForwardSpeed < maxForwardSpeed)
                {
                    _rb.AddForce(transform.forward * forwardAcceleration * moveInput, ForceMode.Acceleration);
                }
            }
            else if (moveInput < 0f)
            {
                if (currentForwardSpeed > -maxBackwardSpeed)
                {
                    _rb.AddForce(transform.forward * backwardAcceleration * moveInput, ForceMode.Acceleration);
                }
            }

            if (Mathf.Abs(turnInput) > 0.01f)
            {
                Quaternion deltaRotation = Quaternion.Euler(0f, turnInput * turnTorque * Time.fixedDeltaTime, 0f);
                _rb.MoveRotation(_rb.rotation * deltaRotation);
            }

            Vector3 angularVelocity = _rb.angularVelocity;
            angularVelocity.x = 0f;
            angularVelocity.z = 0f;
            if (Mathf.Abs(turnInput) <= 0.01f)
            {
                angularVelocity.y = 0f;
            }
            _rb.angularVelocity = angularVelocity;

            float currentVerticalSpeed = _rb.linearVelocity.y;
            if (verticalInput > 0f && currentVerticalSpeed < maxVerticalSpeed)
            {
                _rb.AddForce(Vector3.up * verticalAcceleration * verticalInput, ForceMode.Acceleration);
            }
            else if (verticalInput < 0f && currentVerticalSpeed > -maxVerticalSpeed)
            {
                _rb.AddForce(Vector3.up * verticalAcceleration * verticalInput, ForceMode.Acceleration);
            }
        }

        public void SetPiloted(bool piloted)
        {
            isPiloted = piloted;
        }

        public bool IsPiloted => isPiloted;
    }
}