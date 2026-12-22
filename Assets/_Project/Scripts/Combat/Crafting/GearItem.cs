using System;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;

namespace EmberCovenant.Combat.Crafting
{
    /// <summary>
    /// One crafted piece of gear. It lives either in the town's armory or on one hero, never both.
    /// </summary>
    public sealed class GearItem
    {
        public string RecipeId { get; }
        /// <summary>How many modifiers it can hold.</summary>
        public int ModifierSlots { get; }
        /// <summary>A rare, better result: +10% base stats (at least +1), 1 more slot and the crafter's name.</summary>
        public bool IsMasterwork { get; }
        /// <summary>Modifier ids, in the order they were added.</summary>
        public List<string> Modifiers { get; } = new List<string>();

        public GearItem(string recipeId, int modifierSlots, bool isMasterwork = false, IEnumerable<string> modifiers = null)
        {
            RecipeId = recipeId;
            ModifierSlots = modifierSlots;
            IsMasterwork = isMasterwork;
            if (modifiers != null) Modifiers.AddRange(modifiers);
        }

        public Recipe Recipe => PrototypeCrafting.Recipes[RecipeId];
        public GearSlot Slot => Recipe.Slot.Value;
        public int OpenSlots => Math.Max(0, ModifierSlots - Modifiers.Count);

        public bool FitsClass(string classId) => Recipe.ClassIds.Contains(classId);

        /// <summary>E.g. "Keen Iron Longsword", or "Hilde's Keen Iron Longsword" for a masterwork.</summary>
        public string Name
        {
            get
            {
                var words = Modifiers.Select(m => PrototypeCrafting.Modifiers[m].Prefix).ToList();
                if (IsMasterwork) words.Insert(0, PrototypeCrafting.Crafters[Recipe.CrafterId].Name + "'s");
                words.Add(Recipe.Name);
                return string.Join(" ", words);
            }
        }

        /// <summary>Everything it adds to the wearer's stats, modifiers included.</summary>
        public UnitStats Stats
        {
            get
            {
                var s = IsMasterwork ? MasterworkStats(Recipe.Stats) : Recipe.Stats;
                foreach (var id in Modifiers) s += PrototypeCrafting.Modifiers[id].Stats;
                return s;
            }
        }

        /// <summary>Adds the effects that aren't plain stats (hit, crit) to the wearer.</summary>
        public void ApplyTo(UnitModifiers m)
        {
            foreach (var id in Modifiers) PrototypeCrafting.Modifiers[id].Apply?.Invoke(m);
        }

        public GearItem Clone() => new GearItem(RecipeId, ModifierSlots, IsMasterwork, Modifiers);

        /// <summary>+10% to every stat the base item gives, at least +1. Move, Jump and Speed stay as they are.</summary>
        public static UnitStats MasterworkStats(UnitStats s)
        {
            int Up(int v) => v <= 0 ? v : v + Math.Max(1, MathUtil.RoundHalfUp(v * 0.1));
            return new UnitStats(Up(s.MaxHp), Up(s.MaxEp), Up(s.Strength), Up(s.Intellect), Up(s.Spirit),
                Up(s.Toughness), Up(s.Agility), s.Move, s.Jump, s.Speed);
        }

        public override string ToString() => Name;
    }
}
