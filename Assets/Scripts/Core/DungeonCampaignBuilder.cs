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
        static Material moonIce, sunIce, stoneTrim, grate, spindleTile, silver;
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
            mesh.triangles = new int[] { 0,1,2, 3,4,5, 6,7,8, 9,10,11 };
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

        static void ForgeSpike(Transform root, Vector3 basePos, float height = .85f)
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
        }

        static GameObject Exhibit(Transform root, string modelName, Vector3 center, Vector3 size, float yaw = 0f, float lean = 0f)
        {
            var prefab = LoadProp(modelName);
            if (prefab == null) return null;
            if (!propBounds.TryGetValue(modelName, out var model))
            {
                model = MeasureProp(prefab);
                propBounds.Add(modelName, model);
            }
            var go = UnityEngine.Object.Instantiate(prefab, root, false);
            go.name = "Asset_" + modelName;
            go.transform.localRotation = Quaternion.Euler(0f,yaw,0f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            // Each stock chandelier contains eight lights. Use the room's pooled
            // lighting instead, and retain the original luminous candle meshes.
            if (modelName == "Chandelier" || modelName == "Torch_Wall")
                foreach (var lamp in go.GetComponentsInChildren<Light>(true))
                    lamp.gameObject.SetActive(false);
            Vector3 target = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > .9f
                ? new Vector3(size.z,size.y,size.x) : size;
            Vector3 local = model.size;
            go.transform.localScale = new Vector3(target.x/Mathf.Max(.01f,local.x),
                target.y/Mathf.Max(.01f,local.y), target.z/Mathf.Max(.01f,local.z));
            go.transform.localRotation *= Quaternion.Euler(0f,0f,lean);
            go.transform.position += root.TransformPoint(center) - go.transform.TransformPoint(model.center);
            return go;
        }

        static void Alcove(Transform root, Vector3 center, float yaw, int index)
        {
            var bay = Empty(root,"Recessed dungeon arcade",center);
            bay.localRotation = Quaternion.Euler(0f,yaw,0f);
            var light = Empty(bay,"Intact stonework",Vector3.zero);
            var dark = Empty(bay,"Collapsed stonework",Vector3.zero);
            Exhibit(light,"Dungeon_Custom_Border_Arched",new Vector3(0f,2.1f,0f),new Vector3(5f,4.2f,.46f));
            Exhibit(light,index%2==0?"Jail_Wall":"Dungeon_Wall_Window",new Vector3(0f,1.85f,.24f),new Vector3(3.9f,3.65f,.25f));
            Exhibit(light,index%2==0?"Shield":"Banner",new Vector3(-2f,2.6f,-.30f),new Vector3(.75f,1.35f,.16f));
            Exhibit(dark,"Jail_Wall_broken",new Vector3(.25f,1.45f,0f),new Vector3(4.5f,2.8f,.5f),0f,-8f);
            Exhibit(dark,"Pillar",new Vector3(-1.9f,.8f,-.18f),new Vector3(.65f,1.65f,.65f),0f,13f);
            Exhibit(dark,"Plant_Root",new Vector3(1.3f,2.4f,-.24f),new Vector3(1.9f,2.5f,.37f),0f,-27f);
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
            new(Course.Banks,"Расколотая галерея", 90),
            new(Course.Lifts,"Колёсный зал"),
            new(Course.Beams,"Мосты дозорных", -90),
            new(Course.Blades,"Зал маятников", -90),
            new(Course.Frost,"Зимний склеп"),
            new(Course.Forge,"Плавильня", 90),
            new(Course.Branch,"Зеркальная колоннада", 90),
            new(Course.Collapse,"Обвальный архив"),
            new(Course.Lifts,"Цепная шахта", -90),
            new(Course.Blades,"Оружейная стражи", -90),
            new(Course.Banks,"Последний пролёт", 90)
        };

        static readonly Room[] Temple = {
            new(Course.Gravity,"Врата левой стены",90),
            new(Course.Gravity,"Потолок хранителей"),
            new(Course.Gravity,"Обратная галерея",-90),
            new(Course.Gravity,"Храм перевёрнутых арок",-90),
            new(Course.Gravity,"Висячие фонари"),
            new(Course.Gravity,"Подвесная оружейная",90),
            new(Course.Gravity,"Склеп северной опоры",90),
            new(Course.Gravity,"Ледяной потолок"),
        };

        static readonly Room[] Countdown = {
            new(Course.Banks,"Вестибюль хронометра",90),
            new(Course.Beams,"Порог обратного хода"),
            new(Course.Gravity,"Часовая стрелка",-90),
            new(Course.Lifts,"Спуск противовесов",-90),
            new(Course.Blades,"Ходовой механизм"),
            new(Course.Forge,"Раскалённые минуты",90),
            new(Course.Gravity,"Стена обратного хода",90),
            new(Course.Frost,"Замёрзшие секунды"),
            new(Course.Beams,"Развилка циферблата",-90),
            new(Course.Gravity,"Последний оборот",-90)
        };

        public static GameObject Build(int number, Transform player, out Transform spawn)
        {
            Materials();
            var root = new GameObject("Level_" + number + "_Dungeon");
            root.SetActive(false);
            root.transform.position = Origins[number];
            var visibility = root.AddComponent<DungeonVisibility>();
            visibility.Configure(player, number == 4 ? 25f : 31f);
            if (number == 4) BuildMaze(root.transform, visibility, out spawn);
            else BuildCourse(root.transform, visibility, number, out spawn);
            visibility.Refresh(spawn.position);
            root.AddComponent<WorldSurfaceSkins>();
            return root;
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
                bool gravityRoom = plan.course == Course.Gravity;
                float length = gravityRoom ? 59f : 53f;
                float height = gravityRoom ? 10.9f : 7.4f + index % 3 * .7f;
                var room = Empty(root, plan.title, entry);
                room.localRotation = Quaternion.Euler(0f, heading, 0f);
                Shell(room, length, height, gravityRoom, index);
                FurnishLanding(room, plan.course, length, index);
                Walkable(room, "Входная площадка", 0f, timed && index == 0 ? 9f : 7.1f);
                Walkable(room, "Площадка у выхода", gravityRoom ? 52f : 45.3f, length);
                if (index == 0) Wall(room,Vector3.back,0f,height,false);
                if (timed && index == 0) PlaceClock(room);
                SavePad(room, new Vector3(0f, 0f, 2.1f), index + 1);

                if (gravityRoom) BuildGravity(room, index, timed);
                else BuildParkour(room, plan.course, index, timed);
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
            Exhibit(finale, "Banner", new Vector3(4.8f,3.5f,16f), new Vector3(.3f,2.7f,1.4f), 90f);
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
                Wall(hall, face, 6f, 4.5f, Vector3.Dot(face,incoming) > .99f || Vector3.Dot(face,outgoing) > .99f, .65f);
            var niche = Empty(hall,"Караульная ниша",Vector3.zero);
            niche.localRotation = Quaternion.LookRotation(outgoing);
            float sign = Vector3.Dot(niche.right,incoming) > 0f ? -1f : 1f;
            Exhibit(niche,"Pillar",new Vector3(sign*5.13f,2.22f,0f),new Vector3(.94f,4.44f,.94f));
            Exhibit(niche,"Banner",new Vector3(sign*5.42f,2.6f,-2.14f),new Vector3(.27f,2.67f,1.48f),sign*90f);
            Exhibit(niche,index%2==0?"Chest":"Barrel_Closed",new Vector3(sign*4.73f,.45f,1.58f),new Vector3(1.13f,.90f,1.03f),sign*90f);
            Exhibit(niche,"Torch_Wall",new Vector3(sign*4.49f,2.34f,0f),new Vector3(.42f,1.03f,.20f),-sign*90f);
            Glow(niche,"Свет на повороте",new Vector3(sign*3.84f,2.72f,0f),new Color(1f,.65f,.29f),2.6f,9f);
            return hall;
        }

        static void Wall(Transform root, Vector3 direction, float distance, float height, bool opening, float thickness = .64f)
        {
            var panel = Empty(root,"Каменная перегородка",direction * distance);
            panel.localRotation = Quaternion.LookRotation(direction);
            if (!opening)
            {
                Box(panel,"Кладка",Vector3.up * height*.5f,new Vector3(Width+.16f,height,thickness),stone);
                return;
            }

            float shoulder = (Width - DoorWidth) * .5f;
            for (int sign = -1; sign <= 1; sign += 2)
                Box(panel,"Простенок",new Vector3(sign*(DoorWidth*.5f+shoulder*.5f),height*.5f,0f),
                    new Vector3(shoulder+.08f,height,thickness),stone);
            Box(panel,"Перемычка",new Vector3(0f,(height+DoorHeight)*.5f,0f),
                new Vector3(DoorWidth+.12f,height-DoorHeight,thickness),stone);
            Exhibit(panel,"Dungeon_Custom_Border_Arched",new Vector3(0f,1.60f,-.48f),
                new Vector3(DoorWidth+.9f,3.8f,.64f));
        }

        static void Walkable(Transform room, string title, float from, float to)
        {
            Box(room,title,new Vector3(0f,-.36f,(from+to)*.5f),new Vector3(Width,.72f,to-from+.03f),floor);
        }

        static void Shell(Transform root, float length, float height, bool gravityRoom, int seed)
        {
            int bays = length > 30f ? 6 : 3;
            float pitch = length/bays;
            LavaBed(root,new Vector3(0f,-2.58f,length*.5f),Width,length);
            FittedMesh(root,Gallery(length,height,gravityRoom,bays),stoneTrim,Vector3.zero);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var wall = root.gameObject.AddComponent<BoxCollider>();
                wall.center = new Vector3(sign*Width*.5f,(height-3f)*.5f,length*.5f);
                wall.size = new Vector3(.58f,height+3f,length);
                for (int bay = 0; bay < bays; bay++)
                {
                    float z = (bay+.5f)*pitch;
                    bool aisle = gravityRoom && bay>0 && bay<bays-1;
                    // Keep the entire footprint of the side and ceiling routes clear.
                    float y = aisle ? 1.49f : 2.11f;
                    Exhibit(root,"Torch_Wall",new Vector3(sign*5.43f,y,z),
                        new Vector3(.49f,1.09f,.20f),-sign*90f);
                    if (sign == (bay%2 == 0 ? 1 : -1) && bay%3!=1)
                        Glow(root,"Факел",new Vector3(sign*4.78f,y+.43f,z),new Color(1f,.65f,.30f),2.18f,9f);
                    if ((bay+seed+(sign>0 ? 1 : 0))%3 == 0)
                    {
                        float baseY = aisle ? 6.32f : .22f;
                        Alcove(root,new Vector3(sign*5.32f,baseY,z+1.07f),sign*90f,seed+bay);
                        if (!aisle)
                            Exhibit(root,"Balcony_Railing",new Vector3(sign*4.99f,.65f,z+1.06f),
                                new Vector3(.21f,.85f,4.1f),sign*90f);
                    }
                    else
                    {
                        float flagY = aisle ? 7.79f : 3.64f;
                        Exhibit(root,"Banner",new Vector3(sign*5.53f,flagY,z-1.59f),
                            new Vector3(.24f,2.66f,1.32f),sign*90f);
                    }
                }
            }

            Box(root,"Каменный свод",new Vector3(0f,height+.25f,length*.5f),
                new Vector3(Width+.2f,.64f,length+.15f),stone);
            Wall(root,Vector3.back,0f,height,true);
            if (length > 30f) Wall(root,Vector3.forward,length,height,true);
            float lampZ = gravityRoom ? pitch*.5f : length>30f ? pitch*2.5f : pitch*1.5f;
            Exhibit(root,"Chandelier",new Vector3(0f,height-1.16f,lampZ),new Vector3(2.04f,2.30f,2.04f));
            Glow(root,"Свет люстры",new Vector3(0f,height-2.21f,lampZ),new Color(1f,.73f,.39f),2.6f,12f);
        }

        static void FurnishLanding(Transform room, Course course, float length, int index)
        {
            // Collections stay on solid landings, beyond either side of the door.
            float side = index%2==0 ? -1f : 1f;
            var bay = Empty(room,"Утварь у входа",new Vector3(side*4.35f,0f,3.54f));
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
                    Exhibit(bay,"Amphora",new Vector3(.33f,.34f,.25f),new Vector3(.48f,.68f,.48f));
                    break;
            }
            Exhibit(room,"Skull",new Vector3(-side*3.46f,.18f,length-3.23f),new Vector3(.43f,.36f,.51f),-33f);
            Exhibit(room,"Bone",new Vector3(-side*3.16f,.065f,length-3.63f),new Vector3(.54f,.13f,.14f),24f);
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
            Decoration(zone,"Бронзовая метка",new Vector3(0f,.014f,0f),new Vector3(2.7f,.027f,.95f),gold);
            Decoration(zone,"Светящаяся руна",new Vector3(0f,.038f,0f),new Vector3(1.8f,.025f,.12f),cyan);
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

        static void KillVolume(Transform root, string name, Vector3 position, Vector3 size)
        {
            var zone = Empty(root,name,position).gameObject;
            var trigger = zone.AddComponent<BoxCollider>();
            trigger.size = size;
            Hazard(zone);
        }

        static void PlaceClock(Transform room)
        {
            Exhibit(room,"CrystalBall_Stand",new Vector3(0f,.47f,5.3f),new Vector3(1.16f,.94f,1.16f));
            var clock = Empty(room,"Парящие часы",new Vector3(0f,1.42f,5.3f));
            var col = clock.gameObject.AddComponent<SphereCollider>();
            col.radius = .48f;
            col.isTrigger = true;
            var face = Empty(clock,"Циферблат",Vector3.zero);
            face.localScale = Vector3.one * 1.6f;
            ToolController.BuildWatchFace(face);
            Glow(clock,"Свечение часов",Vector3.zero,new Color(1f,.68f,.32f),1.7f,4.5f);
            var pickup = clock.gameObject.AddComponent<ToolPickup>();
            pickup.kind = ToolKind.Clock;
            pickup.hint = "E — взять часы";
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
            Exhibit(gate,"Dungeon_Custom_Border_Arched",new Vector3(0f,1.99f,.20f),new Vector3(4.86f,4.12f,.94f));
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
