using UnityEngine;

namespace EchoIslands
{
    // One transparent pass on the gameplay camera. No colour buffer copy,
    // extra camera, post-processing stack or full-time render target.
    [RequireComponent(typeof(Camera))]
    public sealed class TransitionVeil : MonoBehaviour
    {
        static readonly int Phase = Shader.PropertyToID("_Phase");
        Material ink;
        WorldState world;
        int style;
        float progress;

        void Awake()
        {
            var shader = Resources.Load<Shader>("EchoMenu/Veil");
            if (shader != null && shader.isSupported)
                ink = new Material(shader) { hideFlags=HideFlags.HideAndDontSave };
            world = WorldState.Instance;
        }

        public void Show(bool portal,bool entering,float time)
        {
            style = (portal ? 3 : 1)+(entering ? 1 : 0);
            progress = time;
        }

        public void Clear() => style = 0;

        void OnPostRender()
        {
            if (ink == null) return;
            bool shift = style == 0;
            if (shift && (world == null || !world.IsTransitioning || Time.timeScale<=0f)) return;
            bool dark = world != null && world.Target == WorldKind.Dark;
            ink.SetVector(Phase,new Vector4(style,shift ? world.TransitionProgress : progress,
                dark ? 1f : 0f,(float)Screen.width/Mathf.Max(1,Screen.height)));
            if (!ink.SetPass(0)) return;
            GL.PushMatrix();
            GL.LoadOrtho();
            GL.Begin(GL.TRIANGLES);
            GL.Vertex3(0,0,0);
            GL.Vertex3(2,0,0);
            GL.Vertex3(0,2,0);
            GL.End();
            GL.PopMatrix();
        }

        void OnDestroy()
        {
            if (ink != null) Destroy(ink);
        }
    }
}
