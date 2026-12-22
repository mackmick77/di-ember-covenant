using System;
using System.Collections.Generic;
using System.Linq;

namespace EmberCovenant.Combat
{
    /// <summary>The result of <see cref="Battle.CheckRange"/>.</summary>
    public enum RangeCheck
    {
        InRange,
        /// <summary>Closer than the minimum or farther than the maximum range.</summary>
        OutOfReach,
        /// <summary>Melee can't reach more than 2 height levels up or down.</summary>
        TooSteep,
        /// <summary>Solid terrain (rocks, walls, fences, trees) can't be targeted.</summary>
        Rock,
        /// <summary>Within distance, but rocks, walls, trees or higher ground block the line.</summary>
        NoLineOfSight,
    }

    public enum BattleOutcome
    {
        InProgress,
        Victory,
        Defeat,
    }

    /// <summary>
    /// One battle's full state and rules: units, timeline, targeting, movement and outcome.
    /// Has no Unity dependencies, so the presentation layer drives it and NUnit tests it.
    /// Start a unit's turn with <see cref="BeginTurn"/> and use the returned <see cref="Turn"/>.
    /// </summary>
    public sealed class Battle
    {
        public const int ActionCost = 100;
        public const int WaitCost = 75;
        public const int ReadyCt = 100;
        public const double EpRegenFraction = 0.1;
        public const double VentBurnFraction = 0.12;

        private readonly List<BattleUnit> _units;
        private readonly IReadOnlyDictionary<string, AbilityDefinition> _abilities;

        public BattleMap Map { get; }
        public IReadOnlyList<BattleUnit> Units => _units;
        /// <summary>The party's shared consumables, by item id.</summary>
        public Dictionary<string, int> Bag { get; }
        /// <summary>Turns started so far, including ember ticks.</summary>
        public int TurnNumber { get; private set; }
        public BattleOutcome Outcome { get; private set; }

        public Battle(BattleMap map, IEnumerable<BattleUnit> units,
            IReadOnlyDictionary<string, AbilityDefinition> abilities, IDictionary<string, int> bag = null)
        {
            Map = map;
            _units = units.ToList();
            _abilities = abilities;
            Bag = bag == null ? new Dictionary<string, int>() : new Dictionary<string, int>(bag);
        }

        public AbilityDefinition Ability(string id) =>
            _abilities.TryGetValue(id, out var a) ? a : throw new KeyNotFoundException($"Unknown ability '{id}'.");

        public BattleUnit UnitAt(GridPos p) => _units.FirstOrDefault(u => !u.IsFaded && u.Position == p);

        public IEnumerable<BattleUnit> FoesOf(BattleUnit u) => _units.Where(o => o.IsAlive && o.IsEnemyOf(u));

        public bool IsNextToFoe(BattleUnit u, GridPos p) =>
            _units.Any(o => o.IsAlive && o.IsEnemyOf(u) && o.Position.ManhattanTo(p) == 1);

        // ---------- timeline ----------

        /// <summary>
        /// Ticks the timeline until a unit has 100 CT and returns it. Ties go to higher CT, then
        /// higher Speed, then lower id. Embers keep their place so their countdown advances.
        /// </summary>
        public BattleUnit NextActor()
        {
            var active = _units.Where(u => !u.IsFaded).ToList();
            if (active.Count == 0) throw new InvalidOperationException("No units left on the timeline.");
            if (active.All(u => u.Stats.Speed <= 0)) throw new InvalidOperationException("No unit has Speed above 0.");
            while (true)
            {
                var ready = active.Where(u => u.Ct >= ReadyCt).ToList();
                if (ready.Count > 0) return ready.OrderBy(u => u, TimelineOrder.Instance).First();
                foreach (var u in active) u.Ct += u.Stats.Speed;
            }
        }

        /// <summary>
        /// Predicts the next <paramref name="count"/> turns without changing state. Assumes every
        /// unit pays a plain 100 CT action. Pass the unit whose turn is in progress, if any.
        /// </summary>
        public List<BattleUnit> PredictTurnOrder(int count = 10, BattleUnit current = null)
        {
            var sim = _units.Where(u => !u.IsFaded)
                .Select(u => new SimUnit { Unit = u, Ct = u.Ct, Countdown = u.EmberCountdown }).ToList();
            var result = new List<BattleUnit>();

            void Spend(SimUnit s)
            {
                s.Ct -= ActionCost;
                if (s.Unit.IsEmber && --s.Countdown <= 0) sim.Remove(s);
            }

            if (current != null)
            {
                result.Add(current);
                var s = sim.FirstOrDefault(o => o.Unit == current);
                if (s != null) Spend(s);
            }
            int guard = 0;
            while (result.Count < count && sim.Count > 0 && guard++ < 5000)
            {
                var ready = sim.Where(o => o.Ct >= ReadyCt).ToList();
                if (ready.Count == 0)
                {
                    if (sim.All(o => o.Unit.Stats.Speed <= 0)) break;
                    foreach (var o in sim) o.Ct += o.Unit.Stats.Speed;
                    continue;
                }
                var next = ready.OrderByDescending(o => o.Ct).ThenByDescending(o => o.Unit.Stats.Speed)
                    .ThenBy(o => o.Unit.Id).First();
                result.Add(next.Unit);
                Spend(next);
            }
            return result;
        }

        private sealed class SimUnit
        {
            public BattleUnit Unit;
            public int Ct;
            public int Countdown;
        }

        private sealed class TimelineOrder : IComparer<BattleUnit>
        {
            public static readonly TimelineOrder Instance = new TimelineOrder();

            public int Compare(BattleUnit a, BattleUnit b)
            {
                int c = b.Ct.CompareTo(a.Ct);
                if (c != 0) return c;
                c = b.Stats.Speed.CompareTo(a.Stats.Speed);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            }
        }

        /// <summary>
        /// Starts <paramref name="unit"/>'s turn. An ember's turn resolves at once (countdown -1,
        /// fade at 0) and the returned turn is already over. A standing unit regains 10% EP and
        /// drops Shield Wall.
        /// </summary>
        public Turn BeginTurn(BattleUnit unit)
        {
            if (Outcome != BattleOutcome.InProgress) throw new InvalidOperationException("The battle is over.");
            if (unit.IsFaded) throw new InvalidOperationException($"{unit.Name} has left the battle.");
            TurnNumber++;
            if (unit.IsEmber)
            {
                unit.Ct -= ActionCost;
                unit.EmberCountdown--;
                if (unit.EmberCountdown <= 0) unit.IsFaded = true;
                UpdateOutcome();
                return Turn.ForEmber(this, unit);
            }
            unit.IsGuarding = false;
            unit.Ep = Math.Min(unit.MaxEp, unit.Ep + MathUtil.RoundHalfUp(unit.MaxEp * EpRegenFraction));
            return new Turn(this, unit);
        }

        // ---------- targeting ----------

        public bool InRange(BattleUnit u, AbilityDefinition ab, GridPos target) =>
            CheckRange(u, ab, target) == RangeCheck.InRange;

        /// <summary>
        /// Whether <paramref name="target"/> is in range of <paramref name="ab"/> from where
        /// <paramref name="u"/> stands, and if not, why. The UI uses this to show the whole range
        /// and to explain blocked tiles.
        /// </summary>
        public RangeCheck CheckRange(BattleUnit u, AbilityDefinition ab, GridPos target)
        {
            if (!Map.InBounds(target)) return RangeCheck.OutOfReach;
            int dist = u.Position.ManhattanTo(target);
            int dh = Map.HeightAt(u.Position) - Map.HeightAt(target);
            int max = MaxRangeFor(u, ab) + (ab.IsRangedWeapon ? Math.Max(0, dh) : 0);
            if (dist < ab.MinRange || dist > max) return RangeCheck.OutOfReach;
            if (ab.IsMelee && Math.Abs(dh) > 2) return RangeCheck.TooSteep;
            if (Map.TerrainAt(target).IsSolid()) return RangeCheck.Rock;
            if (ab.NeedsLineOfSight && dist > 1 && !Map.HasLineOfSight(u.Position, target)) return RangeCheck.NoLineOfSight;
            return RangeCheck.InRange;
        }

        public bool CanUse(BattleUnit u, AbilityDefinition ab)
        {
            if (ab.ItemId != null) return Bag.TryGetValue(ab.ItemId, out var n) && n > 0;
            return u.Ep >= EpCostFor(u, ab);
        }

        /// <summary>EP this unit pays for the ability, after talents. 0 for items.</summary>
        public int EpCostFor(BattleUnit u, AbilityDefinition ab)
        {
            if (ab.ItemId != null || ab.EpCost <= 0) return 0;
            var tw = u.Mods.For(ab.Id);
            double cost = Math.Max(0, ab.EpCost - tw.EpCostFlat) * (1 - tw.EpCostPct);
            return Math.Max(0, MathUtil.RoundHalfUp(cost));
        }

        /// <summary>Extra CT the unit pays after using the ability, after talents.</summary>
        public int DelayFor(BattleUnit u, AbilityDefinition ab) => Math.Max(0, ab.Delay - u.Mods.For(ab.Id).DelayReduction);

        /// <summary>The ability's max range for this unit, after talents (before the high-ground bonus).</summary>
        public int MaxRangeFor(BattleUnit u, AbilityDefinition ab) =>
            ab.Target == TargetKind.Self ? ab.MaxRange : ab.MaxRange + u.Mods.For(ab.Id).RangeBonus;

        public bool IsValidTarget(BattleUnit u, AbilityDefinition ab, GridPos target)
        {
            if (!InRange(u, ab, target)) return false;
            var d = UnitAt(target);
            switch (ab.Target)
            {
                case TargetKind.Self: return target == u.Position;
                case TargetKind.Foe: return d != null && d.IsAlive && d.IsEnemyOf(u);
                case TargetKind.Ally: return d != null && d.IsAlive && !d.IsEnemyOf(u);
                case TargetKind.Ember: return d != null && d.IsEmber && !d.IsEnemyOf(u);
                case TargetKind.Tile: return true;
                default: return false;
            }
        }

        public IEnumerable<GridPos> AreaOf(BattleUnit u, AbilityDefinition ab, GridPos target)
        {
            switch (ab.Shape)
            {
                case AreaShape.AroundUser:
                    return FacingExtensions.All.Select(f => u.Position.Step(f))
                        .Where(p => Map.InBounds(p) && Math.Abs(Map.HeightAt(p) - Map.HeightAt(u.Position)) <= 2);
                case AreaShape.Plus:
                    return new[] { target }.Concat(FacingExtensions.All.Select(f => target.Step(f))).Where(Map.InBounds);
                default:
                    return new[] { target };
            }
        }

        public List<BattleUnit> AffectedUnits(BattleUnit u, AbilityDefinition ab, GridPos target)
        {
            var hit = AreaOf(u, ab, target).Select(UnitAt).Where(x => x != null);
            if (ab.Shape == AreaShape.AroundUser) return hit.Where(d => d.IsAlive && d.IsEnemyOf(u)).ToList();
            if (ab.Kind == AbilityKind.Revive) return hit.Where(d => d.IsEmber).ToList();
            return hit.Where(d => d.IsAlive).ToList();
        }

        public ActionPreview? CounterPreview(BattleUnit attacker, AbilityDefinition ab, BattleUnit defender) =>
            CombatMath.CounterPreview(Map, attacker, ab, defender,
                defender.Class.Abilities.Count > 0 ? Ability(defender.Class.Abilities[0]) : null);

        // ---------- movement ----------

        /// <summary>
        /// Every tile <paramref name="u"/> can end its move on, with the path to it. Includes its own tile.
        /// Water costs 2 (not for fliers); climb up to Jump, drop up to Jump + 1; rocks, foes and embers
        /// block; allies can be passed through but not stopped on. Leaving a tile next to a foe ends the
        /// move unless the class ignores zone of control.
        /// </summary>
        public Dictionary<GridPos, PathNode> ReachableTiles(BattleUnit u)
        {
            int jump = u.Stats.Jump;
            var start = new PathNode(u.Position, u.Stats.Move, null, 0);
            var best = new Dictionary<GridPos, PathNode> { [u.Position] = start };
            var order = new List<GridPos> { u.Position };
            var queue = new List<PathNode> { start };
            while (queue.Count > 0)
            {
                // Same as the prototype: expand the node with the most move left.
                int bi = 0;
                for (int i = 1; i < queue.Count; i++) if (queue[i].MoveLeft > queue[bi].MoveLeft) bi = i;
                var c = queue[bi];
                queue.RemoveAt(bi);
                if (c.MoveLeft <= 0) continue;
                bool stops = !u.Class.IgnoresZoneOfControl && IsNextToFoe(u, c.Position);
                foreach (var f in FacingExtensions.All)
                {
                    var n = c.Position.Step(f);
                    if (!Map.InBounds(n)) continue;
                    var t = Map.TerrainAt(n);
                    if (!t.CanEnter(u.Class.Flies)) continue;
                    int cost = t.MoveCost(u.Class.Flies);
                    if (cost > c.MoveLeft) continue;
                    int up = Map.HeightAt(n) - Map.HeightAt(c.Position);
                    if (up > jump || -up > jump + 1) continue;
                    var o = UnitAt(n);
                    if (o != null && (o.IsEnemyOf(u) || o.IsDown)) continue;
                    int left = stops ? 0 : c.MoveLeft - cost;
                    if (best.TryGetValue(n, out var b) && b.MoveLeft >= left) continue;
                    var node = new PathNode(n, left, c, c.Cost + cost);
                    if (!best.ContainsKey(n)) order.Add(n);
                    best[n] = node;
                    queue.Add(node);
                }
            }
            var result = new Dictionary<GridPos, PathNode>();
            foreach (var p in order)
            {
                var o = UnitAt(p);
                if (o == null || o == u) result[p] = best[p];
            }
            return result;
        }

        // ---------- actions ----------

        /// <summary>
        /// Resolves an ability. Validates range, target and cost, turns the user toward the target,
        /// rolls hit, crit and damage, applies knockouts, then the counter. Returns what happened
        /// and the extra delay the user pays.
        /// </summary>
        internal ActionResult Resolve(BattleUnit u, AbilityDefinition ab, GridPos target, IRandom rng)
        {
            if (!u.IsAlive) throw new InvalidOperationException($"{u.Name} can't act.");
            if (!CanUse(u, ab)) throw new InvalidOperationException($"{u.Name} can't pay for {ab.Name}.");
            if (!IsValidTarget(u, ab, target)) throw new InvalidOperationException($"{ab.Name} can't target {target}.");

            if (ab.ItemId != null) Bag[ab.ItemId]--;
            else u.Ep -= EpCostFor(u, ab);
            u.Tally.Actions++;
            if (target != u.Position) u.Facing = FacingExtensions.Toward(u.Position, target, u.Facing);

            var targets = AffectedUnits(u, ab, target);
            var previews = targets.Select(d => (d, CombatMath.Preview(Map, u, ab, d))).ToList();
            var primary = UnitAt(target);
            var counter = primary != null && ab.Shape != AreaShape.Plus ? CounterPreview(u, ab, primary) : null;
            var result = new ActionResult(u, ab, target);
            int killsBefore = u.Tally.Kills;

            switch (ab.Kind)
            {
                case AbilityKind.Guard:
                    u.IsGuarding = true;
                    break;
                case AbilityKind.Revive:
                    foreach (var (d, _) in previews)
                    {
                        d.IsDown = false;
                        d.EmberCountdown = 0;
                        d.Hp = CombatMath.ReviveHp(d, u, ab);
                        u.Tally.Rekindles++;
                        result.Add(new CombatEvent(CombatEventType.Rekindled, d, d.Hp));
                    }
                    break;
                case AbilityKind.Heal:
                    var healed = new HashSet<BattleUnit>();
                    var rolls = new List<(BattleUnit unit, int roll)>();
                    foreach (var (d, o) in previews)
                    {
                        int roll = rng.Range(o.MinAmount, o.MaxAmount);
                        Heal(u, d, roll, result);
                        healed.Add(d);
                        rolls.Add((d, roll));
                    }
                    if (ab.ItemId == null) HealRipples(u, rolls, healed, result);
                    break;
                default:
                    foreach (var (d, o) in previews)
                    {
                        if (!d.IsAlive) continue;
                        if (rng.Percent() >= o.HitChance)
                        {
                            result.Add(new CombatEvent(CombatEventType.Missed, d, 0));
                            continue;
                        }
                        bool crit = rng.Percent() < o.CritChance;
                        int dmg = MathUtil.RoundHalfUp(rng.Range(o.MinAmount, o.MaxAmount) * (crit ? CombatMath.CritMultiplier : 1));
                        Damage(d, dmg, crit, o.Direction, result, u);
                        if (ab.Kind == AbilityKind.Magical && ab.ItemId == null && u.Mods.ChillCt > 0 && d.IsAlive)
                        {
                            int before = d.Ct;
                            d.Ct = Math.Max(0, d.Ct - u.Mods.ChillCt);
                            if (before > d.Ct) result.Add(new CombatEvent(CombatEventType.Chilled, d, before - d.Ct));
                        }
                    }
                    break;
            }

            if (counter.HasValue && primary.IsAlive && u.IsAlive)
            {
                var c = counter.Value;
                primary.Facing = FacingExtensions.Toward(primary.Position, u.Position, primary.Facing);
                if (rng.Percent() < c.HitChance)
                {
                    int dmg = rng.Range(c.MinAmount, c.MaxAmount);
                    result.Add(new CombatEvent(CombatEventType.Countered, u, dmg, source: primary));
                    Damage(u, dmg, false, AttackDirection.Front, result, primary, counter: true);
                }
                else result.Add(new CombatEvent(CombatEventType.CounterMissed, u, 0, source: primary));
            }

            int kills = u.Tally.Kills - killsBefore;
            if (kills > 0 && u.IsAlive && u.Mods.CtRefundOnKill > 0)
            {
                int refund = kills * u.Mods.CtRefundOnKill;
                u.Ct += refund;
                result.Add(new CombatEvent(CombatEventType.Rushed, u, refund));
            }

            UpdateOutcome();
            result.Delay = DelayFor(u, ab);
            return result;
        }

        private void Heal(BattleUnit healer, BattleUnit d, int amount, ActionResult result)
        {
            int v = Math.Max(0, Math.Min(d.MaxHp - d.Hp, amount));
            d.Hp += v;
            healer.Tally.HealingDone += v;
            result.Add(new CombatEvent(CombatEventType.Healed, d, v));
        }

        /// <summary>
        /// Mender's Healing Circle and Zealot's Purging Light: an ability heal also heals allies next to
        /// the target and burns foes next to it, for a fraction of the rolled heal.
        /// </summary>
        private void HealRipples(BattleUnit u, List<(BattleUnit unit, int roll)> rolls, HashSet<BattleUnit> healed, ActionResult result)
        {
            var m = u.Mods;
            if (m.HealSplashFraction <= 0 && m.HealSearFraction <= 0) return;
            foreach (var (d, roll) in rolls)
            {
                foreach (var f in FacingExtensions.All)
                {
                    var n = UnitAt(d.Position.Step(f));
                    if (n == null || !n.IsAlive) continue;
                    if (!n.IsEnemyOf(u) && m.HealSplashFraction > 0 && healed.Add(n))
                        Heal(u, n, MathUtil.RoundHalfUp(roll * m.HealSplashFraction), result);
                    else if (n.IsEnemyOf(u) && m.HealSearFraction > 0)
                        Damage(n, Math.Max(1, MathUtil.RoundHalfUp(roll * m.HealSearFraction)), false, AttackDirection.Front, result, u);
                }
            }
        }

        private void Damage(BattleUnit d, int amount, bool crit, AttackDirection dir, ActionResult result,
            BattleUnit source, bool counter = false)
        {
            int dealt = Math.Min(d.Hp, amount);
            d.Hp -= dealt;
            if (source != null && source.IsEnemyOf(d)) source.Tally.DamageDealt += dealt;
            if (!counter) result.Add(new CombatEvent(CombatEventType.Damaged, d, amount, crit, dir));
            if (d.Hp > 0) return;
            d.IsDown = true;
            d.IsGuarding = false;
            if (source != null && source.IsEnemyOf(d)) source.Tally.Kills++;
            if (d.Team == Team.Heroes)
            {
                d.EmberCountdown = BattleUnit.EmberTurns + EmberWatchBonus(d);
                result.Add(new CombatEvent(CombatEventType.BecameEmber, d, d.EmberCountdown));
            }
            else
            {
                d.IsFaded = true;
                result.Add(new CombatEvent(CombatEventType.Crumbled, d, 0));
            }
        }

        /// <summary>Ashkeeper's Ember Watch: extra ember turns if a standing ally with the talent is close enough.</summary>
        public int EmberWatchBonus(BattleUnit fallen) =>
            _units.Where(o => o != fallen && o.IsAlive && !o.IsEnemyOf(fallen) && o.Mods.EmberWatchTurns > 0
                              && o.Position.ManhattanTo(fallen.Position) <= o.Mods.EmberWatchRadius)
                .Select(o => o.Mods.EmberWatchTurns).DefaultIfEmpty(0).Max();

        /// <summary>Applies end-of-turn terrain and pays CT. Called by <see cref="Turn.End"/>.</summary>
        internal CombatEvent? FinishTurn(BattleUnit u, bool acted, int delay)
        {
            CombatEvent? burn = null;
            if (u.IsAlive && u.Team == Team.Heroes && Map.TerrainAt(u.Position) == Terrain.EmberVent)
            {
                int n = MathUtil.RoundHalfUp(u.MaxHp * VentBurnFraction);
                var r = new ActionResult(u, null, u.Position);
                Damage(u, n, false, AttackDirection.Front, r, null);
                burn = new CombatEvent(CombatEventType.Burned, u, n);
            }
            u.Ct -= acted ? ActionCost + delay : WaitCost;
            UpdateOutcome();
            return burn;
        }

        /// <summary>
        /// Testing aid: every standing enemy crumbles and the battle ends in victory. No hero gets
        /// knockout credit, so heroes earn the victory XP plus whatever they did before.
        /// </summary>
        public void ForceVictory()
        {
            if (Outcome != BattleOutcome.InProgress) throw new InvalidOperationException("The battle is over.");
            foreach (var u in _units.Where(x => x.Team == Team.Enemies && !x.IsFaded))
            {
                u.Hp = 0;
                u.IsDown = true;
                u.IsFaded = true;
                u.IsGuarding = false;
            }
            Outcome = BattleOutcome.Victory;
        }

        private void UpdateOutcome()
        {
            if (Outcome != BattleOutcome.InProgress) return;
            if (!_units.Any(u => u.Team == Team.Enemies && u.IsAlive)) Outcome = BattleOutcome.Victory;
            else if (!_units.Any(u => u.Team == Team.Heroes && u.IsAlive)) Outcome = BattleOutcome.Defeat;
        }
    }

    /// <summary>A reachable tile and the step it came from. Walk <see cref="Path"/> to animate the move.</summary>
    public sealed class PathNode
    {
        public GridPos Position { get; }
        public int MoveLeft { get; }
        public PathNode Previous { get; }
        /// <summary>Move points spent to get here.</summary>
        public int Cost { get; }

        public PathNode(GridPos position, int moveLeft, PathNode previous, int cost)
        {
            Position = position;
            MoveLeft = moveLeft;
            Previous = previous;
            Cost = cost;
        }

        public List<GridPos> Path()
        {
            var p = new List<GridPos>();
            for (var n = this; n != null; n = n.Previous) p.Insert(0, n.Position);
            return p;
        }
    }
}
