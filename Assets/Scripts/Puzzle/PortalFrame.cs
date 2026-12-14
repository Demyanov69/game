using UnityEngine;

namespace EchoIslands
{
    public class PortalFrame : MonoBehaviour
    {
        public int requiredOrbs = 1;
        public int nextLevel = 2;
        PortalActivationVFX activationVFX;
        public bool completeOnEnter = true;

        public bool requiresStaff;
        public bool HasOrb => filled >= requiredOrbs;
        public bool HasStaff { get; private set; }
        public bool IsAbsorbing { get; private set; }
        int filled;
        bool activated;
        float enterAfter;
        public bool IsActivated => activated;
        BoxCollider enterTrigger, seal;
        internal static readonly Vector3 Socket = new Vector3(0f,1.72f,-.045f);
        Transform centralAbsorptionPoint;

        void Awake()
        {
            // The interaction zone includes the side of the arch, but absorption
            // always finishes at its centre, including in rotated dungeon rooms.
            centralAbsorptionPoint = new GameObject("PortalAbsorptionCenter").transform;
            centralAbsorptionPoint.SetParent(transform, false);
            centralAbsorptionPoint.localPosition = Socket;
            if (GetComponent<Collider>() == null)
            {
                var interaction = gameObject.AddComponent<BoxCollider>();
                interaction.isTrigger = true;
                interaction.center = new Vector3(0f,1.62f,-.06f);
                interaction.size = new Vector3(2.75f,3.18f,.50f);
            }
            // The closed membrane holds the player at the arch during the
            // offering. Otherwise a running player can pass it before it opens.
            seal = gameObject.AddComponent<BoxCollider>();
            seal.center = new Vector3(0f,1.67f,.04f);
            seal.size = new Vector3(2.7f,3.34f,.15f);
            CreateEnterTrigger();
            activationVFX = gameObject.AddComponent<PortalActivationVFX>();
            activationVFX.Initialize(PortalAndOrbVisuals.CreatePortal(transform));
            ApplyRestoredRequirements();
        }

        void CreateEnterTrigger()
        {
            var go = new GameObject("PortalEnterTrigger");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            go.layer = 2;
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            enterTrigger = go.AddComponent<BoxCollider>();
            enterTrigger.isTrigger = true;
            enterTrigger.size = new Vector3(2.6f, 3.4f, 1.25f);
            enterTrigger.enabled = false;
            go.AddComponent<PortalEntrance>();
        }

        void Activate()
        {
            if (activated) return;
            activated = true;
            enterAfter = Time.time + .65f;
            if (enterTrigger != null) enterTrigger.enabled = completeOnEnter;
            if (activationVFX != null) activationVFX.PlayActivation();
        }

        void TryOpen()
        {
            if (HasOrb && (!requiresStaff || HasStaff)) Activate();
        }

        public void InsertStaff()
        {
            HasStaff = true;
            TryOpen();
            if (LevelFlow.Instance != null) LevelFlow.Instance.SaveCurrent();
        }

        public void RestoreRequirements(bool orb, bool staff)
        {
            filled = orb ? requiredOrbs : 0;
            HasStaff = staff && requiresStaff && orb;
            if (enterTrigger != null) ApplyRestoredRequirements();
        }

        void ApplyRestoredRequirements()
        {
            if (HasStaff)
            {
                var pedestal = GetComponentInChildren<StaffPedestal>();
                if (pedestal != null) pedestal.ShowPlacedStaff();
            }
            TryOpen();
        }

        void Update()
        {
            if (activated)
            {
                if (seal.enabled && Time.time >= enterAfter) seal.enabled = false;
                return;
            }
            if (IsAbsorbing || HasOrb || Time.timeScale <= 0f) return;
            var flow = LevelFlow.Instance;
            if (flow == null || flow.InTransit || flow.CarriedOrb == null) return;
            // Crossing the threshold with the orb also works without aiming or E.
            Vector3 p = transform.InverseTransformPoint(flow.player.position);
            if (Mathf.Abs(p.x) < 1.23f && Mathf.Abs(p.z) < 1.75f && p.y > -.45f && p.y < 1.6f)
                TryInsertHeld();
        }

        public void TryInsertHeld()
        {
            if (activated || IsAbsorbing || HasOrb) return;
            var flow = LevelFlow.Instance;
            Orb carried = flow != null ? flow.CarriedOrb : null;
            if (carried == null) return;

            IsAbsorbing = true;
            EchoSound.Play(Cue.Offer,.82f);
            carried.Place(centralAbsorptionPoint, () =>
            {
                IsAbsorbing = false;
                filled++;
                TryOpen();
                if (HasOrb && requiresStaff && !HasStaff)
                {
                    var hud = FindAnyObjectByType<GameHUD>();
                    if (hud != null) hud.Notify("Посох на пьедестал",1.8f);
                }
                if (LevelFlow.Instance != null) LevelFlow.Instance.SaveCurrent();
            });
        }

        void OnTriggerEnter(Collider other)
        {
            if (!activated || !completeOnEnter) return;
            var flow = LevelFlow.Instance;
            if (flow == null || other.GetComponentInParent<FirstPersonController>() != flow.Controller) return;
            TryEnter();
        }

        public void TryEnter()
        {
            if (activated && completeOnEnter && Time.timeScale > 0f && Time.time >= enterAfter) CompleteNextLevel();
        }

        void CompleteNextLevel()
        {
            if (!activated) return;
            activated = false;
            if (enterTrigger != null) enterTrigger.enabled = false;
            if (LevelFlow.Instance != null)
                LevelFlow.Instance.CompleteLevel(nextLevel);
        }
    }
}
