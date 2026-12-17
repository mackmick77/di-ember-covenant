using EmberCovenant.Combat.Content;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>Turns a saved hero into a battle unit with its level-up stats and talent effects.</summary>
    public static class HeroFactory
    {
        public static ClassDefinition ClassOf(HeroRecord h) => PrototypeContent.Classes[h.ClassId];

        /// <summary>Class base + level-up gains, before talents.</summary>
        public static UnitStats BaseStats(HeroRecord h) => UnitStats.Of(ClassOf(h)) + h.Gains;

        /// <summary>The talent effects of the hero's active class tree.</summary>
        public static UnitModifiers Modifiers(HeroRecord h) =>
            TalentRules.BuildModifiers(h, PrototypeTalents.TreeFor(h.ClassId));

        /// <summary>The stats the hero fights with: base stats with talent percentages applied.</summary>
        public static UnitStats BattleStats(HeroRecord h) => BaseStats(h).WithPercent(Modifiers(h));

        public static BattleUnit Create(HeroRecord h, int unitId, Team team, GridPos position, Facing facing)
        {
            var mods = Modifiers(h);
            return new BattleUnit(unitId, h.Name, team, ClassOf(h), position, facing,
                BaseStats(h).WithPercent(mods), mods) { HeroId = h.Id };
        }
    }
}
