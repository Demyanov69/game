using System.Collections.Generic;
using UnityEngine;

namespace EchoIslands
{
    /// <summary>
    /// Builds large, deterministic, replayable dungeon courses from original LowPolyDungeon
    /// assets. No custom external package, addressables or scene-load dependency is required.
    /// All measurements below are metres (Unity units).
    /// </summary>
    public static partial class DungeonCampaignBuilder
    {
        static Material stone, floor, metal, wood, platformTile, cyan, gold, lava, ice, darkTile, lightTile;
        static Material moonIce, sunIce, stoneTrim, grate, spindleTile, moonSpindle, silver;
        static Mesh spikeMesh;
        static readonly Dictionary<string, GameObject> props = new();
        static readonly Dictionary<string, Bounds> propBounds = new();
        static readonly Vector3[] Origins = {
            Vector3.zero, Vector3.zero, new Vector3(480f, 0f, 0f),
            new Vector3(1020f, 0f, 0f), new Vector3(1570f, 0f, 0f),
            new Vector3(2140f, 0f, 0f)
        };

        static void Materials()
        {
            if (stone != null) return;
            // Original LowPolyDungeon prefabs keep their own atlas UVs and materials.
            // Large primitive walls/floors MUST NOT map the entire asset atlas onto a cube.
            stone = TileMat("Vault carved blocks", "StoneBlocks", new Color(1f,.94f,.83f), .215f);
            stone.SetFloat("_WallRatio",1.82f);
            stoneTrim = new Material(stone) { name = "Limestone, sandstone and iron courses" };
            stoneTrim.SetFloat("_VertexShade",1f);
            floor = TileMat("Worn stone pavers", "StonePavers", new Color(1.12f,1.055f,.93f), .33f);
            grate = new Material(floor) { name = "Flagstones and iron grilles" };
            grate.SetFloat("_VertexShade",1f);
            metal = TileMat("Aged dark iron", "DarkIron", new Color(.76f,.83f,.9f), 1.1f);
            platformTile = DeckFinish("Shared limestone", WorldPresence.Both);
            lightTile = DeckFinish("Sun • honey amber", WorldPresence.Light);
            spindleTile = new Material(lightTile) { name = "Sun • marked rotor radius" };
            spindleTile.SetFloat("_Rotor",1f);
            darkTile = DeckFinish("Moon • turquoise obsidian", WorldPresence.Dark);
            moonSpindle = new Material(darkTile) { name = "Moon • marked rotor radius" };
            moonSpindle.SetFloat("_Rotor",1f);
            wood = DeckFinish("Shared oak", WorldPresence.Both, oak:true);
            ice = DeckFinish("Shared ice", WorldPresence.Both, icy:true);
            sunIce = DeckFinish("Sun • ice", WorldPresence.Light, icy:true);
            moonIce = DeckFinish("Moon • ice", WorldPresence.Dark, icy:true);
            silver = Mat("Silver inlay", new Color(.75f,.81f,.94f), .7f);
            cyan = Mat("Aether Cyan", new Color(.055f,.76f,.74f), 1.65f);
            gold = Mat("Ancient Gold", new Color(.86f,.62f,.29f), .65f);
            lava = new Material(Shader.Find("Echo/Magma")) { name = "Molten basalt" };
            lava.mainTexture = Resources.Load<Texture2D>("EchoDungeon/Textures/StoneBlocks_Dark");
        }

        static Material DeckFinish(string title, WorldPresence phase, bool oak = false, bool icy = false)
        {
            var material = new Material(Shader.Find("Echo/Runestone")) { name = title };
            material.SetFloat("_Presence",(float)phase);
            material.SetFloat("_Ice",icy ? 1f : 0f);
            material.SetFloat("_Wood",oak ? 1f : 0f);
            material.mainTexture = Resources.Load<Texture2D>("EchoDungeon/Textures/" + (oak ? "OakBoards" : "StonePavers"));
            return material;
        }

        static Material TileMat(string title, string textureName, Color tint, float tilesPerMetre)
        {
            var template = Resources.Load<Material>("EchoShaderKeep/DungeonStone");
            Shader shader = template != null ? template.shader : Shader.Find("Echo/DungeonTriplanar");
            var mat = new Material(shader) { name = title };
            var texture = Resources.Load<Texture2D>("EchoDungeon/Textures/" + textureName);
            if (texture != null) { mat.SetTexture("_MainTex", texture); texture.wrapMode = TextureWrapMode.Repeat; }
            var shadowTexture = Resources.Load<Texture2D>("EchoDungeon/Textures/" + textureName + "_Dark");
            if (mat.HasProperty("_DarkTex")) mat.SetTexture("_DarkTex", shadowTexture != null ? shadowTexture : texture);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_DarkColor")) mat.SetColor("_DarkColor", new Color(.50f,.64f,.72f,1f));
            if (mat.HasProperty("_TileScale")) mat.SetFloat("_TileScale", tilesPerMetre);
            if (mat.HasProperty("_DarkGlow")) mat.SetFloat("_DarkGlow", textureName == "RuneTiles" ? .48f : .12f);
            return mat;
        }

        static Material Mat(string name, Color tint, float glow = 0f)
        {
            Shader s = Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
            var mat = new Material(s) { name = name };
            if (mat.HasProperty("_Color")) mat.color = tint;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", tint * glow);
            }
            return mat;
        }

        static GameObject Box(Transform root, string name, Vector3 position, Vector3 scale, Material mat, WorldPresence phase = WorldPresence.Both)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (phase != WorldPresence.Both)
                go.AddComponent<DungeonPhase>().Configure(phase, go.GetComponent<Collider>(), new Renderer[] {renderer});
            return go;
        }

        static GameObject LoadProp(string name)
        {
            if (props.TryGetValue(name, out var prefab)) return prefab;
            prefab = Resources.Load<GameObject>("EchoDungeon/" + name);
            props.Add(name, prefab);
            return prefab;
        }

        static Bounds MeasureProp(GameObject prefab)
        {
            Bounds model = new Bounds();
            bool first = true;
            foreach (var mesh in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = mesh.GetComponent<MeshFilter>();
                var bounds = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds : mesh.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var sign = new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                    Vector3 corner = mesh.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents,sign));
                    Vector3 point = prefab.transform.InverseTransformPoint(corner);
                    if (first)
                    {
                        model = new Bounds(point,Vector3.zero);
                        first = false;
                    }
                    else model.Encapsulate(point);
                }
            }
            return model;
        }

        static Transform Empty(Transform root, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        static void Glow(Transform root, string name, Vector3 p, Color tint, float strength = 1.6f, float range = 9f)
        {
            var lightRoot = Empty(root, name, p);
            var l = lightRoot.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = tint;
            l.intensity = strength;
            l.range = range;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForceVertex;
            lightRoot.gameObject.AddComponent<DungeonSconce>().Configure(l, tint, strength);
        }

        static void Hazard(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null) collider.isTrigger = true;
            go.layer = 2;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            go.AddComponent<DungeonHazard>();
        }

        // Actual pointed spikes rather than featureless lethal boxes. Collision is a
        // small trigger *inside* the mesh; the player sees the real pointed hazard.
        static Mesh SpikeMesh()
        {
            if (spikeMesh != null) return spikeMesh;
            var mesh = new Mesh { name = "Four-sided forged iron spike" };
            var vertices = new Vector3[12];
            Vector3 top = new Vector3(0f, 1.18f, 0f);
            Vector3[] baseRing = {
                new Vector3(-.43f,0f,-.43f), new Vector3(.43f,0f,-.43f),
                new Vector3(.43f,0f,.43f), new Vector3(-.43f,0f,.43f)
            };
            for (int i = 0; i < 4; i++)
            {
                vertices[i*3] = baseRing[i];
                vertices[i*3+1] = baseRing[(i+1)%4];
                vertices[i*3+2] = top;
            }
            mesh.vertices = vertices;
            mesh.triangles = new int[] { 0,2,1, 3,5,4, 6,8,7, 9,11,10 };
            var uv = new Vector2[12];
            for(int i=0;i<4;i++)
            {
                uv[i*3]=new Vector2(0f,0f);
                uv[i*3+1]=new Vector2(1f,0f);
                uv[i*3+2]=new Vector2(.5f,1f);
            }
            mesh.uv=uv;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            spikeMesh=mesh;
            return mesh;
        }

        static GameObject ForgeSpike(Transform root, Vector3 basePos, float height = .85f)
        {
            var pivot = Empty(root, "Forged pointed death spike", basePos);
            // A modest trigger avoids unfair collisions before the pointed object.
            var trigger = pivot.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            pivot.gameObject.layer = 2;
            trigger.center = new Vector3(0f,.33f,0f);
            trigger.size = new Vector3(.65f,.70f,.65f);
            var rigid = pivot.gameObject.AddComponent<Rigidbody>();
            rigid.isKinematic = true;
            rigid.useGravity = false;
            pivot.gameObject.AddComponent<DungeonHazard>();
            var body = Empty(pivot, "Triangular iron spike mesh", Vector3.zero);
            body.localScale = new Vector3(.82f, height, .82f);
            var meshFilter = body.gameObject.AddComponent<MeshFilter>();
            meshFilter.sharedMesh=SpikeMesh();
            body.gameObject.AddComponent<MeshRenderer>().sharedMaterial=metal;
            var socket=Box(pivot,"Spike socket",new Vector3(0f,.035f,0f),
                new Vector3(.82f,.07f,.82f),metal);
            var socketCollider=socket.GetComponent<Collider>();
            if(socketCollider!=null)socketCollider.enabled=false;
            return pivot.gameObject;
        }

        static GameObject Exhibit(Transform root, string modelName, Vector3 center, Vector3 size, float yaw = 0f, float lean = 0f)
        {
            var prefab = LoadProp(modelName);
            if (prefab == null)
            {
                Debug.LogError("Missing EchoDungeon prefab: " + modelName);
                return null;
            }
            if (!propBounds.TryGetValue(modelName, out var model))
            {
                model = MeasureProp(prefab);
                propBounds.Add(modelName, model);
            }
            var go = UnityEngine.Object.Instantiate(prefab, root, false);
            go.name = "Asset_" + modelName;
            foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    Debug.LogError("Missing mesh in " + modelName,go);
                    continue;
                }
                // A surplus material makes Unity draw the last submesh twice.
                var materials = renderer.sharedMaterials;
                int count = filter.sharedMesh.subMeshCount;
                bool repair = materials.Length != count;
                if (repair) System.Array.Resize(ref materials,count);
                for (int i=0; i<count; i++)
                    if (materials[i] == null || materials[i].shader == null || !materials[i].shader.isSupported ||
                        materials[i].shader.name == "Hidden/InternalErrorShader")
                    {
                        materials[i] = stone;
                        repair = true;
                    }
                if (repair) renderer.sharedMaterials = materials;
                renderer.enabled = true;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            go.transform.localRotation = Quaternion.Euler(0f,yaw,0f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            // Each stock chandelier contains eight lights. Use the room's pooled
            // lighting instead, and retain the original luminous candle meshes.
            if (modelName == "Chandelier" || modelName == "Torch_Wall")
                foreach (var lamp in go.GetComponentsInChildren<Light>(true))
                    lamp.enabled = false;
            Vector3 target = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > .9f
                ? new Vector3(size.z,size.y,size.x) : size;
            Vector3 local = model.size;
            go.transform.localScale = new Vector3(target.x/Mathf.Max(.01f,local.x),
                target.y/Mathf.Max(.01f,local.y), target.z/Mathf.Max(.01f,local.z));
            go.transform.localRotation *= Quaternion.Euler(0f,0f,lean);
            // Author positions in room space. This also avoids subtracting two
            // large world coordinates in the later chapters.
            go.transform.localPosition = center - go.transform.localRotation * Vector3.Scale(go.transform.localScale,model.center);
            return go;
        }

        static Material watcher;
        static Mesh watcherPlane;

        // Local -Z faces the room. One shared mesh, no collider or point light.
        static void Watcher(Transform parent, Vector3 center, float width)
        {
            if (watcher == null)
                watcher = new Material(Shader.Find("Echo/Watcher")) { name = "Взгляд из тени" };
            if (watcherPlane == null)
            {
                watcherPlane = new Mesh {
                    name = "Глаза в темноте",
                    vertices = new[] { new Vector3(-.5f,-.5f), new Vector3(-.5f,.5f),
                                       new Vector3(.5f,.5f), new Vector3(.5f,-.5f) },
                    triangles = new[] { 0,1,2, 0,2,3 }
                };
                watcherPlane.RecalculateBounds();
                watcherPlane.UploadMeshData(true);
            }
            var eyes = FittedMesh(parent,watcherPlane,watcher,center);
            eyes.transform.localScale = new Vector3(width,width/2.2f,1);
        }

        static void Alcove(Transform root, Vector3 center, float yaw, int index, bool balcony = false)
        {
            var bay = Empty(root,"Recessed dungeon arcade",center);
            bay.localRotation = Quaternion.Euler(0f,yaw,0f);
            var light = Empty(bay,"Intact stonework",Vector3.zero);
            var dark = Empty(bay,"Collapsed stonework",Vector3.zero);
            // Sill extends into the masonry behind the recess. The two sets of
            // bars share this sill, but are never rendered at the same time.
            float depth = balcony ? 1.27f : .95f;
            Decoration(bay,"Подоконник",new Vector3(0,.09f,.495f-depth*.5f),new Vector3(4.66f,.18f,depth),stone);
            if (balcony)
                Exhibit(bay,"Balcony_Railing",new Vector3(0,.605f,-.62f),new Vector3(3.36f,.85f,.17f));
            Frame(bay,new Vector3(0,.18f,-.085f),3.48f,3.11f,.56f);
            if (index%3 == 2)
                Exhibit(light,"Shelf",new Vector3(0,1.39f,-.02f),new Vector3(3.03f,2.42f,.52f));
            else
                Exhibit(light,index%3==0?"Jail_Wall":"Dungeon_Wall_Window",
                    new Vector3(0,1.47f,.115f),new Vector3(3.16f,2.58f,.17f));
            Exhibit(dark,"Jail_Wall_broken",new Vector3(0,1.46f,.062f),new Vector3(3.16f,2.56f,.31f));
            Exhibit(dark,"Skull",new Vector3(.94f,.336f,-.275f),new Vector3(.29f,.312f,.33f),-16f);
            if (index%2 == 0)
                Watcher(dark,new Vector3(-.28f,1.76f,-.15f),1.94f);
            bay.gameObject.AddComponent<DungeonRuin>().Configure(light.gameObject,dark.gameObject);
        }

        const float Width = 12f;
        const float DoorWidth = 4.4f;
        const float DoorHeight = 3.4f;

        enum Course { Banks, Lifts, Blades, Beams, Frost, Forge, Collapse, Branch, Gravity }
        readonly struct Room
        {
            public readonly Course course;
            public readonly string title;
            public readonly int turn;
            public Room(Course course, string title, int turn = 0)
            {
                this.course = course;
                this.title = title;
                this.turn = turn;
            }
        }

        static readonly Room[] Trials = {
            new(Course.Banks,"Янтарная лестница",90),
            new(Course.Lifts,"Шахта противовесов",-90),
            new(Course.Beams,"Мостки дозорных",-90),
            new(Course.Blades,"Зал маятников",90),
            new(Course.Frost,"Хрустальный лёд",90),
            new(Course.Forge,"Зубцы горна",-90),
            new(Course.Branch,"Две дороги",-90),
            new(Course.Collapse,"Обвальный архив",90)
        };

        static readonly Room[] Temple = {
            new(Course.Gravity,"Ступени левой стены",90),
            new(Course.Gravity,"Стеклянный потолок",-90),
            new(Course.Gravity,"Переправа через шахту",90),
            new(Course.Gravity,"Четыре грани",-90),
            new(Course.Gravity,"Осыпавшийся потолок",-90),
            new(Course.Gravity,"Подъём хранителей",90)
        };

        static readonly Room[] Countdown = {
            new(Course.Banks,"Первый удар",-90),
            new(Course.Beams,"Минутная стрелка",90),
            new(Course.Gravity,"Перевёрнутый циферблат",90),
            new(Course.Lifts,"Спуск противовесов",-90),
            new(Course.Blades,"Ходовой механизм",-90),
            new(Course.Forge,"Раскалённые минуты",90),
            new(Course.Gravity,"Последний оборот",90)
        };

        public static GameObject Build(int number, Transform player, out Transform spawn)
        {
            Materials();
            var root = new GameObject("Level_" + number + "_Dungeon");
            root.SetActive(false);
            root.transform.position = Origins[number];
            var visibility = root.AddComponent<DungeonVisibility>();
            visibility.Configure(player, number == 4 ? 29f : 38f);
            if (number == 4) BuildMaze(root.transform, visibility, out spawn);
            else BuildCourse(root.transform, visibility, number, out spawn);
            visibility.Refresh(spawn.position);
            root.AddComponent<WorldSurfaceSkins>();
            return root;
        }

        static Transform BuildHall(Transform root,Vector3 entry,int heading,Room plan,int index,
            bool timed,out float length)
        {
            bool gravityRoom = plan.course == Course.Gravity;
            length = gravityRoom ? 59f : 53f;
            float height = gravityRoom ? 10.9f : 7.4f + index % 3 * .7f;
            var room = Empty(root, plan.title, entry);
            room.localRotation = Quaternion.Euler(0f, heading, 0f);
            Shell(room, length, height, gravityRoom, index, plan.course);
            FurnishLanding(room, plan.course, length, index);
            Walkable(room, "Входная площадка", 0f, 7.1f);
            Walkable(room, "Площадка у выхода", gravityRoom ? 52f : 45.3f, length);
            Wall(room,Vector3.back,0f,height,index != 0);
            if (timed && index == 0) PlaceClock(room);
            SavePad(room, new Vector3(0f, 0f, 2.1f), index + 1);

            BuildRoute(room, timed ? Sprint[index] : gravityRoom ? TempleRoutes[index] : TrialRoutes[index], timed, height);
            return room;
        }

        // Capture the same room that the player reaches in chapter two. Only
        // this hall is built. No player, save data or running campaign is involved.
        internal static void PhotographHall(RenderTexture photo)
        {
            Materials();
            var set = new GameObject("Хрустальный лёд");
            set.SetActive(false);
            set.transform.position = Origins[2]+Vector3.left*1024f;
            var previous = RenderTexture.active;
            try
            {
                const int index = 4;
                var room = BuildHall(set.transform,Vector3.zero,0,Trials[index],index,false,out _);
                set.AddComponent<WorldSurfaceSkins>();
                var eye = Empty(room,"Камера меню",new Vector3(-3.28f,2.38f,6.32f));
                eye.localRotation = Quaternion.Euler(12f,12f,0f);
                var lens = eye.gameObject.AddComponent<Camera>();
                lens.enabled = false;
                lens.clearFlags = CameraClearFlags.SolidColor;
                lens.fieldOfView = 58f;
                lens.nearClipPlane = .08f;
                lens.farClipPlane = 35f;
                lens.allowHDR = lens.allowMSAA = lens.useOcclusionCulling = false;
                lens.targetTexture = photo;
                lens.aspect = (float)photo.width/photo.height;
                set.SetActive(true);
                var lighting = WorldState.Instance.GetComponent<WorldAtmosphere>();
                lighting.Photograph(lens);
                lens.targetTexture = null;
            }
            finally
            {
                RenderTexture.active = previous;
                set.SetActive(false);
                Object.Destroy(set);
            }
        }

        static void BuildCourse(Transform root, DungeonVisibility visibility, int level, out Transform spawn)
        {
            bool timed = level == 5;
            Room[] rooms = level == 2 ? Trials : timed ? Countdown : Temple;
            Vector3 entry = Vector3.zero;
            int heading = 0;
            spawn = Empty(root, "StartSpawn", new Vector3(0f,.10f,1.25f));
            for (int index = 0; index < rooms.Length; index++)
            {
                Room plan = rooms[index];
                var room = BuildHall(root,entry,heading,plan,index,timed,out float length);
                visibility.Add(room, Vector3.forward * (length*.5f), new Vector3(Width, 0f, length));

                Vector3 direction = room.localRotation * Vector3.forward;
                Vector3 nextDirection = Quaternion.Euler(0f, heading + plan.turn, 0f) * Vector3.forward;
                Vector3 end = entry + direction * length;
                var connector = Connector(root, end + direction * 6f, -direction, nextDirection, index);
                visibility.Add(connector, Vector3.zero, new Vector3(Width, 0f, Width));
                entry = end + (direction + nextDirection) * 6f;
                heading += plan.turn;
            }

            var finale = Empty(root, "Святилище выходного портала", entry);
            finale.localRotation = Quaternion.Euler(0f,heading,0f);
            Shell(finale, 22f, 7.6f, false, rooms.Length);
            Wall(finale, Vector3.forward, 22f, 7.6f, false);
            GratedFloor(finale,Width,22f,11f);
            SavePad(finale, new Vector3(0f,0f,2f), rooms.Length + 1);
            PlaceOrb(finale, new Vector3(-2.35f,1.52f,9f));
            PlacePortal(finale, new Vector3(0f,0f,17.5f), level + 1);
            Exhibit(finale,"Banner",new Vector3(0,3.31f,21.56f),new Vector3(1.48f,2.68f,.26f),180f);
            Exhibit(finale, "Cauldron_Full", new Vector3(3.8f,.7f,8f), new Vector3(1.45f,1.4f,1.45f));
            visibility.Add(finale, Vector3.forward * 11f, new Vector3(Width, 0f, 22f));
        }

        static Transform Connector(Transform root, Vector3 center, Vector3 incoming, Vector3 outgoing, int index)
        {
            var hall = Empty(root,"Поворот между залами",center);
            LavaBed(hall,new Vector3(0f,-1.62f,0f),Width,Width);
            GratedFloor(hall,Width,Width,0f);
            Box(hall,"Свод коридора",new Vector3(0f,4.75f,0f),new Vector3(12f,.6f,12f),stone);
            foreach (Vector3 face in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                if (Vector3.Dot(face,incoming)<.99f && Vector3.Dot(face,outgoing)<.99f)
                    Wall(hall,face,6f,4.5f,false,.65f);
            var niche = Empty(hall,"Караульная ниша",Vector3.zero);
            niche.localRotation = Quaternion.LookRotation(outgoing);
            float sign = Vector3.Dot(niche.right,incoming) > 0f ? -1f : 1f;
            Decoration(niche,"Пилон",new Vector3(sign*5.13f,2.20f,0f),new Vector3(.94f,3.66f,.94f),stone);
            Decoration(niche,"Пята",new Vector3(sign*5.13f,.185f,0f),new Vector3(1.13f,.37f,1.13f),floor);
            Decoration(niche,"Капитель",new Vector3(sign*5.13f,4.24f,0f),new Vector3(1.13f,.42f,1.13f),floor);
            Exhibit(niche,"Banner",new Vector3(sign*5.55f,2.6f,-2.14f),new Vector3(.27f,2.67f,1.48f),sign*90f);
            Exhibit(niche,index%2==0?"Chest":"Barrel_Closed",new Vector3(sign*4.73f,.45f,1.58f),new Vector3(1.13f,.90f,1.03f),sign*90f);
            Exhibit(niche,"Torch_Wall",new Vector3(sign*4.47f,2.34f,0f),new Vector3(.42f,1.03f,.20f),-sign*90f);
            Glow(niche,"Свет на повороте",new Vector3(sign*3.84f,2.72f,0f),new Color(1f,.65f,.29f),2.6f,9f);
            return hall;
        }

        static void Wall(Transform root, Vector3 direction, float distance, float height, bool opening, float thickness = .64f)
        {
            var panel = Empty(root,"Каменная перегородка",direction * distance);
            panel.localRotation = Quaternion.LookRotation(direction);
            if (!opening)
            {
                Box(panel,"Кладка",Vector3.up * height*.5f,new Vector3(Width,height,thickness),stone);
                return;
            }

            float shoulder = (Width - DoorWidth) * .5f;
            for (int sign = -1; sign <= 1; sign += 2)
                Box(panel,"Простенок",new Vector3(sign*(DoorWidth*.5f+shoulder*.5f),height*.5f,0f),
                    new Vector3(shoulder,height,thickness),stone);
            Box(panel,"Перемычка",new Vector3(0f,(height+DoorHeight)*.5f,0f),
                new Vector3(DoorWidth,height-DoorHeight,thickness),stone);
            Frame(panel,Vector3.zero,DoorWidth,DoorHeight,1.08f);
        }

        static void Walkable(Transform room, string title, float from, float to)
        {
            Box(room,title,new Vector3(0f,-.36f,(from+to)*.5f),new Vector3(Width,.72f,to-from),floor);
        }

        const float ArchiveLava = -DropDepth - 2.34f;

        static void Shell(Transform root, float length, float height, bool gravityRoom, int seed, Course course = Course.Banks)
        {
            bool fallingBlocks = course == Course.Collapse;
            VaultStyle style = course switch {
                Course.Forge => VaultStyle.Furnace,
                Course.Beams or Course.Frost or Course.Collapse => VaultStyle.Cloister,
                Course.Lifts or Course.Blades => VaultStyle.Iron,
                Course.Gravity => (VaultStyle)((seed+1)%4),
                _ => VaultStyle.Amber
            };
            Color flame = style switch {
                VaultStyle.Furnace => new Color(1f,.42f,.16f),
                VaultStyle.Cloister => new Color(1f,.84f,.60f),
                VaultStyle.Iron => new Color(1f,.72f,.42f),
                _ => new Color(1f,.62f,.25f)
            };
            int bays = length > 30f ? 6 : 3;
            float pitch = length/bays;
            float baseY = fallingBlocks ? ArchiveLava-.4f : -3f;
            LavaBed(root,new Vector3(0f,fallingBlocks ? ArchiveLava : -2.58f,length*.5f),Width,length);
            var vault = FittedMesh(root,Gallery(length,height,gravityRoom,bays,baseY,style),stoneTrim,Vector3.zero);
            Color stoneColor = style switch {
                VaultStyle.Furnace => new Color(1.08f,.77f,.60f),
                VaultStyle.Iron => new Color(.76f,.79f,.84f),
                VaultStyle.Cloister => new Color(1.08f,1.04f,.93f),
                _ => new Color(1f,.91f,.74f)
            };
            var palette = new MaterialPropertyBlock();
            palette.SetColor("_Color",stoneColor);
            palette.SetColor("_TorchTint",flame);
            vault.GetComponent<MeshRenderer>().SetPropertyBlock(palette);
            if (fallingBlocks)
            {
                float depth = -baseY-.72f;
                foreach (float z in new[] {.21f,length-.21f})
                    Box(root,"Основание архива",new Vector3(0,baseY+depth*.5f,z),
                        new Vector3(Width,depth,.42f),stone);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var wall = root.gameObject.AddComponent<BoxCollider>();
                wall.center = new Vector3(sign*Width*.5f,(height+baseY)*.5f,length*.5f);
                wall.size = new Vector3(.58f,height-baseY,length);
                for (int bay = 0; bay < bays; bay++)
                {
                    float z = (bay+.5f)*pitch;
                    bool aisle = gravityRoom && bay>0 && bay<bays-1;
                    // Keep the entire footprint of the side and ceiling routes clear.
                    bool recess = bay>0 && bay<bays-1 && (bay+seed+(sign>0 ? 1 : 0))%3 == 0;
                    float y = aisle ? 1.49f : 2.14f;
                    float torchZ = recess && !aisle ? z-2.67f : z;
                    Exhibit(root,"Torch_Wall",new Vector3(sign*5.46f,y,torchZ),
                        new Vector3(.49f,1.09f,.20f),-sign*90f);
                    if (sign == (bay%2 == 0 ? 1 : -1) && bay%3!=1)
                        Glow(root,"Факел",new Vector3(sign*4.78f,y+.43f,torchZ),flame,2.18f,9f);
                    if (recess)
                    {
                        int pattern = style == VaultStyle.Cloister ? 2+3*(bay%2) : seed+2*bay;
                        Alcove(root,new Vector3(sign*5.36f,aisle?6.66f:.21f,z),sign*90f,pattern,!aisle);
                    }
                    else
                    {
                        float flagY = aisle ? 9.09f : 3.12f;
                        bool paired = style == VaultStyle.Furnace || style == VaultStyle.Amber && bay%3 == 1;
                        float flagWidth = paired ? .83f : style == VaultStyle.Iron ? 1.61f : 1.24f;
                        for (int k = 0; k < (paired ? 2 : 1); k++)
                            Exhibit(root,"Banner",new Vector3(sign*5.56f,flagY,z+(k==0 ? -1.6f : 1.6f)),
                                new Vector3(.24f,2.60f,flagWidth),sign*90f);
                    }
                }
            }

            Box(root,"Каменный свод",new Vector3(0f,height+.25f,length*.5f),
                new Vector3(Width,.64f,length),stone);
            if (length <= 30f) Wall(root,Vector3.back,0f,height,true);
            if (length > 30f) Wall(root,Vector3.forward,length,height,true);
            if (length > 30f && seed%2 == 1)
                Watcher(root,new Vector3(0f,4.98f,length-.39f),3.62f);
            float lampZ = gravityRoom || fallingBlocks ? pitch*.5f : length>30f ? pitch*2.5f : pitch*1.5f;
            Exhibit(root,"Chandelier",new Vector3(0f,height-1.22f,lampZ),new Vector3(2.04f,2.30f,2.04f));
            Glow(root,"Свет люстры",new Vector3(0f,height-2.21f,lampZ),flame,2.6f,12f);
        }

        static void FurnishLanding(Transform room, Course course, float length, int index)
        {
            // Collections stay on solid landings, beyond either side of the door.
            float side = index%2==0 ? -1f : 1f;
            var bay = Empty(room,"Утварь у входа",new Vector3(side*3.93f,0f,3.59f));
            bay.localRotation = Quaternion.Euler(0f,-side*90f,0f);
            switch (course)
            {
                case Course.Collapse:
                case Course.Branch:
                case Course.Gravity when index%3==0:
                    Exhibit(bay,"Shelf",new Vector3(0f,1.32f,-.86f),new Vector3(2.18f,2.64f,.65f));
                    Exhibit(bay,"Scroll_Stack",new Vector3(.13f,.20f,-.11f),new Vector3(.77f,.40f,.48f),-12f);
                    Exhibit(bay,"Book_Open",new Vector3(-.72f,.08f,.30f),new Vector3(.64f,.16f,.53f),22f);
                    break;
                case Course.Forge:
                case Course.Frost:
                case Course.Gravity when index%3==1:
                    Exhibit(bay,"FirewoodStack",new Vector3(.73f,.45f,-.70f),new Vector3(1.66f,.90f,.83f));
                    Exhibit(bay,"Cauldron_Full",new Vector3(-.86f,.55f,-.18f),new Vector3(1.23f,1.10f,1.23f));
                    break;
                default:
                    Exhibit(bay,"Barrel_Closed",new Vector3(.92f,.62f,-.46f),new Vector3(1.13f,1.24f,1.13f));
                    Exhibit(bay,"Chest",new Vector3(-.77f,.43f,-.29f),new Vector3(1.48f,.86f,.87f),-8f);
                    Exhibit(bay,"Amphora",new Vector3(.33f,.38f,.56f),new Vector3(.38f,.76f,.38f));
                    break;
            }
            Exhibit(room,"Skull",new Vector3(-side*3.46f,.18f,length-3.23f),new Vector3(.43f,.36f,.51f),-33f);
            Exhibit(room,"Bone",new Vector3(-side*2.94f,.065f,length-3.81f),new Vector3(.14f,.13f,.56f),51f);
        }

        static void SavePad(Transform floorSpace, Vector3 spot, int id, Vector3? heading = null, float triggerWidth = 11.25f)
        {
            var zone = Empty(floorSpace,"Контрольная точка " + id,spot);
            if (heading.HasValue) zone.localRotation = Quaternion.LookRotation(heading.Value);
            zone.gameObject.layer = 2;
            var trigger = zone.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(triggerWidth,2.1f,2.45f);
            trigger.center = Vector3.up * .95f;
            TriggerBody(zone.gameObject);
            var save = zone.gameObject.AddComponent<CheckpointTrigger>();
            save.checkpoint = Empty(zone,"Позиция возрождения",new Vector3(0f,.12f,.12f));
            save.id = id;
            Decoration(zone,"Бронзовая метка",new Vector3(0f,.015f,0f),new Vector3(2.7f,.030f,.95f),gold);
            Decoration(zone,"Метка сохранения",new Vector3(0f,.0425f,0f),new Vector3(1.8f,.025f,.12f),cyan);
        }

        static void TriggerBody(GameObject go)
        {
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        static GameObject Decoration(Transform root, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = Box(root,name,position,size,material);
            go.GetComponent<Collider>().enabled = false;
            return go;
        }

        static void PlaceClock(Transform room)
        {
            // A floor-standing clock, with a solid case and a separate hand pivot.
            var root = Empty(room,"Часы хранителя",new Vector3(-.48f,0f,3.98f));
            var clock = root.gameObject.AddComponent<VaultClock>();
            var body = root.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0,1.13f,0);
            body.size = new Vector3(1.43f,2.26f,.58f);
            Decoration(root,"Основание",new Vector3(0,.15f,0),new Vector3(1.63f,.30f,.85f),stone);
            Decoration(root,"Корпус",new Vector3(0,1.22f,.12f),new Vector3(1.20f,1.84f,.39f),metal);
            Decoration(root,"Карниз",new Vector3(0,2.22f,.12f),new Vector3(1.52f,.16f,.56f),gold);
            for (int i=-1; i<=1; i+=2)
                Decoration(root,"Стойка",new Vector3(i*.65f,1.22f,.08f),new Vector3(.10f,1.84f,.50f),gold);
            var face = Empty(root,"Циферблат",new Vector3(0,1.46f,0));
            void Disc(string title,float z,float diameter,float depth,Material mat)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                obj.name = title;
                obj.transform.SetParent(face,false);
                obj.transform.localPosition = Vector3.forward*z;
                obj.transform.localScale = new Vector3(diameter,depth*.5f,diameter);
                obj.transform.localRotation = Quaternion.Euler(90f,0,0);
                obj.GetComponent<Collider>().enabled = false;
                obj.GetComponent<Renderer>().sharedMaterial = mat;
            }
            Disc("Обод",-.145f,1.40f,.14f,gold);
            Disc("Эмаль",-.226f,1.23f,.025f,metal);
            for (int i=0; i<12; i++)
            {
                var rotation = Quaternion.Euler(0,0,-30*i);
                Decoration(face,"Деление",rotation*new Vector3(0,.526f,-.247f),
                    new Vector3(.031f,i%3==0 ? .145f : .085f,.018f),silver).transform.localRotation = rotation;
            }
            clock.hand = Empty(face,"Отсчёт",Vector3.zero);
            Decoration(clock.hand,"Стрелка",new Vector3(0,.216f,-.274f),new Vector3(.046f,.47f,.032f),cyan);
            Disc("Ось",-.294f,.136f,.035f,gold);
            Glow(root,"Свет циферблата",new Vector3(0,1.46f,-.55f),new Color(1f,.67f,.33f),1.6f,4f);
            clock.gate = Empty(room,"Затвор хронометра",new Vector3(0,0,6.52f)).gameObject;
            var barrier = clock.gate.AddComponent<BoxCollider>();
            barrier.size = new Vector3(12,4.35f,.25f);
            barrier.center = Vector3.up*2.175f;
            for (int i=-1; i<=1; i++)
                Exhibit(clock.gate.transform,"Portcullis_Metal",new Vector3(i*3.8f,2.17f,0),new Vector3(3.8f,4.34f,.23f));
            Decoration(clock.gate.transform,"Направляющая",new Vector3(0,4.42f,0),new Vector3(11.4f,.16f,.40f),metal);
        }

        static void PlaceOrb(Transform root, Vector3 position)
        {
            Exhibit(root,"CrystalBall_Stand",new Vector3(position.x,.53f,position.z),new Vector3(1.35f,1.06f,1.35f));
            var orbRoot = Empty(root,"Сфера частиц",position);
            var collider = orbRoot.gameObject.AddComponent<SphereCollider>();
            collider.radius = .64f;
            collider.isTrigger = true;
            var world = orbRoot.gameObject.AddComponent<WorldVariant>();
            world.presence = WorldPresence.Dark;
            world.useTransitionWave = false;
            world.scaleAnimMaxExtent = 0f;
            var orb = orbRoot.gameObject.AddComponent<Orb>();
            orb.home = WorldKind.Dark;
        }

        static PortalFrame PlacePortal(Transform root, Vector3 position, int next, bool needsStaff = false)
        {
            var gate = Empty(root,"Выходной портал",position);
            var portal = gate.gameObject.AddComponent<PortalFrame>();
            portal.nextLevel = next;
            portal.requiresStaff = needsStaff;
            Frame(gate,new Vector3(0f,.14f,0),2.68f,3.34f,.93f);
            Box(gate,"Опора портала",new Vector3(0f,.07f,.02f),new Vector3(4.85f,.14f,2.76f),stone);
            var target = gate.gameObject.AddComponent<BoxCollider>();
            target.isTrigger = true;
            target.center = new Vector3(0f,1.62f,-.06f);
            target.size = new Vector3(2.75f,3.18f,.50f);
            Glow(gate,"Жаровня у портала",new Vector3(2.55f,2.2f,-1.6f),new Color(1f,.65f,.40f),2.4f,7f);

            if (needsStaff)
            {
                Exhibit(gate,"CrystalBall_Stand",new Vector3(2.65f,.57f,-1.85f),new Vector3(1.23f,1.14f,1.23f));
                var stand = Empty(gate,"Пьедестал посоха",new Vector3(2.65f,1.28f,-1.85f));
                var targetCollider = stand.gameObject.AddComponent<SphereCollider>();
                targetCollider.radius = .66f;
                targetCollider.isTrigger = true;
                stand.gameObject.AddComponent<StaffPedestal>().portal = portal;
            }
            return portal;
        }
    }
}
