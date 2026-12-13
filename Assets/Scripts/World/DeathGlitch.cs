using UnityEngine;

namespace EchoIslands
{
    // Only enabled during the outgoing death frames. LevelFlow holds gameplay,
    // input and the clock still while the shader advances in discrete steps.
    [RequireComponent(typeof(Camera))]
    public sealed class DeathGlitch : MonoBehaviour
    {
        static readonly int Progress = Shader.PropertyToID("_Progress");
        Material signal;

        public void SetFrame(float time)
        {
            if (signal == null)
            {
                var shader = Resources.Load<Shader>("EchoMenu/SignalLoss");
                if (shader == null || !shader.isSupported) return;
                signal = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            signal.SetFloat(Progress,time);
            enabled = true;
        }

        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if (signal != null) Graphics.Blit(source,destination,signal);
            else Graphics.Blit(source,destination);
        }

        void OnDestroy()
        {
            if (signal != null) Destroy(signal);
        }
    }
}
