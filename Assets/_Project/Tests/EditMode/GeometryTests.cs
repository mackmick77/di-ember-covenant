using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class GeometryTests
    {
        [TestCase(3, 2, AttackDirection.Front)]
        [TestCase(3, 4, AttackDirection.Back)]
        [TestCase(4, 3, AttackDirection.Side)]
        [TestCase(2, 3, AttackDirection.Side)]
        [TestCase(4, 2, AttackDirection.Side)] // diagonals count as side
        [TestCase(3, 0, AttackDirection.Front)]
        [TestCase(4, 6, AttackDirection.Back)]
        public void DirectionOf_DependsOnDefenderFacing(int ax, int ay, AttackDirection expected)
        {
            var defender = Hero(0, "warrior", 3, 3, Facing.North);
            Assert.AreEqual(expected, CombatMath.DirectionOf(defender, new GridPos(ax, ay)));
        }

        [Test]
        public void Toward_PrefersHorizontalOnTies_AndKeepsFacingOnSameTile()
        {
            var o = new GridPos(2, 2);
            Assert.AreEqual(Facing.East, FacingExtensions.Toward(o, new GridPos(4, 4), Facing.North));
            Assert.AreEqual(Facing.North, FacingExtensions.Toward(o, new GridPos(2, 0), Facing.West));
            Assert.AreEqual(Facing.South, FacingExtensions.Toward(o, new GridPos(3, 5), Facing.West));
            Assert.AreEqual(Facing.West, FacingExtensions.Toward(o, o, Facing.West));
        }

        [Test]
        public void FromRows_ParsesHeightAndTerrain()
        {
            var map = BattleMap.FromRows(new[] { "012", "300" }, new[] { ".wg", "rv." });
            Assert.AreEqual(3, map.Width);
            Assert.AreEqual(2, map.Height);
            Assert.AreEqual(2, map.HeightAt(new GridPos(2, 0)));
            Assert.AreEqual(3, map.HeightAt(new GridPos(0, 1)));
            Assert.AreEqual(Terrain.Water, map.TerrainAt(new GridPos(1, 0)));
            Assert.AreEqual(Terrain.TallGrass, map.TerrainAt(new GridPos(2, 0)));
            Assert.AreEqual(Terrain.Rock, map.TerrainAt(new GridPos(0, 1)));
            Assert.AreEqual(Terrain.EmberVent, map.TerrainAt(new GridPos(1, 1)));
        }

        [Test]
        public void LineOfSight_ClearOnFlatGround()
        {
            Assert.IsTrue(Flat().HasLineOfSight(new GridPos(0, 0), new GridPos(5, 3)));
        }

        [Test]
        public void LineOfSight_BlockedByRock()
        {
            var map = BattleMap.FromRows(new[] { "00000" }, new[] { "..r.." });
            Assert.IsFalse(map.HasLineOfSight(new GridPos(0, 0), new GridPos(4, 0)));
            Assert.IsTrue(map.HasLineOfSight(new GridPos(0, 0), new GridPos(1, 0)));
        }

        [Test]
        public void LineOfSight_BlockedByHill_ButNotFromAbove()
        {
            var map = BattleMap.FromRows(new[] { "00200", "30200" }, new[] { ".....", "....." });
            Assert.IsFalse(map.HasLineOfSight(new GridPos(0, 0), new GridPos(4, 0)));
            // From height 3 the line clears a height-2 ridge.
            Assert.IsTrue(map.HasLineOfSight(new GridPos(0, 1), new GridPos(4, 1)));
        }
    }
}
