using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Crafting;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>
    /// One hero's saved progress between battles: character level, class levels, stat gains,
    /// talents and gear. Battles never change it directly; <see cref="BattleRewards.Award"/> does, afterwards.
    /// </summary>
    public sealed class HeroRecord
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>The active class.</summary>
        public string ClassId { get; set; }

        /// <summary>Character level, 1-50. Raises stats along the active class's growth.</summary>
        public int Level { get; set; } = 1;
        /// <summary>XP toward the next character level.</summary>
        public int Xp { get; set; }

        /// <summary>Class level per class id (missing = 1). Each level from 2 gives a talent point.</summary>
        public Dictionary<string, int> ClassLevels { get; } = new Dictionary<string, int>();
        /// <summary>XP toward the next class level, per class id.</summary>
        public Dictionary<string, int> ClassXp { get; } = new Dictionary<string, int>();

        /// <summary>Stats gained from character levels so far, added to the class base.</summary>
        public UnitStats Gains { get; set; }

        /// <summary>Learned talent ranks by talent id (ids are unique across all classes).</summary>
        public Dictionary<string, int> Talents { get; } = new Dictionary<string, int>();

        /// <summary>What the hero wears, per slot. Change it through <see cref="Equipment"/>.</summary>
        public Dictionary<GearSlot, GearItem> Gear { get; } = new Dictionary<GearSlot, GearItem>();

        public HeroRecord(string id, string name, string classId)
        {
            Id = id;
            Name = name;
            ClassId = classId;
        }

        public int ClassLevel(string classId) => ClassLevels.TryGetValue(classId, out var l) ? l : 1;
        public int ClassXpOf(string classId) => ClassXp.TryGetValue(classId, out var x) ? x : 0;
        public int ActiveClassLevel => ClassLevel(ClassId);
        public int TalentRank(string talentId) => Talents.TryGetValue(talentId, out var r) ? r : 0;

        /// <summary>Class level 15 counts as mastered (GDD).</summary>
        public bool HasMastered(string classId) => ClassLevel(classId) >= Leveling.MasteryClassLevel;

        public HeroRecord Clone()
        {
            var c = new HeroRecord(Id, Name, ClassId) { Level = Level, Xp = Xp, Gains = Gains };
            foreach (var kv in ClassLevels) c.ClassLevels[kv.Key] = kv.Value;
            foreach (var kv in ClassXp) c.ClassXp[kv.Key] = kv.Value;
            foreach (var kv in Talents) c.Talents[kv.Key] = kv.Value;
            foreach (var kv in Gear) c.Gear[kv.Key] = kv.Value.Clone();
            return c;
        }
    }

    /// <summary>The whole saved game: every hero's record, the town and a few battle counts.</summary>
    public sealed class PartyProgress
    {
        public List<HeroRecord> Heroes { get; } = new List<HeroRecord>();
        public int BattlesFought { get; set; }
        public int Victories { get; set; }
        public TownState Town { get; set; } = new TownState();

        public HeroRecord Find(string heroId) => Heroes.FirstOrDefault(h => h.Id == heroId);

        /// <summary>A new game: the 4 prototype heroes at level 1 with no talents, and a fresh town.</summary>
        public static PartyProgress NewGame()
        {
            var p = new PartyProgress { Town = TownState.NewTown() };
            p.AddMissingStartingHeroes();
            return p;
        }

        /// <summary>Adds any prototype hero the save doesn't have yet (older or hand-edited saves).</summary>
        public void AddMissingStartingHeroes()
        {
            foreach (var (id, name, classId, _, _) in Content.PrototypeContent.StartingHeroes)
                if (Find(id) == null) Heroes.Add(new HeroRecord(id, name, classId));
        }

        public PartyProgress Clone()
        {
            var p = new PartyProgress { BattlesFought = BattlesFought, Victories = Victories, Town = Town.Clone() };
            foreach (var h in Heroes) p.Heroes.Add(h.Clone());
            return p;
        }
    }
}
