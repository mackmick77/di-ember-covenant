using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class RangeTests
    {
        [Test]
        public void RangedWeapons_GainRangeFromHeight()
        {
            var map = BattleMap.FromRows(new[] { "2000000000" }, new[] { ".........." });
            var archer = Foe(0, "archer", 0, 0);
            var b = Make(map, archer);
            var arrow = b.Ability("arrow"); // range 2-5, +2 from height
            Assert.IsTrue(b.InRange(archer, arrow, new GridPos(7, 0)));
            Assert.IsFalse(b.InRange(archer, arrow, new GridPos(8, 0)));
            Assert.IsFalse(b.InRange(archer, arrow, new GridPos(1, 0))); // min range 2
        }

        [Test]
        public void Spells_DoNotGainRangeFromHeight()
        {
            var map = BattleMap.FromRows(new[] { "2000000000" }, new[] { ".........." });
            var maren = Hero(0, "mage", 0, 0);
            var b = Make(map, maren);
            Assert.IsTrue(b.InRange(maren, b.Ability("firebolt"), new GridPos(5, 0)));
            Assert.IsFalse(b.InRange(maren, b.Ability("firebolt"), new GridPos(6, 0)));
        }

        [Test]
        public void Melee_CannotReachMoreThanTwoLevels()
        {
            var map = BattleMap.FromRows(new[] { "30", "20" }, new[] { "..", ".." });
            var wren = Hero(0, "warrior", 0, 0);
            var b = Make(map, wren);
            Assert.IsFalse(b.InRange(wren, b.Ability("strike"), new GridPos(1, 0))); // 3 levels down
            Assert.IsTrue(b.InRange(wren, b.Ability("strike"), new GridPos(0, 1)));  // 1 level down
        }

        [Test]
        public void LineOfSight_IsNeededForSpellsAtRange()
        {
            var map = BattleMap.FromRows(new[] { "00000" }, new[] { "..r.." });
            var maren = Hero(0, "mage", 0, 0);
            var husk = Foe(1, "husk", 4, 0);
            var b = Make(map, maren, husk);
            Assert.IsFalse(b.IsValidTarget(maren, b.Ability("firebolt"), husk.Position));
        }

        [Test]
        public void Targets_FollowTargetKind()
        {
            var corvin = Hero(0, "priest", 0, 0);
            var wren = Hero(1, "warrior", 1, 0);
            var husk = Foe(2, "husk", 0, 1);
            var b = Make(Flat(), corvin, wren, husk);
            Assert.IsTrue(b.IsValidTarget(corvin, b.Ability("mend"), wren.Position));
            Assert.IsTrue(b.IsValidTarget(corvin, b.Ability("mend"), corvin.Position));
            Assert.IsFalse(b.IsValidTarget(corvin, b.Ability("mend"), husk.Position));
            Assert.IsTrue(b.IsValidTarget(corvin, b.Ability("mace"), husk.Position));
            Assert.IsFalse(b.IsValidTarget(corvin, b.Ability("mace"), wren.Position));
            Assert.IsFalse(b.IsValidTarget(corvin, b.Ability("rekindle"), wren.Position)); // not an ember
        }

        [Test]
        public void CheckRange_SaysWhyATileIsBlocked()
        {
            var map = BattleMap.FromRows(new[] { "0000", "0000", "3000" }, new[] { "..r.", "....", "...." });
            var maren = Hero(0, "mage", 0, 0);
            var wren = Hero(1, "warrior", 0, 1);
            var b = Make(map, maren, wren);
            var bolt = b.Ability("firebolt"); // 2-5, line of sight
            Assert.AreEqual(RangeCheck.OutOfReach, b.CheckRange(maren, bolt, new GridPos(1, 0)));
            Assert.AreEqual(RangeCheck.Rock, b.CheckRange(maren, bolt, new GridPos(2, 0)));
            Assert.AreEqual(RangeCheck.NoLineOfSight, b.CheckRange(maren, bolt, new GridPos(3, 0)));
            Assert.AreEqual(RangeCheck.InRange, b.CheckRange(maren, bolt, new GridPos(3, 1)));
            Assert.AreEqual(RangeCheck.TooSteep, b.CheckRange(wren, b.Ability("strike"), new GridPos(0, 2)));
        }
    }
}
