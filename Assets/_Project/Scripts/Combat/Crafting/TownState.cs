using System;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;

namespace EmberCovenant.Combat.Crafting
{
    /// <summary>A crafter's saved progress.</summary>
    public sealed class CrafterRecord
    {
        public string Id { get; }
        public int Level { get; set; } = 1;
        /// <summary>XP toward the next level.</summary>
        public int Xp { get; set; }

        public CrafterRecord(string id) => Id = id;

        public CrafterDefinition Definition => PrototypeCrafting.Crafters[Id];
    }

    /// <summary>Everything the base holds between battles: materials, battle items, spare gear and crafters.</summary>
    public sealed class TownState
    {
        /// <summary>Amount per material id (missing = 0).</summary>
        public Dictionary<string, int> Materials { get; } = new Dictionary<string, int>();
        /// <summary>Crafted battle items by item id. They come along to every battle until used.</summary>
        public Dictionary<string, int> Items { get; } = new Dictionary<string, int>();
        /// <summary>Gear nobody is wearing.</summary>
        public List<GearItem> Armory { get; } = new List<GearItem>();
        public List<CrafterRecord> Crafters { get; } = PrototypeCrafting.Crafters.Keys.Select(id => new CrafterRecord(id)).ToList();

        /// <summary>The town at the start of a game, with enough materials to craft a first piece or two.</summary>
        public static TownState NewTown()
        {
            var t = new TownState();
            foreach (var (id, n) in PrototypeCrafting.StartingMaterials) t.Materials[id] = n;
            foreach (var (id, n) in PrototypeCrafting.StartingItems) t.Items[id] = n;
            return t;
        }

        public CrafterRecord Crafter(string id) => Crafters.First(c => c.Id == id);
        public int MaterialCount(string id) => Materials.TryGetValue(id, out var n) ? n : 0;
        public int ItemCount(string id) => Items.TryGetValue(id, out var n) ? n : 0;
        public void AddMaterial(string id, int amount) => Materials[id] = Math.Max(0, MaterialCount(id) + amount);
        public void AddItem(string id, int amount) => Items[id] = Math.Max(0, ItemCount(id) + amount);

        public TownState Clone()
        {
            var t = new TownState();
            foreach (var kv in Materials) t.Materials[kv.Key] = kv.Value;
            foreach (var kv in Items) t.Items[kv.Key] = kv.Value;
            foreach (var g in Armory) t.Armory.Add(g.Clone());
            foreach (var c in Crafters)
            {
                t.Crafter(c.Id).Level = c.Level;
                t.Crafter(c.Id).Xp = c.Xp;
            }
            return t;
        }
    }
}
