using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EchoIslands.EditorTools
{
    // Repair only the affected source models, before Unity compresses the LODs.
    // No readable mesh copies or geometry processing in the player.
    sealed class ForestMeshCleanup : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Polytope Studio/Lowpoly_Environments/Sources/Meshes/")) return;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (!name.StartsWith("PT_Fruit_Tree_01_") && !name.StartsWith("PT_Pine_Tree_03_") &&
                name != "PT_Grass_02" && name != "PT_Ore_Rock_01_split") return;

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                var vertices = mesh.vertices;
                for (int section = 0; section < mesh.subMeshCount; section++)
                {
                    if (mesh.GetTopology(section) != MeshTopology.Triangles) continue;
                    var indices = mesh.GetTriangles(section);
                    var kept = Clean(vertices, indices);
                    if (kept.Count != indices.Length) mesh.SetTriangles(kept, section, false);
                }
            }
        }

        static bool Before(Vector3 a, Vector3 b) =>
            a.x != b.x ? a.x < b.x : a.y != b.y ? a.y < b.y : a.z < b.z;

        internal static List<int> Clean(Vector3[] vertices, int[] indices)
        {
            var kept = new List<int>(indices.Length);
            var seen = new HashSet<(Vector3,Vector3,Vector3)>();
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]], b = vertices[indices[i+1]], c = vertices[indices[i+2]];
                if (Vector3.Cross(b-a,c-a).sqrMagnitude == 0f) continue;
                // Rotate only. Opposite winding is intentional on double-sided leaves.
                var key = Before(b,a) && Before(b,c) ? (b,c,a) : Before(c,a) ? (c,a,b) : (a,b,c);
                if (!seen.Add(key)) continue;
                kept.Add(indices[i]);
                kept.Add(indices[i+1]);
                kept.Add(indices[i+2]);
            }
            return kept;
        }
    }
}
