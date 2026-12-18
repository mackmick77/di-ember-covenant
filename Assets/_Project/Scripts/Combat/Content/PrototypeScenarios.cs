using System.Collections.Generic;

namespace EmberCovenant.Combat.Content
{
    /// <summary>
    /// The prototype's battlefields. Names, layouts and enemy mixes are placeholders.
    /// Map legend (see <see cref="BattleMap.FromRows"/>): . ground, w water, g tall grass, r rock,
    /// v ember vent, # wall, x fence, t tree, ~ deep water, f floorboards, b bridge.
    /// North is the first row; heroes start in the south.
    /// </summary>
    public static class PrototypeScenarios
    {
        public static Scenario SaltmarshFord { get; } = new Scenario
        {
            Id = "saltmarsh",
            Name = "Saltmarsh Ford",
            Title = "Skirmish at Saltmarsh Ford",
            Blurb = "Four heroes must rout five Ashborne at the river ford.",
            VictoryLine = "The ford is held",
            Heights = PrototypeContent.SaltmarshHeights,
            Terrain = PrototypeContent.SaltmarshTerrain,
            HeroStarts = new[]
            {
                ("wren", new GridPos(4, 8), Facing.North),
                ("corvin", new GridPos(2, 10), Facing.North),
                ("maren", new GridPos(1, 8), Facing.East),
                ("sable", new GridPos(6, 10), Facing.East),
            },
            Enemies = new[]
            {
                ("Ash Brute", "brute", new GridPos(9, 2), Facing.South),
                ("Ash Husk", "husk", new GridPos(7, 3), Facing.West),
                ("Cinder Hound", "hound", new GridPos(5, 1), Facing.South),
                ("Ash Archer", "archer", new GridPos(10, 1), Facing.West),
                ("Ember Wisp", "wisp", new GridPos(8, 4), Facing.West),
            },
            Bag = new Dictionary<string, int> { [PrototypeContent.KindlingDraught] = 2, [PrototypeContent.HealingTonic] = 2 },
        };

        /// <summary>
        /// A burned-out farmhouse on the edge of town. The Ash Brute holds the house: the south door,
        /// the east door and a collapsed gap in the north wall are the ways in, and the old hearth
        /// still smolders (ember vent). Fences pen the hounds in the east paddock and line the west
        /// field; arrows fly over fences but not through walls. An archer watches from the knoll.
        /// </summary>
        public static Scenario AbandonedFarmhouse { get; } = new Scenario
        {
            Id = "farmhouse",
            Name = "Hollis Farm",
            Title = "Ambush at Hollis Farm",
            Blurb = "Ashborne have nested in an abandoned farmhouse on the outskirts of town. Walls block sight, " +
                    "fences only block feet, and the old hearth still burns.",
            VictoryLine = "The farmhouse is cleared",
            Heights = new[]
            {
                "322000000000", // 0  knoll (NW) and the overgrown field
                "321000000000", // 1
                "211111111000", // 2  house foundation is 1 high (x2-8, y2-6)
                "101111111000", // 3
                "001111111000", // 4
                "001111111000", // 5
                "001111111000", // 6
                "000000000000", // 7
                "000000000000", // 8
                "000000000000", // 9
                "000000000001", // 10
                "000000000011", // 11
            },
            Terrain = new[]
            {
                "tt..ggggg.tt", // 0
                "t...ggggg...", // 1
                "..####.##.r.", // 2  collapsed gap in the north wall (x6), stone well (x10)
                "..#vffff#...", // 3  smoldering hearth (x3)
                "..#fffff..g.", // 4  east door (x8)
                "..#fffff#gg.", // 5
                "..###.###...", // 6  south door (x5)
                "x........xxx", // 7  paddock fence
                "x..r.....x..", // 8  broken cart (x3)
                "x..g.....x..", // 9
                "...gg.......", // 10
                "t.ggg.....tt", // 11
            },
            HeroStarts = new[]
            {
                ("wren", new GridPos(5, 9), Facing.North),
                ("corvin", new GridPos(6, 11), Facing.North),
                ("maren", new GridPos(2, 10), Facing.North),
                ("sable", new GridPos(7, 10), Facing.North),
            },
            Enemies = new[]
            {
                ("Ash Brute", "brute", new GridPos(5, 4), Facing.South),
                ("Ash Husk", "husk", new GridPos(4, 3), Facing.South),
                ("Ash Husk", "husk", new GridPos(9, 5), Facing.South),
                ("Cinder Hound", "hound", new GridPos(10, 9), Facing.West),
                ("Ash Archer", "archer", new GridPos(1, 1), Facing.South),
                ("Ember Wisp", "wisp", new GridPos(6, 1), Facing.South),
            },
            Bag = new Dictionary<string, int> { [PrototypeContent.KindlingDraught] = 2, [PrototypeContent.HealingTonic] = 2 },
        };

        /// <summary>
        /// A river drops off a 6-high cliff into a deep plunge pool, then winds south past a wooden
        /// bridge. Only the wisp can cross deep water. The west side is a staircase anyone can climb;
        /// the east ledges need Jump 2 (Warrior, Rogue). Archers hold the clifftop and the east ledge.
        /// </summary>
        public static Scenario Waterfall { get; } = new Scenario
        {
            Id = "waterfall",
            Name = "Veilfall",
            Title = "Clash at Veilfall",
            Blurb = "A river plunges off the cliffs into a deep pool. Archers hold the high ground: climb the west " +
                    "steps or scale the east ledges, and use the bridge to cross the river.",
            VictoryLine = "The falls are quiet again",
            Heights = new[]
            {
                "666666666666", // 0  clifftop, river on top (x5-6)
                "666666666666", // 1
                "556663366655", // 2  the falls (x5-6) drop toward the pool
                "443100001355", // 3  west steps (x0-2) / plunge pool (x4-7) / east ledges (x9-11)
                "332100001233", // 4
                "221000000123", // 5
                "110000000112", // 6
                "100000000011", // 7
                "000000110000", // 8  bridge deck (x6-7) is 1 high
                "000000000011", // 9
                "100000000011", // 10
                "110000000001", // 11
            },
            Terrain = new[]
            {
                "tt...ww...tt", // 0
                "t..r.ww..g.t", // 1
                "...r.~~.....", // 2  falling water
                "...g~~~~....", // 3  plunge pool
                "..g.~~~~g..t", // 4
                "t..g.ww.r...", // 5  river runs south
                "...g.ww..g..", // 6
                ".t....ww....", // 7
                "....g.bb...t", // 8  bridge
                ".......ww.g.", // 9
                "t.g....ww...", // 10
                "tt......ww.t", // 11
            },
            HeroStarts = new[]
            {
                ("wren", new GridPos(3, 9), Facing.North),
                ("corvin", new GridPos(2, 11), Facing.North),
                ("maren", new GridPos(1, 9), Facing.North),
                ("sable", new GridPos(4, 10), Facing.North),
            },
            Enemies = new[]
            {
                ("Ash Brute", "brute", new GridPos(8, 8), Facing.West),
                ("Ash Husk", "husk", new GridPos(2, 5), Facing.South),
                ("Ash Husk", "husk", new GridPos(8, 7), Facing.West),
                ("Cinder Hound", "hound", new GridPos(9, 5), Facing.South),
                ("Ash Archer", "archer", new GridPos(4, 1), Facing.South),
                ("Ash Archer", "archer", new GridPos(10, 3), Facing.West),
                ("Ember Wisp", "wisp", new GridPos(6, 3), Facing.South),
            },
            Bag = new Dictionary<string, int> { [PrototypeContent.KindlingDraught] = 2, [PrototypeContent.HealingTonic] = 2 },
        };

        /// <summary>Every battlefield, in the order the picker shows them.</summary>
        public static IReadOnlyList<Scenario> All { get; } = new[] { SaltmarshFord, AbandonedFarmhouse, Waterfall };

        /// <summary>The scenario with this id, or Saltmarsh Ford if there is none.</summary>
        public static Scenario Find(string id)
        {
            foreach (var s in All) if (s.Id == id) return s;
            return SaltmarshFord;
        }
    }
}
