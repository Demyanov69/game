using UnityEngine;

namespace EchoIslands
{
    public static partial class DungeonCampaignBuilder
    {
        static readonly Material[] panes = new Material[6];
        static Material fallingGlass, fallingStone;
        static Mesh shards, spikeBed;

        static string RoomTip(int level,int index) => (level,index) switch
        {
            (2,0) => "Удерживайте пробел. Меняйте мир в воздухе.",
            (2,1) or (3,5) => "Дождитесь парома. Прыгайте с дальнего края.",
            (2,2) or (3,2) => "Переезжайте на другой край зала вместе с платформой.",
            (2,5) or (3,3) => "Жёлтая кромка предупреждает о подъёме шипов.",
            (5,3) => "Движение платформ повторяется с каждым ударом часов.",
            _ => null
        };

        // One mesh and one trigger cover the entire deck. All coordinates
        // follow its local frame, including on the left wall of the temple.
        static void SpikeRack(GameObject stage)
        {
            const int columns = RetractingSpikes.Columns, rows = RetractingSpikes.Rows;
            if (spikeBed == null)
            {
                var parts = new CombineInstance[columns*rows];
                for (int z=0; z<rows; z++)
                    for (int x=0; x<columns; x++)
                    {
                        Vector3 point = new Vector3((x+.5f)/columns-.5f,0f,(z+.5f)/rows-.5f);
                        Vector3 size = new Vector3(.94f/columns,1f/1.18f,.94f/rows);
                        parts[z*columns+x] = new CombineInstance {
                            mesh = SpikeMesh(), transform = Matrix4x4.TRS(point,Quaternion.identity,size)
                        };
                    }
                spikeBed = new Mesh { name = "Поле шипов" };
                spikeBed.CombineMeshes(parts);
                spikeBed.UploadMeshData(true);
            }
            var rack = FittedMesh(stage.transform,spikeBed,silver,Vector3.up*.5f);
            var controller = stage.AddComponent<RetractingSpikes>();
            controller.rack = rack.transform;
            controller.offset = stage.transform.localPosition.z;
            // The trigger inherits the full deck dimensions. Its top tracks
            // the rising tips and its footprint is exactly the deck footprint.
            var danger = Empty(stage.transform,"Зона шипов",Vector3.up*.5f).gameObject;
            controller.contact = danger.AddComponent<BoxCollider>();
            Hazard(danger);
        }

        // The archive spans two elevations. A blind wall hides the entire
        // ascending route, even if the player changes worlds at the dead end.
        static GameObject LowerGallery(Transform room, Step hatch, float height)
        {
            float rear = hatch.z - hatch.depth*.5f;
            float face = hatch.z + hatch.depth*.5f;
            const float thick = .94f;
            const float lintel = -.94f;
            float bottom = -DropDepth;
            float z = face + thick*.5f;
            Box(room,"Глухая кладка",new Vector3(0,(height+lintel)*.5f,z),
                new Vector3(Width,height-lintel,thick),stone);
            float span = (Width-hatch.width)*.5f;
            float shaftHeight = height+DropDepth;
            for (int side=-1; side<=1; side+=2)
            {
                Box(room,"Простенок нижней галереи",
                    new Vector3(side*(hatch.width+span)*.5f,(ArchiveLava+lintel)*.5f,z),
                    new Vector3(span,lintel-ArchiveLava,thick),stone);
                Box(room,"Контрфорс архива",
                    new Vector3(side*(hatch.width*.5f+.34f),(height+bottom)*.5f,hatch.z),
                    new Vector3(.68f,shaftHeight,hatch.depth),stone);
                Decoration(room,"Капитель",new Vector3(side*(hatch.width*.5f+.34f),3.14f,hatch.z-.04f),
                    new Vector3(.88f,.28f,hatch.depth+.08f),floor);
                Exhibit(room,"Torch_Wall",new Vector3(side*(hatch.width*.5f+.34f),2.02f,rear-.235f),
                    new Vector3(.22f,1.08f,.48f),180f);
                Glow(room,"Факел архива",new Vector3(side*(hatch.width*.5f+.34f),2.39f,rear-.58f),
                    new Color(1f,.57f,.23f),1.25f,4.7f);
            }
            // The back of the chute seals the sightline below the lip.
            Box(room,"Задняя стенка шахты",new Vector3(0,(bottom-.45f)*.5f,rear-.095f),
                new Vector3(hatch.width,DropDepth-.45f,.19f),stone);
            Decoration(room,"Каменный пояс",new Vector3(0,3.14f,face-.066f),
                new Vector3(hatch.width,.28f,.132f),floor);
            Exhibit(room,"Banner",new Vector3(0,2.1f,face-.134f),new Vector3(1.02f,1.82f,.27f),180f);
            Frame(room,new Vector3(0,bottom,z),hatch.width,lintel-bottom,1.26f);
            Glow(room,"Свет под аркой",new Vector3(0,bottom+1.94f,face+.3f),
                new Color(1f,.60f,.27f),2.6f,3.2f);
            return Deck(room,"Нижняя галерея",new Vector3(0,bottom,(rear+LowerExit)*.5f),
                new Vector3(hatch.width+.38f,.46f,LowerExit-rear),WorldPresence.Both,platformTile,Quaternion.identity);
        }

        static Material PaneMaterial(WorldPresence phase,bool weak)
        {
            int index=(int)phase*2+(weak ? 1 : 0);
            if (panes[index] != null) return panes[index];
            var mat = new Material(Shader.Find("Echo/Prism")) { name = "Хрусталь" };
            mat.SetFloat("_Presence",(float)phase);
            mat.SetFloat("_Weak",weak ? 1f : 0f);
            panes[index] = mat;
            return mat;
        }

        static void TwinPanes(Transform room, GameObject stage, Vector3 surface, Quaternion frame, Step s)
        {
            stage.name = "Стекло";
            stage.GetComponent<Renderer>().sharedMaterial = PaneMaterial(s.phase,false);
            var weak = Deck(room,"Стекло",surface-frame*Vector3.right*(2f*s.offset),
                new Vector3(s.width,.205f,s.depth),s.phase,platformTile,frame);
            weak.GetComponent<Renderer>().sharedMaterial = PaneMaterial(s.phase,true);
            // The direction and colour of the following jump must match on
            // both panes, even when it belongs to the opposite world.
            var paint = new MaterialPropertyBlock();
            stage.GetComponent<Renderer>().GetPropertyBlock(paint);
            weak.GetComponent<Renderer>().SetPropertyBlock(paint);
            Breakable(weak,true);
        }

        static void Breakable(GameObject stage,bool glass)
        {
            if (!stage.TryGetComponent<DungeonPhase>(out _))
                stage.AddComponent<DungeonPhase>().Configure(WorldPresence.Both,stage.GetComponent<Collider>(),
                    new[] { stage.GetComponent<Renderer>() });
            var step = stage.AddComponent<FragileStep>();
            step.glass = glass;
            step.trapdoor = !glass;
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
