using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EchoIslands
{
    public static partial class DungeonCampaignBuilder
    {
        enum VaultStyle { Amber, Iron, Cloister, Furnace }

        // Reuse a single mesh per room profile, independent of world and heading.
        // Trim, mortar gaps, ironwork and arch stones don't create physics bodies.
        static readonly Dictionary<(float length,float height,float baseY,VaultStyle style), Mesh> galleries = new();
        static readonly Dictionary<Vector2, Mesh> gratings = new();
        static Mesh cryptPiers, sealArrows;

        static Mesh archFrame;

        // A freestanding frame has neither a floor nor a wall across the opening.
        // Inner span 4 m, crown at 3.40 m. All jambs start exactly on their sill.
        static void Frame(Transform parent, Vector3 bottom, float opening, float height, float depth)
        {
            if (archFrame == null)
            {
                var m = new Masonry();
                m.Arch(0f,2.38f,2f,1.02f,.82f);
                for (int sign=-1; sign<=1; sign+=2)
                {
                    m.Block(sign*2.24f,1.255f,0f,.48f,1.73f,.84f,.93f);
                    m.Block(sign*2.24f,.195f,0f,.64f,.39f,.98f,.77f);
                    m.Block(sign*2.24f,2.25f,0f,.68f,.26f,1f,1.18f);
                }
                archFrame = m.Finish("Каменный архивольт");
            }
            var frame = FittedMesh(parent,archFrame,stoneTrim,bottom);
            frame.transform.localScale = new Vector3(opening/4f,height/3.40f,depth);
        }

        static Mesh SealArrows()
        {
            if (sealArrows != null) return sealArrows;
            var m = new Masonry();
            for (int i=0; i<2; i++)
            {
                float z = .72f + i*.27f;
                m.Quad(new Vector3(-1.26f,0,z-.38f),new Vector3(-1.26f,0,z-.24f),
                    new Vector3(0,0,z+.14f),new Vector3(0,0,z),1f);
                m.Quad(new Vector3(0,0,z),new Vector3(0,0,z+.14f),
                    new Vector3(1.26f,0,z-.24f),new Vector3(1.26f,0,z-.38f),1f);
            }
            return sealArrows = m.Finish("Указатели гравитационной печати");
        }

        sealed class Masonry
        {
            readonly List<Vector3> vertices = new();
            readonly List<int> indices = new();
            readonly List<Color> colors = new();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float shade)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
                for (int j=0; j<4; j++) colors.Add(new Color(shade,shade,shade,0f));
            }

            // Front contour is counter-clockwise in the local XY plane.
            void Course(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float z, float depth, float shade)
            {
                Vector3 near = Vector3.forward * (z-depth*.5f);
                Vector3 far = near + Vector3.forward * depth;
                Vector3 p = (Vector3)a+near, q = (Vector3)b+near, r = (Vector3)c+near, t = (Vector3)d+near;
                Vector3 u = (Vector3)a+far, v = (Vector3)b+far, w = (Vector3)c+far, x = (Vector3)d+far;
                Quad(t,r,q,p,shade);
                Quad(u,v,w,x,shade);
                Quad(p,q,v,u,shade*.55f);
                Quad(q,r,w,v,shade*.83f);
                Quad(r,t,x,w,shade*1.08f);
                Quad(t,p,u,x,shade*.83f);
            }

            public void Block(float x, float y, float z, float w, float h, float depth, float shade)
            {
                float l=x-w*.5f, r=x+w*.5f, b=y-h*.5f, t=y+h*.5f;
                Course(new Vector2(l,b),new Vector2(r,b),new Vector2(r,t),new Vector2(l,t),z,depth,shade);
            }

            public void Arch(float z, float spring, float radius, float rise, float depth, VaultStyle style = VaultStyle.Amber)
            {
                const int count = 15;
                Vector2 Ring(float angle, float extra)
                {
                    float t = Mathf.Sin(angle);
                    // Squarer shoulders in the foundry. Keep the same clear span.
                    if (style == VaultStyle.Furnace) t += .72f*t*(1f-t);
                    return new Vector2((radius+extra)*Mathf.Cos(angle), spring + (rise+extra)*t);
                }
                for (int j=0; j<count; j++)
                {
                    bool key = j == count/2;
                    float a = j == 0 ? 0f : Mathf.PI * (j+.015f)/count;
                    float b = j == count-1 ? Mathf.PI : Mathf.PI * (j+.985f)/count;
                    float inner = key ? -.13f : 0f;
                    bool band = style == VaultStyle.Iron && j%3==1;
                    float shade = key ? 1.46f : band ? .48f : .92f+.095f*(j%3);
                    Course(Ring(a,inner),Ring(a,.48f),Ring(b,.48f),Ring(b,inner),z,
                        depth+(key ? .19f : band ? .12f : 0f),shade);
                }
            }

            public Mesh Finish(string title, int bays = 0, float length = 0f)
            {
                // Bake pools of torch light into the same mesh. Alpha stores
                // intensity, so the shared shader can cool the light in the curse.
                if (bays > 0)
                {
                    float pitch = length/bays;
                    for (int i=0; i<vertices.Count; i++)
                    {
                        Vector3 p = vertices[i];
                        float z = Mathf.Repeat(p.z,pitch)-.5f*pitch;
                        float x = Mathf.Abs(p.x)-5.25f, y = p.y-2.55f;
                        Color c = colors[i];
                        c.a = Mathf.Pow(Mathf.Clamp01(1f-.085f*(z*z+x*x+y*y)),2f);
                        colors[i] = c;
                    }
                }
                var mesh = new Mesh { name = title };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(indices,0);
                mesh.SetColors(colors);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        static GameObject FittedMesh(Transform parent, Mesh mesh, Material material, Vector3 position)
        {
            var item = Empty(parent,mesh.name,position).gameObject;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return item;
        }

        static Mesh Gallery(float length, float height, bool gravity, int bays, float baseY = -3f,
            VaultStyle style = VaultStyle.Amber)
        {
            var key = (length,height,baseY,style);
            if (galleries.TryGetValue(key,out var existing) && existing != null) return existing;
            var stonework = new Masonry();
            float pitch = length/bays;
            float spring = gravity ? 7.58f : height-2.82f;
            float ribX = gravity ? 5.59f : 5.27f;
            float width = gravity ? .33f : .89f;
            for (int j=1; j<bays; j++)
            {
                float z = j*pitch;
                float rise = height-spring-.58f;
                if (style == VaultStyle.Cloister)
                {
                    stonework.Arch(z-.24f,spring,ribX-.29f,rise,.24f);
                    stonework.Arch(z+.24f,spring,ribX-.29f,rise,.24f);
                }
                else stonework.Arch(z,spring,ribX-.29f,rise,style == VaultStyle.Iron ? .85f : .64f,style);
                for (int side=-1; side<=1; side+=2)
                {
                    float x = side*ribX;
                    stonework.Block(x,(spring+baseY)*.5f,z,width,spring-baseY,.82f,.83f);
                    if (style == VaultStyle.Iron || style == VaultStyle.Furnace)
                    {
                        float band = style == VaultStyle.Iron ? .48f : 1.35f;
                        // The side landing extends to 5.41 m in gravity halls.
                        float bandX = x + (gravity ? side*.07f : 0f);
                        stonework.Block(bandX,1.08f,z,width+.13f,.20f,.96f,band);
                        stonework.Block(bandX,spring-1.08f,z,width+.13f,.20f,.96f,band);
                    }
                    stonework.Block(x,-.29f,z,width+.39f,1.08f,1.29f,.95f);
                    stonework.Block(x,.33f,z,width+.49f,.20f,1.40f,1.17f);
                    stonework.Block(x,spring-.40f,z,width+.18f,.50f,1.01f,.75f);
                    stonework.Block(x,spring-.10f,z,width+.48f,.25f,1.27f,1.23f);
                }
            }
            for (int side=-1; side<=1; side+=2)
            {
                stonework.Block(side*5.58f,-.89f,length*.5f,.56f,.44f,length,.76f);
                stonework.Block(side*5.56f,.06f,length*.5f,.60f,.30f,length,1.10f);
                stonework.Block(side*5.57f,spring,length*.5f,.47f,.29f,length,1.17f);
                stonework.Block(side*5.43f,height-.24f,length*.5f,.64f,.51f,length,.68f);
                // Inner panels are tessellated only here, for vertex lighting.
                for (int j=0; j<bays*10; j++)
                {
                    float start = j*pitch/10f, end = (j+1)*pitch/10f;
                    float near = side==1 ? start : end, far = side==1 ? end : start;
                    for (int row=0; row<12; row++)
                    {
                        float y = Mathf.Lerp(baseY,height,row/12f), top = Mathf.Lerp(baseY,height,(row+1)/12f);
                        float x = side*5.68f;
                        stonework.Quad(new Vector3(x,y,near),new Vector3(x,y,far),
                            new Vector3(x,top,far),new Vector3(x,top,near),.95f);
                    }
                }
            }
            var result = stonework.Finish("Ребристый свод и каменные контрфорсы",bays,length);
            galleries[key] = result;
            return result;
        }

        static void LavaBed(Transform parent, Vector3 surface, float width, float length)
        {
            // The one thick volume starts at the rendered surface, even for
            // fast falls. A common sheet spans the whole of the maze.
            var slab = Box(parent,"Лава под сводом",surface-Vector3.up*1.5f,
                new Vector3(width,3f,length),lava);
            Hazard(slab);
        }

        static void GratedFloor(Transform room, float width, float length, float centerZ)
        {
            var key = new Vector2(width,length);
            if (!gratings.TryGetValue(key,out var mesh) || mesh == null)
            {
                var m = new Masonry();
                float half = length*.5f;
                float center = width < 9f ? 1.91f : length > 16f ? -5.7f : 0f;
                float span = width < 9f ? 2.20f : 3.36f;
                float gap = width < 9f ? 1.36f : 1.95f;
                float a = center-gap*.5f, b = center+gap*.5f;
                m.Block(0,-.31f,(a-half)*.5f,width,.62f,a+half,1f);
                m.Block(0,-.31f,(b+half)*.5f,width,.62f,half-b,1f);
                for (int sign=-1; sign<=1; sign+=2)
                {
                    m.Block(sign*(width+span)*.25f,-.31f,center,(width-span)*.5f,.62f,gap,1f);
                    m.Block(sign*(span*.5f-.06f),-.06f,center,.12f,.12f,gap,.29f);
                    m.Block(0,-.06f,center+sign*(gap*.5f-.06f),span-.24f,.12f,.12f,.29f);
                }
                int bars = Mathf.RoundToInt(span/.24f);
                for (int i=1; i<bars; i++)
                    m.Block(span*(i/(float)bars-.5f),-.07f,center,.081f,.14f,gap-.24f,.38f);
                m.Block(0,-.16f,center,span,.08f,.105f,.28f);
                mesh = m.Finish("Плиты пола с чугунной решёткой");
                gratings[key] = mesh;
            }
            var go = FittedMesh(room,mesh,grate,Vector3.forward*centerZ);
            // The bars are flush. Crossing a grate never needs a jump.
            var safe = go.AddComponent<BoxCollider>();
            safe.center = Vector3.down*.31f;
            safe.size = new Vector3(width,.62f,length);
        }

        static void CryptCorners(Transform room)
        {
            if (cryptPiers == null)
            {
                var m = new Masonry();
                for (int sx=-1; sx<=1; sx+=2)
                    for (int sz=-1; sz<=1; sz+=2)
                    {
                        float x=sx*3.47f, z=sz*3.47f;
                        m.Block(x,2.39f,z,.74f,3.22f,.74f,.79f);
                        m.Block(x,.34f,z,.91f,.68f,.91f,.91f);
                        m.Block(x,.73f,z,.99f,.10f,.99f,1.24f);
                        m.Block(x,4.14f,z,1.05f,.28f,1.05f,1.22f);
                        m.Block(x,4.815f,z,1.26f,1.07f,1.26f,.71f);
                    }
                cryptPiers = m.Finish("Пилоны крипты");
            }
            FittedMesh(room,cryptPiers,stoneTrim,Vector3.zero);
        }
    }
}
