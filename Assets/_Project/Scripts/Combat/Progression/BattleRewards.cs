using System;
using System.Collections.Generic;
using System.Linq;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>One line of a hero's XP breakdown on the results screen, e.g. "2 knockouts: +24".</summary>
    public readonly struct XpLine
    {
        public readonly string Label;
        public readonly int Xp;

        public XpLine(string label, int xp)
        {
            Label = label;
            Xp = xp;
        }

        public override string ToString() => $"{Label}: +{Xp}";
    }

    /// <summary>What one hero got from a battle, with before and after values for the results screen.</summary>
    public sealed class HeroReward
    {
        public string HeroId { get; internal set; }
        public string Name { get; internal set; }
        public string ClassId { get; internal set; }
        public List<XpLine> Lines { get; } = new List<XpLine>();
        public int Xp { get; internal set; }
        /// <summary>The hero's ember faded during the battle (half XP).</summary>
        public bool Faded { get; internal set; }

        public int LevelBefore { get; internal set; }
        public int LevelAfter { get; internal set; }
        public int ClassLevelBefore { get; internal set; }
        public int ClassLevelAfter { get; internal set; }
        public UnitStats StatsBefore { get; internal set; }
        public UnitStats StatsAfter { get; internal set; }
        public int TalentPointsGained { get; internal set; }
        /// <summary>Unspent talent points after this battle, including older ones.</summary>
        public int UnspentPoints { get; internal set; }

        public bool LeveledUp => LevelAfter > LevelBefore;
        public bool ClassLeveledUp => ClassLevelAfter > ClassLevelBefore;
    }

    public sealed class BattleReport
    {
        public BattleOutcome Outcome { get; internal set; }
        public int Turns { get; internal set; }
        public List<HeroReward> Heroes { get; } = new List<HeroReward>();
    }

    /// <summary>
    /// Battle XP (placeholder numbers). Every hero who fought gets the outcome XP (a loss still pays,
    /// as the GDD says XP is kept on defeat) plus XP for what they did. A hero whose ember faded gets half.
    /// </summary>
    public static class BattleRewards
    {
        public const int VictoryXp = 60;
        public const int DefeatXp = 25;
        public const int XpPerKill = 12;
        public const int DamagePerXp = 10;
        public const int HealingPerXp = 5;
        public const int XpPerRekindle = 15;

        public static List<XpLine> XpFor(BattleUnit u, BattleOutcome outcome)
        {
            var t = u.Tally;
            var lines = new List<XpLine>
            {
                outcome == BattleOutcome.Victory ? new XpLine("Victory", VictoryXp) : new XpLine("Fought (defeat)", DefeatXp),
            };
            if (t.Kills > 0) lines.Add(new XpLine($"{t.Kills} knockout{(t.Kills > 1 ? "s" : "")}", t.Kills * XpPerKill));
            if (t.DamageDealt >= DamagePerXp) lines.Add(new XpLine($"{t.DamageDealt} damage dealt", t.DamageDealt / DamagePerXp));
            if (t.HealingDone >= HealingPerXp) lines.Add(new XpLine($"{t.HealingDone} HP healed", t.HealingDone / HealingPerXp));
            if (t.Rekindles > 0) lines.Add(new XpLine($"{t.Rekindles} rekindle{(t.Rekindles > 1 ? "s" : "")}", t.Rekindles * XpPerRekindle));
            if (u.IsFaded)
            {
                int total = lines.Sum(l => l.Xp);
                lines.Add(new XpLine("Ember faded (half XP)", -(total - total / 2)));
            }
            return lines;
        }

        /// <summary>
        /// Awards XP to every hero in a finished battle and updates the party (levels, stats,
        /// battle counts). Heroes without a saved record are skipped. Save the party afterwards.
        /// </summary>
        public static BattleReport Award(PartyProgress party, Battle battle)
        {
            if (battle.Outcome == BattleOutcome.InProgress) throw new InvalidOperationException("The battle isn't over.");
            var report = new BattleReport { Outcome = battle.Outcome, Turns = battle.TurnNumber };
            foreach (var u in battle.Units.Where(x => x.Team == Team.Heroes && x.HeroId != null))
            {
                var h = party.Find(u.HeroId);
                if (h == null) continue;
                var tree = PrototypeTalents.TreeFor(h.ClassId);
                var r = new HeroReward
                {
                    HeroId = h.Id, Name = h.Name, ClassId = h.ClassId, Faded = u.IsFaded,
                    LevelBefore = h.Level, ClassLevelBefore = h.ActiveClassLevel, StatsBefore = HeroFactory.BattleStats(h),
                };
                r.Lines.AddRange(XpFor(u, battle.Outcome));
                r.Xp = Math.Max(0, r.Lines.Sum(l => l.Xp));
                var up = Leveling.GainXp(h, r.Xp);
                r.LevelAfter = h.Level;
                r.ClassLevelAfter = h.ActiveClassLevel;
                r.StatsAfter = HeroFactory.BattleStats(h);
                r.TalentPointsGained = up.TalentPoints;
                r.UnspentPoints = TalentRules.PointsAvailable(h, tree);
                report.Heroes.Add(r);
            }
            party.BattlesFought++;
            if (battle.Outcome == BattleOutcome.Victory) party.Victories++;
            return report;
        }
    }
}
