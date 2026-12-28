using UnityEngine;

namespace QuickDemo.Game
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class PlayerItemInteractor : MonoBehaviour
    {
        public Camera ViewCamera;
        public Transform PickupHandTarget;
        public PickupHUD HUD;
        [Min(0.1f)] public float InteractionDistance = 3f;
        public LayerMask InteractionLayers = Physics.DefaultRaycastLayers;
        public KeyCode PickupKey = KeyCode.E;

        readonly RaycastHit[] m_Hits = new RaycastHit[32];
        PlayerInputHandler m_Input;

        public PickupItem CurrentTarget { get; private set; }

        void Awake()
        {
            m_Input = GetComponent<PlayerInputHandler>();
            if (ViewCamera == null)
            {
                var player = GetComponent<PlayerCharacterController>();
                ViewCamera = player != null ? player.PlayerCamera : Camera.main;
            }
        }

        protected virtual bool CanInteract => isActiveAndEnabled && ViewCamera != null && ViewCamera.isActiveAndEnabled
            && Cursor.lockState == CursorLockMode.Locked && Time.timeScale > 0
            && (m_Input == null || m_Input.CanProcessInput());

        void LateUpdate()
        {
            RefreshTarget();
            if (Input.GetKeyDown(PickupKey))
                TryPickup();
        }

        public void RefreshTarget() => SetTarget(CanInteract ? FindTarget() : null);

        public PickupItem FindTarget()
        {
            if (ViewCamera == null) return null;
            Ray ray = ViewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            int count = Physics.RaycastNonAlloc(ray, m_Hits, InteractionDistance, InteractionLayers,
                QueryTriggerInteraction.Collide);
            // NonAlloc results are unordered. Include ordinary solid geometry so walls occlude pickups.
            var hits = count < m_Hits.Length ? m_Hits : Physics.RaycastAll(ray, InteractionDistance,
                InteractionLayers, QueryTriggerInteraction.Collide);
            count = count < m_Hits.Length ? count : hits.Length;
            float nearest = float.PositiveInfinity;
            PickupItem target = null;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                var item = hit.collider.GetComponentInParent<PickupItem>();
                if (hit.collider.isTrigger && item == null) continue;
                if (hit.distance >= nearest) continue;
                nearest = hit.distance;
                target = item != null && item.IsAvailable ? item : null;
            }
            return target;
        }

        public bool TryPickup()
        {
            RefreshTarget();
            if (CurrentTarget == null || !CurrentTarget.TryPickup(PickupHandTarget))
                return false;
            SetTarget(null);
            return true;
        }

        void SetTarget(PickupItem target)
        {
            if (ReferenceEquals(CurrentTarget, target)) return;
            if (CurrentTarget != null) CurrentTarget.SetFocused(false);
            CurrentTarget = target;
            if (CurrentTarget != null) CurrentTarget.SetFocused(true);
            if (HUD != null) HUD.SetPickupAvailable(CurrentTarget != null);
        }

        void OnDisable() => SetTarget(null);
    }
}
