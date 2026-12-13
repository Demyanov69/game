using UnityEngine;

namespace EchoIslands
{
    // Keep the physics surface at its authored size. Runestone animates just
    // the mesh along local up, even on moving, wall and ceiling platforms.
    public sealed class DungeonPhase : MonoBehaviour
    {
        WorldPresence presence;
        WorldState state;
        Collider surface;
        Renderer[] visuals;
        GameObject hazard;
        bool gate, broken;

        public void SetBroken(bool value)
        {
            broken = value;
            Apply(state != null ? state.blend : 0f);
        }
        Vector3 closedPosition;
        bool? showing;

        public void Configure(WorldPresence mode, Collider collider, Renderer[] renderers, bool slidingGate = false)
        {
            presence = mode;
            surface = collider;
            visuals = renderers;
            gate = slidingGate;
            closedPosition = transform.localPosition;
        }

        public void AttachHazard(GameObject rotor) => hazard = rotor;

        void OnEnable()
        {
            state = WorldState.Instance;
            if (state != null) state.BlendChanged += Apply;
            showing = null;
            Apply(state != null ? state.blend : 0f);
        }

        void OnDisable()
        {
            if (state != null) state.BlendChanged -= Apply;
        }

        void Apply(float blend)
        {
            if (visuals == null) return;
            bool dark = presence == WorldPresence.Dark;
            bool shared = presence == WorldPresence.Both;
            float amount = shared ? 1f : dark ? blend : 1f - blend;
            bool solid = shared || dark == (blend >= .5f);
            bool show = amount > 0f && !broken;
            solid &= !broken;
            if (gate)
            {
                // Raise the model into the lintel. Its collider travels with it.
                float raised = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.93f,.18f,amount));
                transform.localPosition = closedPosition + Vector3.up * (raised * 3.32f);
                show = raised < 1f;
                solid = show;
            }
            if (surface != null && surface.enabled != solid) surface.enabled = solid;
            if (hazard != null && hazard.activeSelf != solid) hazard.SetActive(solid);
            if (showing == show) return;
            showing = show;
            foreach (var visual in visuals) visual.enabled = show;
        }
    }
}
