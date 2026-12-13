using UnityEngine;

namespace EchoIslands
{
    public class ToolController : MonoBehaviour
    {
        public bool staff;
        public bool flashlight;

        public float flashlightRadius = 4.5f;
        public float useDistance = 3.2f;

        public Transform maskOrigin;

        int flashSlot = -1;
        GameObject heldStaffVisual;
        GameObject heldFlashlightVisual;

        void Update()
        {
            // Restore held models even when a saved tool is granted before the camera
            // has finished initializing. All tool models use right-hand camera space.
            RefreshHeldTool();
            if (WorldState.Instance == null || Time.timeScale <= 0f) return;

            if (staff && Input.GetMouseButtonDown(0))
                WorldState.Instance.Toggle();

            UpdateFlashlight();

            if (Input.GetKeyDown(KeyCode.E)) TryUse();
            else if (!staff && Input.GetMouseButtonDown(0) && Aim(out var hit))
            {
                var clock = hit.collider.GetComponentInParent<VaultClock>();
                if (clock != null) clock.Activate();
            }
        }

        void UpdateFlashlight()
        {
            bool held = flashlight && Input.GetMouseButton(1);
            if (!held)
            {
                if (flashSlot >= 0)
                {
                    WorldState.Instance.ClearMask(flashSlot);
                    flashSlot = -1;
                }
                return;
            }

            if (flashSlot < 0) flashSlot = WorldState.Instance.AllocMask();
            if (flashSlot < 0) return;
            Vector3 origin = maskOrigin != null ? maskOrigin.position : transform.position + Vector3.up * 1.4f;
            float opposite = WorldState.Instance.Target == WorldKind.Dark ? 0f : 1f;
            WorldState.Instance.SetMask(flashSlot, origin, flashlightRadius, opposite);
        }

        public bool Aim(out RaycastHit hit)
        {
            Vector3 origin = maskOrigin != null ? maskOrigin.position : transform.position + transform.up*1.5f;
            Vector3 dir = maskOrigin != null ? maskOrigin.forward : transform.forward;
            return Physics.Raycast(origin,dir,out hit,useDistance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
        }

        void TryUse()
        {
            if (!Aim(out RaycastHit hit)) return;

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
            if (orb != null && !orb.carried && WorldState.Instance.IsReal(orb.home, orb.transform.position))
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    orb.Pick(cam.transform);
                    if (LevelFlow.Instance != null) LevelFlow.Instance.SaveCurrent();
                }
                return;
            }

            var beacon = hit.collider.GetComponentInParent<Beacon>();
            if (beacon != null)
            {
                beacon.Toggle();
                return;
            }

            var portal = hit.collider.GetComponentInParent<PortalFrame>();
            if (portal != null)
            {
                portal.TryInsertHeld();
                return;
            }

            var socket = hit.collider.GetComponentInParent<OrbSocket>();
            if (socket != null)
            {
                if (socket.targetPortal != null) socket.targetPortal.TryInsertHeld();
                else socket.TryInsertHeld();
            }
        }

        public bool RemoveStaff()
        {
            if (!staff) return false;
            staff = false;
            if (heldStaffVisual != null)
            {
                heldStaffVisual.SetActive(false);
                Destroy(heldStaffVisual);
                heldStaffVisual = null;
            }
            if (WorldState.Instance != null) WorldState.Instance.SetWorld(WorldKind.Light);
            return true;
        }

        public void ClearTools()
        {
            if (heldStaffVisual != null)
            {
                Destroy(heldStaffVisual);
                heldStaffVisual = null;
            }

            if (heldFlashlightVisual != null) Destroy(heldFlashlightVisual);
            heldFlashlightVisual = null;

            staff = false;
            flashlight = false;
            if (flashSlot >= 0 && WorldState.Instance != null)
                WorldState.Instance.ClearMask(flashSlot);
            flashSlot = -1;
        }

        public void Give(ToolKind kind)
        {
            if (kind == ToolKind.Staff)
            {
                staff = true;
                AttachHeldStaff();
            }
            if (kind == ToolKind.Flashlight) flashlight = true;
            RefreshHeldTool();
        }

        void RefreshHeldTool()
        {
            // The aether orb is owned separately by Orb, on negative local X.
            if (staff && heldStaffVisual == null) AttachHeldStaff();
            if (!staff && flashlight && heldFlashlightVisual == null)
                AttachHeldFlashlight();

            if (heldStaffVisual != null) heldStaffVisual.SetActive(staff);
            if (heldFlashlightVisual != null) heldFlashlightVisual.SetActive(!staff && flashlight);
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
        void AttachHeldFlashlight()
        {
            var cam = Camera.main;
            if (cam == null) return;
            // Reuse the original dungeon torch model, with its own materials.
            var prefab = Resources.Load<GameObject>("EchoDungeon/Torch");
            if (prefab == null) return;
            heldFlashlightVisual = Instantiate(prefab, cam.transform);
            heldFlashlightVisual.name = "HeldTorch_RightHand";
            var t = heldFlashlightVisual.transform;
            t.localPosition = new Vector3(.44f, -.46f, .72f);
            t.localRotation = Quaternion.Euler(16f, -24f, -14f);
            t.localScale = Vector3.one * .27f;
            foreach (var c in heldFlashlightVisual.GetComponentsInChildren<Collider>(true))
                if (c != null) c.enabled = false;
            foreach (var r in heldFlashlightVisual.GetComponentsInChildren<Rigidbody>(true))
                if (r != null) { r.isKinematic = true; r.useGravity = false; }
        }

    }
}
