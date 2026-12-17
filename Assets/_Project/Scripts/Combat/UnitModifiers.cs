using System.Collections.Generic;

namespace EmberCovenant.Combat
{
    /// <summary>
    /// Everything talents can change about a unit in battle. Talents add to these numbers (see
    /// <see cref="Progression.TalentRules.BuildModifiers"/>); <see cref="CombatMath"/> and
    /// <see cref="Battle"/> read them. A unit with no talents has all zeros. Percentages are
    /// fractions: 0.05 means +5%.
    /// </summary>
    public sealed class UnitModifiers
    {
        private readonly Dictionary<string, AbilityTweak> _abilities = new Dictionary<string, AbilityTweak>();

        // ----- stats (applied once, when the hero's battle stats are built) -----
        public double MaxHpPct { get; set; }
        public double MaxEpPct { get; set; }
        public double StrengthPct { get; set; }
        public double IntellectPct { get; set; }
        public double SpiritPct { get; set; }
        public double ToughnessPct { get; set; }
        public double AgilityPct { get; set; }

        // ----- attacking -----
        /// <summary>More damage with every attack.</summary>
        public double DamagePct { get; set; }
        public int HitBonus { get; set; }
        public int CritBonus { get; set; }
        /// <summary>More damage when attacking from the side or behind.</summary>
        public double FlankDamagePct { get; set; }
        /// <summary>Berserker: more damage for every full 10% of max HP the attacker is missing.</summary>
        public double DamagePerMissingTenth { get; set; }
        /// <summary>Damage bonus while below 50% HP.</summary>
        public double LowHpDamagePct { get; set; }
        /// <summary>Hit bonus while below 50% HP.</summary>
        public int LowHpHitBonus { get; set; }
        /// <summary>Magical hits push the target back this much CT (Frost: Chill).</summary>
        public int ChillCt { get; set; }
        /// <summary>CT given back to the attacker for each knockout it causes (Bloodrush).</summary>
        public int CtRefundOnKill { get; set; }

        // ----- defending -----
        /// <summary>Less damage from every attack. Capped at 80%.</summary>
        public double DamageTakenReduction { get; set; }
        /// <summary>Shield Wall blocks this much more (on top of its 40%).</summary>
        public double GuardReduction { get; set; }
        /// <summary>Added to the counter multiplier (75% for classes that counter).</summary>
        public double CounterBonus { get; set; }
        /// <summary>Lets a class that doesn't counter answer melee at this multiplier. 0 = no counter.</summary>
        public double GrantedCounter { get; set; }

        // ----- support -----
        /// <summary>More healing from abilities (not items).</summary>
        public double HealingPct { get; set; }
        /// <summary>More healing from items this unit uses.</summary>
        public double ItemHealingPct { get; set; }
        /// <summary>Ability heals also heal allies next to the target for this fraction of the roll.</summary>
        public double HealSplashFraction { get; set; }
        /// <summary>Ability heals also burn foes next to the target for this fraction of the roll.</summary>
        public double HealSearFraction { get; set; }
        /// <summary>Ability rekindles return this much more of max HP (on top of 25%).</summary>
        public double ReviveHpBonus { get; set; }
        /// <summary>Allies that fall within this many tiles of this unit get extra ember turns.</summary>
        public int EmberWatchRadius { get; set; }
        public int EmberWatchTurns { get; set; }

        /// <summary>Per-ability changes, by ability id.</summary>
        public IReadOnlyDictionary<string, AbilityTweak> Abilities => _abilities;

        /// <summary>The tweak for an ability, created on first use. Use when building modifiers.</summary>
        public AbilityTweak Tweak(string abilityId)
        {
            if (!_abilities.TryGetValue(abilityId, out var t)) _abilities[abilityId] = t = new AbilityTweak();
            return t;
        }

        /// <summary>The tweak for an ability, or an all-zero one. Use when reading.</summary>
        public AbilityTweak For(string abilityId) =>
            abilityId != null && _abilities.TryGetValue(abilityId, out var t) ? t : AbilityTweak.None;
    }

    /// <summary>Talent changes to one ability for one unit.</summary>
    public sealed class AbilityTweak
    {
        /// <summary>Shared all-zero tweak. Never change it.</summary>
        public static readonly AbilityTweak None = new AbilityTweak();

        public double DamagePct { get; set; }
        public int HitBonus { get; set; }
        public int CritBonus { get; set; }
        public int RangeBonus { get; set; }
        /// <summary>EP taken off the cost before <see cref="EpCostPct"/>.</summary>
        public int EpCostFlat { get; set; }
        /// <summary>Fraction taken off the EP cost (0.06 = 6% cheaper).</summary>
        public double EpCostPct { get; set; }
        public int DelayReduction { get; set; }
        /// <summary>Added to the ability's flank multiplier (Ambush).</summary>
        public double FlankMultiplierBonus { get; set; }
    }
}
