# Progression prototype: XP, levels and talents

What the Unity prototype does after a battle, and how it maps to the GDD's Progression section. Every number here is a placeholder for tuning. The rules live in `Assets/_Project/Scripts/Combat/Progression` (pure C#, tested), the screens in `Scripts/Presentation/ProgressionScreens.cs`.

## After a battle

Every hero who fought earns XP, win or lose (the GDD keeps XP on a defeat):

| Source | XP |
| --- | --- |
| Victory | 60 |
| Defeat | 25 |
| Each knockout the hero landed | 12 |
| Damage dealt to foes (overkill doesn't count) | 1 per 10 |
| HP healed (overheal doesn't count) | 1 per 5 |
| Each ally rekindled | 15 |
| Hero's ember faded during the battle | half of the total |

The same XP goes to both levels:

- **Character level** (1 to 50): 100 XP per level. Each level adds the active class's growth to the hero's stats (GDD: "raises stats along the current class's growth curve").
- **Class level** (1 to 20): 50 x current level to go up (50, 100, 150, ...). Every class level from 2 gives 1 talent point, 19 in all. Level 15 counts as mastered.

| Growth per character level | HP | EP | Str | Int | Spi | Tou | Agi |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Warrior | 9 | 2 | 2 | 0 | 1 | 2 | 1 |
| Priest | 6 | 4 | 1 | 1 | 2 | 1 | 1 |
| Mage | 5 | 5 | 0 | 2 | 1 | 1 | 1 |
| Rogue | 6 | 2 | 1 | 0 | 1 | 1 | 2 |

A first win gives each hero roughly 65 to 110 XP: class level 2 (one talent point) for everyone, sometimes level 3, and a character level for the heroes who did the most.

## Talent trees

As in the GDD: 3 branches of 5 tiers per class. Tier 2 needs 3 points in the branch, tier 3 needs 6, tier 4 needs 10 and the capstone 14; only one capstone. To make those thresholds reachable inside one branch, tiers have 3, 3, 4, 4 and 1 ranks (3 + 3 = 6, + 4 = 10, + 4 = 14), so 19 points buy one capstone plus a 4-point dip, never two capstones.

**Tiers 1 to 3 work in battle in this build. Tier 4 and the capstones are shown with their GDD text but can't be learned yet**, because they need systems that don't exist yet (status effects, auras, weapons, Weakened, once-per-battle powers). Respec is free in the prototype; the GDD charges gold at the Barracks.

Where a GDD tier 1 to 3 talent needs one of those missing systems, the prototype uses a stand-in with the same intent. Stand-ins are marked with *.

### Warrior

| Tier | Guardian (protect) | Berserker (damage) | Weaponmaster (versatility) |
| --- | --- | --- | --- |
| 1 | Bulwark: +5% Toughness and max HP per rank | Bloodlust: +2% damage per rank for every 10% HP missing | Drilled*: +4 hit per rank |
| 2 | Steadfast*: Shield Wall blocks 8% more per rank | Bloodrush: each knockout gives back 15 CT per rank | Riposte: counters +10% damage per rank |
| 3 | Hold the Line*: take 4% less damage per rank | Frenzy*: below 50% HP, +5 hit and +5% damage per rank | Sweeping Arc: Cleave +8% damage and 1 less EP per rank |
| 4 | Taunt (planned) | Rending Cleave (planned) | Perfect Form (planned) |
| Cap | Last Stand (planned) | Unchained (planned) | Arsenal (planned) |

### Priest

| Tier | Mender (healing) | Zealot (holy damage) | Ashkeeper (ember care) |
| --- | --- | --- | --- |
| 1 | Gentle Hands: +5% Mend healing per rank | Fervor: Smite and Mace +6% damage per rank | Ember Watch: allies falling within 1 + rank tiles get +1 ember turn |
| 2 | Swift Mend*: Mend costs 2 less EP per rank | Purging Light: Mend burns Ashborne next to the target for 15% of the heal per rank | Warm Embers: Rekindle returns +5% HP per rank (40% at rank 3) |
| 3 | Healing Circle: Mend heals allies next to the target for 20% per rank | Radiance*: Smite +3 hit per rank, +1 range at ranks 2 and 4 | Quick Kindle: Rekindle 5 less delay and 2 less EP per rank |
| 4 | Overheal (planned) | Judgment (planned) | Unbroken (planned) |
| Cap | Sanctuary (planned) | Wrath (planned) | Second Flame (planned) |

### Mage

The GDD only summarizes the Mage tree (Cinder: burn and vents; Frost: slows and ice; Arcanist: EP efficiency and range), so these are new.

| Tier | Cinder | Frost | Arcanist |
| --- | --- | --- | --- |
| 1 | Kindling: Firebolt and Cinderburst +5% damage per rank | Chill: spell hits push the target back 8 CT per rank | Efficiency: Firebolt and Cinderburst cost 6% less EP per rank |
| 2 | Flashpoint: +4% crit with those spells per rank | Frost Armor: take 4% less damage per rank | Focus: +4% Intellect and max EP per rank |
| 3 | Pyre: Cinderburst 10 less delay per rank | Ice Veins: +5% max HP and Spirit per rank | Long Reach: spells +3 hit per rank, +1 range at ranks 2 and 4 |
| 4 | Ventcaller (planned) | Ice Wall (planned) | Spell Echo (planned) |
| Cap | Inferno (planned) | Deep Winter (planned) | Archmage (planned) |

### Rogue

The GDD names the branches (Shadow, Duelist, Scavenger) but not the talents. Scavenger is about stealing materials; there's no loot yet, so tiers 1 to 3 lean on knives and items.

| Tier | Shadow | Duelist | Scavenger |
| --- | --- | --- | --- |
| 1 | Backstab: +5% damage from the side or behind per rank | Precision: +3 hit per rank | Light Fingers: Throw Knife 2 less EP per rank |
| 2 | Fleet: +5% Agility per rank | Parry: counter melee at 25% + 15% per rank | Field Medic: items heal 15% more per rank |
| 3 | Ambush Mastery: Ambush flank bonus +0.1 and 1 less EP per rank | Deadly: +3% crit and +3% damage per rank | Scrap Blades: Throw Knife +5% damage per rank, +1 range at ranks 2 and 4 |
| 4 | Vanish (planned) | Flurry (planned) | Pilfer (planned) |
| Cap | Shadowstep (planned) | Duel (planned) | Jackpot (planned) |

## Save file

Progress is saved after every battle, every talent change and every change in town (see [town-prototype.md](town-prototype.md#save-file)), as plain text in Unity's persistent data folder (`ember-covenant-save.txt`; on Windows under `%USERPROFILE%\AppData\LocalLow\<company>\<product>`). Use **Ember Covenant > Show Save File** to find it and **Ember Covenant > Delete Saved Progress** (or **Start over** on the intro panel) to begin again at level 1. An unreadable save is renamed to `.bad` rather than deleted.

## Not in this build yet

Class changes and multiclass (the record already tracks a level per class, and `HasMastered`), hybrid unlocks, the secondary ability set, new abilities at class levels 3, 5, 8, 12 and 16, tier 4 and capstone talents, Weakened, and gold for respec.
