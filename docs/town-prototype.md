# Town prototype: Lanternfall, crafting and gear

What the player does between battles in the Unity prototype, and how it maps to the GDD's Home base and Crafting sections. Every name and number is a placeholder for tuning. The data is in `Assets/_Project/Scripts/Combat/Content/PrototypeCrafting.cs`, the rules in `Scripts/Combat/Crafting` (pure C#, tested), the town in `Scripts/Presentation/TownView.cs` and `TownScreens.cs`.

## The loop

The game starts in Lanternfall. Win a battle, bring home materials, have a crafter turn them into gear or battle items, equip the gear at the Barracks, march out again. Every change is saved at once.

| Building | Who | What for |
| --- | --- | --- |
| Forge | Hilde, Blacksmith | Weapons for every class, heavy armor |
| Tannery | Bram, Leatherworker | Leathers and robes |
| Still | Odette, Alchemist | Battle items |
| Barracks | The heroes | Stats, equipping gear, talents |
| Watchtower | – | Pick a battlefield and go |

## Materials

A victory pays out for every enemy on the map. A defeat brings nothing (GDD), but heroes keep their XP.

| Enemy | Always | Sometimes |
| --- | --- | --- |
| Ash Brute | 2-3 Iron | Steel 50%, Ember essence 50% |
| Ash Husk | 1-2 Cloth, 1 Iron | Silk 20% |
| Cinder Hound | 2-3 Hide | Tough hide 30% |
| Ash Archer | 1 Hide, 1-2 Cloth | Silk 25%, Steel 15% |
| Ember Wisp | 2-3 Ember essence | Bright essence 40% |

A new town starts with 6 Iron, 6 Hide, 4 Cloth, 4 Ember essence, 1 Healing Tonic and 1 Kindling Draught, so there is something to craft before the first battle.

## Gear

Each hero has a weapon and an armor slot. Fine gear needs its crafter at level 3.

| Class | Weapon | Fine weapon | Armor | Fine armor |
| --- | --- | --- | --- | --- |
| Warrior | Iron Longsword: +3 Str | Steel Longsword: +6 Str | Iron Plate: +12 HP, +3 Tou | Steel Plate: +26 HP, +6 Tou |
| Priest | Iron Mace: +1 Str, +2 Spi | Steel Mace: +2 Str, +5 Spi | Lined Robe: +8 HP, +6 EP, +1 Spi, +1 Tou | Silk Robe: +16 HP, +14 EP, +2 Spi, +3 Tou |
| Mage | Iron-shod Staff: +5 EP, +3 Int | Steel-shod Staff: +12 EP, +6 Int | Lined Robe | Silk Robe |
| Rogue | Iron Daggers: +2 Str, +1 Agi | Steel Daggers: +5 Str, +2 Agi | Hide Leathers: +8 HP, +2 Tou, +1 Agi | Tough Leathers: +18 HP, +4 Tou, +2 Agi |

Gear adds to stats before talent percentages, so +10% max HP from Bulwark also counts the plate's HP.

**Modifiers.** Each modifier slot takes one, picked while crafting or added later. An item can't have the same modifier twice.

| Weapon | Effect | Armor | Effect |
| --- | --- | --- | --- |
| Keen | +5% crit | Sturdy | +2 Toughness |
| True | +5 hit | Vital | +12 max HP |
| Mighty | +2 Strength | Kindled | +10 max EP |
| Wise | +2 Intellect | Climber's | +1 Jump |
| Devout | +2 Spirit | Strider's (crafter level 10) | +1 Move |
| Swift (crafter level 10) | +1 Speed | | |

From the GDD: 1 slot at crafter level 1, 2 at level 10, 3 at 20, 4 at 30. Masterwork chance is 2% plus 0.5% per crafter level; a masterwork gets +10% base stats (at least +1 each), 1 more slot and the crafter's name. Pulling a modifier out frees the slot but loses its materials. Spare gear can be broken down for half its base materials, rounded down (not in the GDD).

## Crafters

Crafters level from 1 to 30: 20 XP to level 2, then 5 more per level. Common gear gives 10 XP, fine gear 20, a batch of battle items 8, and each modifier 4. Each has a trait: Hilde has a 10% chance to save 1 of the main material, Bram has +3% masterwork chance, Odette has a 15% chance of an extra item per batch.

## Battle items

| Item | Makes | Cost | In battle |
| --- | --- | --- | --- |
| Healing Tonic | 2 | 1 Ember essence, 1 Cloth | Heals an ally for about 40 HP |
| Kindling Draught | 1 | 2 Ember essence | Rekindles an ember |
| Firepot | 2 | 2 Ember essence, 1 Iron | Range 2-4, 34 damage before mitigation to everyone on the tile and next to it, allies too |

Every battle comes with 1 free tonic and 1 free draught (it was 2 of each before the town existed). Crafted items come along to every battle on top of that, the free ones are used first, and unused ones return. Leaving the game mid-battle costs nothing.

## Different from the GDD, for now

- The Tailor and Jeweler aren't here yet. The Leatherworker makes robes, and crafters fit modifiers themselves instead of using gems and essences from others.
- 2 material tiers instead of 4, and no accessories.
- No gold, building upgrades, recruiting, roster cap, expeditions or town events.
- Heroes whose ember faded are back for the next battle at no cost. The Hearth Temple's rekindling cost comes later.

## Save file

The save is version 2 (see [progression-prototype.md](progression-prototype.md)). Older saves keep their heroes and get a new town. New lines: `material.iron=4`, `item.tonic=2`, `crafter.hilde.level=2`, `crafter.hilde.xp=5`, `gear=ironsword|1|normal|keen` for spare gear and `wears=...` under a hero, as recipe, slots, normal or masterwork, modifiers.
