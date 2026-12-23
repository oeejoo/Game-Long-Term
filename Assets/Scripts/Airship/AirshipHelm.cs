using UnityEngine;

namespace KurirKepulauan.Airship
{
    /// <summary>
    /// Komponen kemudi kapal udara. Mengatur aktivasi mode kemudi pada AirshipController
    /// serta mengunci posisi berdiri pemain tepat di belakang kemudi selama menyetir.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Collider))]
    public class AirshipHelm : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private AirshipController airshipController;

        [Tooltip("Titik berdiri pemain di belakang kemudi. Jika kosong, menggunakan fallback offset lokal.")]
        [SerializeField] private Transform pilotStandPoint;

        [Header("Stand Settings")]
        [SerializeField] private Vector3 fallbackStandOffset = new Vector3(0f, 0f, -1.2f);
        [SerializeField] private bool disableCharacterControllerWhilePiloting = true;

        private Transform _currentPilot;
        private CharacterController _pilotController;
        private bool _wasControllerEnabled;

        public bool IsPiloted => airshipController != null && airshipController.IsPiloted;
        public Transform CurrentPilot => _currentPilot;

        private void Awake()
        {
            if (airshipController == null)
            {
                airshipController = GetComponentInParent<AirshipController>();
            }

            if (airshipController == null)
            {
                airshipController = FindFirstObjectByType<AirshipController>();
            }
        }

        private void FixedUpdate()
        {
            SyncPilotTransform();
        }

        private void LateUpdate()
        {
            SyncPilotTransform();
        }

        private void OnDisable()
        {
            if (_currentPilot != null)
            {
                StopPiloting();
            }
        }

        /// <summary>
        /// Mengaktifkan atau menonaktifkan mode mengemudi untuk pemain yang berinteraksi.
        /// </summary>
        public bool Interact(Transform playerTransform)
        {
            if (playerTransform == null || airshipController == null)
            {
                return false;
            }

            if (_currentPilot == null)
            {
                StartPiloting(playerTransform);
                return true;
            }

            if (_currentPilot == playerTransform)
            {
                StopPiloting();
                return true;
            }

            return false;
        }

        public void StartPiloting(Transform playerTransform)
        {
            if (playerTransform == null || airshipController == null) return;

            _currentPilot = playerTransform;
            _pilotController = playerTransform.GetComponent<CharacterController>();

            if (disableCharacterControllerWhilePiloting && _pilotController != null)
            {
                _wasControllerEnabled = _pilotController.enabled;
                _pilotController.enabled = false;
            }

            airshipController.SetPiloted(true);
            SyncPilotTransform();
        }

        public void StopPiloting()
        {
            if (airshipController != null)
            {
                airshipController.SetPiloted(false);
            }

            if (_pilotController != null && disableCharacterControllerWhilePiloting)
            {
                _pilotController.enabled = _wasControllerEnabled;
            }

            _currentPilot = null;
            _pilotController = null;
            _wasControllerEnabled = false;
        }

        private void SyncPilotTransform()
        {
            if (_currentPilot == null || !IsPiloted) return;

            GetStandPose(out Vector3 standPosition, out Quaternion standRotation);
            _currentPilot.SetPositionAndRotation(standPosition, standRotation);
        }

        private void GetStandPose(out Vector3 position, out Quaternion rotation)
        {
            if (pilotStandPoint != null)
            {
                position = pilotStandPoint.position;
                Vector3 forward = Vector3.ProjectOnPlane(pilotStandPoint.forward, Vector3.up);
                rotation = forward.sqrMagnitude > 1e-6f
                    ? Quaternion.LookRotation(forward.normalized, Vector3.up)
                    : pilotStandPoint.rotation;
                return;
            }

            position = transform.position + transform.rotation * fallbackStandOffset;
            Vector3 helmForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            rotation = helmForward.sqrMagnitude > 1e-6f
                ? Quaternion.LookRotation(helmForward.normalized, Vector3.up)
                : transform.rotation;
        }
    }
}
