using UnityEngine;

namespace EchoIslands
{
    public static partial class DungeonCampaignBuilder
    {
        static readonly int Mark = Shader.PropertyToID("_Device");
        static readonly Material[] panes = new Material[6];
        static Material jade, scarlet, fallingGlass, fallingStone;
        static Mesh shards;

        static string RoomTip(int level,int index) => (level,index) switch
        {
            (2,0) => "Меняйте мир в прыжке. Встаньте на медную плиту.",
            (2,1) or (3,5) => "Прыгните на паром и доедьте до дальнего края.",
            (2,2) => "На островке нажмите три руны по порядку.",
            (2,3) or (5,4) => "Зелёный щит гасит один удар. Лава смертельна.",
            (2,4) or (3,1) or (5,2) or (5,6) => "Прыгайте на стекло с целым кольцом.",
            (2,5) => "Красная полоса предупреждает о выдвижении шипов.",
            (2,7) => "В середине зала спуститесь через люк.",
            (3,0) or (5,3) => "Встаньте на медную плиту, чтобы поднять ступени.",
            (3,3) => "Для рун на потолке важны порядок и мир.",
            _ => null
        };

        static void MarkDeck(GameObject stage,float device)
        {
            var skin = stage.GetComponent<Renderer>();
            var paint = new MaterialPropertyBlock();
            skin.GetPropertyBlock(paint);
            paint.SetFloat(Mark,device);
            skin.SetPropertyBlock(paint);
        }

        static Material Jade => jade != null ? jade :
            jade = Mat("Малахитовая эмаль",new Color(.14f,.76f,.29f),1.2f);

        static void BuildSwitch(Transform room, GameObject stage, Vector3 surface, Quaternion frame,
            PathReveal reveal, bool puzzle, GravitySide side, WorldPresence nextWorld)
        {
            // Use an unscaled mount so the key travel, reach and engraving stay
            // identical even when the island itself is wide or upside down.
            var mount = Empty(room,puzzle ? "Рунный пульт" : "Нажимная печать",surface);
            mount.localRotation = frame;
            var control = stage.AddComponent<RouteSwitch>();
            control.reveal = reveal;
            control.nextWorld = nextWorld;
            if (!puzzle)
            {
                var piston = Empty(mount,"Медная плита",new Vector3(0f,.065f,0f));
                control.mechanism = piston;
                Decoration(piston,"Основание",new Vector3(0f,-.044f,0f),new Vector3(1.63f,.088f,1.22f),metal);
                Decoration(piston,"Полированная медь",new Vector3(0f,.011f,0f),new Vector3(1.52f,.022f,1.11f),gold);
                for (int sign=-1; sign<=1; sign+=2)
                {
                    var arm = Decoration(piston,"Стрела",new Vector3(sign*.232f,.031f,0f),new Vector3(.66f,.018f,.14f),metal);
                    arm.transform.localRotation = Quaternion.Euler(0f,sign*38f,0f);
                }
                return;
            }

            var altar = Empty(mount,"Пульт с тремя рунами",new Vector3(0f,0f,1.13f));
            control.mechanism = altar;
            control.buttons = new Renderer[3];
            control.ready = metal;
            control.lit = Jade;
            control.twoWorlds = side != GravitySide.Floor;
            Box(altar,"Базальтовая тумба",new Vector3(0,.57f,0),new Vector3(2.35f,1.14f,.40f),stone);
            Decoration(altar,"Венец",new Vector3(0,1.176f,0),new Vector3(2.54f,.072f,.53f),gold);
            Decoration(altar,"Цоколь",new Vector3(0,.08f,0),new Vector3(2.55f,.16f,.56f),metal);
            for (int i=0; i<3; i++)
            {
                float x=(i-1)*.745f;
                Decoration(altar,"Оправа",new Vector3(x,.79f,-.221f),new Vector3(.67f,.65f,.042f),silver);
                var key = Box(altar,"Кнопка "+(i+1),new Vector3(x,.79f,-.318f),new Vector3(.58f,.56f,.15f),metal);
                var input = key.AddComponent<RuneButton>();
                input.panel = control;
                input.number = i;
                control.buttons[i] = key.GetComponent<Renderer>();
                // Numerals are geometry, independent of fonts and language packs.
                for (int j=0; j<=i; j++)
                    Decoration(key.transform,"Насечка",new Vector3((j-i*.5f)*.219f,0f,-.537f),
                        new Vector3(.085f,.55f,.075f),gold);
            }
        }

        static void SpikeRack(Transform room, GameObject stage, Vector3 surface, Quaternion frame, int side)
        {
            var socket = Empty(room,"Выдвижная ловушка",surface+frame*new Vector3(side*.53f,0,0));
            socket.localRotation = frame;
            var controller = socket.gameObject.AddComponent<RetractingSpikes>();
            controller.offset = surface.z;
            controller.safe = Jade;
            if (scarlet == null) scarlet = Mat("Жар горна",new Color(1f,.095f,.023f),1.6f);
            controller.hot = scarlet;
            controller.warning = Decoration(socket,"Сигнальная полоса",new Vector3(0,.014f,-.49f),
                new Vector3(2.02f,.028f,.105f),Jade).GetComponent<Renderer>();
            Decoration(socket,"Прорезь",new Vector3(0,.022f,0),new Vector3(2.04f,.044f,.7f),metal);
            var rack = Empty(socket,"Зубцы",new Vector3(0,.044f,0));
            controller.rack = rack;
            for (int i=-1; i<=1; i++)
            {
                var spike = Empty(rack,"Зубец",new Vector3(.666f*i,0,0));
                spike.localScale = new Vector3(.72f,.87f,.72f);
                spike.gameObject.AddComponent<MeshFilter>().sharedMesh = SpikeMesh();
                var renderer = spike.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = silver;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var trigger = rack.gameObject.AddComponent<BoxCollider>();
            trigger.center = Vector3.up*.38f;
            trigger.size = new Vector3(1.84f,.76f,.51f);
            controller.contact = trigger;
            Hazard(rack.gameObject).blockable = true;
            if (stage.TryGetComponent<DungeonPhase>(out var phase)) phase.AttachHazard(socket.gameObject);
        }

        static Material PaneMaterial(WorldPresence phase,bool cracked)
        {
            int index=(int)phase*2+(cracked ? 1 : 0);
            if (panes[index] != null) return panes[index];
            var mat = new Material(Shader.Find("Echo/Prism")) { name = cracked ? "Треснувшее стекло" : "Закалённое стекло" };
            mat.SetFloat("_Presence",(float)phase);
            mat.SetFloat("_Cracked",cracked ? 1f : 0f);
            panes[index] = mat;
            return mat;
        }

        static void TwinPanes(Transform room, GameObject stage, Vector3 surface, Quaternion frame, Step s)
        {
            stage.name = "Стекло с целым кольцом";
            stage.GetComponent<Renderer>().sharedMaterial = PaneMaterial(s.phase,false);
            var weak = Deck(room,"Стекло с разорванным кольцом",surface-frame*Vector3.right*(2f*s.offset),
                new Vector3(s.width,.205f,s.depth),s.phase,platformTile,frame);
            weak.GetComponent<Renderer>().sharedMaterial = PaneMaterial(s.phase,true);
            Breakable(weak,true,null);
        }

        static void Breakable(GameObject stage,bool glass,PathReveal trapdoor)
        {
            if (!stage.TryGetComponent<DungeonPhase>(out _))
                stage.AddComponent<DungeonPhase>().Configure(WorldPresence.Both,stage.GetComponent<Collider>(),
                    new[] { stage.GetComponent<Renderer>() });
            var step = stage.AddComponent<FragileStep>();
            step.glass = glass;
            step.trapdoor = trapdoor;
            if (shards == null) shards = ShardMesh();
            if (fallingGlass == null)
            {
                fallingGlass = new Material(Shader.Find("Echo/Prism")) { name = "Хрустальная крошка" };
                fallingStone = new Material(fallingGlass) { name = "Каменная крошка" };
                fallingStone.SetFloat("_Stone",1f);
            }
            step.fragments = shards;
            step.shardMaterial = glass ? fallingGlass : fallingStone;
        }

        // Each triangle has independent vertices. The shader tumbles all pieces
        // in one draw call, without adding rigid bodies, colliders or debris.
        static Mesh ShardMesh()
        {
            const int count = 4;
            int n=count*count*6;
            var vertices = new Vector3[n];
            var centers = new Vector2[n];
            var indices = new int[n];
            int cursor = 0;
            void Piece(Vector3 a,Vector3 b,Vector3 c)
            {
                Vector3 center = (a+b+c)/3f;
                for (int i=0; i<3; i++)
                {
                    indices[cursor] = cursor;
                    centers[cursor] = new Vector2(center.x,center.z);
                    vertices[cursor++] = i==0 ? a : i==1 ? b : c;
                }
            }
            for (int i=0; i<count; i++)
                for (int j=0; j<count; j++)
                {
                    Vector3 a=new Vector3(i/(float)count-.5f,.5f,j/(float)count-.5f);
                    Vector3 x=Vector3.right/count, z=Vector3.forward/count;
                    if ((i+j)%2==0) { Piece(a,a+z,a+x); Piece(a+x,a+z,a+x+z); }
                    else { Piece(a,a+z,a+x+z); Piece(a,a+x+z,a+x); }
                }
            var mesh = new Mesh { name="Осколки",vertices=vertices,uv=centers,triangles=indices };
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.down*4f,new Vector3(3f,12f,3f));
            return mesh;
        }
    }
}
