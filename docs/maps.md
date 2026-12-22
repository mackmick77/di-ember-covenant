# Prototype battlefields

Three 12×12 maps, picked at the Watchtower before a battle (the results screen has **Return to Lanternfall** to go back). Map data lives in `Assets/_Project/Scripts/Combat/Content/PrototypeScenarios.cs`; each map is a `Scenario` (rows of heights and terrain, hero starts, enemies, item bag and intro text). Names, layouts and enemy mixes are placeholders.

## Terrain

| Char | Terrain | Rules |
| --- | --- | --- |
| `.` | Ground | – |
| `w` | Water | Costs 2 move (fliers 1) |
| `g` | Tall grass | Physical attacks against a unit here get −20 hit |
| `r` | Rock | Impassable, can't be targeted, blocks line of sight |
| `v` | Ember vent | Burns a hero who ends a turn here |
| `#` | Wall | Impassable, can't be targeted, blocks line of sight |
| `x` | Fence | Impassable and can't be targeted, but arrows and spells pass over it |
| `t` | Tree | Impassable, can't be targeted, blocks line of sight |
| `~` | Deep water | Only fliers can enter; doesn't block line of sight |
| `f` | Floorboards | Plays like ground |
| `b` | Bridge | Plays like ground |

Walls, fences, trees, deep water, floorboards and bridges are new with these maps. A water tile 2+ levels below a neighboring water tile is drawn with a falling-water sheet and foam.

## Saltmarsh Ford

The original river ford, unchanged: 4 heroes against 5 Ashborne. See [combat-prototype.md](combat-prototype.md#map).

## Hollis Farm (abandoned farmhouse)

```
height          terrain
322000000000    tt..ggggg.tt
321000000000    t...ggggg...
211111111000    ..####.##.r.
101111111000    ..#vffff#...
001111111000    ..#fffff..g.
001111111000    ..#fffff#gg.
001111111000    ..###.###...
000000000000    x........xxx
000000000000    x..r.....x..
000000000000    x..g.....x..
000000000001    ...gg.......
000000000011    t.ggg.....tt
```

A burned-out farmhouse on the outskirts of town. The Ash Brute and a Husk hold the house, which stands on a 1-high foundation. The ways in are the south door, the east door and a collapsed gap in the north wall; the old hearth inside still smolders (ember vent). A Cinder Hound waits in the fenced paddock to the east, an Ash Archer watches from the knoll to the northwest and an Ember Wisp drifts over the overgrown field. Arrows fly over fences but not through walls, so the house is the safe approach and the yard is the fast one.

Enemies (6): Ash Brute, 2 Ash Husks, Cinder Hound, Ash Archer, Ember Wisp.

## Veilfall (waterfall)

```
height          terrain
666666666666    tt...ww...tt
666666666666    t..r.ww..g.t
556663366655    ...r.~~.....
443100001355    ...g~~~~....
332100001233    ..g.~~~~g..t
221000000123    t..g.ww.r...
110000000112    ...g.ww..g..
100000000011    .t....ww....
000000110000    ....g.bb...t
000000000011    .......ww.g.
100000000011    t.g....ww...
110000000001    tt......ww.t
```

A river runs across the 6-high clifftop, drops into a deep plunge pool and winds south past a wooden bridge. Only the Ember Wisp can cross deep water. The west side is a staircase anyone can climb; the east ledges need Jump 2 (Warrior and Rogue). One Ash Archer holds the clifftop and another the east ledge, with the Brute and a Husk at the far end of the bridge. This is the hardest of the three.

Enemies (7): Ash Brute, 2 Ash Husks, Cinder Hound, 2 Ash Archers, Ember Wisp.

## Balance check

With the enemy AI playing both sides (100 seeds each, level 1 party), the hero side wins Saltmarsh Ford 85%, Hollis Farm 95% and Veilfall 60% of the time. A human player usually does better than the AI. These are rough placeholders to tune after playtesting.

Rows run north (top) to south; heroes start in the south.
