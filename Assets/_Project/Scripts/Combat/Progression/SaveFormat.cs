using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Crafting;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>
    /// Reads and writes <see cref="PartyProgress"/> as plain text, so a save can be opened and fixed in
    /// any text editor and needs no JSON library. The presentation layer decides where the file lives.
    /// <code>
    /// version=2
    /// battles=3
    /// victories=2
    /// material.iron=4
    /// item.tonic=2
    /// crafter.hilde.level=2
    /// crafter.hilde.xp=5
    /// gear=ironsword|1|normal|keen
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
    /// wears=ironplate|2|masterwork|vital
    /// </code>
    /// Gear is recipe|modifier slots|normal or masterwork|modifiers. Version 1 saves (before the town)
    /// get a fresh town. Unknown keys are ignored, so older builds can read newer saves.
    /// </summary>
    public static class SaveFormat
    {
        public const int Version = 2;

        public static string Write(PartyProgress party)
        {
            var sb = new StringBuilder();
            sb.Append("# Ember Covenant save. Safe to edit; delete the file to start over.\n");
            sb.Append($"version={Version}\n");
            sb.Append($"battles={party.BattlesFought}\n");
            sb.Append($"victories={party.Victories}\n");
            var town = party.Town;
            foreach (var id in PrototypeCrafting.Materials.Keys.Where(m => town.MaterialCount(m) > 0))
                sb.Append($"material.{id}={Num(town.MaterialCount(id))}\n");
            foreach (var kv in town.Items.Where(k => k.Value > 0).OrderBy(k => k.Key, StringComparer.Ordinal))
                sb.Append($"item.{kv.Key}={Num(kv.Value)}\n");
            foreach (var c in town.Crafters)
                sb.Append($"crafter.{c.Id}.level={Num(c.Level)}\ncrafter.{c.Id}.xp={Num(c.Xp)}\n");
            foreach (var g in town.Armory) sb.Append($"gear={WriteGear(g)}\n");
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
                foreach (var kv in h.Gear.OrderBy(k => k.Key)) sb.Append($"wears={WriteGear(kv.Value)}\n");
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
            int version = 0;
            var worn = new List<(HeroRecord hero, GearItem item)>();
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
                        case "version": version = Int(value, lineNo); break; // newer versions: read what we know
                        case "battles": party.BattlesFought = Int(value, lineNo); break;
                        case "victories": party.Victories = Int(value, lineNo); break;
                        case "gear":
                            var spare = ReadGear(value, lineNo);
                            if (spare != null) party.Town.Armory.Add(spare);
                            break;
                        default: ReadTownKey(party.Town, key, value, lineNo); break;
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
                    case "wears":
                        var item = ReadGear(value, lineNo);
                        if (item != null) worn.Add((hero, item));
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
            // Gear a hero can't wear (hand-edited saves) goes to the armory instead of getting lost.
            foreach (var (h, item) in worn)
                if (item.FitsClass(h.ClassId) && !h.Gear.ContainsKey(item.Slot)) h.Gear[item.Slot] = item;
                else party.Town.Armory.Add(item);
            if (version < 2) party.Town = TownState.NewTown();
            party.AddMissingStartingHeroes();
            return party;
        }

        private static void ReadTownKey(TownState town, string key, string value, int lineNo)
        {
            var parts = key.Split('.');
            if (parts.Length == 2 && parts[0] == "material" && PrototypeCrafting.Materials.ContainsKey(parts[1]))
                town.Materials[parts[1]] = Math.Max(0, Int(value, lineNo));
            else if (parts.Length == 2 && parts[0] == "item" && PrototypeContent.Abilities.TryGetValue(parts[1], out var ab) && ab.ItemId != null)
                town.Items[parts[1]] = Math.Max(0, Int(value, lineNo));
            else if (parts.Length == 3 && parts[0] == "crafter" && PrototypeCrafting.Crafters.ContainsKey(parts[1]))
            {
                var c = town.Crafter(parts[1]);
                if (parts[2] == "level") c.Level = Math.Max(1, Math.Min(Workshop.MaxCrafterLevel, Int(value, lineNo)));
                else if (parts[2] == "xp") c.Xp = Math.Max(0, Int(value, lineNo));
            }
        }

        private static string WriteGear(GearItem g) =>
            $"{g.RecipeId}|{Num(g.ModifierSlots)}|{(g.IsMasterwork ? "masterwork" : "normal")}|{string.Join(",", g.Modifiers)}";

        /// <summary>Null for gear this build doesn't know. Unknown or misplaced modifiers are dropped.</summary>
        private static GearItem ReadGear(string value, int lineNo)
        {
            var p = value.Split('|');
            if (p.Length < 2) throw new FormatException($"Line {lineNo}: '{value}' is not a piece of gear.");
            int slots = Math.Max(0, Math.Min(5, Int(p[1].Trim(), lineNo)));
            if (!PrototypeCrafting.Recipes.TryGetValue(p[0].Trim(), out var r) || !r.IsGear) return null;
            var mods = (p.Length > 3 ? p[3] : "").Split(',').Select(m => m.Trim())
                .Where(m => PrototypeCrafting.Modifiers.TryGetValue(m, out var d) && d.Slot == r.Slot).Distinct().Take(slots);
            return new GearItem(r.Id, slots, p.Length > 2 && p[2].Trim() == "masterwork", mods);
        }

        private static string Num(int v) => v.ToString(CultureInfo.InvariantCulture);

        private static int Int(string s, int lineNo) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
                ? v
                : throw new FormatException($"Line {lineNo}: '{s}' is not a whole number.");
    }
}
