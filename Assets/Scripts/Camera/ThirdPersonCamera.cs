using KurirKepulauan.Airship;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KurirKepulauan.Camera
{
    /// <summary>
    /// Kamera third-person dengan smooth damping, orbit mouse (Unity Input System),
    /// zoom out otomatis saat mengemudikan Airship, dan anti-kliping via Physics.SphereCast.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target References")]
        [SerializeField] private Transform target;
        [SerializeField] private AirshipController airshipController;

        [Header("Follow & Pivot")]
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private float pilotedPivotHeightBonus = 1.0f;
        [SerializeField] private float followSmoothTime = 0.08f;

        [Header("Orbit Settings")]
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float rotationSmoothTime = 0.04f;
        [SerializeField] private bool lockCursorOnStart = true;

        [Header("Zoom Settings (Walking vs Piloting)")]
        [SerializeField] private float walkingDistance = 5.5f;
        [SerializeField] private float pilotedDistance = 16f;
        [SerializeField] private float zoomSmoothTime = 0.35f;

        [Header("Collision Avoidance")]
        [SerializeField] private float collisionRadius = 0.3f;
        [SerializeField] private float minCollisionDistance = 0.8f;
        [SerializeField] private float collisionBuffer = 0.15f;
        [SerializeField] private float collisionRecoverySpeed = 10f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private float _yaw;
        private float _pitch = 15f;
        private float _currentYaw;
        private float _currentPitch = 15f;
        private float _yawVelocity;
        private float _pitchVelocity;

        private Vector3 _smoothedPivot;
        private Vector3 _pivotVelocity;

        private float _currentBaseDistance;
        private float _distanceVelocity;
        private float _currentCollisionDistance;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

        private void Start()
        {
            ResolveReferences();

            Vector3 initialAngles = transform.eulerAngles;
            _yaw = _currentYaw = initialAngles.y;
            _pitch = _currentPitch = Mathf.Clamp(NormalizeAngle(initialAngles.x), minPitch, maxPitch);

            bool isPiloted = airshipController != null && airshipController.IsPiloted;
            _currentBaseDistance = isPiloted ? pilotedDistance : walkingDistance;
            _currentCollisionDistance = _currentBaseDistance;

            if (target != null)
            {
                _smoothedPivot = target.position + GetTargetPivotOffset(isPiloted);
            }

            if (lockCursorOnStart)
            {
                SetCursorLocked(true);
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                ResolveReferences();
                if (target == null) return;
            }

            HandleCursorInput();

            bool isPiloted = airshipController != null && airshipController.IsPiloted;

            HandleMouseOrbit();
            UpdatePivot(isPiloted);
            UpdateZoom(isPiloted);
            ApplyCameraTransform();
        }

        private void ResolveReferences()
        {
            if (target == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj == null)
                {
                    playerObj = GameObject.Find("Player");
                }

                if (playerObj != null)
                {
                    target = playerObj.transform;
                }
            }

            if (airshipController == null)
            {
                airshipController = FindFirstObjectByType<AirshipController>();
            }
        }

        private void HandleCursorInput()
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
            }
        }

        private void HandleMouseOrbit()
        {
            if (Mouse.current == null) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            _yaw += mouseDelta.x * mouseSensitivity;
            _pitch -= mouseDelta.y * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

            _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _yaw, ref _yawVelocity, rotationSmoothTime);
            _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _pitch, ref _pitchVelocity, rotationSmoothTime);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void UpdatePivot(bool isPiloted)
        {
            Vector3 desiredPivot = target.position + GetTargetPivotOffset(isPiloted);
            _smoothedPivot = Vector3.SmoothDamp(_smoothedPivot, desiredPivot, ref _pivotVelocity, followSmoothTime);
        }

        private void UpdateZoom(bool isPiloted)
        {
            float desiredDistance = isPiloted ? pilotedDistance : walkingDistance;
            _currentBaseDistance = Mathf.SmoothDamp(_currentBaseDistance, desiredDistance, ref _distanceVelocity, zoomSmoothTime);
        }

        private void ApplyCameraTransform()
        {
            Quaternion orbitRotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 castDirection = orbitRotation * Vector3.back;

            float safeDistance = ResolveCameraCollision(_smoothedPivot, castDirection, _currentBaseDistance);

            if (safeDistance < _currentCollisionDistance)
            {
                _currentCollisionDistance = safeDistance;
            }
            else
            {
                _currentCollisionDistance = Mathf.Lerp(
                    _currentCollisionDistance,
                    safeDistance,
                    Time.deltaTime * collisionRecoverySpeed
                );
            }

            transform.rotation = orbitRotation;
            transform.position = _smoothedPivot + castDirection * _currentCollisionDistance;
        }

        private float ResolveCameraCollision(Vector3 pivot, Vector3 direction, float maxDistance)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                pivot,
                collisionRadius,
                direction,
                _hitBuffer,
                maxDistance,
                collisionMask,
                QueryTriggerInteraction.Ignore
            );

            float closestDistance = maxDistance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hitBuffer[i];
                if (hit.collider == null) continue;

                Transform hitTransform = hit.collider.transform;
                if (hitTransform == target || hitTransform.IsChildOf(target)) continue;

                float adjustedDistance = Mathf.Max(minCollisionDistance, hit.distance - collisionBuffer);
                if (adjustedDistance < closestDistance)
                {
                    closestDistance = adjustedDistance;
                }
            }

            return closestDistance;
        }

        private Vector3 GetTargetPivotOffset(bool isPiloted)
        {
            return isPiloted
                ? pivotOffset + Vector3.up * pilotedPivotHeightBonus
                : pivotOffset;
        }

        private static float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }
    }
}
