namespace EmberCovenant.Combat
{
    /// <summary>A unit's live state in one battle.</summary>
    public sealed class BattleUnit
    {
        public const int EmberTurns = 3;

        public int Id { get; }
        public string Name { get; }
        public Team Team { get; }
        public ClassDefinition Class { get; }

        public GridPos Position { get; set; }
        public Facing Facing { get; set; }
        public int Hp { get; set; }
        public int Ep { get; set; }
        /// <summary>Charge time. The unit acts once it reaches 100.</summary>
        public int Ct { get; set; }

        /// <summary>Knocked out. A hero becomes an ember; an enemy crumbles (and is also Faded).</summary>
        public bool IsDown { get; set; }
        /// <summary>Turns left before the ember fades.</summary>
        public int EmberCountdown { get; set; }
        /// <summary>Gone from the battle. Faded units take no turns and occupy no tile.</summary>
        public bool IsFaded { get; set; }
        /// <summary>Shield Wall is up until this unit's next turn.</summary>
        public bool IsGuarding { get; set; }

        public BattleUnit(int id, string name, Team team, ClassDefinition cls, GridPos position, Facing facing)
        {
            Id = id;
            Name = name;
            Team = team;
            Class = cls;
            Position = position;
            Facing = facing;
            Hp = cls.MaxHp;
            Ep = cls.MaxEp;
        }

        public int MaxHp => Class.MaxHp;
        public int MaxEp => Class.MaxEp;

        /// <summary>Standing and able to act: not an ember and not faded.</summary>
        public bool IsAlive => !IsDown && !IsFaded;
        /// <summary>A hero waiting to be rekindled.</summary>
        public bool IsEmber => IsDown && !IsFaded;

        public bool IsEnemyOf(BattleUnit other) => Team != other.Team;

        public override string ToString() => $"{Name} ({Class.Name}) {Hp}/{MaxHp} at {Position}";
    }
}
