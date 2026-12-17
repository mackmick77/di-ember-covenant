using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Progression;

namespace EmberCovenant.Combat.Tests
{
    /// <summary>Predictable dice: returns queued values, then the fallbacks.</summary>
    internal sealed class ScriptedRandom : IRandom
    {
        private readonly Queue<double> _percents;
        private readonly double _fallbackPercent;
        private readonly bool _rangeMax;

        /// <param name="percents">Rolls for hit/crit checks, in order.</param>
        /// <param name="fallbackPercent">Used once the queue is empty.</param>
        /// <param name="rangeMax">Damage and heal rolls return the max instead of the min.</param>
        public ScriptedRandom(IEnumerable<double> percents = null, double fallbackPercent = 0, bool rangeMax = false)
        {
            _percents = new Queue<double>(percents ?? Enumerable.Empty<double>());
            _fallbackPercent = fallbackPercent;
            _rangeMax = rangeMax;
        }

        public int Range(int min, int max) => _rangeMax ? max : min;
        public double Percent() => _percents.Count > 0 ? _percents.Dequeue() : _fallbackPercent;
    }

    internal static class TestBattles
    {
        public static ClassDefinition Cls(string id) => PrototypeContent.Classes[id];

        public static BattleMap Flat(int w = 8, int h = 8)
        {
            var hr = Enumerable.Repeat(new string('0', w), h).ToArray();
            var tr = Enumerable.Repeat(new string('.', w), h).ToArray();
            return BattleMap.FromRows(hr, tr);
        }

        public static Battle Make(BattleMap map, params BattleUnit[] units) =>
            new Battle(map, units, PrototypeContent.Abilities,
                new Dictionary<string, int> { [PrototypeContent.KindlingDraught] = 2, [PrototypeContent.HealingTonic] = 2 });

        public static BattleUnit Hero(int id, string cls, int x, int y, Facing f = Facing.North) =>
            new BattleUnit(id, cls, Team.Heroes, Cls(cls), new GridPos(x, y), f);

        /// <summary>A saved hero at class level 20 (19 points) with the given talent ranks, e.g. ("warrior.bulwark", 2).</summary>
        public static HeroRecord Record(string cls, params (string id, int rank)[] talents)
        {
            var h = new HeroRecord(cls, cls, cls);
            h.ClassLevels[cls] = Leveling.MaxClassLevel;
            foreach (var (id, rank) in talents) h.Talents[id] = rank;
            return h;
        }

        /// <summary>A hero unit built from a saved record, so its talents are active.</summary>
        public static BattleUnit Talented(int id, string cls, int x, int y, Facing f, params (string id, int rank)[] talents) =>
            HeroFactory.Create(Record(cls, talents), id, Team.Heroes, new GridPos(x, y), f);

        public static BattleUnit Foe(int id, string cls, int x, int y, Facing f = Facing.South) =>
            new BattleUnit(id, cls, Team.Enemies, Cls(cls), new GridPos(x, y), f);
    }
}
