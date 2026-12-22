using System;

namespace EmberCovenant.Combat
{
    /// <summary>What the hit preview panel shows before the player confirms an action.</summary>
    public readonly struct ActionPreview
    {
        /// <summary>Hit chance, 5-100. Always 100 for heals and revives.</summary>
        public readonly int HitChance;
        public readonly int MinAmount;
        public readonly int MaxAmount;
        public readonly int CritChance;
        public readonly AttackDirection Direction;
        public readonly int HeightDifference;

        public ActionPreview(int hit, int min, int max, int crit, AttackDirection direction, int heightDifference)
        {
            HitChance = hit;
            MinAmount = min;
            MaxAmount = max;
            CritChance = crit;
            Direction = direction;
            HeightDifference = heightDifference;
        }

        public double AverageAmount => (MinAmount + MaxAmount) / 2.0;
    }

    /// <summary>The formulas from docs/combat-prototype.md. All numbers are placeholders.</summary>
    public static class CombatMath
    {
        public const int SideHitBonus = 15;
        public const int BackHitBonus = 30;
        public const int BackCritBonus = 15;
        public const int TallGrassEvasion = 20;
        public const double HeightDamagePerLevel = 0.1;
        public const int MaxHeightBonusLevels = 3;
        public const double GuardDamageMultiplier = 0.6;
        public const double CritMultiplier = 1.5;
        public const double CounterMultiplier = 0.75;
        public const double ReviveHpFraction = 0.25;
        public const double MaxDamageReduction = 0.8;

        /// <summary>Where <paramref name="attackerPos"/> is relative to the defender's facing. Diagonals count as side.</summary>
        public static AttackDirection DirectionOf(BattleUnit defender, GridPos attackerPos)
        {
            int dx = attackerPos.X - defender.Position.X, dy = attackerPos.Y - defender.Position.Y;
            var (fx, fy) = defender.Facing.ToOffset();
            int dot = dx * fx + dy * fy;
            int cross = Math.Abs(dx * fy - dy * fx);
            if (dot > cross) return AttackDirection.Front;
            if (-dot > cross) return AttackDirection.Back;
            return AttackDirection.Side;
        }

        public static ActionPreview Preview(BattleMap map, BattleUnit attacker, AbilityDefinition ability, BattleUnit defender)
        {
            int dh = map.HeightAt(attacker.Position) - map.HeightAt(defender.Position);
            var a = attacker.Stats;
            var d = defender.Stats;
            var am = attacker.Mods;
            var tw = am.For(ability.Id);

            if (ability.Kind == AbilityKind.Heal)
            {
                double v = ability.FlatAmount > 0 ? ability.FlatAmount : a.Spirit * ability.Power;
                v *= 1 + (ability.ItemId != null ? am.ItemHealingPct : am.HealingPct);
                return new ActionPreview(100, MathUtil.RoundHalfUp(v * 0.9), MathUtil.RoundHalfUp(v * 1.1), 0, AttackDirection.Front, dh);
            }
            if (ability.Kind == AbilityKind.Revive)
            {
                int hp = ReviveHp(defender, attacker, ability);
                return new ActionPreview(100, hp, hp, 0, AttackDirection.Front, dh);
            }
            if (ability.Kind == AbilityKind.Guard)
                return new ActionPreview(100, 0, 0, 0, AttackDirection.Front, dh);

            var dir = defender.IsGuarding ? AttackDirection.Front : DirectionOf(defender, attacker.Position);
            double baseDamage, mitigation, hit;
            if (ability.Kind == AbilityKind.Physical)
            {
                baseDamage = a.Strength * ability.Power;
                mitigation = d.Toughness * 0.6;
                hit = 85 + a.Agility * 0.5 - d.Agility * 1.5
                      - (map.TerrainAt(defender.Position) == Terrain.TallGrass ? TallGrassEvasion : 0);
            }
            else
            {
                baseDamage = (ability.Kind == AbilityKind.Holy ? a.Spirit : a.Intellect) * ability.Power;
                mitigation = d.Spirit * 0.5;
                hit = 95 - d.Spirit * 0.5;
            }

            if (ability.FlatAmount > 0) baseDamage = ability.FlatAmount;

            bool low = IsBelowHalf(attacker);
            double mul = 1;
            if (ability.IsMelee) mul *= 1 + HeightDamagePerLevel * MathUtil.Clamp(dh, -MaxHeightBonusLevels, MaxHeightBonusLevels);
            if (dir != AttackDirection.Front) mul *= (ability.FlankMultiplier + tw.FlankMultiplierBonus) * (1 + am.FlankDamagePct);
            mul *= 1 + am.DamagePct + tw.DamagePct + am.DamagePerMissingTenth * MissingTenths(attacker)
                   + (low ? am.LowHpDamagePct : 0);
            if (defender.IsGuarding) mul *= GuardMultiplier(defender);
            mul *= 1 - Math.Min(MaxDamageReduction, defender.Mods.DamageTakenReduction);

            hit += dir == AttackDirection.Side ? SideHitBonus : dir == AttackDirection.Back ? BackHitBonus : 0;
            hit += am.HitBonus + tw.HitBonus + (low ? am.LowHpHitBonus : 0);
            int crit = MathUtil.Clamp(MathUtil.RoundHalfUp(5 + a.Agility * 0.5 + (dir == AttackDirection.Back ? BackCritBonus : 0)
                                                           + am.CritBonus + tw.CritBonus), 0, 100);
            double dmg = Math.Max(1, baseDamage * mul - mitigation);

            return new ActionPreview(
                MathUtil.Clamp(MathUtil.RoundHalfUp(hit), 5, 100),
                Math.Max(1, (int)Math.Floor(dmg * 0.9)),
                Math.Max(1, (int)Math.Ceiling(dmg * 1.1)),
                crit, dir, dh);
        }

        /// <summary>Full tenths of max HP the unit is missing, 0-10.</summary>
        public static int MissingTenths(BattleUnit u) =>
            u.MaxHp <= 0 ? 0 : MathUtil.Clamp((u.MaxHp - u.Hp) * 10 / u.MaxHp, 0, 10);

        public static bool IsBelowHalf(BattleUnit u) => u.Hp * 2 < u.MaxHp;

        /// <summary>Damage taken while Shield Wall is up: 60%, less with Guardian talents, never below 20%.</summary>
        public static double GuardMultiplier(BattleUnit defender) =>
            Math.Max(0.2, GuardDamageMultiplier - defender.Mods.GuardReduction);

        /// <summary>How hard this unit counters melee (0.75 for Warriors and Brutes), or 0 if it doesn't.</summary>
        public static double CounterMultiplierOf(BattleUnit u)
        {
            double m = u.Class.CountersMelee ? CounterMultiplier : u.Mods.GrantedCounter;
            return m <= 0 ? 0 : m + u.Mods.CounterBonus;
        }

        /// <summary>
        /// The defender's counterattack, or null if it won't counter: only single-target melee,
        /// only units that counter (class or talent), only against enemies, only while standing.
        /// </summary>
        public static ActionPreview? CounterPreview(BattleMap map, BattleUnit attacker, AbilityDefinition ability,
            BattleUnit defender, AbilityDefinition defenderBasicAttack)
        {
            double m = CounterMultiplierOf(defender);
            if (!ability.IsMelee || ability.Shape != AreaShape.Single || m <= 0
                || !defender.IsEnemyOf(attacker) || !defender.IsAlive || defenderBasicAttack == null)
                return null;
            var o = Preview(map, defender, defenderBasicAttack, attacker);
            return new ActionPreview(o.HitChance,
                Math.Max(1, MathUtil.RoundHalfUp(o.MinAmount * m)),
                Math.Max(1, MathUtil.RoundHalfUp(o.MaxAmount * m)),
                0, o.Direction, o.HeightDifference);
        }

        public static int ReviveHp(BattleUnit unit) => MathUtil.RoundHalfUp(unit.MaxHp * ReviveHpFraction);

        /// <summary>HP a rekindled unit returns with. Ability rekindles get the reviver's talent bonus; items don't.</summary>
        public static int ReviveHp(BattleUnit unit, BattleUnit reviver, AbilityDefinition ability)
        {
            double f = ReviveHpFraction + (ability != null && ability.ItemId == null && reviver != null ? reviver.Mods.ReviveHpBonus : 0);
            return Math.Max(1, MathUtil.RoundHalfUp(unit.MaxHp * Math.Min(1, f)));
        }
    }
}
