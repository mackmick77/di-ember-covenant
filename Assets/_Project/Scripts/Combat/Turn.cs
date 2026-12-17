using System;
using System.Collections.Generic;

namespace EmberCovenant.Combat
{
    /// <summary>
    /// One unit's turn: move and act once each, in either order. The move can be undone until the
    /// unit acts. <see cref="End"/> sets the final facing and pays CT (100 + delay if it acted, 75 if not).
    /// </summary>
    public sealed class Turn
    {
        private readonly Battle _battle;
        private GridPos _startPos;
        private Facing _startFacing;
        private int _delay;

        public BattleUnit Unit { get; }
        public bool HasMoved { get; private set; }
        public bool HasActed { get; private set; }
        public bool IsOver { get; private set; }
        /// <summary>True when this was an ember's countdown tick, which resolves at once.</summary>
        public bool WasEmberTick { get; private set; }

        internal Turn(Battle battle, BattleUnit unit)
        {
            _battle = battle;
            Unit = unit;
            _startPos = unit.Position;
            _startFacing = unit.Facing;
        }

        internal static Turn ForEmber(Battle battle, BattleUnit unit) =>
            new Turn(battle, unit) { IsOver = true, WasEmberTick = true };

        public bool CanMove => !IsOver && !HasMoved && Unit.IsAlive;
        public bool CanAct => !IsOver && !HasActed && Unit.IsAlive;
        public bool CanUndoMove => !IsOver && HasMoved && !HasActed;

        public Dictionary<GridPos, PathNode> ReachableTiles() =>
            CanMove ? _battle.ReachableTiles(Unit) : new Dictionary<GridPos, PathNode>();

        /// <summary>Moves to a reachable tile and returns the path for animation.</summary>
        public List<GridPos> Move(GridPos destination)
        {
            if (!CanMove) throw new InvalidOperationException($"{Unit.Name} can't move now.");
            if (!_battle.ReachableTiles(Unit).TryGetValue(destination, out var node))
                throw new InvalidOperationException($"{destination} is out of reach.");
            _startPos = Unit.Position;
            _startFacing = Unit.Facing;
            var path = node.Path();
            if (path.Count >= 2)
            {
                var last = path[path.Count - 1];
                Unit.Facing = FacingExtensions.Toward(path[path.Count - 2], last, Unit.Facing);
            }
            Unit.Position = destination;
            HasMoved = true;
            return path;
        }

        public void UndoMove()
        {
            if (!CanUndoMove) throw new InvalidOperationException("There is no move to undo.");
            Unit.Position = _startPos;
            Unit.Facing = _startFacing;
            HasMoved = false;
        }

        public ActionResult Act(string abilityId, GridPos target, IRandom rng)
        {
            if (!CanAct) throw new InvalidOperationException($"{Unit.Name} can't act now.");
            var result = _battle.Resolve(Unit, _battle.Ability(abilityId), target, rng);
            HasActed = true;
            _delay = result.Delay;
            return result;
        }

        /// <summary>Ends the turn facing <paramref name="facing"/>. Returns a vent burn, if any.</summary>
        public CombatEvent? End(Facing? facing = null)
        {
            if (IsOver) throw new InvalidOperationException("The turn is already over.");
            if (facing.HasValue && Unit.IsAlive) Unit.Facing = facing.Value;
            IsOver = true;
            return _battle.FinishTurn(Unit, HasActed, _delay);
        }
    }

    public enum CombatEventType
    {
        Damaged,
        Missed,
        Healed,
        Rekindled,
        BecameEmber,
        Crumbled,
        Countered,
        CounterMissed,
        Burned,
        /// <summary>Frost's Chill pushed the unit back on the timeline. Amount = CT removed.</summary>
        Chilled,
        /// <summary>Berserker's Bloodrush gave the unit CT back after a knockout. Amount = CT gained.</summary>
        Rushed,
    }

    /// <summary>Something that happened to a unit, for the battle log and for animation.</summary>
    public readonly struct CombatEvent
    {
        public readonly CombatEventType Type;
        public readonly BattleUnit Unit;
        public readonly int Amount;
        public readonly bool IsCrit;
        public readonly AttackDirection Direction;
        /// <summary>The countering unit, for counter events.</summary>
        public readonly BattleUnit Source;

        public CombatEvent(CombatEventType type, BattleUnit unit, int amount, bool isCrit = false,
            AttackDirection direction = AttackDirection.Front, BattleUnit source = null)
        {
            Type = type;
            Unit = unit;
            Amount = amount;
            IsCrit = isCrit;
            Direction = direction;
            Source = source;
        }

        public override string ToString() => $"{Type} {Unit?.Name} {Amount}{(IsCrit ? " (crit)" : "")}";
    }

    public sealed class ActionResult
    {
        private readonly List<CombatEvent> _events = new List<CombatEvent>();

        public BattleUnit User { get; }
        public AbilityDefinition Ability { get; }
        public GridPos Target { get; }
        public IReadOnlyList<CombatEvent> Events => _events;
        /// <summary>Extra CT the user pays at the end of the turn.</summary>
        public int Delay { get; internal set; }

        internal ActionResult(BattleUnit user, AbilityDefinition ability, GridPos target)
        {
            User = user;
            Ability = ability;
            Target = target;
        }

        internal void Add(CombatEvent e) => _events.Add(e);
    }
}
