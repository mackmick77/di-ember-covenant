using System;
using System.Collections.Generic;

namespace EmberCovenant.Combat.Crafting
{
    /// <summary>A crafting material that enemies drop, e.g. iron.</summary>
    public sealed class MaterialDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>1 = common, 2 = fine. The GDD plans 4 tiers.</summary>
        public int Tier { get; set; }
    }

    public enum GearSlot
    {
        Weapon,
        Armor,
    }

    /// <summary>
    /// Something a crafter can make: a piece of gear (has a <see cref="Slot"/>) or a batch of battle
    /// items (has an <see cref="ItemId"/>).
    /// </summary>
    public sealed class Recipe
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string CrafterId { get; set; }
        public int MinCrafterLevel { get; set; } = 1;
        /// <summary>Amount needed per material id. The first entry is the main material.</summary>
        public IReadOnlyList<(string material, int amount)> Cost { get; set; }
        /// <summary>Crafter XP for making it.</summary>
        public int Xp { get; set; }

        // ----- gear -----
        public GearSlot? Slot { get; set; }
        /// <summary>Classes that can equip it.</summary>
        public IReadOnlyList<string> ClassIds { get; set; } = new string[0];
        /// <summary>Stats it adds before modifiers.</summary>
        public UnitStats Stats { get; set; }

        // ----- battle items -----
        /// <summary>The item ability it stocks, e.g. the Healing Tonic.</summary>
        public string ItemId { get; set; }
        /// <summary>How many one craft makes.</summary>
        public int Amount { get; set; } = 1;
        /// <summary>What the battle item does, for the workshop screen.</summary>
        public string Description { get; set; }

        public bool IsGear => Slot.HasValue;
    }

    /// <summary>A customization that fills one modifier slot on a piece of gear.</summary>
    public sealed class GearModifier
    {
        public string Id { get; set; }
        /// <summary>Goes in front of the gear's name, e.g. "Keen" Iron Longsword.</summary>
        public string Prefix { get; set; }
        /// <summary>Player-facing effect, e.g. "+5% crit chance".</summary>
        public string Effect { get; set; }
        public GearSlot Slot { get; set; }
        public int MinCrafterLevel { get; set; } = 1;
        public IReadOnlyList<(string material, int amount)> Cost { get; set; }
        public UnitStats Stats { get; set; }
        /// <summary>Adds effects that aren't plain stats, such as crit chance. May be null.</summary>
        public Action<UnitModifiers> Apply { get; set; }
    }

    /// <summary>A crafter who lives in town. Crafters never fight.</summary>
    public sealed class CrafterDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>E.g. "Blacksmith".</summary>
        public string Craft { get; set; }
        /// <summary>The building they work in, e.g. "Forge".</summary>
        public string Building { get; set; }
        public string Greeting { get; set; }

        /// <summary>The crafter's personal trait, in words. The numbers below make it work.</summary>
        public string Trait { get; set; }
        /// <summary>Chance (0-100) to get 1 of the main material back.</summary>
        public double RefundChance { get; set; }
        /// <summary>Added to the masterwork chance (0-100).</summary>
        public double MasterworkBonus { get; set; }
        /// <summary>Chance (0-100) for one extra battle item per batch.</summary>
        public double ExtraItemChance { get; set; }
    }
}
