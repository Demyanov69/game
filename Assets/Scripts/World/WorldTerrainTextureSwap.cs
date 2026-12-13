using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EchoIslands
{
    [DefaultExecutionOrder(-40)]
    public sealed class WorldTerrainTextureSwap : MonoBehaviour
    {
        readonly Dictionary<Terrain, Material> originals = new();
        Material renderingMaterial;
        Terrain garden;
        TerrainData originalGround, simpleGround;
        TerrainCollider gardenCollider;

        void Start()
        {
            var shader = Shader.Find("Echo/Terrain");
            var darkGround = Resources.Load<Texture2D>("EchoWorldGround/DarkGround");
            if (shader != null && shader.isSupported && darkGround != null)
            {
                renderingMaterial = new Material(shader) { name = "Echo Islands terrain", enableInstancing = true };
                Shader.SetGlobalTexture("_EchoTerrainDark", darkGround);
            }

            foreach (var terrain in Terrain.activeTerrains)
            {
                SimplifyGarden(terrain);
                terrain.drawInstanced = true;
                terrain.heightmapPixelError = Mathf.Max(terrain.heightmapPixelError, 9f);
                terrain.basemapDistance = Mathf.Min(terrain.basemapDistance, 30f);
                terrain.treeDistance = Mathf.Min(terrain.treeDistance, 64f);
                terrain.treeBillboardDistance = Mathf.Min(terrain.treeBillboardDistance, 24f);
                terrain.treeMaximumFullLODCount = Mathf.Min(terrain.treeMaximumFullLODCount, 16);
                terrain.detailObjectDistance = Mathf.Min(terrain.detailObjectDistance, 18f);
                terrain.detailObjectDensity = Mathf.Min(terrain.detailObjectDensity, .22f);
                terrain.shadowCastingMode = ShadowCastingMode.Off;
                if (renderingMaterial == null) continue;
                originals.Add(terrain, terrain.materialTemplate);
                terrain.materialTemplate = renderingMaterial;
            }

            PrepareNearbyTrees();
        }

        // Grass density does not affect the stumps, mushrooms and bushes painted
        // as trees. Thin those on the spawn tile, leaving the canopy and banks.
        void SimplifyGarden(Terrain terrain)
        {
            var flow = LevelFlow.Instance;
            if (garden != null || flow == null || flow.forestSpawn == null || terrain.terrainData == null) return;
            Vector3 local = flow.forestSpawn.position - terrain.transform.position;
            var data = terrain.terrainData;
            if (local.x<0 || local.z<0 || local.x>=data.size.x || local.z>=data.size.z) return;
            var models = data.treePrototypes;
            var small = new bool[models.Length];
            for (int i=0;i<models.Length;i++)
            {
                string name = models[i].prefab != null ? models[i].prefab.name : "";
                small[i] = name.Contains("Shrub") || name.Contains("stump") || name.Contains("Mushroom");
            }
            var kept = new List<TreeInstance>(data.treeInstanceCount);
            int detail = 0;
            foreach (var tree in data.treeInstances)
            {
                if (small[tree.prototypeIndex] && ++detail%2 == 0) continue;
                kept.Add(tree);
            }
            if (kept.Count == data.treeInstanceCount) return;
            garden = terrain;
            originalGround = data;
            simpleGround = Instantiate(data);
            simpleGround.SetTreeInstances(kept.ToArray(),false);
            garden.terrainData = simpleGround;
            if (garden.TryGetComponent<TerrainCollider>(out var collider) && collider.terrainData == data)
            {
                gardenCollider = collider;
                gardenCollider.terrainData = simpleGround;
            }
        }

        static void PrepareNearbyTrees()
        {
            var flow = LevelFlow.Instance;
            if (flow == null || flow.forestRoot == null) return;
            var pine = Resources.Load<GameObject>("EchoL1/PT_Pine_Tree_03_dead");
            var fruit = Resources.Load<GameObject>("EchoL1/PT_Fruit_Tree_01_dead");
            var shrub = Resources.Load<GameObject>("EchoL1/PT_Generic_Shrub_01_dead");
            var course = flow.forestSpawn != null ? flow.forestSpawn.position + Vector3.right * 13f : Vector3.zero;
            foreach (var tree in flow.forestRoot.GetComponentsInChildren<Transform>())
            {
                Vector3 offset = tree.position - course;
                if (offset.x*offset.x + offset.z*offset.z > 42f*42f) continue;
                // Only replace the complete prefab. Treating every LOD child
                // as a separate tree creates stacks of coincident trunks.
                if (tree.name.Contains("_LOD") || tree.parent != null && tree.parent.GetComponentInParent<LODGroup>() != null)
                    continue;
                string name = tree.name;
                GameObject deadModel = name.StartsWith("PT_Pine_Tree") && name.Contains("green") ? pine :
                    name.StartsWith("PT_Fruit_Tree") && !name.Contains("dead") && !name.Contains("stump") ? fruit :
                    name.StartsWith("PT_Generic_Shrub") && !name.Contains("dead") ? shrub : null;
                if (deadModel == null || tree.GetComponentInParent<DungeonRuin>() != null) continue;
                var group = new GameObject("Seasonal grove").transform;
                group.SetParent(tree.parent,false);
                group.SetLocalPositionAndRotation(tree.localPosition, tree.localRotation);
                group.localScale = tree.localScale;
                tree.SetParent(group,false);
                tree.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                tree.localScale = Vector3.one;
                var dead = Instantiate(deadModel,group,false);
                dead.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                dead.transform.localScale = Vector3.one;
                dead.SetActive(false);
                var swap = group.gameObject.AddComponent<DungeonRuin>();
                swap.Configure(tree.gameObject, dead);
            }
        }

        void OnDestroy()
        {
            if (garden != null) garden.terrainData = originalGround;
            if (gardenCollider != null) gardenCollider.terrainData = originalGround;
            if (simpleGround != null) Destroy(simpleGround);
            foreach (var pair in originals)
                if (pair.Key != null) pair.Key.materialTemplate = pair.Value;
            if (renderingMaterial != null) Destroy(renderingMaterial);
        }
    }
}
