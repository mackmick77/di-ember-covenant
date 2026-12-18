# Combat prototype: Skirmish at Saltmarsh Ford

A playable browser prototype of the combat rules from the [game design document](game-design-document.md). It exists to test whether the core fight is fun before any Unity work, and it is the reference the Unity port in `Assets/_Project/Scripts/Combat/` follows.

- **Play it:** [Claude artifact](https://claude.ai/artifact/AH1Yi2UCBZSmb3GUfkTAbj)
- **Source:** [`prototype/browser/index.html`](../prototype/browser/index.html), one self-contained HTML file (canvas 2D, isometric). Open it in any browser.
- **Status:** all numbers are placeholders. They were picked to make one fight readable, not balanced.

## The scenario

A 12×12 height-mapped river ford. Four heroes must rout five Ashborne. The battle is won when no enemy is standing and lost when no hero is standing (embers do not count as standing).

| Side | Unit | Class | Start tile (x, y) |
| --- | --- | --- | --- |
| Heroes | Wren | Warrior | 4, 8 |
| Heroes | Corvin | Priest | 2, 10 |
| Heroes | Maren | Mage | 1, 8 |
| Heroes | Sable | Rogue | 6, 10 |
| Ashborne | Ash Brute | Ashborne leader | 9, 2 |
| Ashborne | Ash Husk | Ashborne | 7, 3 |
| Ashborne | Cinder Hound | Ashborne beast | 5, 1 |
| Ashborne | Ash Archer | Ashborne archer | 10, 1 |
| Ashborne | Ember Wisp | Ashborne caster (flies) | 8, 4 |

The party carries 2 Kindling Draughts and 2 Healing Tonics, shared.

Maren is an invented name for the prototype's Mage; she is not in the GDD cast.

## Rules as implemented

**Turn order (CT timeline).** Every unit has a charge-time counter. When no unit has 100 CT or more, every unit gains CT equal to its Speed. The unit with the most CT acts (ties: higher Speed, then lower unit id). After its turn a unit pays 100 CT if it acted, or 75 if it only moved or waited. Heavy abilities add delay on top of the 100 (Rekindle +20, Cinderburst +40). The UI predicts the next 10 turns.

**A unit's turn.** At the start of its turn a unit regains 10% of max EP and drops any Shield Wall. It may move and act once each, in either order, and can undo the move until it acts. It ends the turn by choosing a facing.

**Movement.**

- Move points per turn from the class. Water costs 2; flying units (Ember Wisp) pay 1.
- A unit can climb up to its Jump in height and drop up to Jump + 1.
- Rock tiles are impassable and block line of sight.
- Units can pass through allies but not enemies or embers, and cannot end on an occupied tile.
- **Zone of control:** stepping out of a tile next to an enemy ends movement. The Rogue ignores this.

**Range and line of sight.**

- Range is Manhattan distance with a min and max per ability.
- Ranged weapons (Throw Knife, Ash Arrow) get +1 max range per level of height advantage.
- Melee can't reach a target more than 2 height levels away.
- Line of sight is checked for abilities that need it at distance 2 or more: the line from 1 unit above the attacker's tile to 1 unit above the target's tile is blocked by rocks or by terrain higher than the line (with 0.2 tolerance).

**Facing.** Each unit faces north, east, south or west. An attacker is in *front*, at the *side* or *behind* depending on where it stands relative to the defender's facing (a diagonal counts as side). Side attacks get +15 hit, back attacks +30 hit and +15 crit. A unit in Shield Wall counts every attacker as front.

**Attack math.**

| Part | Physical | Magical / Holy |
| --- | --- | --- |
| Base damage | Strength × power | Intellect × power (Holy: Spirit × power) |
| Mitigation | defender Toughness × 0.6 | defender Spirit × 0.5 |
| Hit chance | 85 + attacker Agility × 0.5 − defender Agility × 1.5 − 20 if defender is in tall grass | 95 − defender Spirit × 0.5 |

Multipliers on base damage, in order:

- **Height (melee only):** × (1 + 0.1 × height difference), difference clamped to −3..+3.
- **Ambush:** × 1.6 when not attacking from the front.
- **Shield Wall:** × 0.6 when the defender is guarding.

Then damage = max(1, base × multipliers − mitigation). The damage range is floor(damage × 0.9) to ceil(damage × 1.1), at least 1. Hit chance gets the facing bonus and is clamped to 5..100. Crit chance = 5 + attacker Agility × 0.5 (+15 from behind), clamped to 0..100. A crit deals × 1.5.

**Healing.** Spirit × power (or a flat amount for items), ±10%, capped at missing HP.

**Counters.** Warriors and the Ash Brute counter single-target melee attacks with their basic attack at 75% damage, if they survive. Counters turn the defender to face the attacker and never crit.

**Knockout and embers.**

- A hero at 0 HP becomes an ember on its tile with a countdown of 3. The ember keeps its place on the timeline; on each of its turns the countdown drops by 1, and at 0 the ember fades and the hero leaves the battle.
- Rekindle (Priest, range 1–2) or a Kindling Draught (range 1) returns the ember at 25% max HP.
- Enemies crumble at 0 HP; they don't leave embers. (The GDD doesn't say yet whether enemies should.)

**Terrain.**

| Tile | Effect |
| --- | --- |
| Ground | None |
| Water | Costs 2 move |
| Tall grass | −20 hit for attacks against a unit standing in it |
| Rock | Impassable, blocks line of sight |
| Ember vent | Burns a hero who ends a turn on it for 12% of max HP |

**Enemy AI.** For every reachable tile and every usable ability and target, the AI scores expected damage (hit × average damage × crit bonus), +25 × hit chance if the hit could kill, +4 against Priests and Mages, −8 if the target would counter. Heals are scored by expected HP restored and only used on allies missing more than 20 HP. Ranged units add a bonus for staying up to 4 steps from the nearest hero. If nothing scores above 0, the unit walks toward the nearest hero (ranged units hold back from within 2 steps). It then faces the nearest hero.

## Placeholder tuning

### Classes

| Class | HP | EP | Str | Int | Spi | Tou | Agi | Move | Jump | Speed | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Warrior | 120 | 40 | 16 | 4 | 6 | 12 | 8 | 4 | 2 | 7 | Counters melee |
| Priest | 85 | 70 | 9 | 8 | 16 | 7 | 9 | 4 | 1 | 7 | |
| Mage | 70 | 80 | 5 | 18 | 10 | 5 | 9 | 3 | 1 | 6 | |
| Rogue | 85 | 50 | 13 | 4 | 6 | 7 | 16 | 5 | 3 | 9 | Ignores zone of control |
| Ash Brute | 130 | 0 | 17 | 0 | 5 | 13 | 5 | 3 | 1 | 5 | Counters melee |
| Ash Husk | 80 | 0 | 12 | 0 | 4 | 8 | 6 | 4 | 1 | 6 | |
| Cinder Hound | 60 | 0 | 11 | 0 | 4 | 5 | 15 | 6 | 3 | 9 | |
| Ash Archer | 65 | 30 | 11 | 0 | 5 | 6 | 10 | 3 | 2 | 7 | Keeps range |
| Ember Wisp | 55 | 60 | 3 | 14 | 9 | 4 | 11 | 4 | 4 | 7 | Flies, keeps range |

Speed is a separate stat in the prototype; the GDD derives it from Agility and gear.

### Abilities

| Ability | User | Kind | Power | Range | EP | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| Strike | Warrior | Physical melee | 1.6 | 1 | 0 | |
| Cleave | Warrior | Physical melee | 1.15 | 1 | 12 | Hits every enemy next to the user; never countered |
| Shield Wall | Warrior | Buff | – | self | 10 | −40% damage and no flank bonus until next turn |
| Mace | Priest | Physical melee | 1.3 | 1 | 0 | |
| Mend | Priest | Heal | 2.0 | 0–3 | 10 | |
| Rekindle | Priest | Revive | – | 1–2 | 24 | Ember returns at 25% HP; +20 delay |
| Smite | Priest | Holy | 1.7 | 1–3 | 12 | Line of sight |
| Staff | Mage | Physical melee | 1.1 | 1 | 0 | |
| Firebolt | Mage | Magical | 2.0 | 2–5 | 10 | Line of sight |
| Cinderburst | Mage | Magical | 1.55 | 2–4 | 24 | Target tile + 4 neighbors, hits allies; line of sight; +40 delay |
| Stab | Rogue | Physical melee | 1.5 | 1 | 0 | |
| Throw Knife | Rogue | Physical ranged | 1.1 | 2–3 | 6 | +1 range per height level; line of sight |
| Ambush | Rogue | Physical melee | 1.4 | 1 | 14 | × 1.6 from side or back |
| Slam | Ash Brute | Physical melee | 1.6 | 1 | 0 | |
| Claw | Ash Husk | Physical melee | 1.5 | 1 | 0 | |
| Bite | Cinder Hound | Physical melee | 1.4 | 1 | 0 | |
| Ash Arrow | Ash Archer | Physical ranged | 1.4 | 2–5 | 0 | +1 range per height level; line of sight |
| Kick | Ash Archer | Physical melee | 1.0 | 1 | 0 | |
| Cinder Spit | Ember Wisp | Magical | 1.6 | 1–4 | 10 | Line of sight |
| Ash Mend | Ember Wisp | Heal | 2.2 | 0–3 | 15 | |
| Kindling Draught | Item | Revive | – | 1 | – | Ember returns at 25% HP |
| Healing Tonic | Item | Heal | flat 40 | 0–1 | – | |

### Map

Height (0–3) and terrain per row, y = 0 at the top (north). Terrain: `.` ground, `w` water, `g` tall grass, `r` rock, `v` ember vent. The Unity prototype adds two more maps and more terrain; see [maps.md](maps.md).

```
height          terrain
000000123333    ..w.........
000000123333    ..ww........
000000112332    ...ww...r...
100000012222    .....w...gg.
110000011111    .g...ww.....
210000000110    ...g..ww.vr.
221000000000    ..r.gv..w...
321000000000    ......r.ww..
321100000000    .....gg..ww.
221000000000    ....rg....ww
110000000000    ...........w
000000000000    ............
```

## Differences from the GDD

These are prototype choices MacK hasn't confirmed:

- Speed is its own stat rather than coming from Agility and gear.
- "Waiting gives a 25% delay reduction" is implemented as paying 75 CT instead of 100 when the unit doesn't act.
- Enemies crumble instead of leaving embers.
- Heavy actions use fixed delays (+20, +40) on top of the action cost.
- There are no arcing attacks (ignore cover, cost delay) yet.
- The GDD says water halves Move; the prototype makes each water tile cost 2.
