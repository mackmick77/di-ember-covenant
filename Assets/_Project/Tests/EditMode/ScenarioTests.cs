using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;
using NUnit.Framework;

namespace EmberCovenant.Combat.Tests
{
    public class ScenarioTests
    {
        private static IEnumerable<string> Ids => PrototypeScenarios.All.Select(s => s.Id);

        [TestCaseSource(nameof(Ids))]
        public void Scenario_StartsAreOnFreeTilesUnitsCanStandOn(string id)
        {
            var s = PrototypeScenarios.Find(id);
            var b = s.CreateBattle();
            Assert.AreEqual(s.HeroStarts.Length + s.Enemies.Length, b.Units.Count);
            Assert.AreEqual(b.Units.Count, b.Units.Select(u => u.Position).Distinct().Count(), "two units share a tile");
            foreach (var u in b.Units)
            {
                Assert.IsTrue(b.Map.InBounds(u.Position), $"{u.Name} is off the map");
                Assert.IsTrue(b.Map.TerrainAt(u.Position).CanEnter(u.Class.Flies), $"{u.Name} starts on {b.Map.TerrainAt(u.Position)}");
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Scenario_EveryWalkingEnemyCanBeReachedOnFootWithJump1(string id)
        {
            var s = PrototypeScenarios.Find(id);
            var map = s.BuildMap();
            var reached = Walk(map, s.HeroStarts[0].start, jump: 1);
            foreach (var h in s.HeroStarts) Assert.IsTrue(reached.Contains(h.start), $"hero start {h.start} is cut off");
            foreach (var e in s.Enemies.Where(e => !PrototypeContent.Classes[e.classId].Flies))
                Assert.IsTrue(reached.Contains(e.start), $"{e.name} at {e.start} can't be reached by Jump 1 heroes");
        }

        [Test]
        public void SaltmarshFord_StillMatchesTheOriginalUnitIds()
        {
            var b = PrototypeContent.SaltmarshFord();
            Assert.AreEqual("Wren", b.Units[0].Name);
            Assert.AreEqual(new GridPos(4, 8), b.Units[0].Position);
            Assert.AreEqual("Ash Brute", b.Units[4].Name);
            Assert.AreEqual(4, b.Units[4].Id);
        }

        [TestCase("farmhouse", 1)]
        [TestCase("farmhouse", 2)]
        [TestCase("farmhouse", 3)]
        [TestCase("waterfall", 1)]
        [TestCase("waterfall", 2)]
        [TestCase("waterfall", 3)]
        public void Scenario_PlaysToAnEnd_WithAiOnBothSides(string id, int seed)
        {
            var b = PrototypeScenarios.Find(id).CreateBattle();
            var rng = new SystemRandom(seed);
            int turns = 0;
            while (b.Outcome == BattleOutcome.InProgress && turns++ < 3000)
            {
                var u = b.NextActor();
                var t = b.BeginTurn(u);
                if (!t.IsOver) EnemyAi.TakeTurn(t, b, rng);
            }
            Assert.AreNotEqual(BattleOutcome.InProgress, b.Outcome, $"no result after {turns} turns");
        }

        [Test]
        public void Fence_BlocksMovementButNotSight()
        {
            var map = BattleMap.FromRows(new[] { "000", "000" }, new[] { ".x.", "..." });
            Assert.IsFalse(Terrain.Fence.CanEnter(false));
            Assert.IsTrue(map.HasLineOfSight(new GridPos(0, 0), new GridPos(2, 0)));
        }

        [TestCase('#')]
        [TestCase('t')]
        public void WallsAndTrees_BlockMovementAndSight(char c)
        {
            var map = BattleMap.FromRows(new[] { "000" }, new[] { "." + c + "." });
            Assert.IsFalse(map.TerrainAt(new GridPos(1, 0)).CanEnter(true));
            Assert.IsFalse(map.HasLineOfSight(new GridPos(0, 0), new GridPos(2, 0)));
        }

        [Test]
        public void DeepWater_OnlyFliersEnter_AndSightPassesOver()
        {
            var map = BattleMap.FromRows(new[] { "000" }, new[] { ".~." });
            Assert.IsFalse(Terrain.DeepWater.CanEnter(false));
            Assert.IsTrue(Terrain.DeepWater.CanEnter(true));
            Assert.IsTrue(map.HasLineOfSight(new GridPos(0, 0), new GridPos(2, 0)));
        }

        [Test]
        public void Reach_GoesAroundDeepWaterForWalkers_AndOverItForFliers()
        {
            var s = PrototypeScenarios.Waterfall;
            var b = s.CreateBattle();
            var wisp = b.Units.First(u => u.Class.Id == "wisp");
            var hound = b.Units.First(u => u.Class.Id == "hound");
            Assert.IsTrue(b.ReachableTiles(wisp).Keys.Any(p => b.Map.TerrainAt(p) == Terrain.DeepWater && p != wisp.Position));
            Assert.IsFalse(b.ReachableTiles(hound).Keys.Any(p => b.Map.TerrainAt(p) == Terrain.DeepWater));
        }

        [Test]
        public void FloorAndBridge_PlayLikeGround()
        {
            Assert.IsTrue(Terrain.Floor.CanEnter(false));
            Assert.IsTrue(Terrain.Bridge.CanEnter(false));
            Assert.AreEqual(1, Terrain.Bridge.MoveCost(false));
        }

        /// <summary>Tiles a walker can get to, ignoring units: up to Jump levels up, Jump + 1 down.</summary>
        private static HashSet<GridPos> Walk(BattleMap map, GridPos from, int jump)
        {
            var seen = new HashSet<GridPos> { from };
            var queue = new Queue<GridPos>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var f in FacingExtensions.All)
                {
                    var n = p.Step(f);
                    if (!map.InBounds(n) || seen.Contains(n) || !map.TerrainAt(n).CanEnter(false)) continue;
                    int up = map.HeightAt(n) - map.HeightAt(p);
                    if (up > jump || -up > jump + 1) continue;
                    seen.Add(n);
                    queue.Enqueue(n);
                }
            }
            return seen;
        }
    }
}
