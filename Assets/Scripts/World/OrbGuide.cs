using UnityEngine;
using UnityEngine.Rendering;

namespace EchoIslands
{
    // One short stream of moving sparks, attached to the level rather than the
    // portal. The maze turns off the portal room when it is out of sight.
    public sealed class OrbGuide : MonoBehaviour
    {
        PortalFrame portal;
        Transform gardenGate;
        LineRenderer stream;
        Material sparks;

        public void Bind(PortalFrame target, Transform gate)
        {
            portal = target;
            gardenGate = gate;
        }

        void CreateStream()
        {
            var go = new GameObject("След сферы");
            go.transform.SetParent(transform, false);
            stream = go.AddComponent<LineRenderer>();
            stream.useWorldSpace = true;
            stream.positionCount = 17;
            stream.startWidth = .105f;
            stream.endWidth = .24f;
            stream.shadowCastingMode = ShadowCastingMode.Off;
            stream.receiveShadows = false;
            sparks = new Material(Shader.Find("Echo/OrbTrail"));
            stream.sharedMaterial = sparks;
        }

        void LateUpdate()
        {
            var flow = LevelFlow.Instance;
            var orb = flow != null ? flow.CarriedOrb : null;
            if (orb == null || portal == null || portal.HasOrb || portal.IsAbsorbing || flow.InTransit)
            {
                if (stream != null) stream.enabled = false;
                return;
            }
            if (Time.timeScale <= 0f) return;
            if (stream == null) CreateStream();
            Vector3 feet = flow.player.position;
            Vector3 start = orb.transform.position;
            Vector3 end = portal.transform.TransformPoint(PortalFrame.Socket);
            if (gardenGate != null && feet.x < gardenGate.position.x)
                end = gardenGate.position + Vector3.up * 1.15f + Vector3.right * .45f;
            else if (flow.current == 4)
                end = DungeonCampaignBuilder.MazeWaypoint(transform,feet,end);

            // Curve below the reticle so the next door remains unobstructed.
            Vector3 delta = end - start;
            float length = delta.magnitude;
            stream.enabled = length > .1f;
            float sag = Mathf.Min(.86f,length*.18f);
            for (int i = 0; i < stream.positionCount; i++)
            {
                float t = i / (stream.positionCount - 1f);
                stream.SetPosition(i, start + t*delta - Vector3.up*(4f*t*(1f-t)*sag));
            }
            sparks.SetFloat("_Length",length);
        }

        void OnDestroy()
        {
            if (sparks != null) Destroy(sparks);
        }
    }
}
