using UnityEngine;

namespace EchoIslands
{
    // One world-independent clock for the visuals and damage volume.
    // Leaving and re-entering the room cannot restart the safe window.
    public sealed class RetractingSpikes : MonoBehaviour
    {
        public const int Columns = 6, Rows = 4;
        public const float Period = 4.4f, Warn = 1.80f, Rise = 2.5f, Peak = 2.78f, Fall = 4.02f;
        const float TipHeight = 1.13f;
        static readonly int Grid = Shader.PropertyToID("_SpikeGrid");

        public Transform rack;
        public BoxCollider contact;
        public float offset;
        Renderer deck, tips;
        MaterialPropertyBlock paint;
        float previousHeight = -1f;
        int previousSignal = -1;

        void Awake()
        {
            deck = GetComponent<Renderer>();
            tips = rack.GetComponent<Renderer>();
            paint = new MaterialPropertyBlock();
            deck.GetPropertyBlock(paint);
        }

        internal static float Extension(float t)
        {
            if (t <= Rise) return 0f;
            if (t < Peak) return Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(Rise,Peak,t));
            return Mathf.SmoothStep(1f,0f,Mathf.InverseLerp(Fall,Period,t));
        }

        void OnEnable() => Update();

        void Update()
        {
            float t = Mathf.Repeat(Time.time+offset,Period);
            float height = Extension(t);
            int signal = t < Warn ? 0 : t <= Rise ? 1 : 2;
            if (signal != previousSignal)
            {
                paint.SetVector(Grid,new Vector4(Columns,Rows,signal,0f));
                deck.SetPropertyBlock(paint);
                previousSignal = signal;
            }
            if (height == previousHeight) return;
            previousHeight = height;
            bool exposed = height > .015f;
            tips.enabled = exposed;
            contact.enabled = exposed;
            if (!exposed) return;
            float localHeight = height*TipHeight/transform.localScale.y;
            rack.localScale = new Vector3(1f,localHeight,1f);
            contact.size = new Vector3(1f,localHeight,1f);
            contact.center = Vector3.up*(localHeight*.5f);
        }
    }
}
