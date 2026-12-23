using KurirKepulauan.Airship;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KurirKepulauan.Player
{
    /// <summary>
    /// Mendeteksi objek interaktif di sekitar pemain dan memicu interaksi saat tombol E ditekan.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Detection Settings")]
        [SerializeField] private float interactionRadius = 2.5f;
        [SerializeField] private Vector3 detectionOffset = new Vector3(0f, 0.9f, 0.6f);
        [SerializeField] private LayerMask interactionMask = ~0;

        private readonly Collider[] _overlapResults = new Collider[16];
        private AirshipHelm _activeHelm;

        public AirshipHelm NearestHelm { get; private set; }
        public bool IsPiloting => _activeHelm != null && _activeHelm.IsPiloted;

        private void Awake()
        {
            if (interactionRadius < 2.5f) interactionRadius = 2.5f;
            if (interactionMask.value == 0) interactionMask = ~0;
        }

        private void Update()
        {
            NearestHelm = IsPiloting ? _activeHelm : FindNearestHelm();

            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            {
                return;
            }

            TryInteract();
        }

        private void TryInteract()
        {
            if (IsPiloting)
            {
                if (_activeHelm.Interact(transform))
                {
                    _activeHelm = null;
                }
                return;
            }

            AirshipHelm targetHelm = NearestHelm != null ? NearestHelm : FindNearestHelm();
            if (targetHelm == null) return;

            if (targetHelm.Interact(transform))
            {
                _activeHelm = targetHelm.IsPiloted ? targetHelm : null;
            }
        }

        private AirshipHelm FindNearestHelm()
        {
            Vector3 center = GetDetectionCenter();
            int hitCount = Physics.OverlapSphereNonAlloc(
                center,
                interactionRadius,
                _overlapResults,
                interactionMask,
                QueryTriggerInteraction.Collide
            );

            AirshipHelm closestHelm = null;
            float closestSqrDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _overlapResults[i];
                if (hit == null) continue;

                AirshipHelm helm = hit.GetComponentInParent<AirshipHelm>();
                if (helm == null) continue;

                float sqrDistance = (helm.transform.position - center).sqrMagnitude;
                if (sqrDistance < closestSqrDistance)
                {
                    closestSqrDistance = sqrDistance;
                    closestHelm = helm;
                }
            }

            return closestHelm;
        }

        private Vector3 GetDetectionCenter()
        {
            return transform.position + transform.rotation * detectionOffset;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(GetDetectionCenter(), interactionRadius);
        }
    }
}
