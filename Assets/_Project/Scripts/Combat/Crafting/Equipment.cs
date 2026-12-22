using System;
using EmberCovenant.Combat.Progression;

namespace EmberCovenant.Combat.Crafting
{
    /// <summary>Moves gear between the armory and heroes.</summary>
    public static class Equipment
    {
        /// <summary>Puts an armory item on a hero. Whatever was in that slot goes back to the armory.</summary>
        public static void Equip(PartyProgress party, HeroRecord hero, GearItem item)
        {
            if (!item.FitsClass(hero.ClassId)) throw new InvalidOperationException($"{hero.Name} can't use {item.Name}.");
            if (!party.Town.Armory.Remove(item)) throw new InvalidOperationException($"{item.Name} isn't in the armory.");
            Unequip(party, hero, item.Slot);
            hero.Gear[item.Slot] = item;
        }

        /// <summary>Returns the item in a slot to the armory. Does nothing if the slot is empty.</summary>
        public static void Unequip(PartyProgress party, HeroRecord hero, GearSlot slot)
        {
            if (!hero.Gear.TryGetValue(slot, out var old)) return;
            hero.Gear.Remove(slot);
            party.Town.Armory.Add(old);
        }

        /// <summary>The hero's battle stats if they wore this item instead of what's in its slot.</summary>
        public static UnitStats StatsWith(HeroRecord hero, GearItem item)
        {
            var h = hero.Clone();
            h.Gear[item.Slot] = item;
            return HeroFactory.BattleStats(h);
        }
    }
}
