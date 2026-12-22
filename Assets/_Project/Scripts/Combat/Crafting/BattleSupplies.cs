using System;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Progression;

namespace EmberCovenant.Combat.Crafting
{
    /// <summary>What goes from town to a battle (items) and comes back (materials, unused items).</summary>
    public static class BattleSupplies
    {
        /// <summary>The town's free supplies for the battle plus every crafted item in store.</summary>
        public static Dictionary<string, int> PackBag(IReadOnlyDictionary<string, int> free, TownState town)
        {
            var bag = free.ToDictionary(k => k.Key, k => k.Value);
            foreach (var kv in town.Items) bag[kv.Key] = (bag.TryGetValue(kv.Key, out var n) ? n : 0) + kv.Value;
            return bag;
        }

        /// <summary>
        /// Settles a finished battle with the town. Used items leave the stores (free supplies are used
        /// first), and a victory brings home materials from every enemy. A defeat brings none (GDD).
        /// Returns the materials found.
        /// </summary>
        public static List<(string material, int amount)> BringHome(PartyProgress party, Battle battle, IRandom rng)
        {
            if (battle.Outcome == BattleOutcome.InProgress) throw new InvalidOperationException("The battle isn't over.");
            var town = party.Town;
            foreach (var id in town.Items.Keys.ToList())
                town.Items[id] = Math.Min(town.Items[id], battle.Bag.TryGetValue(id, out var left) ? left : 0);

            var found = new Dictionary<string, int>();
            if (battle.Outcome == BattleOutcome.Victory)
                foreach (var u in battle.Units.Where(x => x.Team == Team.Enemies))
                {
                    if (!PrototypeCrafting.Drops.TryGetValue(u.Class.Id, out var drops)) continue;
                    foreach (var d in drops)
                    {
                        if (d.Chance < 100 && rng.Percent() >= d.Chance) continue;
                        found[d.Material] = (found.TryGetValue(d.Material, out var n) ? n : 0) + rng.Range(d.Min, d.Max);
                    }
                }
            foreach (var kv in found) town.AddMaterial(kv.Key, kv.Value);
            return PrototypeCrafting.Materials.Keys.Where(found.ContainsKey).Select(id => (id, found[id])).ToList();
        }
    }

    /// <summary>One line of an enemy's drop table.</summary>
    public readonly struct MaterialDrop
    {
        public readonly string Material;
        public readonly int Min;
        public readonly int Max;
        /// <summary>0-100.</summary>
        public readonly double Chance;

        public MaterialDrop(string material, int min, int max, double chance = 100)
        {
            Material = material;
            Min = min;
            Max = max;
            Chance = chance;
        }
    }
}
