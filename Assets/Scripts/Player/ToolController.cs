using UnityEngine;

namespace EchoIslands
{
    public class ToolController : MonoBehaviour
    {
        public bool staff;
        public float useDistance = 3.2f;
        public Transform aimOrigin;
        GameObject heldStaffVisual;

        void Update()
        {
            if (staff && heldStaffVisual == null) AttachHeldStaff();
            if (WorldState.Instance == null || Time.timeScale <= 0f) return;

            if (staff && Input.GetMouseButtonDown(0))
                WorldState.Instance.Toggle();

            if (Input.GetKeyDown(KeyCode.E)) TryUse();
            else if (!staff && Input.GetMouseButtonDown(0) && Aim(out var hit))
            {
                var clock = hit.collider.GetComponentInParent<VaultClock>();
                if (clock != null) clock.Activate();
            }
        }

        public bool Aim(out RaycastHit hit)
        {
            Vector3 origin = aimOrigin != null ? aimOrigin.position : transform.position + transform.up*1.5f;
            Vector3 dir = aimOrigin != null ? aimOrigin.forward : transform.forward;
            return Physics.Raycast(origin,dir,out hit,useDistance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
        }

        void TryUse()
        {
            if (!Aim(out RaycastHit hit)) return;

            if (hit.collider.TryGetComponent<RuneButton>(out var key)) { key.Press(); return; }
            var clock = hit.collider.GetComponentInParent<VaultClock>();
            if (clock != null) { clock.Activate(); return; }

            var pedestal = hit.collider.GetComponentInParent<StaffPedestal>();
            if (pedestal != null)
            {
                pedestal.TryPlace(this);
                return;
            }

            var pickup = hit.collider.GetComponentInParent<ToolPickup>();
            if (pickup != null)
            {
                pickup.Take(this);
                return;
            }

            var orb = hit.collider.GetComponentInParent<Orb>();
            if (orb != null && !orb.carried && WorldState.Instance.IsReal(orb.home))
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    orb.Pick(cam.transform);
                    if (LevelFlow.Instance != null) LevelFlow.Instance.SaveCurrent();
                }
                return;
            }

            var portal = hit.collider.GetComponentInParent<PortalFrame>();
            if (portal != null) portal.TryInsertHeld();
        }

        public bool RemoveStaff()
        {
            if (!staff) return false;
            ClearTools();
            if (WorldState.Instance != null) WorldState.Instance.SetWorld(WorldKind.Light);
            return true;
        }

        public void ClearTools()
        {
            staff = false;
            if (heldStaffVisual == null) return;
            heldStaffVisual.SetActive(false);
            Destroy(heldStaffVisual);
            heldStaffVisual = null;
        }

        public void GiveStaff()
        {
            staff = true;
            AttachHeldStaff();
        }

        void AttachHeldStaff()
        {
            if (heldStaffVisual != null) return;
            var prefab = Resources.Load<GameObject>("EchoL1/AirStaff");
            var cam = Camera.main;
            if (prefab == null || cam == null) return;

            heldStaffVisual = Instantiate(prefab, cam.transform);
            heldStaffVisual.name = "HeldStaff";
            heldStaffVisual.transform.localPosition = new Vector3(0.42f, -0.34f, 0.62f);
            heldStaffVisual.transform.localRotation = Quaternion.Euler(18f, -28f, 10f);
            heldStaffVisual.transform.localScale = Vector3.one * 0.42f;
            StaffSurface.Apply(heldStaffVisual);

            var colliders = heldStaffVisual.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null) colliders[i].enabled = false;

            var rigidbodies = heldStaffVisual.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rigidbodies.Length; i++)
                if (rigidbodies[i] != null) rigidbodies[i].isKinematic = true;
        }
    }
}
