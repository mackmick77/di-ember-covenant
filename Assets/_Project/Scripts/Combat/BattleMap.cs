using System;

namespace EmberCovenant.Combat
{
    public enum Terrain
    {
        Ground,
        /// <summary>Costs 2 move unless the unit flies.</summary>
        Water,
        /// <summary>Attacks against a unit standing here get -20 hit.</summary>
        TallGrass,
        /// <summary>Impassable and blocks line of sight.</summary>
        Rock,
        /// <summary>Burns a hero who ends a turn here.</summary>
        EmberVent,
        /// <summary>A building wall. Impassable and blocks line of sight.</summary>
        Wall,
        /// <summary>Impassable, but arrows and spells pass over it.</summary>
        Fence,
        /// <summary>Impassable and blocks line of sight.</summary>
        Tree,
        /// <summary>Only fliers can enter. Doesn't block line of sight.</summary>
        DeepWater,
        /// <summary>Plays exactly like ground; drawn as floorboards.</summary>
        Floor,
        /// <summary>Plays exactly like ground; drawn as a wooden bridge.</summary>
        Bridge,
    }

    /// <summary>What each terrain does to movement and sight, in one place.</summary>
    public static class TerrainRules
    {
        /// <summary>Solid things: nobody stands here, it can't be targeted, and it blocks line of sight unless it's a fence.</summary>
        public static bool IsSolid(this Terrain t) =>
            t == Terrain.Rock || t == Terrain.Wall || t == Terrain.Fence || t == Terrain.Tree;

        public static bool BlocksSight(this Terrain t) => t == Terrain.Rock || t == Terrain.Wall || t == Terrain.Tree;

        /// <summary>True when a unit can end or pass through its move here.</summary>
        public static bool CanEnter(this Terrain t, bool flies) => !t.IsSolid() && (flies || t != Terrain.DeepWater);

        /// <summary>Move cost of stepping onto this terrain: 2 for water unless flying, otherwise 1.</summary>
        public static int MoveCost(this Terrain t, bool flies) => t == Terrain.Water && !flies ? 2 : 1;
    }

    /// <summary>A square-tile height map. Pure data plus geometry queries; no units.</summary>
    public sealed class BattleMap
    {
        private readonly int[,] _height;
        private readonly Terrain[,] _terrain;

        public int Width { get; }
        public int Height { get; }

        public BattleMap(int[,] height, Terrain[,] terrain)
        {
            if (height.GetLength(0) != terrain.GetLength(0) || height.GetLength(1) != terrain.GetLength(1))
                throw new ArgumentException("Height and terrain grids must be the same size.");
            Width = height.GetLength(0);
            Height = height.GetLength(1);
            _height = height;
            _terrain = terrain;
        }

        /// <summary>
        /// Builds a map from rows of text, north row first, as the browser prototype stores it.
        /// Height rows use digits 0-9. Terrain rows use . ground, w water, g grass, r rock, v vent,
        /// # wall, x fence, t tree, ~ deep water, f floorboards, b bridge.
        /// </summary>
        public static BattleMap FromRows(string[] heightRows, string[] terrainRows)
        {
            if (heightRows.Length == 0 || heightRows.Length != terrainRows.Length)
                throw new ArgumentException("Height and terrain need the same, non-zero number of rows.");
            int w = heightRows[0].Length, h = heightRows.Length;
            var height = new int[w, h];
            var terrain = new Terrain[w, h];
            for (int y = 0; y < h; y++)
            {
                if (heightRows[y].Length != w || terrainRows[y].Length != w)
                    throw new ArgumentException($"Row {y} has the wrong width.");
                for (int x = 0; x < w; x++)
                {
                    char hc = heightRows[y][x];
                    if (hc < '0' || hc > '9') throw new ArgumentException($"Bad height '{hc}' at ({x}, {y}).");
                    height[x, y] = hc - '0';
                    terrain[x, y] = ParseTerrain(terrainRows[y][x], x, y);
                }
            }
            return new BattleMap(height, terrain);
        }

        private static Terrain ParseTerrain(char c, int x, int y)
        {
            switch (c)
            {
                case '.': return Terrain.Ground;
                case 'w': return Terrain.Water;
                case 'g': return Terrain.TallGrass;
                case 'r': return Terrain.Rock;
                case 'v': return Terrain.EmberVent;
                case '#': return Terrain.Wall;
                case 'x': return Terrain.Fence;
                case 't': return Terrain.Tree;
                case '~': return Terrain.DeepWater;
                case 'f': return Terrain.Floor;
                case 'b': return Terrain.Bridge;
                default: throw new ArgumentException($"Bad terrain '{c}' at ({x}, {y}).");
            }
        }

        public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;
        public int HeightAt(GridPos p) => _height[p.X, p.Y];
        public Terrain TerrainAt(GridPos p) => _terrain[p.X, p.Y];

        /// <summary>
        /// True when nothing blocks a line from one unit above <paramref name="from"/> to one unit
        /// above <paramref name="to"/>. Rocks, walls and trees block (fences don't), and so does terrain higher than the line
        /// (0.2 tolerance). The end tiles themselves never block.
        /// </summary>
        public bool HasLineOfSight(GridPos from, GridPos to)
        {
            double eyeFrom = HeightAt(from) + 1, eyeTo = HeightAt(to) + 1;
            int samples = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)) * 4;
            for (int i = 1; i < samples; i++)
            {
                double t = (double)i / samples;
                var c = new GridPos(
                    MathUtil.RoundHalfUp(from.X + (to.X - from.X) * t),
                    MathUtil.RoundHalfUp(from.Y + (to.Y - from.Y) * t));
                if (c == from || c == to) continue;
                if (TerrainAt(c).BlocksSight()) return false;
                if (HeightAt(c) > eyeFrom + (eyeTo - eyeFrom) * t + 0.2) return false;
            }
            return true;
        }
    }

    internal static class MathUtil
    {
        /// <summary>Rounds .5 up, like JavaScript's Math.round, so results match the browser prototype.</summary>
        public static int RoundHalfUp(double v) => (int)Math.Floor(v + 0.5);

        public static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
        public static double Clamp(double v, double min, double max) => v < min ? min : v > max ? max : v;
    }
}
