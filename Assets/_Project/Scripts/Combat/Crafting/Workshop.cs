using System;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;

namespace EmberCovenant.Combat.Crafting
{
    /// <summary>Whether a crafter can make something, and if not, why.</summary>
    public enum CraftCheck
    {
        CanCraft,
        CrafterLevelTooLow,
        /// <summary>More modifiers than the item has slots.</summary>
        NoOpenSlot,
        /// <summary>The modifier is for the other gear slot, or already on the item.</summary>
        ModifierDoesNotFit,
        NotEnoughMaterials,
    }

    /// <summary>What one craft produced.</summary>
    public sealed class CraftResult
    {
        /// <summary>The new gear (already in the armory), or null for battle items.</summary>
        public GearItem Gear { get; internal set; }
        /// <summary>How many battle items were made (0 for gear).</summary>
        public int ItemsMade { get; internal set; }
        /// <summary>Material id the crafter's trait gave back, or null.</summary>
        public string Refunded { get; internal set; }
        /// <summary>The trait added an extra battle item.</summary>
        public bool ExtraItem { get; internal set; }
        public int LevelsGained { get; internal set; }
    }

    /// <summary>
    /// Crafting rules (GDD Crafting and economy): crafting costs only materials, modifier slots grow with
    /// crafter level, and every piece of gear has a small masterwork chance. Numbers are placeholders.
    /// </summary>
    public static class Workshop
    {
        public const int MaxCrafterLevel = 30;
        public const double MasterworkBaseChance = 2;
        public const double MasterworkChancePerLevel = 0.5;
        /// <summary>Crafter XP for adding a modifier to finished gear or as part of a craft.</summary>
        public const int XpPerModifier = 4;

        /// <summary>1 modifier slot at level 1, 2 at 10, 3 at 20, 4 at 30 (GDD).</summary>
        public static int SlotsAt(int crafterLevel) => Math.Min(4, 1 + crafterLevel / 10);

        /// <summary>XP from <paramref name="level"/> to the next: 20, 25, 30, ...</summary>
        public static int XpToNext(int level) => level >= MaxCrafterLevel ? 0 : 15 + 5 * level;

        /// <summary>Chance (0-100) that this crafter's next piece of gear is a masterwork.</summary>
        public static double MasterworkChance(CrafterRecord c) =>
            MasterworkBaseChance + MasterworkChancePerLevel * c.Level + c.Definition.MasterworkBonus;

        // ---------- crafting ----------

        /// <summary>Recipe cost plus every chosen modifier's cost, merged per material.</summary>
        public static List<(string material, int amount)> TotalCost(Recipe r, IEnumerable<string> modifierIds = null)
        {
            var all = r.Cost.Concat((modifierIds ?? new string[0]).SelectMany(m => PrototypeCrafting.Modifiers[m].Cost));
            return all.GroupBy(c => c.material).Select(g => (g.Key, g.Sum(c => c.amount))).ToList();
        }

        public static bool CanAfford(TownState town, IEnumerable<(string material, int amount)> cost) =>
            cost.All(c => town.MaterialCount(c.material) >= c.amount);

        public static CraftCheck Check(TownState town, Recipe r, IReadOnlyList<string> modifierIds = null)
        {
            modifierIds = modifierIds ?? new string[0];
            int level = town.Crafter(r.CrafterId).Level;
            if (level < r.MinCrafterLevel) return CraftCheck.CrafterLevelTooLow;
            if (modifierIds.Count > (r.IsGear ? SlotsAt(level) : 0)) return CraftCheck.NoOpenSlot;
            if (modifierIds.Distinct().Count() != modifierIds.Count) return CraftCheck.ModifierDoesNotFit;
            foreach (var id in modifierIds)
            {
                var m = PrototypeCrafting.Modifiers[id];
                if (m.Slot != r.Slot) return CraftCheck.ModifierDoesNotFit;
                if (level < m.MinCrafterLevel) return CraftCheck.CrafterLevelTooLow;
            }
            return CanAfford(town, TotalCost(r, modifierIds)) ? CraftCheck.CanCraft : CraftCheck.NotEnoughMaterials;
        }

        /// <summary>
        /// Spends the materials and makes the item: gear goes to the armory, battle items to the stores.
        /// Throws if <see cref="Check"/> doesn't allow it.
        /// </summary>
        public static CraftResult Craft(TownState town, Recipe r, IRandom rng, IReadOnlyList<string> modifierIds = null)
        {
            modifierIds = modifierIds ?? new string[0];
            var check = Check(town, r, modifierIds);
            if (check != CraftCheck.CanCraft) throw new InvalidOperationException($"Can't craft {r.Name}: {check}.");
            Pay(town, TotalCost(r, modifierIds));

            var crafter = town.Crafter(r.CrafterId);
            var def = crafter.Definition;
            var result = new CraftResult();
            if (r.IsGear)
            {
                bool masterwork = rng.Percent() < MasterworkChance(crafter);
                result.Gear = new GearItem(r.Id, SlotsAt(crafter.Level) + (masterwork ? 1 : 0), masterwork, modifierIds);
                town.Armory.Add(result.Gear);
            }
            else
            {
                result.ExtraItem = def.ExtraItemChance > 0 && rng.Percent() < def.ExtraItemChance;
                result.ItemsMade = r.Amount + (result.ExtraItem ? 1 : 0);
                town.AddItem(r.ItemId, result.ItemsMade);
            }
            if (def.RefundChance > 0 && rng.Percent() < def.RefundChance)
            {
                result.Refunded = r.Cost[0].material;
                town.AddMaterial(result.Refunded, 1);
            }
            result.LevelsGained = GainXp(crafter, r.Xp + XpPerModifier * modifierIds.Count);
            return result;
        }

        private static void Pay(TownState town, IEnumerable<(string material, int amount)> cost)
        {
            foreach (var (material, amount) in cost) town.AddMaterial(material, -amount);
        }

        /// <summary>Adds XP and returns how many levels the crafter gained.</summary>
        public static int GainXp(CrafterRecord c, int xp)
        {
            int before = c.Level;
            c.Xp += Math.Max(0, xp);
            while (c.Level < MaxCrafterLevel && c.Xp >= XpToNext(c.Level))
            {
                c.Xp -= XpToNext(c.Level);
                c.Level++;
            }
            if (c.Level >= MaxCrafterLevel) c.Xp = 0;
            return c.Level - before;
        }

        // ---------- changing finished gear ----------

        public static CraftCheck CheckAddModifier(TownState town, GearItem item, string modifierId)
        {
            var m = PrototypeCrafting.Modifiers[modifierId];
            if (m.Slot != item.Slot || item.Modifiers.Contains(modifierId)) return CraftCheck.ModifierDoesNotFit;
            if (item.OpenSlots <= 0) return CraftCheck.NoOpenSlot;
            if (town.Crafter(item.Recipe.CrafterId).Level < m.MinCrafterLevel) return CraftCheck.CrafterLevelTooLow;
            return CanAfford(town, m.Cost) ? CraftCheck.CanCraft : CraftCheck.NotEnoughMaterials;
        }

        /// <summary>Fills an open slot on finished gear. Returns the crafter levels gained.</summary>
        public static int AddModifier(TownState town, GearItem item, string modifierId)
        {
            var check = CheckAddModifier(town, item, modifierId);
            if (check != CraftCheck.CanCraft) throw new InvalidOperationException($"Can't add {modifierId} to {item.Name}: {check}.");
            Pay(town, PrototypeCrafting.Modifiers[modifierId].Cost);
            item.Modifiers.Add(modifierId);
            return GainXp(town.Crafter(item.Recipe.CrafterId), XpPerModifier);
        }

        /// <summary>Pulls a modifier out to free its slot. Its materials are lost (GDD Reforging).</summary>
        public static void RemoveModifier(GearItem item, string modifierId)
        {
            if (!item.Modifiers.Remove(modifierId)) throw new InvalidOperationException($"{item.Name} has no {modifierId}.");
        }

        /// <summary>What breaking the item down returns: half its base materials, rounded down.</summary>
        public static List<(string material, int amount)> SalvageValue(GearItem item) =>
            item.Recipe.Cost.Select(c => (c.material, c.amount / 2)).Where(c => c.Item2 > 0).ToList();

        /// <summary>Breaks down a spare item from the armory.</summary>
        public static void Salvage(TownState town, GearItem item)
        {
            if (!town.Armory.Remove(item)) throw new InvalidOperationException($"{item.Name} isn't in the armory.");
            foreach (var (material, amount) in SalvageValue(item)) town.AddMaterial(material, amount);
        }
    }
}
