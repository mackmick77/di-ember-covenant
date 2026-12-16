using System;

namespace EmberCovenant.Combat
{
    /// <summary>A tile coordinate. x grows east, y grows south (y = 0 is the north edge).</summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public readonly int X;
        public readonly int Y;

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int ManhattanTo(GridPos other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

        public GridPos Step(Facing direction)
        {
            var (dx, dy) = direction.ToOffset();
            return new GridPos(X + dx, Y + dy);
        }

        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPos p && Equals(p);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(GridPos a, GridPos b) => a.Equals(b);
        public static bool operator !=(GridPos a, GridPos b) => !a.Equals(b);
        public override string ToString() => $"({X}, {Y})";
    }

    /// <summary>The four facings, in clockwise order. The numeric values match the browser prototype.</summary>
    public enum Facing
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3,
    }

    /// <summary>Where an attacker stands relative to the defender's facing.</summary>
    public enum AttackDirection
    {
        Front,
        Side,
        Back,
    }

    public enum Team
    {
        Heroes,
        Enemies,
    }

    public static class FacingExtensions
    {
        public static readonly Facing[] All = { Facing.North, Facing.East, Facing.South, Facing.West };

        public static (int dx, int dy) ToOffset(this Facing f)
        {
            switch (f)
            {
                case Facing.North: return (0, -1);
                case Facing.East: return (1, 0);
                case Facing.South: return (0, 1);
                default: return (-1, 0);
            }
        }

        /// <summary>
        /// The facing that points from <paramref name="from"/> toward <paramref name="to"/>.
        /// Horizontal wins ties. Returns <paramref name="current"/> when the tiles are the same.
        /// </summary>
        public static Facing Toward(GridPos from, GridPos to, Facing current)
        {
            int dx = to.X - from.X, dy = to.Y - from.Y;
            if (dx == 0 && dy == 0) return current;
            if (Math.Abs(dx) >= Math.Abs(dy)) return dx > 0 ? Facing.East : Facing.West;
            return dy > 0 ? Facing.South : Facing.North;
        }
    }
}
