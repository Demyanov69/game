using UnityEngine;

namespace EchoIslands
{
    [DefaultExecutionOrder(-15)]
    public sealed class MovingDungeonPlatform : MonoBehaviour
    {
        public Vector3 travel;
        public float period;
        public bool timed;
        Vector3 origin;
        float elapsed;
        LevelFlow flow;
        Collider deck;

        void Start()
        {
            origin = transform.localPosition;
            deck = GetComponent<Collider>();
            flow = LevelFlow.Instance;
            transform.localPosition = origin + travel * Sample();
        }

        // Ease into both stops, with enough time to plant the feet before takeoff.
        // In the finale each near stop is centred 1.86 seconds into the beat.
        internal static float Stroke(float cycles)
        {
            float t = Mathf.Repeat(cycles,1f);
            float leg = 1f - Mathf.Abs(2f*t - 1f);
            return Mathf.SmoothStep(-1f,1f,Mathf.InverseLerp(.16f,.84f,leg));
        }

        float Sample()
        {
            if (!timed || flow == null) return Stroke(elapsed / period);
            return Stroke((LevelFlow.FinalTime-flow.Level5Remaining) / LevelFlow.BeatLength - .31f);
        }

        void Update()
        {
            if (Time.deltaTime <= 0f) return;
            elapsed += Time.deltaTime;
            Vector3 next = origin + travel * Sample();
            Vector3 delta = transform.parent.TransformVector(next - transform.localPosition);
            if (delta.sqrMagnitude < 1e-10f) return;
            var rider = flow != null ? flow.Controller : null;
            bool nearby = deck.enabled && rider != null &&
                (rider.transform.position-transform.position).sqrMagnitude < 10f;
            bool carry = false;
            if (nearby && rider.CanRide)
            {
                Vector3 up = rider.transform.up;
                carry = Physics.Raycast(rider.transform.position+up*.18f,-up,out var hit,.37f,
                    ~0,QueryTriggerInteraction.Ignore) && hit.collider == deck;
            }

            // Move the upper body first on ascent and the floor first on descent.
            // This also prevents a rising platform penetrating the wall-run capsule.
            bool upFirst = carry && Vector3.Dot(delta,rider.transform.up) > 0f;
            if (upFirst) rider.ApplyExternalMotion(delta);
            transform.localPosition = next;
            if (nearby) Physics.SyncTransforms();
            if (carry && !upFirst) rider.ApplyExternalMotion(delta);
        }
    }
}
