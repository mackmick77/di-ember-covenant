using System;
using System.Collections.Generic;
using System.Linq;

namespace EmberCovenant.Combat
{
    /// <summary>What the AI wants to do this turn. Any part can be empty.</summary>
    public sealed class AiPlan
    {
        /// <summary>Where to move, or null to stay.</summary>
        public GridPos? MoveTo { get; set; }
        public string AbilityId { get; set; }
        public GridPos? Target { get; set; }
        public double Score { get; set; }
    }

    /// <summary>
    /// The prototype's greedy enemy AI: try every reachable tile x ability x target, score expected
    /// value, and take the best. If nothing scores above 0, walk toward the nearest hero.
    /// </summary>
    public static class EnemyAi
    {
        public static AiPlan Plan(Battle battle, BattleUnit u)
        {
            var reach = battle.ReachableTiles(u);
            var dist = DistanceField(battle, u.Team);
            bool ranged = u.Class.PrefersRange;
            var origin = u.Position;
            AiPlan best = null;

            try
            {
                foreach (var node in reach.Values)
                {
                    u.Position = node.Position;
                    double pos = (ranged ? Math.Min(dist[node.Position.X, node.Position.Y], 4) * 2 : 0) - node.Cost * 0.05;
                    foreach (var id in u.Class.Abilities)
                    {
                        var ab = battle.Ability(id);
                        if (!battle.CanUse(u, ab)) continue;
                        foreach (var d in battle.Units)
                        {
                            if (!d.IsAlive || !battle.IsValidTarget(u, ab, d.Position)) continue;
                            double ev;
                            var o = CombatMath.Preview(battle.Map, u, ab, d);
                            if (ab.Kind == AbilityKind.Heal)
                            {
                                if (d.Hp > d.MaxHp - 20) continue;
                                ev = Math.Min(d.MaxHp - d.Hp, o.AverageAmount) * 0.9;
                            }
                            else if (ab.Kind == AbilityKind.Revive || ab.Kind == AbilityKind.Guard)
                            {
                                continue;
                            }
                            else
                            {
                                ev = o.HitChance / 100.0 * o.AverageAmount * (1 + o.CritChance / 200.0);
                                if (o.MaxAmount >= d.Hp) ev += 25 * o.HitChance / 100.0;
                                if (d.Class.IsPriorityTarget) ev += 4;
                                if (battle.CounterPreview(u, ab, d).HasValue) ev -= 8;
                            }
                            ev += pos;
                            if (best == null || ev > best.Score)
                                best = new AiPlan { MoveTo = node.Position, AbilityId = id, Target = d.Position, Score = ev };
                        }
                    }
                }
            }
            finally
            {
                u.Position = origin;
            }

            if (best != null && best.Score > 0)
            {
                if (best.MoveTo == origin) best.MoveTo = null;
                return best;
            }

            // Nothing worth doing: close in (ranged units stop short).
            PathNode walk = null;
            double walkScore = double.MaxValue;
            foreach (var n in reach.Values)
            {
                int d = dist[n.Position.X, n.Position.Y];
                double s = d * 10.0 + n.Cost * 0.1 + (ranged && d < 3 ? 30 : 0);
                if (s < walkScore)
                {
                    walkScore = s;
                    walk = n;
                }
            }
            return new AiPlan { MoveTo = walk != null && walk.Position != origin ? walk.Position : (GridPos?)null };
        }

        /// <summary>Runs a whole AI turn on <paramref name="turn"/>: move, act, face the nearest foe, end.</summary>
        public static ActionResult TakeTurn(Turn turn, Battle battle, IRandom rng)
        {
            var u = turn.Unit;
            var plan = Plan(battle, u);
            if (plan.MoveTo.HasValue) turn.Move(plan.MoveTo.Value);
            ActionResult result = null;
            if (plan.AbilityId != null && plan.Target.HasValue)
            {
                var target = battle.UnitAt(plan.Target.Value);
                if (target != null && target.IsAlive) result = turn.Act(plan.AbilityId, plan.Target.Value, rng);
            }
            Facing? face = null;
            if (u.IsAlive)
            {
                var nearest = battle.FoesOf(u).OrderBy(f => f.Position.ManhattanTo(u.Position)).FirstOrDefault();
                if (nearest != null) face = FacingExtensions.Toward(u.Position, nearest.Position, u.Facing);
            }
            if (!turn.IsOver) turn.End(face);
            return result;
        }

        /// <summary>
        /// Steps from every tile to the nearest standing unit of the other team. Water costs 2 and
        /// each height level past the first adds 1. Solid terrain and deep water are impassable.
        /// </summary>
        public static int[,] DistanceField(Battle battle, Team team)
        {
            var map = battle.Map;
            var d = new int[map.Width, map.Height];
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                    d[x, y] = int.MaxValue / 2;
            var queue = new List<GridPos>();
            foreach (var u in battle.Units)
            {
                if (!u.IsAlive || u.Team == team) continue;
                d[u.Position.X, u.Position.Y] = 0;
                queue.Add(u.Position);
            }
            while (queue.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < queue.Count; i++)
                    if (d[queue[i].X, queue[i].Y] < d[queue[bi].X, queue[bi].Y]) bi = i;
                var p = queue[bi];
                queue.RemoveAt(bi);
                foreach (var f in FacingExtensions.All)
                {
                    var n = p.Step(f);
                    if (!map.InBounds(n) || !map.TerrainAt(n).CanEnter(false)) continue;
                    int nd = d[p.X, p.Y] + map.TerrainAt(n).MoveCost(false)
                             + Math.Max(0, Math.Abs(map.HeightAt(n) - map.HeightAt(p)) - 1);
                    if (nd < d[n.X, n.Y])
                    {
                        d[n.X, n.Y] = nd;
                        queue.Add(n);
                    }
                }
            }
            return d;
        }
    }
}
