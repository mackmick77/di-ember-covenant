using System;
using System.Collections.Generic;

namespace EmberCovenant.Combat.Content
{
    /// <summary>
    /// One battlefield: the map, where the heroes start, which enemies wait there, and the words
    /// the UI shows. Pure data; <see cref="CreateBattle"/> turns it into a fresh <see cref="Battle"/>.
    /// In M1 this becomes a ScriptableObject so maps can be edited in Unity.
    /// </summary>
    public sealed class Scenario
    {
        public string Id;
        /// <summary>Short place name, e.g. "Saltmarsh Ford".</summary>
        public string Name;
        /// <summary>The intro panel's title, e.g. "Skirmish at Saltmarsh Ford".</summary>
        public string Title;
        /// <summary>One or two sentences for the intro panel and the battlefield picker.</summary>
        public string Blurb;
        /// <summary>Victory text, followed by "after N turns.", e.g. "The ford is held".</summary>
        public string VictoryLine;
        /// <summary>Height rows, north first. See <see cref="BattleMap.FromRows"/>.</summary>
        public string[] Heights;
        /// <summary>Terrain rows, north first. See <see cref="BattleMap.FromRows"/>.</summary>
        public string[] Terrain;
        /// <summary>Start tile and facing per hero save id. Heroes not listed don't fight here.</summary>
        public (string heroId, GridPos start, Facing facing)[] HeroStarts;
        public (string name, string classId, GridPos start, Facing facing)[] Enemies;
        /// <summary>Free supplies for this battle. Crafted items from town are added on top.</summary>
        public Dictionary<string, int> Bag;

        public BattleMap BuildMap() => BattleMap.FromRows(Heights, Terrain);

        /// <summary>
        /// A fresh battle here. Pass the saved party to field the heroes with their levels and
        /// talents and gear, and to bring crafted items; without one they fight at level 1.
        /// </summary>
        public Battle CreateBattle(Progression.PartyProgress party = null)
        {
            var classes = PrototypeContent.Classes;
            var units = new List<BattleUnit>();
            foreach (var (heroId, start, facing) in HeroStarts)
            {
                int id = units.Count;
                var record = party?.Find(heroId);
                if (record != null)
                {
                    units.Add(Progression.HeroFactory.Create(record, id, Team.Heroes, start, facing));
                    continue;
                }
                var hero = Array.Find(PrototypeContent.StartingHeroes, h => h.id == heroId);
                if (hero.id == null) throw new InvalidOperationException($"Unknown hero '{heroId}' in {Id}.");
                units.Add(new BattleUnit(id, hero.name, Team.Heroes, classes[hero.classId], start, facing) { HeroId = heroId });
            }
            foreach (var (name, classId, start, facing) in Enemies)
                units.Add(new BattleUnit(units.Count, name, Team.Enemies, classes[classId], start, facing));
            return new Battle(BuildMap(), units, PrototypeContent.Abilities,
                party == null ? Bag : Crafting.BattleSupplies.PackBag(Bag, party.Town));
        }
    }
}
