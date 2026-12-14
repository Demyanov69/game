using UnityEngine;

namespace EchoIslands
{
    /// <summary>Pulse only the portal membrane/light; never change the asset masonry.</summary>
    public sealed class PortalActivationVFX : MonoBehaviour
    {
        public float activationDuration = 1.30f;
        public float activeLightIntensity = 5.0f;
        public float idlePulseSpeed = 2.2f;
        Renderer energy;
        PortalFrame portal;
        int offering = -1;
        MaterialPropertyBlock block;
        Light[] lights;
        bool active;
        float energyLevel;
        float time;

        public void Initialize(Renderer membrane)
        {
            portal = GetComponent<PortalFrame>();
            energy = membrane;
            block = new MaterialPropertyBlock();
            lights = new Light[3];
            var locations = new[]
            {
                new Vector3(0f,1.72f,-0.12f),
                new Vector3(-0.55f,2.10f,0.12f),
                new Vector3(0.55f,1.35f,0.12f)
            };
            for(int i=0;i<lights.Length;i++)
            {
                var child = new GameObject("AuroraLight_"+i).transform;
                child.SetParent(transform,false);
                child.localPosition=locations[i];
                lights[i]=child.gameObject.AddComponent<Light>();
                lights[i].type=LightType.Point;
                lights[i].range=7.2f;
                lights[i].color=new Color(.26f,1f,.86f);
                lights[i].shadows=LightShadows.None;
                lights[i].renderMode=LightRenderMode.ForceVertex;
            }
            Render();
        }

        void LateUpdate()
        {
            if (!active)
            {
                var flow = LevelFlow.Instance;
                int next = portal.HasOrb ? 2 : portal.IsAbsorbing || (flow != null && flow.CarriedOrb != null) ? 1 : 0;
                if (next != offering) { offering = next; Render(); }
                return;
            }
            time+=Time.deltaTime;
            float target=active?1f:0f;
            energyLevel=Mathf.MoveTowards(energyLevel,target,Time.deltaTime/Mathf.Max(.1f,activationDuration));
            Render();
        }
        public void PlayActivation()
        {
            active=true;
            offering=2;
            energyLevel=0f;
            time=0f;
            Render();
        }
        void OnDestroy()
        {
            if (energy != null && energy.sharedMaterial != null) Destroy(energy.sharedMaterial);
        }

        void Render()
        {
            if(energy!=null)
            {
                energy.enabled=true;
                energy.GetPropertyBlock(block);
                block.SetFloat("_Activation",energyLevel);
                block.SetFloat("_Offering",Mathf.Max(0,offering));
                energy.SetPropertyBlock(block);
            }
            float intensity=(active?.35f:0f)+energyLevel*activeLightIntensity*
                (1f+Mathf.Sin(time*idlePulseSpeed)*.13f);
            if(lights!=null)
                for(int i=0;i<lights.Length;i++)
                    if(lights[i]!=null)
                    {
                        lights[i].enabled = active || i == 0;
                        lights[i].intensity = active ? intensity : offering > 0 ? 2.4f : 1.15f;
                    }
        }
    }
}
