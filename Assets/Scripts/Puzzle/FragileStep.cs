using UnityEngine;

namespace EchoIslands
{
    // One foot test in the local gravity frame, so a jump passing above a
    // fragile tile never consumes it. The phase owns both render and collision.
    [RequireComponent(typeof(DungeonPhase))]
    public sealed class FragileStep : MonoBehaviour
    {
        static readonly int Deadline = Shader.PropertyToID("_BreakAt");
        MaterialPropertyBlock paint;
        DungeonPhase phase;
        Renderer skin;
        Collider deck;
        float breakAt;

        void Awake()
        {
            phase = GetComponent<DungeonPhase>();
            skin = GetComponent<Renderer>();
            deck = GetComponent<Collider>();
            paint = new MaterialPropertyBlock();
            skin.GetPropertyBlock(paint);
            SetDeadline(0f);
        }

        void SetDeadline(float value)
        {
            breakAt = value;
            paint.SetFloat(Deadline,value);
            skin.SetPropertyBlock(paint);
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (breakAt > 0f)
            {
                if (Time.time >= breakAt+1.85f)
                {
                    phase.SetBroken(false);
                    SetDeadline(0f);
                }
                else if (Time.time >= breakAt && deck.enabled) phase.SetBroken(true);
                return;
            }
            if (!deck.enabled) return;
            var flow = LevelFlow.Instance;
            if (flow == null || flow.player == null || flow.Controller == null || flow.Controller.IsTurningGravity) return;
            Vector3 foot = flow.player.position;
            if ((foot-transform.position).sqrMagnitude > 4f) return;
            var up = flow.player.up;
            if (Physics.Raycast(foot+up*.13f,-up,out var hit,.19f,~0,QueryTriggerInteraction.Ignore) && hit.collider==deck)
                SetDeadline(Time.time+1.12f);
        }
    }
}
