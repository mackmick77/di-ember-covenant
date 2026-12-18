using EmberCovenant.Combat;

namespace EmberCovenant.Presentation
{
    /// <summary>Player-facing words for facings, terrain and combat events. Kept in one place for later localization.</summary>
    public static class BattleText
    {
        public static string FacingName(Facing f)
        {
            switch (f)
            {
                case Facing.North: return "north";
                case Facing.East: return "east";
                case Facing.South: return "south";
                default: return "west";
            }
        }

        public static string TerrainName(Terrain t)
        {
            switch (t)
            {
                case Terrain.Water: return "water (2 move)";
                case Terrain.TallGrass: return "tall grass (-20 hit against)";
                case Terrain.Rock: return "rock";
                case Terrain.EmberVent: return "ember vent (burns heroes)";
                case Terrain.Wall: return "wall (blocks movement and sight)";
                case Terrain.Fence: return "fence (blocks movement, not sight)";
                case Terrain.Tree: return "tree (blocks movement and sight)";
                case Terrain.DeepWater: return "deep water (fliers only)";
                case Terrain.Floor: return "floorboards";
                case Terrain.Bridge: return "bridge";
                default: return "ground";
            }
        }

        public static string Direction(AttackDirection d) =>
            d == AttackDirection.Back ? "from behind" : d == AttackDirection.Side ? "from the side" : "";

        /// <summary>
        /// "range 2-5", "range 1", "self", with "+height" for ranged weapons. Pass the unit's max range
        /// (<see cref="Battle.MaxRangeFor"/>) so talent range bonuses show.
        /// </summary>
        public static string Range(AbilityDefinition ab, int? maxRange = null)
        {
            if (ab.Target == TargetKind.Self) return "self";
            int max = maxRange ?? ab.MaxRange;
            string r = ab.MinRange == max ? $"range {max}" : $"range {ab.MinRange}-{max}";
            if (max > ab.MaxRange) r += $" (+{max - ab.MaxRange} talent)";
            if (ab.IsRangedWeapon) r += " (+1 per level of high ground)";
            if (ab.NeedsLineOfSight) r += ", needs line of sight";
            if (ab.Shape == AreaShape.Plus) r += ", hits a + shape";
            if (ab.Shape == AreaShape.AroundUser) r += ", hits all around you";
            return r;
        }

        /// <summary>One battle log line for an event caused by <paramref name="result"/>'s user.</summary>
        public static string Describe(ActionResult result, CombatEvent e)
        {
            string user = result.User.Name;
            string ability = result.Ability != null ? result.Ability.Name : "";
            switch (e.Type)
            {
                case CombatEventType.Damaged:
                    string dir = Direction(e.Direction);
                    return $"{user}'s {ability} hits {e.Unit.Name}{(dir.Length > 0 ? " " + dir : "")} for {e.Amount}{(e.IsCrit ? " (critical!)" : "")}.";
                case CombatEventType.Missed:
                    return $"{user}'s {ability} misses {e.Unit.Name}.";
                case CombatEventType.Healed:
                    return $"{user}'s {ability} heals {e.Unit.Name} for {e.Amount}.";
                case CombatEventType.Rekindled:
                    return $"{e.Unit.Name} is rekindled with {e.Amount} HP.";
                case CombatEventType.BecameEmber:
                    return $"{e.Unit.Name} falls and becomes an ember. {e.Amount} turns to rekindle them.";
                case CombatEventType.Crumbled:
                    return $"{e.Unit.Name} crumbles to ash.";
                case CombatEventType.Countered:
                    return $"{e.Source?.Name} counters {e.Unit.Name} for {e.Amount}.";
                case CombatEventType.CounterMissed:
                    return $"{e.Source?.Name}'s counter misses {e.Unit.Name}.";
                case CombatEventType.Burned:
                    return $"{e.Unit.Name} is burned by the ember vent for {e.Amount}.";
                case CombatEventType.Chilled:
                    return $"{e.Unit.Name} is chilled and loses {e.Amount} CT.";
                case CombatEventType.Rushed:
                    return $"{e.Unit.Name}'s Bloodrush gives back {e.Amount} CT.";
                default:
                    return e.ToString();
            }
        }
    }
}
