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
        /// <summary>The numbers this unit fights with: class base, plus level-ups and talents for heroes.</summary>
        public UnitStats Stats { get; }
        /// <summary>Talent effects. All zeros for enemies and for heroes without talents.</summary>
        public UnitModifiers Mods { get; }
        /// <summary>The saved hero this unit stands for (see <see cref="Progression.HeroRecord"/>), or null.</summary>
        public string HeroId { get; set; }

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

        /// <summary>What this unit did this battle, for XP. Filled in by <see cref="Battle"/>.</summary>
        public BattleTally Tally { get; } = new BattleTally();

        public BattleUnit(int id, string name, Team team, ClassDefinition cls, GridPos position, Facing facing,
            UnitStats? stats = null, UnitModifiers mods = null)
        {
            Id = id;
            Name = name;
            Team = team;
            Class = cls;
            Stats = stats ?? UnitStats.Of(cls);
            Mods = mods ?? new UnitModifiers();
            Position = position;
            Facing = facing;
            Hp = Stats.MaxHp;
            Ep = Stats.MaxEp;
        }

        public int MaxHp => Stats.MaxHp;
        public int MaxEp => Stats.MaxEp;

        /// <summary>Standing and able to act: not an ember and not faded.</summary>
        public bool IsAlive => !IsDown && !IsFaded;
        /// <summary>A hero waiting to be rekindled.</summary>
        public bool IsEmber => IsDown && !IsFaded;

        public bool IsEnemyOf(BattleUnit other) => Team != other.Team;

        public override string ToString() => $"{Name} ({Class.Name}) {Hp}/{MaxHp} at {Position}";
    }

    /// <summary>A unit's contributions in one battle, used to award XP afterwards.</summary>
    public sealed class BattleTally
    {
        /// <summary>Foes this unit knocked out.</summary>
        public int Kills { get; set; }
        /// <summary>HP actually removed from foes (overkill doesn't count).</summary>
        public int DamageDealt { get; set; }
        /// <summary>HP actually restored to allies (overheal doesn't count).</summary>
        public int HealingDone { get; set; }
        /// <summary>Allies this unit rekindled.</summary>
        public int Rekindles { get; set; }
        /// <summary>Abilities and items used.</summary>
        public int Actions { get; set; }
    }
}
