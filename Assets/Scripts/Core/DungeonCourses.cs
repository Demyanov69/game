using UnityEngine;

namespace EchoIslands
{
    public static partial class DungeonCampaignBuilder
    {
        static Material DeckMaterial(WorldPresence phase, Material neutral)
        {
            if (phase == WorldPresence.Dark) return neutral == ice ? moonIce : darkTile;
            if (phase == WorldPresence.Light) return neutral == ice ? sunIce : lightTile;
            return neutral;
        }

        static GameObject Deck(Transform room, string name, Vector3 surface, Vector3 size,
            WorldPresence world, Material neutral, Quaternion rotation)
        {
            var tile = Box(room,name,surface - rotation * Vector3.up * (size.y*.5f),size,
                DeckMaterial(world, neutral),world);
            tile.transform.localRotation = rotation;
            return tile;
        }

        // A small inlay on the leading edge gives a bearing to the next
        // landing, even when that landing is absent. No extra ghost surface.
        static float Lane(Step s)
        {
            return s.offset + (s.feature switch {
                Feature.Sweep => -.87f,
                Feature.TeethLeft => 1.03f,
                Feature.TeethRight => -1.03f,
                Feature.SpikeLeft => .58f,
                Feature.SpikeRight => -.58f,
                _ => 0f
            });
        }

        static readonly int HintMark = Shader.PropertyToID("_NextStep");

        static void Inlay(GameObject tile, Step[] steps, int index, MaterialPropertyBlock paint, bool mirror = false)
        {
            var here = steps[index];
            if (index+1 == steps.Length) return;
            var next = steps[index+1];
            if (next.turn.HasValue || next.phase == WorldPresence.Both) return;
            // Each arm of the fork leads to a different world. Both are valid.
            if (next.feature == Feature.Fork && here.feature != Feature.Fork) return;
            var world = next.phase;
            // The ring, rather than a directional arrow, identifies good glass.
            float aim = next.feature == Feature.Glass ? 0f : Lane(next);
            if (mirror && next.feature == Feature.Fork)
            {
                aim = -aim;
                world = world == WorldPresence.Light ? WorldPresence.Dark : WorldPresence.Light;
            }
            float from = mirror ? -Lane(here) : Lane(here);
            float slope = (aim-from)/(next.z-here.z);
            float lane = from - (mirror ? -here.offset : here.offset);
            paint.SetVector(HintMark,new Vector4(slope,lane,(float)world,here.feature == Feature.Spring ? 1f : 0f));
            tile.GetComponent<Renderer>().SetPropertyBlock(paint);
        }

        static void BuildRoute(Transform room, Step[] steps, bool timed, float height)
        {
            var paint = new MaterialPropertyBlock();
            var first = steps[0];
            if (!first.turn.HasValue && first.phase != WorldPresence.Both)
            {
                var arrow = FittedMesh(room,SealArrows(),first.phase == WorldPresence.Dark ? cyan : gold,
                    new Vector3(0,.009f,5.75f));
                arrow.transform.localRotation = Quaternion.LookRotation(new Vector3(Lane(first),0,first.z-5.75f));
            }
            GravitySide side = GravitySide.Floor;
            Transform segment = room;
            int revealUntil = -1;
            for (int i=0; i<steps.Length; i++)
            {
                Step s = steps[i];
                Quaternion frame = Quaternion.LookRotation(Vector3.forward,FaceUp(side));
                float rise = s.rise + (s.feature==Feature.Lift && side!=GravitySide.Floor ? .30f : 0f);
                Vector3 surface = FacePoint(side,s.z) + frame * new Vector3(s.offset,rise,0);
                // Both the launch pad and its receiver survive a world change.
                if (s.turn.HasValue)
                {
                    var next = s.turn.Value;
                    var size = new Vector3(s.width,.45f,s.depth);
                    Deck(room,"Печать",surface,size,WorldPresence.Both,platformTile,frame);
                    var receiver = Deck(room,"Приёмная плита",FacePoint(next,s.z),size,WorldPresence.Both,platformTile,
                        Quaternion.LookRotation(Vector3.forward,FaceUp(next)));
                    Inlay(receiver,steps,i,paint);
                    GravitySeal(room,side,next,s.z,!timed && s.phase != WorldPresence.Both,
                        s.phase==WorldPresence.Light ? WorldKind.Light : WorldKind.Dark,s.barrier);
                    side = next;
                    continue;
                }

                if (i > revealUntil) segment = room;
                bool beam = s.feature == Feature.Beam;
                float thickness = s.feature == Feature.Glass ? .205f : .43f;
                var stage = Deck(segment,beam?"Балка":"Опора",surface,new Vector3(s.width,thickness,s.depth),s.phase,
                    beam ? wood : s.feature==Feature.Ice ? ice : platformTile,frame);
                if (s.feature != Feature.Trapdoor) Inlay(stage,steps,i,paint);
                switch (s.feature)
                {
                    case Feature.Pressure:
                    case Feature.RuneLock:
                    case Feature.Trapdoor:
                        // Link only the following jump chain, never a gravity transfer.
                        revealUntil = i;
                        while (revealUntil < i+2 && revealUntil+1 < steps.Length && !steps[revealUntil+1].turn.HasValue)
                            revealUntil++;
                        segment = Empty(room,"Скрытый путь",Vector3.zero);
                        segment.gameObject.SetActive(false);
                        var reveal = stage.AddComponent<PathReveal>();
                        reveal.path = segment;
                        if (s.feature == Feature.Trapdoor)
                        {
                            var below = Deck(room,"Нижняя опора",surface-frame*Vector3.up*DropDepth,
                                new Vector3(s.width+.20f,.42f,s.depth+.18f),WorldPresence.Both,platformTile,frame);
                            Inlay(below,steps,i,paint);
                            MarkDeck(stage,3f);
                            Breakable(stage,false,reveal);
                        }
                        else BuildSwitch(room,stage,surface,frame,reveal,s.feature == Feature.RuneLock,side,steps[i+1].phase);
                        break;
                    case Feature.Glass:
                        TwinPanes(room,stage,surface,frame,s);
                        break;
                    case Feature.Ward:
                        stage.AddComponent<WardPad>();
                        MarkDeck(stage,1f);
                        break;
                    case Feature.TeethLeft:
                    case Feature.TeethRight:
                        SpikeRack(room,stage,surface,frame,s.feature == Feature.TeethLeft ? -1 : 1);
                        break;
                    case Feature.Spring:
                        stage.AddComponent<SpringPad>();
                        break;
                    case Feature.Ice:
                        AddIce(stage);
                        break;
                    case Feature.Slide:
                    case Feature.Lift:
                    case Feature.Ferry:
                        var mover = stage.AddComponent<MovingDungeonPlatform>();
                        mover.travel = frame * (s.feature switch {
                            Feature.Slide => Vector3.right*(timed ? .68f : 1.04f),
                            Feature.Ferry => Vector3.forward*FerryTravel,
                            _ => Vector3.up*.29f
                        });
                        mover.period = s.feature == Feature.Ferry ? 5.8f : 3.65f + i%3*.45f;
                        if (s.feature == Feature.Ferry) MarkDeck(stage,2f);
                        break;
                    case Feature.Sweep:
                        stage.GetComponent<MeshRenderer>().sharedMaterial = s.phase==WorldPresence.Dark ? moonSpindle : spindleTile;
                        Blade(stage,room,surface+frame*new Vector3(.84f,.53f,0f),frame,1.60f,54f);
                        break;
                    case Feature.Hammer:
                        FallingBlock(room,new Vector3(s.offset+.5f,height-.54f,s.z));
                        break;
                    case Feature.Fragile:
                        stage.AddComponent<FragileStep>();
                        break;
                    case Feature.SpikeLeft:
                    case Feature.SpikeRight:
                        float x = s.feature == Feature.SpikeLeft ? -.86f : .86f;
                        var spike = ForgeSpike(room,surface+frame*new Vector3(x,0,0),.78f);
                        spike.transform.localRotation = frame;
                        if (stage.TryGetComponent<DungeonPhase>(out var shift)) shift.AttachHazard(spike);
                        break;
                    case Feature.Fork:
                        var other = s.phase==WorldPresence.Dark ? WorldPresence.Light : WorldPresence.Dark;
                        var reflection = Deck(room,"Зеркальный путь",new Vector3(-s.offset,s.rise,s.z),
                            new Vector3(s.width,.43f,s.depth),other,wood,frame);
                        Inlay(reflection,steps,i,paint,true);
                        break;
                }
            }
        }

        static void AddIce(GameObject deck)
        {
            var mark = Empty(deck.transform,"Скользкая поверхность",Vector3.zero).gameObject;
            mark.layer = 2;
            var trigger = mark.AddComponent<BoxCollider>();
            trigger.center = new Vector3(0f,.80f,0f);
            trigger.size = new Vector3(1f,1.20f,1f);
            trigger.isTrigger = true;
            TriggerBody(mark);
            mark.AddComponent<IcePatch>().surface = deck.GetComponent<Collider>();
        }

        static void Blade(GameObject stage, Transform room, Vector3 center, Quaternion rotation, float span, float speed)
        {
            var hub = Empty(room,"Ось лезвия",center);
            hub.localRotation = rotation;
            var beam = Box(hub,"Вращающееся лезвие",Vector3.zero,new Vector3(span,.19f,.32f),metal);
            Hazard(beam).blockable = true;
            hub.gameObject.AddComponent<SpinningDungeonHazard>().degreesPerSecond = speed;
            Decoration(hub,"Ось на опоре",new Vector3(0,-.235f,0),new Vector3(.21f,.57f,.21f),metal);
            Decoration(hub,"Колпачок",new Vector3(0,.15f,0),new Vector3(.34f,.13f,.34f),gold);
            if (stage.TryGetComponent<DungeonPhase>(out var shift)) shift.AttachHazard(hub.gameObject);
        }

        static void FallingBlock(Transform room, Vector3 position)
        {
            Decoration(room,"Гнездо плиты",position+Vector3.up*.462f,new Vector3(2.16f,.044f,1.84f),metal);
            var block = Box(room,"Осыпавшаяся плита свода",position,new Vector3(1.8f,.88f,1.56f),stone);
            Hazard(block).blockable = true;
            block.AddComponent<FallingDungeonBlock>().triggerDistance = 2.15f;
        }

        static Vector3 FaceUp(GravitySide side)
        {
            return side switch
            {
                GravitySide.LeftWall => Vector3.right,
                GravitySide.RightWall => Vector3.left,
                GravitySide.Ceiling => Vector3.down,
                _ => Vector3.up
            };
        }

        static Vector3 FacePoint(GravitySide side, float z)
        {
            return side switch
            {
                GravitySide.LeftWall => new Vector3(-4.96f,4.24f,z),
                GravitySide.RightWall => new Vector3(4.96f,4.24f,z),
                GravitySide.Ceiling => new Vector3(0f,9.0f,z),
                _ => new Vector3(0f,0f,z)
            };
        }

        static void GravitySeal(Transform room, GravitySide side, GravitySide next, float z,
            bool needsWorld, WorldKind world, bool barrier)
        {
            var stamp = Empty(room,barrier?"Гравитационный барьер":"Гравитационная плита",FacePoint(side,z));
            stamp.localRotation = Quaternion.LookRotation(Vector3.forward,FaceUp(side));
            var pad = stamp.gameObject.AddComponent<GravityPad>();
            pad.source = side;
            pad.destination = next;
            pad.needsWorld = needsWorld;
            pad.requiredWorld = world;
            pad.barrier = barrier;
            pad.landingPosition = room.TransformPoint(FacePoint(next,z) + FaceUp(next)*.08f);
            pad.landingUp = room.TransformDirection(FaceUp(next));
            pad.routeForward = room.forward;
            var rune = !needsWorld ? silver : world == WorldKind.Dark ? cyan : gold;
            FittedMesh(stamp,SealArrows(),rune,new Vector3(0f,.012f,0f));
            if (barrier)
            {
                Frame(stamp,new Vector3(0,0,.1f),2.18f,2.94f,.48f);
                for (int sideSign=-1; sideSign<=1; sideSign+=2)
                    Decoration(stamp,"Линия барьера",new Vector3(sideSign*1.22f,1.14f,-.113f),
                        new Vector3(.083f,2.16f,.08f),rune);
            }
            Glow(stamp,"Свет печати",new Vector3(0f,1.26f,.15f),
                !needsWorld ? new Color(.73f,.82f,1f) : world==WorldKind.Dark ?
                    new Color(.26f,.95f,.86f) : new Color(1f,.58f,.18f),1.55f,5.0f);
        }
    }
}
