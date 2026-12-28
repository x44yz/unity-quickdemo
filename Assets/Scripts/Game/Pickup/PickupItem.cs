using DG.Tweening;
using QuickDemo.Engine;
using UnityEngine;

namespace QuickDemo.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ItemOutline))]
    public class PickupItem : MonoBehaviour
    {
        [Min(0.05f)] public float PickupDuration = 0.55f;
        [Min(0f)] public float FlightArcHeight = 0.25f;

        ItemOutline m_Outline;
        Collider[] m_Colliders;
        bool[] m_ColliderStates;
        Rigidbody m_Body;
        bool m_WasKinematic;
        Sequence m_PickupTween;
        Vector3 m_StartPosition;
        Vector3 m_StartScale;
        Quaternion m_StartRotation;
        bool m_Completed;

        public bool IsPickingUp { get; private set; }
        public bool IsAvailable => isActiveAndEnabled && !IsPickingUp && !m_Completed;

        void Awake()
        {
            m_Outline = GetComponent<ItemOutline>();
            m_Colliders = GetComponentsInChildren<Collider>(true);
            m_ColliderStates = new bool[m_Colliders.Length];
            m_Body = GetComponent<Rigidbody>();
        }

        public void SetFocused(bool focused) => m_Outline.SetHighlighted(focused && IsAvailable);

        public bool TryPickup(Transform handTarget)
        {
            if (!IsAvailable || handTarget == null)
                return false;

            IsPickingUp = true;
            SetFocused(false);
            m_StartPosition = transform.position;
            m_StartScale = transform.localScale;
            m_StartRotation = transform.rotation;
            for (int i = 0; i < m_Colliders.Length; i++)
            {
                if (m_Colliders[i] == null) continue;
                m_ColliderStates[i] = m_Colliders[i].enabled;
                m_Colliders[i].enabled = false;
            }
            if (m_Body != null)
            {
                m_WasKinematic = m_Body.isKinematic;
                if (!m_WasKinematic)
                {
                    m_Body.velocity = Vector3.zero;
                    m_Body.angularVelocity = Vector3.zero;
                }
                m_Body.isKinematic = true;
            }

            float progress = 0;
            Vector3 destination = handTarget.position;
            Quaternion rotation = handTarget.rotation;
            var flight = DOTween.To(() => progress, value =>
            {
                progress = value;
                // Read the destination every frame so walking/turning during pickup still ends at the hand.
                if (handTarget != null)
                {
                    destination = handTarget.position;
                    rotation = handTarget.rotation;
                }
                transform.position = Vector3.LerpUnclamped(m_StartPosition, destination, progress)
                    + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * FlightArcHeight);
                transform.rotation = Quaternion.Slerp(m_StartRotation, rotation, progress);
            }, 1f, PickupDuration).SetEase(Ease.InCubic);

            m_PickupTween = DOTween.Sequence()
                .Join(flight)
                .Join(transform.DOScale(Vector3.zero, PickupDuration).SetEase(Ease.InQuad))
                .SetUpdate(UpdateType.Late)
                .SetLink(gameObject, LinkBehaviour.KillOnDestroy)
                .OnComplete(() =>
                {
                    m_Completed = true;
                    m_PickupTween = null;
                    EventManager.Broadcast(new PickupEvent { Pickup = gameObject });
                    Destroy(gameObject);
                });
            return true;
        }

        void OnDisable()
        {
            if (m_Outline != null)
                m_Outline.SetHighlighted(false);
            if (m_PickupTween == null)
                return;

            m_PickupTween.Kill();
            m_PickupTween = null;
            if (m_Completed)
                return;

            // Cancelling a disabled/pooled item must not leave it tiny or permanently unpickable.
            transform.SetPositionAndRotation(m_StartPosition, m_StartRotation);
            transform.localScale = m_StartScale;
            for (int i = 0; i < m_Colliders.Length; i++)
                if (m_Colliders[i] != null) m_Colliders[i].enabled = m_ColliderStates[i];
            if (m_Body != null) m_Body.isKinematic = m_WasKinematic;
            IsPickingUp = false;
        }
    }
}
