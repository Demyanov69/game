using System;
using UnityEngine;

namespace EchoIslands
{
    public enum WorldKind
    {
        Light = 0,
        Dark = 1
    }

    [DefaultExecutionOrder(-100)]
    public class WorldState : MonoBehaviour
    {
        public static WorldState Instance { get; private set; }

        [Range(0f, 1f)] public float blend;
        [Min(0.2f)] public float transitionDuration = 0.90f;
        [Min(5f)] public float transitionRadius = 70f;

        public WorldKind Current => blend >= 0.5f ? WorldKind.Dark : WorldKind.Light;
        public WorldKind Target { get; private set; } = WorldKind.Light;
        public bool IsTransitioning { get; private set; }
        public float TransitionProgress { get; private set; } = 1f;
        public Vector3 TransitionOrigin { get; private set; }

        float transitionStartBlend;
        float transitionTargetBlend;
        float transitionElapsed;

        public event Action<WorldKind> TransitionStarted;
        public event Action<WorldKind> Changed;
        // Only active sectors subscribe. Sent while the blend moves, including reversals and snaps.
        public event Action<float> BlendChanged;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transitionStartBlend = blend;
            transitionTargetBlend = blend;
            Target = blend >= 0.5f ? WorldKind.Dark : WorldKind.Light;
            EnsureVisualSystems();
            PushShader();
        }

        void Update()
        {
            if (!IsTransitioning || Time.deltaTime <= 0f) return;

            transitionElapsed += Time.deltaTime;
            float duration = Mathf.Max(0.2f, transitionDuration);
            TransitionProgress = Mathf.Clamp01(transitionElapsed / duration);
            float eased = Smooth01(TransitionProgress);
            WorldKind before = Current;
            blend = Mathf.Lerp(transitionStartBlend, transitionTargetBlend, eased);
            if (TransitionProgress >= 1f)
            {
                blend = transitionTargetBlend;
                IsTransitioning = false;
            }
            PushShader();
            BlendChanged?.Invoke(blend);
            if (before != Current) Changed?.Invoke(Current);
        }

        public void SetWorld(WorldKind kind)
        {
            float target = kind == WorldKind.Dark ? 1f : 0f;
            if (!IsTransitioning && Mathf.Abs(blend - target) < 0.0001f)
            {
                Target = kind;
                return;
            }

            transitionStartBlend = blend;
            transitionTargetBlend = target;
            transitionElapsed = 0f;
            TransitionProgress = 0f;
            Target = kind;
            IsTransitioning = true;
            TransitionOrigin = ResolveTransitionOrigin();
            TransitionStarted?.Invoke(kind);
            PushShader();
        }

        public void SnapTo(WorldKind world)
        {
            if (Target == world && !IsTransitioning) return;
            Target = world;
            blend = world == WorldKind.Dark ? 1f : 0f;
            TransitionProgress = 1f;
            IsTransitioning = false;
            PushShader();
            BlendChanged?.Invoke(blend);
            Changed?.Invoke(world);
        }

        public void Toggle() => SetWorld(Target == WorldKind.Light ? WorldKind.Dark : WorldKind.Light);

        Vector3 ResolveTransitionOrigin()
        {
            var flow = LevelFlow.Instance;
            var player = flow != null ? flow.player : null;
            if (player != null) return player.position + player.up * .9f;
            var cam = Camera.main;
            if (cam != null) return cam.transform.position;
            return transform.position;
        }

        static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        void EnsureVisualSystems()
        {
            if (GetComponent<WorldAtmosphere>() == null)
                gameObject.AddComponent<WorldAtmosphere>();
            if (GetComponent<WorldSurfaceSkins>() == null)
                gameObject.AddComponent<WorldSurfaceSkins>();
            if (GetComponent<WorldTerrainTextureSwap>() == null)
                gameObject.AddComponent<WorldTerrainTextureSwap>();
            if (GetComponent<WorldTransitionVFX>() == null)
                gameObject.AddComponent<WorldTransitionVFX>();
            if (GetComponent<WorldAmbientVFX>() == null)
                gameObject.AddComponent<WorldAmbientVFX>();
        }

        public bool IsReal(WorldKind home) =>
            home == WorldKind.Dark ? blend >= .55f : blend <= .45f;

        public float GetTransitionWave(float worldDistance, float width)
        {
            if (!IsTransitioning) return Target == WorldKind.Dark ? 1f : 0f;
            float traveled = TransitionProgress * transitionRadius;
            float front = worldDistance - traveled;
            float normalized = Mathf.InverseLerp(width, -width, front);
            return Mathf.SmoothStep(0f, 1f, normalized);
        }

        void PushShader()
        {
            Shader.SetGlobalFloat("_EchoWorldBlend", blend);
            Shader.SetGlobalFloat("_EchoTransitionProgress", TransitionProgress);
            Shader.SetGlobalVector("_EchoTransitionOrigin", new Vector4(TransitionOrigin.x, TransitionOrigin.y, TransitionOrigin.z, 1f));
            Shader.SetGlobalFloat("_EchoTransitionDirection", Target == WorldKind.Dark ? 1f : -1f);
            Shader.SetGlobalFloat("_EchoTransitionPulse", IsTransitioning ? Mathf.Sin(TransitionProgress * Mathf.PI) : 0f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
