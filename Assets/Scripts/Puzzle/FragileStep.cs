using System.Collections;
using UnityEngine;

namespace EchoIslands
{
    // A real landing starts the countdown. Normal stones and false panes
    // regenerate. A trapdoor stays open over its permanent lower landing.
    [RequireComponent(typeof(DungeonPhase))]
    public sealed class FragileStep : LandingPad
    {
        public bool glass;
        public PathReveal trapdoor;
        public Mesh fragments;
        public Material shardMaterial;
        static readonly int Deadline = Shader.PropertyToID("_BreakAt");
        static readonly int Flight = Shader.PropertyToID("_Scatter");
        MaterialPropertyBlock paint;
        DungeonPhase phase;
        Renderer skin, shards;
        const float GlassDelay = .16f;
        bool started;

        void Awake()
        {
            phase = GetComponent<DungeonPhase>();
            skin = GetComponent<Renderer>();
            paint = new MaterialPropertyBlock();
            SetDeadline(0f);
        }

        void SetDeadline(float value)
        {
            skin.GetPropertyBlock(paint);
            paint.SetFloat(Deadline,value);
            skin.SetPropertyBlock(paint);
        }

        public override void Land(FirstPersonController runner)
        {
            if (started) return;
            started = true;
            if (glass) runner.LoseFooting(GlassDelay + .21f);
            if (trapdoor != null) LevelFlow.Instance.Notify("Останьтесь на люке. Внизу есть опора.",2f);
            StartCoroutine(Crumble());
        }

        IEnumerator Crumble()
        {
            float delay = glass ? GlassDelay : 1.12f;
            SetDeadline(Time.time+delay);
            yield return new WaitForSeconds(delay);
            phase.SetBroken(true);
            if (trapdoor != null) trapdoor.Open();
            if (glass || trapdoor != null)
            {
                if (shards == null)
                {
                    var pieces = new GameObject("Осколки");
                    pieces.transform.SetParent(transform,false);
                    pieces.AddComponent<MeshFilter>().sharedMesh = fragments;
                    shards = pieces.AddComponent<MeshRenderer>();
                    shards.sharedMaterial = shardMaterial;
                    shards.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                shards.enabled = true;
                paint.Clear();
                for (float t=0f; t<.48f; t+=Time.deltaTime)
                {
                    paint.SetFloat(Flight,t/.48f);
                    shards.SetPropertyBlock(paint);
                    yield return null;
                }
                shards.enabled = false;
            }
            if (trapdoor != null) yield break;
            yield return new WaitForSeconds(1.85f);
            Restore();
        }

        void Restore()
        {
            started = false;
            phase.SetBroken(false);
            SetDeadline(0f);
        }

        void OnDisable()
        {
            if (shards != null) shards.enabled = false;
            if (started && phase != null && skin != null && (trapdoor == null || !trapdoor.IsOpen))
                Restore();
        }
    }
}
