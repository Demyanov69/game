using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoIslands
{
    public static partial class DungeonCampaignBuilder
    {
        const int MazeSize = 11;
        const float Cell = 8.4f;
        const float MazeHeight = 5.35f;
        static readonly Vector2Int[] MazeDirections =
        {
            new(0,1), new(1,0), new(0,-1), new(-1,0)
        };

        // The supplied drawing, north at the top. One character between cell
        // centres is one boundary. West and east gaps lead to the two vestibules.
        static readonly string[] Blueprint =
        {
            "#######################",
            "#...#.......#...#.....#",
            "#.###.###.#####.#.#####",
            "#.....#.......#.#......",
            "#####.#.#####.#.#.#####",
            "#.#...#.....#.#.#.#...#",
            "#.#.#.###.###.#.#.###.#",
            "#.#.#...#.#...#.....#.#",
            "#.###.#.#.#.#######.#.#",
            "#...#.#.#.#.#.........#",
            "###.###.###.#.#.###.###",
            "#.#.....#...#.#.#...#.#",
            "#.###.###.#.###.#####.#",
            "#...#.#...#...#.....#.#",
            "###.#.###.###.###.#.#.#",
            "#...#...#.#...#.#.#...#",
            "#.#####.###.###.#.#####",
            "#.........#.....#.....#",
            "#####.###.#.#.#######.#",
            "......#...#.#.#.......#",
            "#####.#.###.###.#.#####",
            "#.....#...#.....#.....#",
            "#######################",
        };

        sealed class MazePlan
        {
            public readonly bool[,,] passages = new bool[MazeSize,MazeSize,4];
            public readonly List<Vector2Int> route = new();
        }

        static bool InMaze(Vector2Int cell) => cell.x >= 0 && cell.x < MazeSize && cell.y >= 0 && cell.y < MazeSize;

        static bool OpenEdge(Vector2Int cell, int d)
        {
            var step = MazeDirections[d];
            return Blueprint[2*(MazeSize-1-cell.y)+1-step.y][2*cell.x+1+step.x] == '.';
        }

        static MazePlan PlanMaze()
        {
            var plan = new MazePlan();
            var start = new Vector2Int(0,1);
            var exit = new Vector2Int(10,9);
            var parents = new Dictionary<Vector2Int,Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (int d=0; d<4; d++)
                {
                    var next = cell + MazeDirections[d];
                    if (!InMaze(next) || !OpenEdge(cell,d)) continue;
                    plan.passages[cell.x,cell.y,d] = true;
                    if (parents.ContainsKey(next)) continue;
                    parents.Add(next,cell);
                    queue.Enqueue(next);
                }
            }
            if (parents.Count != MazeSize*MazeSize || !OpenEdge(start,3) || !OpenEdge(exit,1))
                throw new InvalidOperationException("The maze blueprint is disconnected");
            for (var p=exit; p!=start; p=parents[p]) plan.route.Add(p);
            plan.route.Add(start);
            plan.route.Reverse();
            return plan;
        }

        static Vector3 CellCenter(Vector2Int cell) => new((cell.x - (MazeSize-1)*.5f)*Cell,0f,cell.y*Cell);

        static Vector3 MazeForward(Vector2Int direction) => new(direction.x,0f,direction.y);

        // A reverse flood fill gives the next open doorway from every cell,
        // including dead ends and checkpoints restored after picking up the orb.
        static Vector2Int[,] towardExit;

        static void MapExit()
        {
            towardExit = new Vector2Int[MazeSize,MazeSize];
            var visited = new bool[MazeSize,MazeSize];
            var queue = new Queue<Vector2Int>();
            var exit = new Vector2Int(10,9);
            towardExit[exit.x,exit.y] = exit + MazeDirections[1];
            visited[exit.x,exit.y] = true;
            queue.Enqueue(exit);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    var next = cell + MazeDirections[d];
                    if (!InMaze(next) || visited[next.x,next.y] || !OpenEdge(cell,d)) continue;
                    towardExit[next.x,next.y] = cell;
                    visited[next.x,next.y] = true;
                    queue.Enqueue(next);
                }
            }
        }

        internal static Vector3 MazeWaypoint(Transform root,Vector3 feet,Vector3 socket)
        {
            var pos = root.InverseTransformPoint(feet);
            int x = Mathf.RoundToInt(pos.x/Cell) + MazeSize/2;
            int z = Mathf.RoundToInt(pos.z/Cell);
            if (x >= MazeSize) return socket;
            if (x < 0) return root.TransformPoint(CellCenter(new Vector2Int(0,1))+Vector3.up*1.26f);
            z = Mathf.Clamp(z,0,MazeSize-1);
            if (towardExit == null) MapExit();
            var center = CellCenter(new Vector2Int(x,z));
            var step = CellCenter(towardExit[x,z]) - center;
            return root.TransformPoint(center + step*.54f + Vector3.up*1.26f);
        }

        static void BuildMaze(Transform root, DungeonVisibility visibility, out Transform spawn)
        {
            MazePlan plan = PlanMaze();
            var routePositions = new Dictionary<Vector2Int,int>();
            for (int i=0; i<plan.route.Count; i++) routePositions.Add(plan.route[i],i);
            var start = plan.route[0];
            var last = plan.route[^1];
            int orbIndex = plan.route.Count * 4 / 5;
            var orbCell = plan.route[orbIndex];

            var entry = Vestibule(root,visibility,CellCenter(start)+Vector3.left*Cell,false);
            Vestibule(root,visibility,CellCenter(last)+Vector3.right*Cell,true);
            spawn = Empty(entry,"StartSpawn",new Vector3(0f,.12f,-1.62f));
            LavaBed(root,new Vector3(0f,-1.38f,(MazeSize-1)*Cell*.5f),MazeSize*Cell,MazeSize*Cell);
            Box(root,"Свод лабиринта",new Vector3(0f,MazeHeight+.28f,(MazeSize-1)*Cell*.5f),
                new Vector3(MazeSize*Cell+.4f,.56f,MazeSize*Cell+.4f),stone);

            for (int x=0; x<MazeSize; x++)
                for (int z=0; z<MazeSize; z++)
                {
                    Vector2Int cell = new(x,z);
                    var room = Empty(root,"Ячейка " + x + "–" + z,CellCenter(cell));
                    bool mainRoute = routePositions.TryGetValue(cell,out int routeIndex);
                    int degree = 0, entryDir = 0;
                    for (int d=0; d<4; d++)
                        if (plan.passages[x,z,d]) { degree++; entryDir = d; }

                    bool trap = !mainRoute && degree == 1 && (x*7 + z*11)%5 == 1;
                    if (trap) MazeTrap(room,MazeForward(MazeDirections[entryDir]));
                    else GratedFloor(room,Cell,Cell,0f);
                    CryptCorners(room);

                    for (int d=0; d<4; d++)
                    {
                        var neighbor = cell + MazeDirections[d];
                        bool exterior = !InMaze(neighbor);
                        if (exterior ? OpenEdge(cell,d) : d > 1) continue;
                        Vector3 direction = MazeForward(MazeDirections[d]);
                        var door = Empty(room,"Граница камеры",direction * Cell*.5f);
                        door.localRotation = Quaternion.LookRotation(direction);
                        if (exterior || !plan.passages[x,z,d])
                        {
                            Box(door,"Массивная кладка",Vector3.up * MazeHeight*.5f,
                                new Vector3(Cell,MazeHeight,.48f),stone);
                            if (!trap && (x*2+z+d)%5==0)
                                Alcove(door,new Vector3(0f,0f,-.55f),0f,x+z);
                            continue;
                        }

                        bool routeEdge = mainRoute && routePositions.TryGetValue(neighbor,out var nextIndex) &&
                            Math.Abs(nextIndex-routeIndex) == 1;
                        if (routeEdge)
                        {
                            int order = Math.Min(routeIndex,routePositions[neighbor]);
                            if (order%2 == 1) MazeDoor(door,order%4==1?WorldPresence.Light:WorldPresence.Dark);
                        }
                        else if ((x*13+z*7+d)%3 == 0)
                            MazeDoor(door,(x+3*z+d)%2==0?WorldPresence.Light:WorldPresence.Dark);
                    }

                    if (mainRoute && routeIndex>0 && routeIndex<plan.route.Count-1 && routeIndex%10==0)
                    {
                        SavePad(room,Vector3.zero,routeIndex+1,
                            MazeForward(plan.route[routeIndex+1]-cell), 6.4f);
                    }

                    if ((x+z*2)%3 != 1 || mainRoute && routeIndex%5==0)
                    {
                        var sconce = new Vector3(-3.47f,2.28f,-2.88f);
                        Exhibit(room,"Torch_Wall",sconce,new Vector3(.18f,1.01f,.47f));
                        Glow(room,"Масляный факел",sconce + Vector3.up*.43f,new Color(1f,.61f,.33f),2.65f,9.4f);
                    }

                    if (degree>=3)
                    {
                        Exhibit(room,"Banner",new Vector3(3.47f,2.73f,3.0f),new Vector3(.92f,2.13f,.21f),180f);
                        Exhibit(room,(x+z)%2==0?"Barrel_Closed":"Cauldron_Full",new Vector3(3.21f,.52f,2.24f),
                            new Vector3(.97f,1.04f,.97f));
                    }
                    if (!mainRoute && degree==1 && !trap)
                        Exhibit(room,"Skull",new Vector3(1.75f,.22f,1.6f),new Vector3(.54f,.43f,.55f));
                    if (cell==orbCell)
                    {
                        PlaceOrb(room,new Vector3(-1.28f,1.51f,1.11f));
                        Exhibit(room,"Chandelier",new Vector3(0f,4.71f,0f),new Vector3(1.75f,1.28f,1.75f));
                        Glow(room,"Вход в крипту сферы",new Vector3(-1.8f,2.55f,1.5f),new Color(.68f,1f,.92f),2.8f,9f);
                    }
                    visibility.Add(room, Vector3.zero, new Vector3(Cell, 0f, Cell));
                }
            Glow(root,"Вход в лабиринт",CellCenter(start)+Vector3.up*3.3f,new Color(1f,.74f,.46f),3.9f,10.7f);
        }

        static Transform Vestibule(Transform root, DungeonVisibility visibility, Vector3 pos, bool exit)
        {
            var hall = Empty(root,exit?"Зал подношения":"Западный вход",pos);
            hall.localRotation = Quaternion.LookRotation(Vector3.right);
            GratedFloor(hall,Cell,Cell,0f);
            LavaBed(hall,Vector3.down*1.38f,Cell,Cell);
            Box(hall,"Свод",Vector3.up*(MazeHeight+.28f),new Vector3(Cell,.56f,Cell),stone);
            foreach (var face in new[] { Vector3.left,Vector3.right,exit ? Vector3.forward : Vector3.back })
            {
                var panel = Empty(hall,"Кладка преддверия",face*Cell*.5f);
                panel.localRotation = Quaternion.LookRotation(face);
                Box(panel,"Стена",Vector3.up*MazeHeight*.5f,new Vector3(Cell,MazeHeight,.48f),stone);
            }
            CryptCorners(hall);
            if (exit)
            {
                SavePad(hall,new Vector3(0,0,-2.16f),MazeSize*MazeSize+1);
                PlacePortal(hall,new Vector3(-.72f,0f,2.1f),5,true);
            }
            else
                Exhibit(hall,"Banner",new Vector3(0,2.8f,-3.85f),new Vector3(1.34f,2.58f,.24f));
            Glow(hall,"Свет алтаря",Vector3.up*3.23f,new Color(1f,.72f,.42f),3.1f,9f);
            visibility.Add(hall,Vector3.zero,new Vector3(Cell,0,Cell));
            return hall;
        }

        static void MazeDoor(Transform door, WorldPresence presence)
        {
            const float opening = 3.8f;
            float edge = (Cell-opening)*.5f;
            for (int sign = -1; sign <= 1; sign += 2)
                Box(door,"Камень вокруг проёма",new Vector3(sign*(opening+edge)*.5f,MazeHeight*.5f,0f),
                    new Vector3(edge,MazeHeight,.54f),stone);
            Box(door,"Низкая перемычка",new Vector3(0f,4.26f,0f),new Vector3(opening,2.18f,.58f),stone);
            Frame(door,Vector3.zero,opening,3.17f,.90f);

            var phased = Empty(door,"Межмировая решётка",Vector3.zero);
            var collision = phased.gameObject.AddComponent<BoxCollider>();
            collision.center = new Vector3(0f,1.56f,0f);
            collision.size = new Vector3(opening+.13f,3.16f,.38f);
            var model = Exhibit(phased,"Portcullis_Metal",new Vector3(0f,1.57f,0f),
                new Vector3(opening,3.12f,.31f));
            var visuals = model == null ? Array.Empty<Renderer>() : model.GetComponentsInChildren<Renderer>(true);
            var paint = new MaterialPropertyBlock();
            paint.SetFloat("_GateWorld",(float)presence);
            foreach (var visual in visuals) visual.SetPropertyBlock(paint);
            phased.gameObject.AddComponent<DungeonPhase>().Configure(presence, collision, visuals, slidingGate: true);

            Decoration(door,"Индикатор закрытого прохода",new Vector3(0f,3.41f,0f),
                new Vector3(.66f,.20f,1.06f),presence==WorldPresence.Light?gold:cyan);
        }

        static void MazeTrap(Transform room, Vector3 entry)
        {
            var trap = Empty(room,"Осыпавшаяся камера",Vector3.zero);
            trap.localRotation = Quaternion.LookRotation(entry);
            Box(trap,"Безопасный край",new Vector3(0f,-.30f,2.60f),new Vector3(Cell,.60f,3.20f),floor);
            Box(trap,"Плита над ловушкой",new Vector3(0f,-.30f,-2.60f),new Vector3(Cell,.60f,3.20f),floor);
            ForgeSpike(trap,new Vector3(-1.65f,0f,-1.49f),.82f);
            Exhibit(trap,"Skull",new Vector3(1.25f,.25f,1.61f),new Vector3(.62f,.50f,.68f));
            Glow(trap,"Красная трещина",new Vector3(0f,-.35f,0f),new Color(1f,.20f,.05f),2.4f,8f);
        }
    }
}
