using System;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Crafting;

namespace EmberCovenant.Combat.Content
{
    /// <summary>
    /// The first crafters, materials, recipes, modifiers and enemy drops (docs/town-prototype.md).
    /// Names and numbers are placeholders. In M1 this moves to ScriptableObjects.
    /// </summary>
    public static class PrototypeCrafting
    {
        public const string Blacksmith = "hilde", Leatherworker = "bram", Alchemist = "odette";

        private const string Iron = "iron", Hide = "hide", Cloth = "cloth", Essence = "essence";
        private const string Steel = "steel", ToughHide = "toughhide", Silk = "silk", BrightEssence = "brightessence";

        public static IReadOnlyDictionary<string, MaterialDefinition> Materials { get; } = new[]
        {
            new MaterialDefinition { Id = Iron, Name = "Iron", Tier = 1 },
            new MaterialDefinition { Id = Hide, Name = "Hide", Tier = 1 },
            new MaterialDefinition { Id = Cloth, Name = "Cloth", Tier = 1 },
            new MaterialDefinition { Id = Essence, Name = "Ember essence", Tier = 1 },
            new MaterialDefinition { Id = Steel, Name = "Steel", Tier = 2 },
            new MaterialDefinition { Id = ToughHide, Name = "Tough hide", Tier = 2 },
            new MaterialDefinition { Id = Silk, Name = "Silk", Tier = 2 },
            new MaterialDefinition { Id = BrightEssence, Name = "Bright essence", Tier = 2 },
        }.ToDictionary(m => m.Id);

        public static readonly (string id, int amount)[] StartingMaterials = { (Iron, 6), (Hide, 6), (Cloth, 4), (Essence, 4) };

        public static readonly (string id, int amount)[] StartingItems =
            { (PrototypeContent.KindlingDraught, 1), (PrototypeContent.HealingTonic, 1) };

        /// <summary>What each enemy class leaves behind after a victory.</summary>
        public static IReadOnlyDictionary<string, MaterialDrop[]> Drops { get; } = new Dictionary<string, MaterialDrop[]>
        {
            ["brute"] = new[] { new MaterialDrop(Iron, 2, 3), new MaterialDrop(Steel, 1, 1, 50), new MaterialDrop(Essence, 1, 1, 50) },
            ["husk"] = new[] { new MaterialDrop(Cloth, 1, 2), new MaterialDrop(Iron, 1, 1), new MaterialDrop(Silk, 1, 1, 20) },
            ["hound"] = new[] { new MaterialDrop(Hide, 2, 3), new MaterialDrop(ToughHide, 1, 1, 30) },
            ["archer"] = new[] { new MaterialDrop(Hide, 1, 1), new MaterialDrop(Cloth, 1, 2), new MaterialDrop(Silk, 1, 1, 25), new MaterialDrop(Steel, 1, 1, 15) },
            ["wisp"] = new[] { new MaterialDrop(Essence, 2, 3), new MaterialDrop(BrightEssence, 1, 1, 40) },
        };

        public static IReadOnlyDictionary<string, CrafterDefinition> Crafters { get; } = new[]
        {
            new CrafterDefinition
            {
                Id = Blacksmith, Name = "Hilde", Craft = "Blacksmith", Building = "Forge",
                Greeting = "Bring me metal and I'll send you back with something worth swinging.",
                Trait = "Thrifty: 10% chance to save 1 of the main material", RefundChance = 10,
            },
            new CrafterDefinition
            {
                Id = Leatherworker, Name = "Bram", Craft = "Leatherworker", Building = "Tannery",
                Greeting = "Measure twice, cut once, come home in one piece.",
                Trait = "Perfectionist: +3% masterwork chance", MasterworkBonus = 3,
            },
            new CrafterDefinition
            {
                Id = Alchemist, Name = "Odette", Craft = "Alchemist", Building = "Still",
                Greeting = "Careful where you lean. That shelf is mostly fire.",
                Trait = "Generous pour: 15% chance of an extra item per batch", ExtraItemChance = 15,
            },
        }.ToDictionary(c => c.Id);

        public static IReadOnlyDictionary<string, Recipe> Recipes { get; } = BuildRecipes().ToDictionary(r => r.Id);
        public static IReadOnlyDictionary<string, GearModifier> Modifiers { get; } = BuildModifiers().ToDictionary(m => m.Id);

        public static IEnumerable<Recipe> RecipesOf(string crafterId) => Recipes.Values.Where(r => r.CrafterId == crafterId);
        public static IEnumerable<GearModifier> ModifiersFor(GearSlot slot) => Modifiers.Values.Where(m => m.Slot == slot);

        /// <summary>Crafter level that opens fine (tier 2) recipes.</summary>
        public const int FineLevel = 3;

        private static IEnumerable<Recipe> BuildRecipes()
        {
            Recipe Gear(string crafter, string id, string name, GearSlot slot, UnitStats stats, string[] classes,
                bool fine, params (string, int)[] cost) => new Recipe
            {
                Id = id, Name = name, CrafterId = crafter, Slot = slot, Stats = stats, ClassIds = classes,
                MinCrafterLevel = fine ? FineLevel : 1, Xp = fine ? 20 : 10, Cost = cost,
            };
            Recipe Item(string id, string name, string itemId, int amount, string description, params (string, int)[] cost) => new Recipe
            {
                Id = id, Name = name, CrafterId = Alchemist, ItemId = itemId, Amount = amount, Description = description, Xp = 8, Cost = cost,
            };
            string[] warrior = { "warrior" }, priest = { "priest" }, mage = { "mage" }, rogue = { "rogue" }, casters = { "priest", "mage" };
            // UnitStats order: HP, EP, Str, Int, Spi, Tou, Agi.
            return new[]
            {
                Gear(Blacksmith, "ironsword", "Iron Longsword", GearSlot.Weapon, new UnitStats(0, 0, 3, 0, 0, 0, 0), warrior, false, (Iron, 4), (Hide, 1)),
                Gear(Blacksmith, "ironmace", "Iron Mace", GearSlot.Weapon, new UnitStats(0, 0, 1, 0, 2, 0, 0), priest, false, (Iron, 3), (Essence, 1)),
                Gear(Blacksmith, "ironstaff", "Iron-shod Staff", GearSlot.Weapon, new UnitStats(0, 5, 0, 3, 0, 0, 0), mage, false, (Iron, 2), (Essence, 2)),
                Gear(Blacksmith, "irondaggers", "Iron Daggers", GearSlot.Weapon, new UnitStats(0, 0, 2, 0, 0, 0, 1), rogue, false, (Iron, 3), (Hide, 1)),
                Gear(Blacksmith, "ironplate", "Iron Plate", GearSlot.Armor, new UnitStats(12, 0, 0, 0, 0, 3, 0), warrior, false, (Iron, 5), (Cloth, 1)),
                Gear(Blacksmith, "steelsword", "Steel Longsword", GearSlot.Weapon, new UnitStats(0, 0, 6, 0, 0, 0, 0), warrior, true, (Steel, 2), (Iron, 3), (ToughHide, 1)),
                Gear(Blacksmith, "steelmace", "Steel Mace", GearSlot.Weapon, new UnitStats(0, 0, 2, 0, 5, 0, 0), priest, true, (Steel, 2), (Iron, 2), (BrightEssence, 1)),
                Gear(Blacksmith, "steelstaff", "Steel-shod Staff", GearSlot.Weapon, new UnitStats(0, 12, 0, 6, 0, 0, 0), mage, true, (Steel, 1), (Iron, 2), (BrightEssence, 2)),
                Gear(Blacksmith, "steeldaggers", "Steel Daggers", GearSlot.Weapon, new UnitStats(0, 0, 5, 0, 0, 0, 2), rogue, true, (Steel, 2), (Iron, 2), (ToughHide, 1)),
                Gear(Blacksmith, "steelplate", "Steel Plate", GearSlot.Armor, new UnitStats(26, 0, 0, 0, 0, 6, 0), warrior, true, (Steel, 3), (Iron, 3), (Silk, 1)),

                Gear(Leatherworker, "leathers", "Hide Leathers", GearSlot.Armor, new UnitStats(8, 0, 0, 0, 0, 2, 1), rogue, false, (Hide, 4), (Cloth, 1)),
                Gear(Leatherworker, "robe", "Lined Robe", GearSlot.Armor, new UnitStats(8, 6, 0, 0, 1, 1, 0), casters, false, (Cloth, 3), (Hide, 1)),
                Gear(Leatherworker, "fineleathers", "Tough Leathers", GearSlot.Armor, new UnitStats(18, 0, 0, 0, 0, 4, 2), rogue, true, (ToughHide, 2), (Hide, 3), (Silk, 1)),
                Gear(Leatherworker, "finerobe", "Silk Robe", GearSlot.Armor, new UnitStats(16, 14, 0, 0, 2, 3, 0), casters, true, (Silk, 2), (Cloth, 3), (BrightEssence, 1)),

                Item("tonics", "Healing Tonic", PrototypeContent.HealingTonic, 2, "Heals an ally for about 40 HP.", (Essence, 1), (Cloth, 1)),
                Item("draught", "Kindling Draught", PrototypeContent.KindlingDraught, 1, "Rekindles a fallen ally's ember.", (Essence, 2)),
                Item("firepots", "Firepot", PrototypeContent.Firepot, 2, "Thrown 2 to 4 tiles. Burns everyone on the tile and next to it, allies too.", (Essence, 2), (Iron, 1)),
            };
        }

        private static IEnumerable<GearModifier> BuildModifiers()
        {
            GearModifier M(string id, string prefix, string effect, GearSlot slot, UnitStats stats, Action<UnitModifiers> apply,
                int minLevel, params (string, int)[] cost) => new GearModifier
            {
                Id = id, Prefix = prefix, Effect = effect, Slot = slot, Stats = stats, Apply = apply, MinCrafterLevel = minLevel, Cost = cost,
            };
            const GearSlot w = GearSlot.Weapon, a = GearSlot.Armor;
            return new[]
            {
                M("keen", "Keen", "+5% crit chance", w, default, m => m.CritBonus += 5, 1, (Essence, 1), (Iron, 1)),
                M("true", "True", "+5 hit with every attack", w, default, m => m.HitBonus += 5, 1, (Essence, 1), (Hide, 1)),
                M("mighty", "Mighty", "+2 Strength", w, new UnitStats(0, 0, 2, 0, 0, 0, 0), null, 1, (Essence, 1), (Iron, 1)),
                M("wise", "Wise", "+2 Intellect", w, new UnitStats(0, 0, 0, 2, 0, 0, 0), null, 1, (Essence, 2)),
                M("devout", "Devout", "+2 Spirit", w, new UnitStats(0, 0, 0, 0, 2, 0, 0), null, 1, (Essence, 2)),
                M("swift", "Swift", "+1 Speed (act more often)", w, new UnitStats(0, 0, 0, 0, 0, 0, 0, speed: 1), null, 10, (BrightEssence, 2), (Steel, 1)),

                M("sturdy", "Sturdy", "+2 Toughness", a, new UnitStats(0, 0, 0, 0, 0, 2, 0), null, 1, (Essence, 1), (Hide, 1)),
                M("vital", "Vital", "+12 max HP", a, new UnitStats(12, 0, 0, 0, 0, 0, 0), null, 1, (Essence, 1), (Hide, 1)),
                M("kindled", "Kindled", "+10 max EP", a, new UnitStats(0, 10, 0, 0, 0, 0, 0), null, 1, (Essence, 2)),
                M("climbers", "Climber's", "+1 Jump", a, new UnitStats(0, 0, 0, 0, 0, 0, 0, jump: 1), null, 1, (Essence, 1), (Cloth, 1)),
                M("striders", "Strider's", "+1 Move", a, new UnitStats(0, 0, 0, 0, 0, 0, 0, move: 1), null, 10, (BrightEssence, 2), (Silk, 1)),
            };
        }
    }
}
