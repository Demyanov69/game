using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EchoIslands
{
    // One UV atlas per opaque prop. Only the lighting and tint change at night.
    [DisallowMultipleComponent]
    public sealed class WorldSurfaceSkins : MonoBehaviour
    {
        struct OriginalBinding
        {
            public MeshRenderer renderer;
            public Material[] originals;
        }

        readonly List<OriginalBinding> bindings = new List<OriginalBinding>();
        readonly Dictionary<Material, Material> cloned = new Dictionary<Material, Material>();
        Shader skinShader;
        Coroutine scanRoutine;
        bool dungeon;

        void OnEnable()
        {
            scanRoutine = StartCoroutine(ScanAfterSceneSetup());
        }

        IEnumerator ScanAfterSceneSetup()
        {
            // Level-1 prefabs spawn at runtime; scene-authored renderers have
            // completed Awake/Start by the time this first pass runs.
            dungeon = GetComponent<WorldState>() == null;
            if (!dungeon) yield return null;
            var keep = Resources.Load<Material>("EchoShaderKeep/WorldSurfaceSkin");
            skinShader = keep != null ? keep.shader : Shader.Find("Echo/WorldSurfaceSkin");
            if (skinShader == null) yield break;

            if (!dungeon)
            {
                var flow = LevelFlow.Instance;
                var forestRoot = flow != null ? flow.forestRoot : null;
                var renderers = forestRoot != null ? forestRoot.GetComponentsInChildren<MeshRenderer>(true) :
                    FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
                foreach (var renderer in renderers) Bind(renderer);
            }
            else
            {
                foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true)) Bind(renderer);
            }
            scanRoutine = null;
        }

        static bool IsSpecialObject(Transform tr)
        {
            if (tr.GetComponentInParent<Orb>() != null ||
                tr.GetComponentInParent<PortalFrame>() != null ||
                tr.GetComponentInParent<FirstPersonController>() != null ||
                tr.GetComponentInParent<ToolPickup>() != null) return true;
            string n = tr.name.ToLowerInvariant();
            return n.Contains("portal") || n.Contains("orbvfx") ||
                n.Contains("particle") || n.Contains("aurora") ||
                n.Contains("rift") || n.Contains("glow") ||
                n.Contains("held") || n.Contains("aether");
        }

        void Bind(MeshRenderer renderer)
        {
            if (renderer == null || IsSpecialObject(renderer.transform)) return;
            var original = renderer.sharedMaterials;
            if (original == null || original.Length == 0) return;
            Material[] replacements = null;
            bool changed = false;
            for (int i = 0; i < original.Length; i++)
            {
                var source = original[i];
                if (!CanConvert(source)) continue;
                if (replacements == null) replacements = (Material[])original.Clone();
                if (!cloned.TryGetValue(source, out var replacement))
                {
                    replacement = MakeNightVariant(source);
                    cloned[source] = replacement;
                }
                replacements[i] = replacement;
                changed = true;
            }
            if (!changed) return;
            bindings.Add(new OriginalBinding { renderer = renderer, originals = original });
            renderer.sharedMaterials = replacements;
        }

        bool CanConvert(Material source)
        {
            if (source == null || source.shader == null) return false;
            string shaderName = source.shader.name;
            if (!dungeon)
            {
                if (source.HasProperty("_TextureSample9") || source.HasProperty("_DecalsTexture"))
                    return false;
                if (!source.HasProperty("_MainTex") && !source.HasProperty("_BaseMap") &&
                    !source.HasProperty("_BaseTexture")) return false;
            }
            if (shaderName.StartsWith("Echo/") ||
                shaderName.Contains("Particle") || shaderName.Contains("Sprite") ||
                shaderName.Contains("Unlit") || shaderName.Contains("Transparent")) return false;
            // This set contains opaque prop atlases plus the stock translucent
            // cauldron fill. Bind them with depth writes even in the cursed world.
            // Particle, orb and portal materials are excluded separately.
            if (dungeon && shaderName == "Standard")
                return !source.HasProperty("_EmissionColor") ||
                    source.GetColor("_EmissionColor").maxColorComponent <= .12f;
            if (source.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent) return false;
            if (shaderName.Contains("Nature/") || shaderName.Contains("Tree") ||
                source.GetTag("RenderType", false, "") == "TransparentCutout") return false;
            if (source.HasProperty("_Color") && source.GetColor("_Color").a < .96f) return false;
            if (source.HasProperty("_BaseColor") && source.GetColor("_BaseColor").a < .96f) return false;
            if (source.HasProperty("_Mode") && source.GetFloat("_Mode") > 0.1f) return false;
            if (source.HasProperty("_Surface") && source.GetFloat("_Surface") > 0.1f) return false;
            if (source.HasProperty("_Cutoff") && source.GetFloat("_Cutoff") > 0.1f &&
                shaderName.Contains("Cutout")) return false;
            if (source.HasProperty("_EmissionColor") &&
                source.GetColor("_EmissionColor").maxColorComponent > .12f) return false;
            return true;
        }

        static readonly string[] AtlasKeys = { "_MainTex", "_BaseMap", "_BaseTexture" };

        Material MakeNightVariant(Material source)
        {
            var replacement = new Material(skinShader)
            {
                name = source.name + " (two-world runtime skin)",
                hideFlags = HideFlags.DontSave
            };
            // The texture and its scale/offset must come from the same UV binding.
            foreach (string key in AtlasKeys)
            {
                if (!source.HasProperty(key) || source.GetTexture(key) == null) continue;
                replacement.SetTexture("_MainTex", source.GetTexture(key));
                replacement.SetTextureScale("_MainTex", source.GetTextureScale(key));
                replacement.SetTextureOffset("_MainTex", source.GetTextureOffset(key));
                break;
            }
            var tint = source.HasProperty("_Color") ? source.GetColor("_Color") :
                source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white;
            tint.a = 1f;
            replacement.SetColor("_Color", tint);
            replacement.SetFloat("_Cull",dungeon ? 0f : 2f);
            replacement.SetColor("_DarkTint", dungeon ? new Color(.68f,.64f,.82f) : new Color(.52f,.70f,.76f));
            return replacement;
        }

        void OnDisable()
        {
            if (scanRoutine != null) { StopCoroutine(scanRoutine); scanRoutine = null; }
            foreach (var b in bindings)
                if (b.renderer != null) b.renderer.sharedMaterials = b.originals;
            bindings.Clear();
            foreach (var m in cloned.Values)
                if (m != null) Destroy(m);
            cloned.Clear();
        }
    }
}
