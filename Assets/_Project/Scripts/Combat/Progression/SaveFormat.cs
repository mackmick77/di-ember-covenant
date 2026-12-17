using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>
    /// Reads and writes <see cref="PartyProgress"/> as plain text, so a save can be opened and fixed in
    /// any text editor and needs no JSON library. The presentation layer decides where the file lives.
    /// <code>
    /// version=1
    /// battles=3
    /// victories=2
    ///
    /// [hero wren]
    /// name=Wren
    /// class=warrior
    /// level=2
    /// xp=35
    /// gains=9,2,2,0,1,2,1,0,0,0
    /// classLevel.warrior=3
    /// classXp.warrior=20
    /// talent.warrior.bulwark=2
    /// </code>
    /// Unknown keys are ignored, so older builds can read newer saves.
    /// </summary>
    public static class SaveFormat
    {
        public const int Version = 1;

        public static string Write(PartyProgress party)
        {
            var sb = new StringBuilder();
            sb.Append("# Ember Covenant save. Safe to edit; delete the file to start over.\n");
            sb.Append($"version={Version}\n");
            sb.Append($"battles={party.BattlesFought}\n");
            sb.Append($"victories={party.Victories}\n");
            foreach (var h in party.Heroes)
            {
                sb.Append($"\n[hero {h.Id}]\n");
                sb.Append($"name={h.Name}\n");
                sb.Append($"class={h.ClassId}\n");
                sb.Append($"level={h.Level}\n");
                sb.Append($"xp={h.Xp}\n");
                var g = h.Gains;
                sb.Append("gains=").Append(string.Join(",", new[]
                {
                    g.MaxHp, g.MaxEp, g.Strength, g.Intellect, g.Spirit, g.Toughness, g.Agility, g.Move, g.Jump, g.Speed,
                }.Select(Num))).Append('\n');
                foreach (var kv in h.ClassLevels.OrderBy(k => k.Key, StringComparer.Ordinal)) sb.Append($"classLevel.{kv.Key}={Num(kv.Value)}\n");
                foreach (var kv in h.ClassXp.OrderBy(k => k.Key, StringComparer.Ordinal)) sb.Append($"classXp.{kv.Key}={Num(kv.Value)}\n");
                foreach (var kv in h.Talents.Where(k => k.Value > 0).OrderBy(k => k.Key, StringComparer.Ordinal))
                    sb.Append($"talent.{kv.Key}={Num(kv.Value)}\n");
            }
            return sb.ToString();
        }

        /// <summary>
        /// Parses a save. Missing prototype heroes are added at level 1. Throws <see cref="FormatException"/>
        /// on a save it can't make sense of, so the caller can keep a backup and start fresh.
        /// </summary>
        public static PartyProgress Read(string text)
        {
            var party = new PartyProgress();
            HeroRecord hero = null;
            int lineNo = 0;
            foreach (var raw in (text ?? "").Split('\n'))
            {
                lineNo++;
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                if (line.StartsWith("[hero ") && line.EndsWith("]"))
                {
                    var id = line.Substring(6, line.Length - 7).Trim();
                    if (id.Length == 0) throw new FormatException($"Line {lineNo}: hero section without an id.");
                    hero = party.Find(id);
                    if (hero == null)
                    {
                        hero = new HeroRecord(id, id, null);
                        party.Heroes.Add(hero);
                    }
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) throw new FormatException($"Line {lineNo}: expected key=value, got '{line}'.");
                string key = line.Substring(0, eq).Trim(), value = line.Substring(eq + 1).Trim();

                if (hero == null)
                {
                    switch (key)
                    {
                        case "version": Int(value, lineNo); break; // newer versions: read what we know
                        case "battles": party.BattlesFought = Int(value, lineNo); break;
                        case "victories": party.Victories = Int(value, lineNo); break;
                    }
                    continue;
                }

                switch (key)
                {
                    case "name": hero.Name = value; break;
                    case "class": hero.ClassId = value; break;
                    case "level": hero.Level = Math.Max(1, Math.Min(Leveling.MaxCharacterLevel, Int(value, lineNo))); break;
                    case "xp": hero.Xp = Math.Max(0, Int(value, lineNo)); break;
                    case "gains":
                        var p = value.Split(',').Select(v => Int(v.Trim(), lineNo)).ToList();
                        while (p.Count < 10) p.Add(0);
                        hero.Gains = new UnitStats(p[0], p[1], p[2], p[3], p[4], p[5], p[6], p[7], p[8], p[9]);
                        break;
                    default:
                        if (key.StartsWith("classLevel."))
                            hero.ClassLevels[key.Substring(11)] = Math.Max(1, Math.Min(Leveling.MaxClassLevel, Int(value, lineNo)));
                        else if (key.StartsWith("classXp."))
                            hero.ClassXp[key.Substring(8)] = Math.Max(0, Int(value, lineNo));
                        else if (key.StartsWith("talent."))
                        {
                            int r = Int(value, lineNo);
                            if (r > 0) hero.Talents[key.Substring(7)] = r;
                        }
                        break;
                }
            }

            foreach (var h in party.Heroes)
                if (string.IsNullOrEmpty(h.ClassId) || !Content.PrototypeContent.Classes.ContainsKey(h.ClassId))
                    throw new FormatException($"Hero '{h.Id}' has an unknown class '{h.ClassId}'.");
            party.AddMissingStartingHeroes();
            return party;
        }

        private static string Num(int v) => v.ToString(CultureInfo.InvariantCulture);

        private static int Int(string s, int lineNo) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
                ? v
                : throw new FormatException($"Line {lineNo}: '{s}' is not a whole number.");
    }
}
