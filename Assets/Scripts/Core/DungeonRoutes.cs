using static EchoIslands.WorldPresence;
using static EchoIslands.GravitySide;

namespace EchoIslands
{
    public static partial class DungeonCampaignBuilder
    {
        enum Feature
        {
            Plain, Ice, Beam, Sweep, Slide, Lift, Spring, SpikeLeft, SpikeRight, Fragile, Hammer, Fork,
            Ferry, Glass, Pressure, RuneLock, Ward, Trapdoor, TeethLeft, TeethRight
        }

        // Coordinates in metres relative to the current running surface. Positive
        // offset is always on the player's right, including after a half turn.
        readonly struct Step
        {
            public readonly float z, offset, width, depth, rise;
            public readonly WorldPresence phase;
            public readonly Feature feature;
            public readonly GravitySide? turn;
            public readonly bool barrier;

            public Step(float z, float offset, WorldPresence phase, float width = 2.12f, float depth = 1.53f,
                float rise = 0f, Feature feature = Feature.Plain, GravitySide? turn = null, bool barrier = false)
            {
                this.z=z; this.offset=offset; this.phase=phase; this.width=width; this.depth=depth;
                this.rise=rise; this.feature=feature; this.turn=turn; this.barrier=barrier;
            }
        }

        static Step Gate(float z,GravitySide target,WorldPresence need = Both,bool arch = true)
            => new(z,0,need,2.85f,2.45f,turn:target,barrier:arch);
        static Step Beam(float z,float x,WorldPresence phase,float depth)
            => new(z,x,phase,.60f,depth,feature:Feature.Beam);
        static Step Rotor(float z,WorldPresence phase)
            => new(z,0,phase,3.8f,2.65f,feature:Feature.Sweep);
        static Step Rest(float z,float x=0f) => new(z,x,Both,2.78f,2.12f);

        // For glass the offset is the centre of the intact pane. The cracked
        // twin is generated at the opposite offset in the same local frame.
        static Step Glass(float z, int safeSide, WorldPresence phase = Both, float rise = 0f)
            => new(z,1.10f*safeSide,phase,1.96f,1.98f,rise,Feature.Glass);
        static Step Plate(float z,float x,float rise = 0f)
            => new(z,x,Both,2.84f,2.14f,rise,Feature.Pressure);
        static Step Lock(float z,float x)
            => new(z,x,Both,3.54f,2.94f,feature:Feature.RuneLock);
        static Step Ward(float z,float x)
            => new(z,x,Both,2.64f,1.98f,feature:Feature.Ward);
        static Step Ferry(float z,float x,WorldPresence phase)
            => new(z,x,phase,2.6f,2.10f,feature:Feature.Ferry);
        const float FerryTravel = 3.13f;
        const float DropDepth = .98f;

        static readonly Step[][] TrialRoutes =
        {
            // Ascend to a ridge, then reverse direction on the way down.
            new Step[] {
                new(9.7f,0,Both),new(13.1f,1.12f,Dark,rise:.32f),new(16.5f,2.18f,Light,rise:.67f),
                new(20,1.28f,Dark,rise:1f),Plate(23.4f,0,1.32f),
                new(26.9f,-1.47f,Light,rise:1f),new(30.8f,-2.36f,Dark,rise:.68f),
                new(34.85f,-1,Light,rise:.37f),new(38.9f,.62f,Dark),Rest(42.9f)
            },
            new Step[] {
                Rest(9.7f),new(13.5f,-.5f,Light,feature:Feature.Slide),new(17.2f,-1.65f,Dark),
                Ferry(22.75f,.05f,Both),
                new(28.3f,1.8f,Light),new(32.1f,1.45f,Both,feature:Feature.Slide),
                new(35.9f,0,Dark,feature:Feature.Lift),new(39.3f,-1,Light),new(42.9f,0,Dark)
            },
            new Step[] {
                Beam(10.3f,0,Light,2.8f),Beam(14.55f,-.9f,Dark,1.9f),Beam(18.9f,-1.65f,Light,2.92f),
                Lock(23.35f,-.76f),Beam(27.5f,.2f,Dark,1.92f),Beam(31.7f,1.18f,Light,2.94f),
                Beam(36.15f,1.18f,Dark,2.3f),Beam(40.82f,.14f,Light,3.65f)
            },
            new Step[] {
                Ward(9.6f,-.53f),Rotor(13.7f,Light),new(17.8f,-.94f,Dark),
                new(21.3f,-1.62f,Light),Rotor(25.3f,Dark),new(29.3f,-.9f,Light),
                new(32.9f,.34f,Dark),new(36.1f,-.44f,Both),Rotor(39.9f,Light),new(43.16f,-.65f,Dark)
            },
            new Step[] {
                Rest(9.5f),Glass(13.1f,-1,rise:.18f),Glass(16.62f,1,rise:.35f),Glass(20.3f,1,rise:.53f),
                new(24.1f,.15f,Light,2.55f,2f,.37f,Feature.Ice),new(27.9f,-.91f,Dark,2.4f,2f,.13f,Feature.Ice),
                Rest(31.42f,-.8f),Glass(35.22f,1),Glass(38.86f,-1),new(42.7f,-.42f,Dark)
            },
            new Step[] {
                new(9.76f,.45f,Both,3.18f,1.7f,feature:Feature.SpikeLeft),
                new(13.5f,1.71f,Dark),new(17.2f,.55f,Light,3.56f,2f,feature:Feature.TeethRight),
                new(20.8f,-1.55f,Dark),new(24.45f,-1.36f,Light,3.56f,2f,feature:Feature.TeethLeft),
                new(28.16f,-.82f,Dark,2.7f,2.1f,feature:Feature.Spring),new(34.95f,.48f,Light,3f,2.34f),
                new(39.14f,.7f,Dark,3.18f,1.7f,feature:Feature.SpikeRight),Rest(42.95f)
            },
            new Step[] {
                Rest(9.7f),new(13.26f,-1.34f,Light,feature:Feature.Fork),
                new(17,-2.02f,Dark,feature:Feature.Fork),new(20.8f,-1.47f,Light,feature:Feature.Fork),
                Rest(24.6f),new(28.3f,1.52f,Dark,feature:Feature.Fork),new(32.1f,2.22f,Light,feature:Feature.Fork),
                new(35.7f,1.27f,Dark,feature:Feature.Fork),new(39.26f,0,Light),Rest(43)
            },
            new Step[] {
                Ward(9.55f,0f),new(13.35f,1,Dark,feature:Feature.Fragile),new(17.1f,1.73f,Light,feature:Feature.Fragile),
                new(20.6f,.45f,Dark,feature:Feature.Hammer),new(24.34f,-.89f,Both,2.91f,2.2f,feature:Feature.Trapdoor),
                new(27.96f,-1.85f,Light,2.4f,1.87f,-.76f),new(31.66f,-1.54f,Dark,2.34f,1.88f,-.38f,Feature.Fragile),
                new(35.48f,0,Light,feature:Feature.Fragile),new(39.21f,1.35f,Dark,feature:Feature.Hammer),new(43,0,Light)
            }
        };

        static readonly Step[][] TempleRoutes =
        {
            // 1. A staircase that rises out from the left-hand wall.
            new Step[] {
                new(9.65f,0,Both),Gate(13.58f,LeftWall,Dark),new(17.4f,.67f,Dark,rise:.3f),
                new(20.87f,1.22f,Light,rise:.6f),new(24.33f,0,Dark,rise:.93f),
                Plate(28,-1.15f,.75f),new(31.8f,-1.30f,Light,rise:.43f),
                new(35.54f,-.35f,Dark),Gate(39.62f,Floor,Light,false),
                new(43.05f,1.25f,Light),new(46.43f,.65f,Dark),new(49.86f,-.32f,Light)
            },
            // 2. Direct half-turn, overhead glass, then a short right-wall sprint.
            new Step[] {
                new(9.82f,-.5f,Light),new(13.3f,.62f,Dark),Gate(17.3f,Ceiling,Both,false),
                Glass(21.4f,1),Glass(25.15f,-1),Glass(28.84f,-1,Light),
                new(32.10f,.25f,Dark),Gate(35f,RightWall,Dark),
                new(38.81f,1,Dark),new(42.25f,-.2f,Light),Gate(46.15f,Floor),Rest(50.04f)
            },
            // 3. Cross between opposite walls. The first moving stone is a safe rest.
            new Step[] {
                Gate(10.1f,RightWall,Light),new(14f,.4f,Both,2.38f,1.88f,feature:Feature.Slide),
                new(17.85f,.86f,Dark,2.53f,2.06f,feature:Feature.Spring),new(24.54f,-.23f,Light,2.84f,2.21f),
                Gate(28.83f,LeftWall,Both,false),new(32.77f,-.6f,Light,feature:Feature.Lift),
                new(36.3f,-1.21f,Dark),new(39.85f,-.6f,Light,3.18f,1.85f,feature:Feature.SpikeLeft),new(43.4f,.74f,Dark),
                Gate(47.1f,Floor,Light),new(50.32f,0,Light)
            },
            // 4. One full circuit around the perimeter of the vault.
            new Step[] {
                Gate(10,RightWall,Dark),new(13.96f,-.64f,Dark),Rotor(18f,Light),
                Gate(22.26f,Ceiling,Both,false),Lock(26.15f,0),new(29.86f,.17f,Light),
                Gate(33.58f,LeftWall,Dark),new(37.4f,-.22f,Dark),new(40.96f,.56f,Light,3.56f,2f,feature:Feature.TeethRight),
                Gate(44.88f,Floor,Both,false),Beam(49.24f,0,Dark,2.43f)
            },
            // 5. Crumbling overhead stairs, then a drop onto the other slope.
            new Step[] {
                new(9.6f,0,Dark),new(13.15f,-1.05f,Light,2.48f,2.16f,feature:Feature.Spring),
                new(19.98f,-.13f,Dark,2.7f,2.28f),Gate(24.3f,Ceiling,Dark),
                new(28.12f,.93f,Dark,feature:Feature.Fragile),new(31.73f,1.49f,Light,feature:Feature.Fragile),
                new(35.45f,.24f,Dark,feature:Feature.Fragile),Gate(39.45f,Floor,Both,false),
                new(43.21f,-1.26f,Light,feature:Feature.Ice),new(46.67f,-1.35f,Dark,3.18f,1.84f,feature:Feature.SpikeLeft),new(50.14f,-.58f,Light)
            },
            // 6. Ride the shuttle on the left wall, use the ward on the right, then change to the ceiling.
            new Step[] {
                Gate(10.05f,LeftWall,Light,false),Ferry(16.54f,.28f,Dark),
                Gate(23.1f,RightWall,Dark),Ward(27.06f,-.68f),Rotor(31.22f,Light),
                Gate(35.44f,Ceiling,Dark,false),new(39.38f,.76f,Dark,feature:Feature.Slide),
                new(43.09f,.35f,Light,3.18f,1.84f,feature:Feature.SpikeRight),Gate(47.02f,Floor,Dark),new(50.32f,0,Dark)
            }
        };

        // One clock controls the entire sprint. Short runs of one colour are
        // separated by permanent stones. Players can wait for any missed beat.
        static readonly Step[][] Sprint =
        {
            new Step[] {
                new(9.68f,0,Dark),new(13.1f,.91f,Dark,rise:.32f),new(16.62f,1.52f,Dark,rise:.63f),
                Plate(20.63f,0),new(24.42f,-1.54f,Light),new(28.3f,-1.98f,Light),Rest(32.17f,-.74f),
                new(35.7f,.91f,Dark),new(39.32f,1.44f,Dark),Rest(42.95f)
            },
            new Step[] {
                Beam(10.17f,-.42f,Dark,2.6f),Beam(14.34f,-1,Dark,2.1f),Rest(18.44f),
                Beam(22.89f,.85f,Light,2.7f),Beam(27.35f,1.52f,Light,2.48f),Rest(31.57f,.44f),
                Beam(35.61f,-.62f,Dark,2.08f),Beam(40.88f,-.33f,Dark,3.63f)
            },
            new Step[] {
                Gate(10.12f,Ceiling),Glass(13.9f,-1,Dark),Glass(17.66f,1,Dark),Rest(21.55f),
                new(25.32f,-.91f,Light),new(29.06f,-1.31f,Light),Gate(33f,LeftWall,Both,false),
                new(36.8f,-.5f,Dark),new(40.53f,.9f,Dark),Gate(44.6f,Floor),Rest(49f)
            },
            new Step[] {
                new(9.7f,0,Light),new(13.36f,.42f,Light,feature:Feature.Lift),Rest(17.08f,1.05f),
                new(20.89f,.48f,Dark),new(24.68f,-.24f,Dark,feature:Feature.Slide),Plate(28.36f,-.83f),
                new(32.13f,-.6f,Light),new(35.64f,.35f,Light,feature:Feature.Lift),new(39.25f,1.03f,Light),Rest(42.94f)
            },
            new Step[] {
                new(9.65f,-.62f,Dark),Rotor(13.62f,Dark),Ward(17.84f,-.86f),
                new(21.55f,-.65f,Light),Rotor(25.57f,Light),Rest(29.88f,-.66f),
                new(33.77f,-1,Dark),Rotor(37.96f,Dark),Rest(42.42f,-.38f)
            },
            new Step[] {
                new(9.6f,-.8f,Dark),new(13.34f,-.41f,Dark,3.2f,1.8f,feature:Feature.SpikeLeft),Rest(17,.99f),
                new(20.78f,1.47f,Light),new(24.44f,.56f,Light,3.2f,1.8f,feature:Feature.SpikeRight),Rest(28.13f,-1.02f),
                new(31.85f,-1.52f,Dark),new(35.58f,-.66f,Dark,feature:Feature.Fragile),new(39.2f,.59f,Dark),Rest(42.95f)
            },
            new Step[] {
                Gate(10.14f,RightWall),Beam(14.55f,.39f,Dark,2.45f),Beam(18.8f,-.53f,Dark,2.24f),
                Gate(23.05f,LeftWall,Both,false),new(27.03f,-.9f,Light,3.18f,1.83f,feature:Feature.SpikeLeft),new(30.86f,.38f,Light),
                Gate(34.77f,Ceiling),Glass(38.71f,1,Dark),Glass(42.38f,-1,Dark),
                Gate(46.28f,Floor,Both,false),Rest(50.19f)
            }
        };
    }
}
