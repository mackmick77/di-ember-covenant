using System.Collections.Generic;

namespace EmberCovenant.Combat.Content
{
    /// <summary>
    /// The browser prototype's classes, abilities and map (docs/combat-prototype.md), as C# data.
    /// Every number is a placeholder. In M1 this moves to ScriptableObjects so it can be tuned in the editor.
    /// </summary>
    public static class PrototypeContent
    {
        public const string KindlingDraught = "draught";
        public const string HealingTonic = "tonic";

        public static IReadOnlyDictionary<string, AbilityDefinition> Abilities { get; } = BuildAbilities();
        public static IReadOnlyDictionary<string, ClassDefinition> Classes { get; } = BuildClasses();

        public static readonly string[] SaltmarshHeights =
        {
            "000000123333", "000000123333", "000000112332", "100000012222",
            "110000011111", "210000000110", "221000000000", "321000000000",
            "321100000000", "221000000000", "110000000000", "000000000000",
        };

        public static readonly string[] SaltmarshTerrain =
        {
            "..w.........", "..ww........", "...ww...r...", ".....w...gg.",
            ".g...ww.....", "...g..ww.vr.", "..r.gv..w...", "......r.ww..",
            ".....gg..ww.", "....rg....ww", "...........w", "............",
        };

        /// <summary>The 4 prototype heroes: save id, name, class and where they start at Saltmarsh Ford.</summary>
        public static readonly (string id, string name, string classId, GridPos start, Facing facing)[] StartingHeroes =
        {
            ("wren", "Wren", "warrior", new GridPos(4, 8), Facing.North),
            ("corvin", "Corvin", "priest", new GridPos(2, 10), Facing.North),
            ("maren", "Maren", "mage", new GridPos(1, 8), Facing.East),
            ("sable", "Sable", "rogue", new GridPos(6, 10), Facing.East),
        };

        /// <summary>
        /// A fresh Skirmish at Saltmarsh Ford: 4 heroes against 5 Ashborne. Pass the saved party to
        /// field the heroes with their levels and talents; without one they fight at level 1.
        /// </summary>
        public static Battle SaltmarshFord(Progression.PartyProgress party = null)
        {
            var map = BattleMap.FromRows(SaltmarshHeights, SaltmarshTerrain);
            var c = Classes;
            var units = new List<BattleUnit>();
            for (int i = 0; i < StartingHeroes.Length; i++)
            {
                var (id, name, classId, start, facing) = StartingHeroes[i];
                var record = party?.Find(id);
                units.Add(record != null
                    ? Progression.HeroFactory.Create(record, i, Team.Heroes, start, facing)
                    : new BattleUnit(i, name, Team.Heroes, c[classId], start, facing) { HeroId = id });
            }
            units.AddRange(new[]
            {
                new BattleUnit(4, "Ash Brute", Team.Enemies, c["brute"], new GridPos(9, 2), Facing.South),
                new BattleUnit(5, "Ash Husk", Team.Enemies, c["husk"], new GridPos(7, 3), Facing.West),
                new BattleUnit(6, "Cinder Hound", Team.Enemies, c["hound"], new GridPos(5, 1), Facing.South),
                new BattleUnit(7, "Ash Archer", Team.Enemies, c["archer"], new GridPos(10, 1), Facing.West),
                new BattleUnit(8, "Ember Wisp", Team.Enemies, c["wisp"], new GridPos(8, 4), Facing.West),
            });
            var bag = new Dictionary<string, int> { [KindlingDraught] = 2, [HealingTonic] = 2 };
            return new Battle(map, units, Abilities, bag);
        }

        /// <summary>Hero ability ids, including the shared items.</summary>
        public static IEnumerable<string> HeroActions(BattleUnit u)
        {
            foreach (var a in u.Class.Abilities) yield return a;
            yield return KindlingDraught;
            yield return HealingTonic;
        }

        private static Dictionary<string, ClassDefinition> BuildClasses()
        {
            ClassDefinition C(string id, string name, int hp, int ep, int str, int intl, int spi, int tou, int agi,
                int mv, int jp, int spd, params string[] abilities) => new ClassDefinition
            {
                Id = id, Name = name, MaxHp = hp, MaxEp = ep, Strength = str, Intellect = intl, Spirit = spi,
                Toughness = tou, Agility = agi, Move = mv, Jump = jp, Speed = spd, Abilities = abilities,
            };

            var list = new[]
            {
                C("warrior", "Warrior", 120, 40, 16, 4, 6, 12, 8, 4, 2, 7, "strike", "cleave", "wall"),
                C("priest", "Priest", 85, 70, 9, 8, 16, 7, 9, 4, 1, 7, "mace", "mend", "rekindle", "smite"),
                C("mage", "Mage", 70, 80, 5, 18, 10, 5, 9, 3, 1, 6, "staff", "firebolt", "burst"),
                C("rogue", "Rogue", 85, 50, 13, 4, 6, 7, 16, 5, 3, 9, "stab", "knife", "ambush"),
                C("brute", "Ashborne leader", 130, 0, 17, 0, 5, 13, 5, 3, 1, 5, "slam"),
                C("husk", "Ashborne", 80, 0, 12, 0, 4, 8, 6, 4, 1, 6, "claw"),
                C("hound", "Ashborne beast", 60, 0, 11, 0, 4, 5, 15, 6, 3, 9, "bite"),
                C("archer", "Ashborne archer", 65, 30, 11, 0, 5, 6, 10, 3, 2, 7, "arrow", "kick"),
                C("wisp", "Ashborne caster", 55, 60, 3, 14, 9, 4, 11, 4, 4, 7, "spit", "ashmend"),
            };
            var d = new Dictionary<string, ClassDefinition>();
            foreach (var cls in list) d[cls.Id] = cls;
            // Growth per character level: HP, EP, Str, Int, Spi, Tou, Agi. Placeholders.
            d["warrior"].Growth = new UnitStats(9, 2, 2, 0, 1, 2, 1);
            d["priest"].Growth = new UnitStats(6, 4, 1, 1, 2, 1, 1);
            d["mage"].Growth = new UnitStats(5, 5, 0, 2, 1, 1, 1);
            d["rogue"].Growth = new UnitStats(6, 2, 1, 0, 1, 1, 2);
            d["warrior"].CountersMelee = true;
            d["brute"].CountersMelee = true;
            d["rogue"].IgnoresZoneOfControl = true;
            d["wisp"].Flies = true;
            d["archer"].PrefersRange = true;
            d["wisp"].PrefersRange = true;
            d["priest"].IsPriorityTarget = true;
            d["mage"].IsPriorityTarget = true;
            return d;
        }

        private static Dictionary<string, AbilityDefinition> BuildAbilities()
        {
            AbilityDefinition Melee(string id, string name, double power, int ep = 0) => new AbilityDefinition
            {
                Id = id, Name = name, Kind = AbilityKind.Physical, Target = TargetKind.Foe, Power = power,
                MinRange = 1, MaxRange = 1, IsMelee = true, EpCost = ep,
            };

            var list = new[]
            {
                Melee("strike", "Strike", 1.6),
                new AbilityDefinition { Id = "cleave", Name = "Cleave", Kind = AbilityKind.Physical, Target = TargetKind.Foe,
                    Shape = AreaShape.AroundUser, Power = 1.15, MinRange = 1, MaxRange = 1, IsMelee = true, EpCost = 12 },
                new AbilityDefinition { Id = "wall", Name = "Shield Wall", Kind = AbilityKind.Guard, Target = TargetKind.Self,
                    MinRange = 0, MaxRange = 0, EpCost = 10 },
                Melee("mace", "Mace", 1.3),
                new AbilityDefinition { Id = "mend", Name = "Mend", Kind = AbilityKind.Heal, Target = TargetKind.Ally,
                    Power = 2, MinRange = 0, MaxRange = 3, EpCost = 10 },
                new AbilityDefinition { Id = "rekindle", Name = "Rekindle", Kind = AbilityKind.Revive, Target = TargetKind.Ember,
                    MinRange = 1, MaxRange = 2, EpCost = 24, Delay = 20 },
                new AbilityDefinition { Id = "smite", Name = "Smite", Kind = AbilityKind.Holy, Target = TargetKind.Foe,
                    Power = 1.7, MinRange = 1, MaxRange = 3, EpCost = 12, NeedsLineOfSight = true },
                Melee("staff", "Staff", 1.1),
                new AbilityDefinition { Id = "firebolt", Name = "Firebolt", Kind = AbilityKind.Magical, Target = TargetKind.Foe,
                    Power = 2, MinRange = 2, MaxRange = 5, EpCost = 10, NeedsLineOfSight = true },
                new AbilityDefinition { Id = "burst", Name = "Cinderburst", Kind = AbilityKind.Magical, Target = TargetKind.Tile,
                    Shape = AreaShape.Plus, Power = 1.55, MinRange = 2, MaxRange = 4, EpCost = 24, NeedsLineOfSight = true, Delay = 40 },
                Melee("stab", "Stab", 1.5),
                new AbilityDefinition { Id = "knife", Name = "Throw Knife", Kind = AbilityKind.Physical, Target = TargetKind.Foe,
                    Power = 1.1, MinRange = 2, MaxRange = 3, EpCost = 6, NeedsLineOfSight = true, IsRangedWeapon = true },
                new AbilityDefinition { Id = "ambush", Name = "Ambush", Kind = AbilityKind.Physical, Target = TargetKind.Foe,
                    Power = 1.4, MinRange = 1, MaxRange = 1, IsMelee = true, EpCost = 14, FlankMultiplier = 1.6 },
                Melee("slam", "Slam", 1.6),
                Melee("claw", "Claw", 1.5),
                Melee("bite", "Bite", 1.4),
                new AbilityDefinition { Id = "arrow", Name = "Ash Arrow", Kind = AbilityKind.Physical, Target = TargetKind.Foe,
                    Power = 1.4, MinRange = 2, MaxRange = 5, NeedsLineOfSight = true, IsRangedWeapon = true },
                Melee("kick", "Kick", 1.0),
                new AbilityDefinition { Id = "spit", Name = "Cinder Spit", Kind = AbilityKind.Magical, Target = TargetKind.Foe,
                    Power = 1.6, MinRange = 1, MaxRange = 4, EpCost = 10, NeedsLineOfSight = true },
                new AbilityDefinition { Id = "ashmend", Name = "Ash Mend", Kind = AbilityKind.Heal, Target = TargetKind.Ally,
                    Power = 2.2, MinRange = 0, MaxRange = 3, EpCost = 15 },
                new AbilityDefinition { Id = KindlingDraught, Name = "Kindling Draught", Kind = AbilityKind.Revive,
                    Target = TargetKind.Ember, MinRange = 1, MaxRange = 1, ItemId = KindlingDraught },
                new AbilityDefinition { Id = HealingTonic, Name = "Healing Tonic", Kind = AbilityKind.Heal,
                    Target = TargetKind.Ally, FlatAmount = 40, MinRange = 0, MaxRange = 1, ItemId = HealingTonic },
            };
            var d = new Dictionary<string, AbilityDefinition>();
            foreach (var a in list) d[a.Id] = a;
            return d;
        }
    }
}
