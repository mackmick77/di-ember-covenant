# The Ember Covenant: Game design document

Exported from the live design doc on Dec 16, 2026. The [Claude Doc](https://claude.ai/artifact/NAEJZJrz9cm8p9tsyaK79p) is the working copy; re-export this file when it changes.

## Overview

The Ember Covenant is a story-driven tactical grid RPG where death has stopped working, and the fallen can be rekindled for a price. It is an original IP for iOS, Android and PC, built in Unity with C#.

**Pitch.** Lead a band of frontier volunteers out of the town of Lanternfall to learn why the dead no longer pass on. Fight turn-based battles on height-mapped grids, grow each character through classes, talent trees and hybrid unlocks, and arm them with gear made by your own crafters.

**Design pillars**

- **Terrain is a weapon.** Height, facing and line of sight decide most fights, so the camera rotates and every map is built around elevation.
- **Characters are built, not bought.** Levels, talent branches and hybrid classes let two units of the same class play very differently.
- **Your town makes your army.** Crafters are a separate roster who turn battle drops into gear with modifiers. Better crafters mean better soldiers.
- **Loss costs, but never ends a run.** No permadeath. A knocked-out unit becomes an ember that can be rekindled, and rekindling costs materials, time or gold.

**Technical and art baseline**

| Area | Decision |
| --- | --- |
| Platforms | iOS, Android, PC (Steam first) |
| Engine | Unity 6, C#, Universal Render Pipeline |
| Art | Stylized low-poly 3D, flat-shaded with warm ember lighting, chibi-proportioned units; built from bought asset packs, recolored to fit |
| Camera | Isometric-style 3D, 4 snap rotations plus zoom, tilt toggle for top-down |
| Session length | Battles of 10 to 20 minutes; mid-battle suspend on mobile |

## Story and world

The dead stopped passing on, and the party learns that their own town caused it.

**The world.** The Vael Reach is a frontier of forests, salt flats and old ruins on the edge of the Ashen Wilds. For as long as anyone remembers, souls have returned to the Great Hearth at death, burned clean and reborn. That cycle is the Ember Covenant, an ancient pact between mortals and the Hearth.

**The break.** A year before the game starts, the dying began to linger as embers: glowing remnants that keep a faint will. Embers can be rekindled into living bodies, but each rekindling is imperfect. Embers left too long go feral and become the Ashborne, the main enemy type.

**Main cast (working names)**

| Character | Role |
| --- | --- |
| Wren Ashby | Protagonist; lamplighter’s apprentice in Lanternfall, starts as a Warrior or Ashwarden |
| Mother Ilse | Lantern Keeper of Lanternfall and Wren’s mentor; quietly central to the twist |
| Corvin Hale | Disgraced Hearth priest who has studied the embers; joins in Act 1 |
| Sable | Rogue and ember smuggler who sells rekindlings on the black market |
| The Pale Choir | Antagonist cult that wants to end death entirely by hoarding embers |

**Act outline**

1. **Act 1, Lanternfall (MVP chapter).** Ashborne raids hit the town. Wren forms a militia, recruits the first crafters and learns to rekindle allies. The act ends with the discovery that the Pale Choir is harvesting embers.
2. **Act 2, The Reach.** The party pursues the Choir across the frontier, gaining hybrid classes and new crafters. Clues point to the Lanterns, the wards that have kept Lanternfall safe from the Wilds for 30 years.
3. **Act 3, The Hearth.** The twist: during a plague 30 years ago, Lanternfall’s founders, Mother Ilse among them, bound the town’s Lanterns to the Hearth. The Lanterns have been siphoning the dead ever since, and the Choir only exploited the crack. The party reaches the Hearth and must decide what to do about the Lanterns.

**Ending.** There is one ending with a final choice: restore the Covenant, which puts out the Lanterns and leaves the town exposed, or renegotiate it at a personal cost. Both lead to the same epilogue with different town scenes, and expansions continue the story from there.

## Home base: Lanternfall

Lanternfall is the hub between battles, and it grows from a raided outpost into a walled town as the player invests in it. Growth is the visible reward for crafting and exploration, and it ties the story’s twist to a place the player has built.

**Buildings**

| Building | What it does | Unlocks |
| --- | --- | --- |
| Barracks | Roster, class changes, talent respec (gold fee) | Start |
| Tavern | Recruit units, rumors, side contracts | Start |
| Forge | Blacksmith: weapons, heavy armor | Act 1, battle 2 |
| Tannery | Leatherworker: medium armor, bows, packs | Act 1 |
| Loom | Tailor: robes, cloaks, light armor | Act 1 |
| Gem bench | Jeweler: rings, amulets, cut gems as modifiers | Act 1 end |
| Still | Alchemist: rekindling reagents, potions, modifier reagents | Act 1, battle 3 |
| Hearth Temple | Rekindle with gold, cleanse Weakened | Act 1 |
| Watchtower | World map, scouting reports on enemy makeup | Start |
| Wall and Lanterns | Town defense level; story-gated | Act 2 |

**Town level.** Each building has 3 to 5 upgrade levels paid in gold and town materials (timber, stone, iron). Upgrades raise crafter level caps, unlock recipes and add recruits with better starting classes.

**Roster cap.** The roster starts at 8 fighters and 3 crafters. Each Barracks upgrade adds 2 fighter slots, up to 16, and each new workshop or workshop upgrade adds a crafter slot, up to 8.

**Town events.** Between battles, short scenes play in town: crafters bicker, recruits ask for favors, and later the Lanterns flicker. Some events start side battles that defend the town on maps of its own streets.

## Combat rules

Battles are turn-based on square-tile maps of about 12×12 to 20×20, with up to 6 player units against 4 to 12 enemies. Each unit gets individual turns on a shared timeline rather than whole-team phases.

**Stats**

| Stat | Effect |
| --- | --- |
| HP | Health; 0 HP knocks the unit out |
| Ember (EP) | Resource for abilities; regenerates 10% per turn |
| Strength | Physical damage |
| Intellect | Spell damage and spell hit |
| Spirit | Healing power and magic resistance |
| Toughness | Physical damage reduction |
| Agility | Evasion, crit chance, turn speed |
| Move / Jump | Tiles per turn / height levels a unit can climb |

**Turn order.** A visible timeline shows the next 10 turns. Speed comes from Agility and gear. Heavy actions such as big spells add delay, so a unit that casts a slow spell acts later next round. Waiting without acting gives a 25% delay reduction.

**A unit’s turn.** Move and act in either order, once each. A move can be undone until the unit acts. The turn ends by choosing a facing.

**Positioning rules**

- **Facing.** Attacks from the side get +15% hit and from behind +30% hit and +15% crit chance.
- **Height.** Each level of height advantage gives +10% damage for melee and +1 range for bows and thrown weapons. Attacking uphill gives −10% per level.
- **Line of sight.** Bows and most spells need a clear line; cover tiles block it. Arcing attacks such as mortars and lobbed potions ignore cover but cost a turn of delay.
- **Terrain.** Water halves Move, ember vents burn units ending a turn on them, and tall grass gives +20% evasion.
- **Zone of control.** Moving out of a tile next to an enemy ends movement. Rogues ignore this.

**Knockout and embers.** A unit at 0 HP becomes an ember on its tile with a 3-turn countdown. Allies can rekindle it in battle with a Kindling Draught or a Priest ability, and it returns at 25% HP. If the countdown runs out, the ember fades and the unit leaves the battle. No unit is ever lost for good.

**After battle.** A faded unit must be rekindled in town by one of two paths:

- **Draught path.** Use a Kindling Draught (Alchemist-crafted). The unit is Weakened, −10% to all stats for the next battle.
- **Temple path.** Pay gold at the Hearth Temple, scaled to unit level. No debuff.

**Win and loss.** Most maps are rout or reach-the-exit objectives; story maps add protect, survive N turns or defeat the leader. If every player unit is down, the battle is lost and the player retries or returns to town keeping XP earned, but no loot.

**Hit preview.** Before confirming, the player sees hit chance, damage range, crit chance and any counterattack.

## Classes

The base game has 9 base classes, all available by the end of Act 1, and 7 hybrid classes unlocked from combined class levels. Every class has 3 talent branches.

**Base classes**

| Class | Role | Weapon and armor | Talent branches | Available |
| --- | --- | --- | --- | --- |
| Warrior | Frontline damage and control | Swords, axes, shields; heavy | Guardian, Berserker, Weaponmaster | Start |
| Priest | Healing, buffs, in-battle rekindling | Maces, staves; light | Mender, Zealot, Ashkeeper | Start |
| Rogue | Mobility, back attacks, theft of materials | Daggers, thrown; medium | Shadow, Duelist, Scavenger | Start |
| Mage | Area damage and terrain effects | Staves, wands; cloth | Cinder, Frost, Arcanist | Start |
| Hunter | Ranged damage, height specialist | Bows, crossbows; medium | Marksman, Trapper, Falconer | Act 1, battle 2 |
| Druid | Terrain shaping, regeneration, shapeshift | Staves, sickles; medium | Grove, Storm, Wildshape | Act 1, battle 4 |
| Tinker | Turrets, traps, gadget support | Hammers, launchers; medium | Artillerist, Engineer, Saboteur | Act 1, battle 5 |
| Cantor | Songs that buff allies in an aura | Lutes, horns; light | Anthem, Dirge, Echo | Act 1, battle 6 |
| Ashwarden | Setting class: commands embers, drains and redirects | Scythes, lanterns; medium | Pyre, Tether, Ashwalker | Act 1, battle 8 |

**The Ashwarden** is the setting’s signature class. It can push a dying enemy’s ember into an ally as a shield, delay an ally’s ember countdown, and turn fading embers into explosions. It also gives the story a mechanical face: Lanternfall’s Lantern Keepers are Ashwardens.

**Hybrid classes** are shown in the progression section below, with their unlock requirements.

## Progression

Progression has three layers: character level for stats, class level for abilities and talent points, and hybrid unlocks from combined class levels.

**Character level (1 to 50).** Earned from all battle XP regardless of class. Each level raises stats along the current class’s growth curve, so time spent as a Warrior makes a sturdier unit even after switching.

**Class level (1 to 20 per class).** Earned only in the active class. Levels 1, 3, 5, 8, 12 and 16 grant core abilities. Every class level from 2 grants 1 talent point for that class’s tree, 19 points in all. Class level 15 counts as mastered.

**Secondary ability set.** A unit can equip the core abilities of one mastered class alongside its active class. A Priest who mastered Warrior can use Shield Wall and Cleave, but not Warrior talents.

**Talent trees.** Each class has 3 branches of 5 tiers. Tier 2 needs 3 points in the branch, tier 3 needs 6, tier 4 needs 10 and the capstone needs 14. With 19 points a unit can take one capstone and dip into a second branch, never two capstones. Respec costs gold at the Barracks.

**Sample tree: Warrior**

| Tier | Guardian (protect) | Berserker (damage) | Weaponmaster (versatility) |
| --- | --- | --- | --- |
| 1 | +10% Toughness | +5% damage per 10% HP missing | Swap weapon type without spending the action |
| 2 | Intercept: take a hit for an adjacent ally once per round | Bloodrush: a kill refunds 50% delay | Axes cleave adjacent tiles; swords riposte |
| 3 | Allies behind you take no back-attack bonus | Ignore Weakened while below 50% HP | +1 range with spears and thrown weapons |
| 4 | Taunt aura, 2 tiles | Cleave crits apply Bleed | Perfect Form: first attack each battle always hits |
| Capstone | Last Stand: cannot fall below 1 HP for 2 turns, once per battle | Unchained: act twice this turn, then skip the next | Arsenal: carry and use two weapon sets in one turn |

**Sample tree: Priest**

| Tier | Mender (healing) | Zealot (holy damage) | Ashkeeper (ember care) |
| --- | --- | --- | --- |
| 1 | +15% healing | Smite scales with Spirit | Ember countdown of nearby allies +1 turn |
| 2 | Heals cleanse one debuff | Heals also damage adjacent undead and Ashborne | Rekindle at 40% HP instead of 25% |
| 3 | Heal radius 1 | Consecrate: tile area that damages Ashborne each turn | Rekindle costs no delay |
| 4 | Overheal becomes a shield | Judgment: +50% damage against the target with the most kills | Units you rekindle skip Weakened after battle |
| Capstone | Sanctuary: area heal over 3 turns, once per battle | Wrath: line attack across the map | Second Flame: rekindle a faded ally, once per battle |

**Sample tree: Mage (summary).** Cinder for burn damage and ember vents, Frost for slows and ice tiles that block movement, Arcanist for EP efficiency and spell range.

**Hybrid unlocks.** Hybrids are full classes with their own trees. They unlock per unit when that unit meets the class levels shown below. Paladin, Spellblade and Beastmaster ship in the MVP; the other four come with Acts 2 and 3.

| Hybrid | Requires | Role | Ships in |
| --- | --- | --- | --- |
| Paladin | Warrior 10 + Priest 5 | Heavy tank with healing auras | MVP (Act 1) |
| Spellblade | Rogue 8 + Mage 8 | Melee caster; blink strikes, enchanted blades | MVP (Act 1) |
| Beastmaster | Hunter 8 + Druid 8 | Commands a companion beast as a second unit | MVP (Act 1) |
| Stormcaller | Mage 10 + Druid 5 | Weather that reshapes terrain map-wide | Act 2 |
| Warcaller | Warrior 8 + Cantor 8 | Shouts that grant allies extra movement | Act 2 |
| Infiltrator | Rogue 8 + Tinker 8 | Deploys traps behind enemy lines, stealth | Act 2 |
| Pyre Saint | Priest 10 + Ashwarden 8 | Rekindles enemy embers as temporary allies | Act 3 |

## Crafting and economy

All good gear is crafted. Battles drop materials, crafters turn them into a base item, and modifier slots on that item take reagents that add stats or effects. Shops sell only basic tier-1 gear.

**Crafters.** Crafters are a separate roster who never fight. They join through story beats and Tavern recruitment, level 1 to 30 by crafting, and each has one personal trait, such as “10% chance to refund a rare material.”

| Crafter | Makes | Supplies to others |
| --- | --- | --- |
| Blacksmith | Swords, axes, maces, heavy armor, shields | Ingots for Jeweler settings and Tinker parts |
| Leatherworker | Bows, medium armor, boots, packs | Straps and bindings |
| Tailor | Robes, cloaks, light armor, banners | Thread and enchanted cloth |
| Jeweler | Rings, amulets, cut gems | Gem modifiers (stat reagents) |
| Alchemist | Kindling Draughts, potions, bombs | Essence modifiers (effect reagents) |

**Materials.** Materials come in 4 tiers (common, fine, rare, relic) and 4 families: metal, hide, fiber and essence. Enemy type and map biome set the drops, so Ashborne drop ember essence and salt-flat maps drop crystal. Rogues with the Scavenger branch add an extra drop roll.

**Gear structure**

- **Base item.** Material tier sets base stats. An iron sword and a starsteel sword differ in damage and in how many slots they can hold.
- **Modifier slots.** Each slot takes one reagent: Jeweler gems for flat stats such as +1 Strength or +5% crit, Alchemist essences for effects such as burn on hit or +1 Jump.
- **Slot count by crafter level.** 1 slot at level 1, 2 at level 10, 3 at level 20, 4 at level 30. Rarer modifiers unlock at the same steps.
- **Masterwork.** Each craft rolls a masterwork chance of 2% plus 0.5% per crafter level. A masterwork item gets one bonus slot, +10% base stats and the crafter’s name, as in “Hilde’s Starsteel Cleaver.”
- **Reforging.** Modifiers can be pulled out to swap them, destroying the reagent. No durability or breakage.

**Expeditions.** Idle crafters can leave town on gathering expeditions to regions the party has cleared. An expedition lasts a set number of battles rather than real time, and the crafter cannot craft while away. It returns materials from that region’s families with a small chance of a rare find, and Watchtower upgrades unlock new destinations.

**Gold.** Gold comes from battle rewards, side contracts and selling surplus materials. It is spent on Temple rekindling, building upgrades, talent respecs, recruiting and basic shop gear. Crafting itself costs only materials, which keeps the loop focused on what you found in battle.

## UI and platform notes

One UI layout serves all platforms in landscape, with touch targets sized for phones and keyboard, mouse and controller support on PC.

**Battle screen**

- Turn timeline across the top; selected unit card bottom-left; action menu bottom-right.
- Tap or click a unit, tap a tile to preview the path, tap again to confirm. The same pattern applies to targeting.
- Rotate the camera with on-screen buttons, a two-finger twist, Q and E keys or the shoulder buttons. Height numbers show on tiles while a unit is selected.
- The hit preview panel shows hit %, damage range, crit % and counterattack before every confirm.
- Speed controls of 1x, 2x and 4x for enemy turns, and an auto-skip for animations.

**Platform specifics**

| Platform | Input | Notes |
| --- | --- | --- |
| iOS and Android | Touch | Landscape only; minimum 44pt touch targets; suspend and resume mid-battle; target 60 fps on 2021-era mid-range phones |
| PC (Steam) | Mouse, keyboard, controller | Full rebinding; Steam Deck verified as a goal; ultrawide UI anchoring |

**Accessibility.** Colorblind-safe tile highlights with shape markers, text size options, and a toggle to show exact numbers everywhere.

**Unity architecture notes**

- Classes, abilities, talents, items, materials and modifiers are ScriptableObjects, so content is data, not code, and expansions add assets without engine changes.
- Combat runs as pure C# rules separate from presentation. That makes the rules unit-testable in NUnit and keeps the door open for replays.
- Addressables for expansion content, so each expansion downloads as its own bundle.
- Saves are versioned JSON, local first. Cross-save comes later through a cloud save service keyed to a player account.

## Monetization and expansions

The game is a one-time purchase with paid story expansions. There are no ads, no loot boxes and no paid consumables, so rekindling can never be bought with real money.

| Product | What it contains | Notes |
| --- | --- | --- |
| Base game | Acts 1 to 3, 9 base classes, 7 hybrids, 5 crafters | Tentatively $15; mobile is the same build |
| Mobile free demo | Act 1 through the first town upgrade (about 6 battles) | One-time in-app unlock for the full game; demo saves carry over |
| Expansion (per region) | New region and story chapter, 2 to 3 new classes or hybrids, new talents, materials and gear tiers, 1 new crafter specialty | Tentatively $5 to $10; requires base game; delivered as Addressables bundles |

**Expansion ideas.** A sunken coast where embers drift in the tide, or the Choir’s home city after the ending. Each expansion should add a material family or terrain rule, not only content.

**Early release.** Act 1 goes out early on all three platforms, but only Steam can charge for it:

- **Steam:** paid Early Access with Act 1; Acts 2 and 3 arrive as free updates.
- **Android:** a Google Play open testing track, which the store shows as early access. Players install it for free and give feedback.
- **iOS:** a TestFlight public link. Apple has no paid early access, so iOS earns nothing until full launch.

**Multiplayer (post-MVP).** The campaign stays PvE, and co-op and PvP both come after the MVP. Co-op lets two players split a squad in campaign and side battles. PvP comes in two steps: first asynchronous PvP, where a player sets a defense squad that others attack against the AI, then live 1v1 turn-based battles with a turn timer. PvP uses level sync and caps modifier slots so crafted gear stays fair. It needs a backend for accounts and matchmaking, which can be shared with cross-save.

## Scope and MVP milestone plan

The MVP is Act 1: a complete, sellable first chapter that proves the combat, progression and crafting loops. Acts 2 and 3 reuse the same systems and add content.

**In the MVP:** 9 base classes, 3 hybrids, all 5 crafters, 12 to 15 battles, Lanternfall with its first upgrade levels, mobile demo and unlock.

**Deferred:** Acts 2 and 3, the other 4 hybrids, co-op, PvP, cross-save, controller polish beyond basics, localization beyond English.

**MVP roadmap: solo and part-time, Act 1 ships in about 31 months**

| Milestone | Length | Scope | Gate to pass before the next |
| --- | --- | --- | --- |
| M0 Combat prototype | About 4 months | Grid, height, turn timeline, facing, line of sight; 3 classes, 1 test map, greybox art, combat rules in pure C# | A 10-minute greybox fight is fun to replay |
| M1 Vertical slice | About 7 months | 4 base classes with full talent trees; embers and rekindling; hub stub, Blacksmith and Alchemist, 3 maps from bought asset packs | 5 outside playtesters finish the slice and want more |
| M2 Systems complete | About 8 months | All 9 base classes plus Paladin, Spellblade, Beastmaster; all 5 crafters, modifiers, masterwork, town upgrades | A new map goes from blockout to playable in a week |
| M3 Act 1 content | About 8 months | 12 to 15 story battles, town events, saves and settings; mobile demo cut with the one-time unlock flow | Act 1 plays start to finish on all 3 platforms |
| M4 Act 1 release | About 4 months | Balance, polish and store pages on Steam, iOS and Android; Steam Early Access, Play open testing and TestFlight | — |

Each milestone ends at a gate that must pass before the next starts. Durations assume one developer working part-time, about 10 to 15 hours a week, using bought art, animation and audio packs and Claude for code and design help. More hours or contracted art would shorten them.

## Open questions for MacK

- [ ] **Prices.** Tentatively $15 for the base game and $5 to $10 per expansion. What should the one-time unlock that turns the free mobile demo into the full game cost, and should it match the PC price?
- [ ] **Names.** Lanternfall, the Ashwarden and the other working names stay for now. Revisit later.
