using EmberCovenant.Combat.Content;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>Turns a saved hero into a battle unit with its level-up stats, talents and gear.</summary>
    public static class HeroFactory
    {
        public static ClassDefinition ClassOf(HeroRecord h) => PrototypeContent.Classes[h.ClassId];

        /// <summary>Class base + level-up gains, before gear and talents.</summary>
        public static UnitStats BaseStats(HeroRecord h) => UnitStats.Of(ClassOf(h)) + h.Gains;

        /// <summary>Base stats plus everything the hero's gear adds, before talents.</summary>
        public static UnitStats GearedStats(HeroRecord h)
        {
            var s = BaseStats(h);
            foreach (var g in h.Gear.Values) s += g.Stats;
            return s;
        }

        /// <summary>The effects of the hero's active talent tree and of gear modifiers such as crit.</summary>
        public static UnitModifiers Modifiers(HeroRecord h)
        {
            var m = TalentRules.BuildModifiers(h, PrototypeTalents.TreeFor(h.ClassId));
            foreach (var g in h.Gear.Values) g.ApplyTo(m);
            return m;
        }

        /// <summary>The stats the hero fights with: geared stats with talent percentages applied.</summary>
        public static UnitStats BattleStats(HeroRecord h) => GearedStats(h).WithPercent(Modifiers(h));

        public static BattleUnit Create(HeroRecord h, int unitId, Team team, GridPos position, Facing facing)
        {
            var mods = Modifiers(h);
            return new BattleUnit(unitId, h.Name, team, ClassOf(h), position, facing,
                GearedStats(h).WithPercent(mods), mods) { HeroId = h.Id };
        }
    }
}
