using UnityEngine;
using UnityEngine.Rendering;

namespace EchoIslands
{
    // The entire playable garden fits on one 129 x 129 tile. Draw that tile as
    // an ordinary mesh so the player build needs no instanced terrain patches.
    [RequireComponent(typeof(Terrain)), DisallowMultipleComponent]
    public sealed class GardenGround : MonoBehaviour
    {
        [SerializeField] Material surface = null;
        Terrain terrain;
        Mesh mesh;

        void Awake()
        {
            terrain = GetComponent<Terrain>();
            var data = terrain.terrainData;
            if (data == null || surface == null || surface.shader == null || !surface.shader.isSupported ||
                data.alphamapTextureCount == 0 || data.alphamapLayers != 2)
            {
                Debug.LogWarning("Garden surface unavailable. Using the original Unity Terrain.", this);
                return;
            }

            // Keep the original TerrainData, trees, details and TerrainCollider.
            // Only hide the original heightmap once its replacement is ready.
            mesh = BuildMesh(data);
            var ground = new GameObject("Garden banks", typeof(MeshFilter), typeof(MeshRenderer));
            ground.layer = gameObject.layer;
            ground.transform.SetParent(transform, false);
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = ground.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = surface;
            var textures = new MaterialPropertyBlock();
            textures.SetTexture("_Control", data.GetAlphamapTexture(0));
            renderer.SetPropertyBlock(textures);
            terrain.drawHeightmap = false;
        }

        static Mesh BuildMesh(TerrainData data)
        {
            int n = data.heightmapResolution;
            var scale = data.heightmapScale;
            var heights = data.GetHeights(0, 0, n, n);
            var positions = new Vector3[n * n];
            var uv = new Vector2[positions.Length];
            var triangles = new int[6 * (n - 1) * (n - 1)];
            int t = 0;
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int a = z * n + x;
                positions[a] = new Vector3(x * scale.x, heights[z, x] * scale.y, z * scale.z);
                uv[a] = new Vector2(x, z) / (n - 1);
                if (x == n - 1 || z == n - 1) continue;
                triangles[t++] = a;
                triangles[t++] = a + n;
                triangles[t++] = a + 1;
                triangles[t++] = a + 1;
                triangles[t++] = a + n;
                triangles[t++] = a + n + 1;
            }

            var result = new Mesh {
                name = "Garden heightmap",
                indexFormat = positions.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                vertices = positions, uv = uv, triangles = triangles
            };
            result.RecalculateNormals();
            result.UploadMeshData(true);
            return result;
        }

        void OnDestroy()
        {
            if (mesh == null) return;
            if (terrain != null) terrain.drawHeightmap = true;
            Destroy(mesh);
        }
    }
}
