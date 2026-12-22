using System.Collections.Generic;

namespace EmberCovenant.Combat
{
    /// <summary>
    /// Base stats for a class or enemy type. For M0 these are plain C# objects built in
    /// <see cref="Content.PrototypeContent"/>; later they can be filled from ScriptableObjects.
    /// </summary>
    public sealed class ClassDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public int MaxHp { get; set; }
        public int MaxEp { get; set; }
        public int Strength { get; set; }
        public int Intellect { get; set; }
        public int Spirit { get; set; }
        public int Toughness { get; set; }
        public int Agility { get; set; }
        public int Move { get; set; }
        public int Jump { get; set; }
        /// <summary>CT gained per timeline tick.</summary>
        public int Speed { get; set; }

        /// <summary>Counters single-target melee attacks with its first ability at 75% damage.</summary>
        public bool CountersMelee { get; set; }
        /// <summary>Ignores zone of control (the Rogue).</summary>
        public bool IgnoresZoneOfControl { get; set; }
        /// <summary>Pays 1 move for water.</summary>
        public bool Flies { get; set; }
        /// <summary>AI hint: tries to stay a few tiles from enemies.</summary>
        public bool PrefersRange { get; set; }
        /// <summary>AI hint: enemies score attacks on this class a little higher (healers, casters).</summary>
        public bool IsPriorityTarget { get; set; }

        /// <summary>
        /// Stats a hero gains per character level while in this class (GDD: "each level raises stats
        /// along the current class's growth curve"). Zero for enemies, which don't level.
        /// </summary>
        public UnitStats Growth { get; set; }

        /// <summary>Ability ids. The first one is the basic attack used for counters.</summary>
        public IReadOnlyList<string> Abilities { get; set; } = new string[0];
    }

    public enum AbilityKind
    {
        Physical,
        Magical,
        /// <summary>Magical damage that scales with Spirit instead of Intellect.</summary>
        Holy,
        Heal,
        Revive,
        /// <summary>Shield Wall: guard until the unit's next turn.</summary>
        Guard,
    }

    public enum TargetKind
    {
        Self,
        Foe,
        Ally,
        /// <summary>An ally's ember (a knocked-out hero).</summary>
        Ember,
        /// <summary>Any tile in range, for area attacks.</summary>
        Tile,
    }

    public enum AreaShape
    {
        Single,
        /// <summary>The 4 tiles around the user (Cleave). Hits foes only, never countered.</summary>
        AroundUser,
        /// <summary>The target tile and the 4 around it (Cinderburst). Hits everyone.</summary>
        Plus,
    }

    public sealed class AbilityDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public AbilityKind Kind { get; set; }
        public TargetKind Target { get; set; }
        public AreaShape Shape { get; set; } = AreaShape.Single;
        /// <summary>Damage or heal multiplier on the scaling stat.</summary>
        public double Power { get; set; }
        /// <summary>Fixed heal or damage before mitigation (items). Used instead of stat x Power when above 0.</summary>
        public int FlatAmount { get; set; }
        public int MinRange { get; set; }
        public int MaxRange { get; set; }
        /// <summary>Melee: gets the height damage bonus, can't reach more than 2 levels, can be countered.</summary>
        public bool IsMelee { get; set; }
        /// <summary>Ranged weapon: +1 max range per level of height advantage.</summary>
        public bool IsRangedWeapon { get; set; }
        public bool NeedsLineOfSight { get; set; }
        public int EpCost { get; set; }
        /// <summary>Damage multiplier when not attacking from the front (Ambush). 1 = none.</summary>
        public double FlankMultiplier { get; set; } = 1;
        /// <summary>Extra CT the user pays after a heavy action.</summary>
        public int Delay { get; set; }
        /// <summary>Consumes one of this item from the party bag instead of EP. Null when not an item.</summary>
        public string ItemId { get; set; }
    }
}
