using System;
using System.Collections.Generic;

namespace EmberCovenant.Combat.Progression
{
    /// <summary>
    /// Talent trees for the 4 prototype classes, from the GDD's sample trees (Warrior, Priest) and
    /// branch summaries (Mage, Rogue). Tiers 1-3 work in battle. Tier 4 and the capstones are shown
    /// with their GDD text but can't be learned yet; most need systems that don't exist yet
    /// (status effects, weapons, Weakened, once-per-battle powers). Where a GDD tier 1-3 talent
    /// needs one of those systems, the node is a simpler stand-in with the same intent (noted below).
    /// All numbers are placeholders.
    /// </summary>
    public static class PrototypeTalents
    {
        public static IReadOnlyDictionary<string, TalentTree> Trees { get; } = Build();

        public static TalentTree TreeFor(string classId) => Trees.TryGetValue(classId, out var t) ? t : null;

        private static string Pct(double v) => $"{Math.Round(v * 100)}%";

        private static Dictionary<string, TalentTree> Build()
        {
            var d = new Dictionary<string, TalentTree>();
            foreach (var t in new[] { Warrior(), Priest(), Mage(), Rogue() }) d[t.ClassId] = t;
            return d;
        }

        private static TalentNode N(string cls, string id, string name, int tier, Func<int, string> effect,
            Action<UnitModifiers, int> apply) =>
            new TalentNode($"{cls}.{id}", name, tier, TalentRules.TierMaxRank[tier - 1], effect, apply);

        private static TalentNode Planned(string cls, string id, string name, int tier, string text) =>
            new TalentNode($"{cls}.{id}", name, tier, TalentRules.TierMaxRank[tier - 1], r => text, null);

        // ---------------- Warrior ----------------

        private static TalentTree Warrior()
        {
            const string c = "warrior";
            return new TalentTree(c,
                new TalentBranch("guardian", "Guardian", "protect",
                    N(c, "bulwark", "Bulwark", 1, r => $"+{Pct(0.05 * r)} Toughness and max HP",
                        (m, r) => { m.ToughnessPct += 0.05 * r; m.MaxHpPct += 0.05 * r; }),
                    // GDD tier 2 is Intercept (needs reactions); stand-in strengthens Shield Wall.
                    N(c, "steadfast", "Steadfast", 2, r => $"Shield Wall blocks {Pct(0.4 + 0.08 * r)} of damage (base 40%)",
                        (m, r) => m.GuardReduction += 0.08 * r),
                    // GDD tier 3 protects allies from back attacks (needs auras); stand-in reduces damage taken.
                    N(c, "holdtheline", "Hold the Line", 3, r => $"Take {Pct(0.04 * r)} less damage from every attack",
                        (m, r) => m.DamageTakenReduction += 0.04 * r),
                    Planned(c, "taunt", "Taunt", 4, "Taunt aura, 2 tiles (not in this build)"),
                    Planned(c, "laststand", "Last Stand", 5, "Can't fall below 1 HP for 2 turns, once per battle (not in this build)")),
                new TalentBranch("berserker", "Berserker", "damage",
                    N(c, "bloodlust", "Bloodlust", 1, r => $"+{Pct(0.02 * r)} damage for every 10% of HP you're missing",
                        (m, r) => m.DamagePerMissingTenth += 0.02 * r),
                    // GDD: "a kill refunds 50% delay". Warriors have no delayed abilities, so the refund is CT.
                    N(c, "bloodrush", "Bloodrush", 2, r => $"Each knockout gives back {15 * r} CT, so you act sooner",
                        (m, r) => m.CtRefundOnKill += 15 * r),
                    // GDD tier 3 ignores Weakened (not built); stand-in rewards fighting hurt.
                    N(c, "frenzy", "Frenzy", 3, r => $"Below 50% HP: +{5 * r} hit and +{Pct(0.05 * r)} damage",
                        (m, r) => { m.LowHpHitBonus += 5 * r; m.LowHpDamagePct += 0.05 * r; }),
                    Planned(c, "rend", "Rending Cleave", 4, "Cleave crits apply Bleed (not in this build)"),
                    Planned(c, "unchained", "Unchained", 5, "Act twice this turn, then skip the next (not in this build)")),
                new TalentBranch("weaponmaster", "Weaponmaster", "versatility",
                    // GDD tier 1 swaps weapons (no weapons yet); stand-in is accuracy.
                    N(c, "drilled", "Drilled", 1, r => $"+{4 * r} hit with every attack",
                        (m, r) => m.HitBonus += 4 * r),
                    N(c, "riposte", "Riposte", 2, r => $"Counters deal {Pct(0.75 + 0.1 * r)} damage (base 75%)",
                        (m, r) => m.CounterBonus += 0.1 * r),
                    // GDD: axes cleave adjacent tiles. Cleave already does; this makes it stronger and cheaper.
                    N(c, "sweepingarc", "Sweeping Arc", 3, r => $"Cleave: +{Pct(0.08 * r)} damage and costs {r} less EP",
                        (m, r) => { var t = m.Tweak("cleave"); t.DamagePct += 0.08 * r; t.EpCostFlat += r; }),
                    Planned(c, "perfectform", "Perfect Form", 4, "First attack each battle always hits (not in this build)"),
                    Planned(c, "arsenal", "Arsenal", 5, "Carry and use two weapon sets in one turn (not in this build)")));
        }

        // ---------------- Priest ----------------

        private static TalentTree Priest()
        {
            const string c = "priest";
            return new TalentTree(c,
                new TalentBranch("mender", "Mender", "healing",
                    N(c, "gentlehands", "Gentle Hands", 1, r => $"+{Pct(0.05 * r)} healing from Mend",
                        (m, r) => m.HealingPct += 0.05 * r),
                    // GDD tier 2 cleanses debuffs (none exist yet); stand-in makes Mend cheaper.
                    N(c, "swiftmend", "Swift Mend", 2, r => $"Mend costs {2 * r} less EP",
                        (m, r) => m.Tweak("mend").EpCostFlat += 2 * r),
                    N(c, "healingcircle", "Healing Circle", 3, r => $"Mend also heals allies next to the target for {Pct(0.2 * r)} of the heal",
                        (m, r) => m.HealSplashFraction += 0.2 * r),
                    Planned(c, "overheal", "Overheal", 4, "Overheal becomes a shield (not in this build)"),
                    Planned(c, "sanctuary", "Sanctuary", 5, "Area heal over 3 turns, once per battle (not in this build)")),
                new TalentBranch("zealot", "Zealot", "holy damage",
                    // GDD: "Smite scales with Spirit". It already does in the prototype, so this adds damage.
                    N(c, "fervor", "Fervor", 1, r => $"Smite and Mace: +{Pct(0.06 * r)} damage",
                        (m, r) => { m.Tweak("smite").DamagePct += 0.06 * r; m.Tweak("mace").DamagePct += 0.06 * r; }),
                    N(c, "purginglight", "Purging Light", 2, r => $"Mend burns Ashborne next to the target for {Pct(0.15 * r)} of the heal",
                        (m, r) => m.HealSearFraction += 0.15 * r),
                    // GDD tier 3 is Consecrate (needs lasting tile effects); stand-in extends Smite.
                    N(c, "radiance", "Radiance", 3, r => $"Smite: +{r / 2} range and +{3 * r} hit",
                        (m, r) => { var t = m.Tweak("smite"); t.RangeBonus += r / 2; t.HitBonus += 3 * r; }),
                    Planned(c, "judgment", "Judgment", 4, "+50% damage against the target with the most kills (not in this build)"),
                    Planned(c, "wrath", "Wrath", 5, "Line attack across the map (not in this build)")),
                new TalentBranch("ashkeeper", "Ashkeeper", "ember care",
                    N(c, "emberwatch", "Ember Watch", 1, r => $"Allies that fall within {1 + r} tiles of you get +1 ember turn",
                        (m, r) => { m.EmberWatchRadius = Math.Max(m.EmberWatchRadius, 1 + r); m.EmberWatchTurns = Math.Max(m.EmberWatchTurns, 1); }),
                    N(c, "warmembers", "Warm Embers", 2, r => $"Rekindle returns allies at {Pct(0.25 + 0.05 * r)} HP (base 25%)",
                        (m, r) => m.ReviveHpBonus += 0.05 * r),
                    N(c, "quickkindle", "Quick Kindle", 3, r => $"Rekindle: {5 * r} less delay and {2 * r} less EP",
                        (m, r) => { var t = m.Tweak("rekindle"); t.DelayReduction += 5 * r; t.EpCostFlat += 2 * r; }),
                    Planned(c, "unweakened", "Unbroken", 4, "Units you rekindle skip Weakened after battle (not in this build)"),
                    Planned(c, "secondflame", "Second Flame", 5, "Rekindle a faded ally, once per battle (not in this build)")));
        }

        // ---------------- Mage ----------------

        private static TalentTree Mage()
        {
            const string c = "mage";
            return new TalentTree(c,
                new TalentBranch("cinder", "Cinder", "burn damage",
                    N(c, "kindling", "Kindling", 1, r => $"Firebolt and Cinderburst: +{Pct(0.05 * r)} damage",
                        (m, r) => { m.Tweak("firebolt").DamagePct += 0.05 * r; m.Tweak("burst").DamagePct += 0.05 * r; }),
                    N(c, "flashpoint", "Flashpoint", 2, r => $"Firebolt and Cinderburst: +{4 * r}% crit chance",
                        (m, r) => { m.Tweak("firebolt").CritBonus += 4 * r; m.Tweak("burst").CritBonus += 4 * r; }),
                    N(c, "pyre", "Pyre", 3, r => $"Cinderburst: {10 * r} less delay (base 40)",
                        (m, r) => m.Tweak("burst").DelayReduction += 10 * r),
                    Planned(c, "ventcaller", "Ventcaller", 4, "Cinderburst leaves an ember vent behind (not in this build)"),
                    Planned(c, "inferno", "Inferno", 5, "Burning ground across a wide area, once per battle (not in this build)")),
                new TalentBranch("frost", "Frost", "slows",
                    N(c, "chill", "Chill", 1, r => $"Your spell hits push the target back {8 * r} CT (they act later)",
                        (m, r) => m.ChillCt += 8 * r),
                    N(c, "frostarmor", "Frost Armor", 2, r => $"Take {Pct(0.04 * r)} less damage from every attack",
                        (m, r) => m.DamageTakenReduction += 0.04 * r),
                    N(c, "iceveins", "Ice Veins", 3, r => $"+{Pct(0.05 * r)} max HP and Spirit",
                        (m, r) => { m.MaxHpPct += 0.05 * r; m.SpiritPct += 0.05 * r; }),
                    Planned(c, "icewall", "Ice Wall", 4, "Ice tiles that block movement (not in this build)"),
                    Planned(c, "deepwinter", "Deep Winter", 5, "Freeze every foe in an area for a turn (not in this build)")),
                new TalentBranch("arcanist", "Arcanist", "efficiency and range",
                    N(c, "efficiency", "Efficiency", 1, r => $"Firebolt and Cinderburst cost {Pct(0.06 * r)} less EP",
                        (m, r) => { m.Tweak("firebolt").EpCostPct += 0.06 * r; m.Tweak("burst").EpCostPct += 0.06 * r; }),
                    N(c, "focus", "Focus", 2, r => $"+{Pct(0.04 * r)} Intellect and max EP",
                        (m, r) => { m.IntellectPct += 0.04 * r; m.MaxEpPct += 0.04 * r; }),
                    N(c, "longreach", "Long Reach", 3, r => $"Firebolt and Cinderburst: +{r / 2} range and +{3 * r} hit",
                        (m, r) =>
                        {
                            foreach (var id in new[] { "firebolt", "burst" })
                            {
                                var t = m.Tweak(id);
                                t.RangeBonus += r / 2;
                                t.HitBonus += 3 * r;
                            }
                        }),
                    Planned(c, "spellecho", "Spell Echo", 4, "Every third spell costs no EP (not in this build)"),
                    Planned(c, "archmage", "Archmage", 5, "Cast two spells in one turn, once per battle (not in this build)")));
        }

        // ---------------- Rogue ----------------

        private static TalentTree Rogue()
        {
            const string c = "rogue";
            return new TalentTree(c,
                new TalentBranch("shadow", "Shadow", "back attacks",
                    N(c, "backstab", "Backstab", 1, r => $"+{Pct(0.05 * r)} damage from the side or behind",
                        (m, r) => m.FlankDamagePct += 0.05 * r),
                    N(c, "fleet", "Fleet", 2, r => $"+{Pct(0.05 * r)} Agility (hit, dodge, crit)",
                        (m, r) => m.AgilityPct += 0.05 * r),
                    N(c, "ambushmastery", "Ambush Mastery", 3, r => $"Ambush: flank bonus x{1.6 + 0.1 * r:0.0} (base x1.6) and costs {r} less EP",
                        (m, r) => { var t = m.Tweak("ambush"); t.FlankMultiplierBonus += 0.1 * r; t.EpCostFlat += r; }),
                    Planned(c, "vanish", "Vanish", 4, "Can't be targeted until your next turn after a back attack (not in this build)"),
                    Planned(c, "shadowstep", "Shadowstep", 5, "Teleport behind a foe and strike, once per battle (not in this build)")),
                new TalentBranch("duelist", "Duelist", "one on one",
                    N(c, "precision", "Precision", 1, r => $"+{3 * r} hit with every attack",
                        (m, r) => m.HitBonus += 3 * r),
                    N(c, "parry", "Parry", 2, r => $"Counter melee attacks for {Pct(0.25 + 0.15 * r)} damage",
                        (m, r) => m.GrantedCounter = 0.25 + 0.15 * r),
                    N(c, "deadly", "Deadly", 3, r => $"+{3 * r}% crit chance and +{Pct(0.03 * r)} damage",
                        (m, r) => { m.CritBonus += 3 * r; m.DamagePct += 0.03 * r; }),
                    Planned(c, "flurry", "Flurry", 4, "Stab hits twice against a lone foe (not in this build)"),
                    Planned(c, "duel", "Duel", 5, "Lock a foe in single combat for 2 turns (not in this build)")),
                // GDD: Scavenger steals materials. There's no loot yet, so tiers 1-3 lean on knives and items.
                new TalentBranch("scavenger", "Scavenger", "knives and items",
                    N(c, "lightfingers", "Light Fingers", 1, r => $"Throw Knife costs {2 * r} less EP",
                        (m, r) => m.Tweak("knife").EpCostFlat += 2 * r),
                    N(c, "fieldmedic", "Field Medic", 2, r => $"Items you use heal {Pct(0.15 * r)} more",
                        (m, r) => m.ItemHealingPct += 0.15 * r),
                    N(c, "scrapblades", "Scrap Blades", 3, r => $"Throw Knife: +{r / 2} range and +{Pct(0.05 * r)} damage",
                        (m, r) => { var t = m.Tweak("knife"); t.RangeBonus += r / 2; t.DamagePct += 0.05 * r; }),
                    Planned(c, "pilfer", "Pilfer", 4, "Steal materials from foes you hit from behind (not in this build)"),
                    Planned(c, "jackpot", "Jackpot", 5, "Double material drops this battle, once per battle (not in this build)")));
        }
    }
}
