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
            // Extend the rim outside the original tile, keeping every playable
            // vertex exactly on the collider. The extra row hides the map edge.
            int last = data.heightmapResolution - 1;
            int n = last + 3;
            var scale = data.heightmapScale;
            var heights = data.GetHeights(0, 0, last + 1, last + 1);
            var positions = new Vector3[n * n];
            var uv = new Vector2[positions.Length];
            var triangles = new int[6 * (n - 1) * (n - 1)];
            int t = 0;
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int a = z * n + x;
                int u = Mathf.Clamp(x - 1, 0, last);
                int v = Mathf.Clamp(z - 1, 0, last);
                int dx = x - 1 - u, dz = z - 1 - v;
                float height = heights[v, u] * scale.y;
                if (dx != 0 || dz != 0)
                    height += 9f + 2.4f * Mathf.Sin((u+v)*.19f) + 1.1f * Mathf.Sin((u-v)*.41f);
                positions[a] = new Vector3(u * scale.x + dx*9f, height, v * scale.z + dz*9f);
                uv[a] = new Vector2(u + dx*16, v + dz*16) / last;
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
