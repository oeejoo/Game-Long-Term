using UnityEngine;

namespace KurirKepulauan.Airship
{
    public class DeckPlatformHandler : MonoBehaviour
    {
        [Tooltip("Transform dek kapal yang geraknya akan disinkronkan ke player di atasnya.")]
        [SerializeField] private Transform deckTransform;

        private Vector3 _lastPosition;
        private Quaternion _lastRotation;

        public Vector3 DeltaPosition { get; private set; }
        public Quaternion DeltaRotation { get; private set; }

        public Transform DeckTransform => deckTransform;

        public bool HasDelta => DeltaPosition.sqrMagnitude > 1e-6f || Quaternion.Angle(DeltaRotation, Quaternion.identity) > 0.01f;

        public Vector3 GetDeltaForPlayer(Transform playerTransform)
        {
            if (!HasDelta) return Vector3.zero;

            Vector3 relativePosition = playerTransform.position - deckTransform.position;
            Vector3 targetPosition = deckTransform.position + DeltaRotation * relativePosition + DeltaPosition;
            return targetPosition - playerTransform.position;
        }

        private void Awake()
        {
            if (deckTransform == null)
            {
                deckTransform = transform.Find("Deck");
            }
            if (deckTransform == null)
            {
                deckTransform = transform;
            }

            _lastPosition = deckTransform.position;
            _lastRotation = deckTransform.rotation;
        }

        private void FixedUpdate()
        {
            DeltaPosition = deckTransform.position - _lastPosition;
            DeltaRotation = deckTransform.rotation * Quaternion.Inverse(_lastRotation);

            _lastPosition = deckTransform.position;
            _lastRotation = deckTransform.rotation;
        }

        public void ApplyToPlayer(Transform playerTransform)
        {
            if (!HasDelta) return;

            Vector3 relativePosition = playerTransform.position - deckTransform.position;
            playerTransform.position = deckTransform.position + DeltaRotation * relativePosition + DeltaPosition;
        }
    }
}