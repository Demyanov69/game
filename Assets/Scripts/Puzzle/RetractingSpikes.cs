using UnityEngine;

namespace EchoIslands
{
    // The full collider is armed only while the metal is above the slot.
    // Time is global so changing worlds never restarts the safe interval.
    public sealed class RetractingSpikes : MonoBehaviour
    {
        public Transform rack;
        public Collider contact;
        public Renderer warning;
        public Material safe, hot;
        public float offset;
        bool? warned;

        void OnEnable() => Update();

        void Update()
        {
            float time = Mathf.Repeat(Time.time + offset,3.8f);
            float extension = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.07f,2.33f,time))
                            * Mathf.SmoothStep(1f,0f,Mathf.InverseLerp(3.43f,3.77f,time));
            rack.localScale = new Vector3(1f,Mathf.Max(.005f,extension),1f);
            bool armed = extension > .2f;
            if (contact.enabled != armed) contact.enabled = armed;
            bool danger = time >= 1.52f && time < 3.73f;
            if (danger == warned) return;
            warned = danger;
            warning.sharedMaterial = danger ? hot : safe;
        }
    }
}
