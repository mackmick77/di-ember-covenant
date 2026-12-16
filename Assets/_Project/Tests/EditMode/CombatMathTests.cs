using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class CombatMathTests
    {
        private static ActionPreview StrikeOnHusk(BattleMap map, Facing huskFacing, int ax = 3, int ay = 4)
        {
            var wren = Hero(0, "warrior", ax, ay);
            var husk = Foe(1, "husk", 3, 3, huskFacing);
            var b = Make(map, wren, husk);
            return CombatMath.Preview(b.Map, wren, b.Ability("strike"), husk);
        }

        [Test]
        public void Physical_FromTheFront()
        {
            // base 16 x 1.6 = 25.6, mitigation 8 x 0.6 = 4.8, damage 20.8
            var o = StrikeOnHusk(Flat(), Facing.South);
            Assert.AreEqual(AttackDirection.Front, o.Direction);
            Assert.AreEqual(18, o.MinAmount);
            Assert.AreEqual(23, o.MaxAmount);
            Assert.AreEqual(80, o.HitChance); // 85 + 4 - 9
            Assert.AreEqual(9, o.CritChance); // 5 + 4
        }

        [Test]
        public void Physical_FromTheSide_Adds15Hit()
        {
            var o = StrikeOnHusk(Flat(), Facing.East);
            Assert.AreEqual(AttackDirection.Side, o.Direction);
            Assert.AreEqual(95, o.HitChance);
            Assert.AreEqual(9, o.CritChance);
        }

        [Test]
        public void Physical_FromBehind_Adds30HitAnd15Crit_HitCappedAt100()
        {
            var o = StrikeOnHusk(Flat(), Facing.North);
            Assert.AreEqual(AttackDirection.Back, o.Direction);
            Assert.AreEqual(100, o.HitChance);
            Assert.AreEqual(24, o.CritChance);
        }

        [Test]
        public void Melee_HighGround_Adds10PercentPerLevel()
        {
            var map = BattleMap.FromRows(new[] { "000", "000", "000", "000", "001", "000" },
                new[] { "...", "...", "...", "...", "...", "..." });
            // Attacker at (2,4) height 1, husk at (2,3) height 0.
            var wren = Hero(0, "warrior", 2, 4);
            var husk = Foe(1, "husk", 2, 3);
            var b = Make(map, wren, husk);
            var o = CombatMath.Preview(b.Map, wren, b.Ability("strike"), husk);
            // 25.6 x 1.1 - 4.8 = 23.36
            Assert.AreEqual(21, o.MinAmount);
            Assert.AreEqual(26, o.MaxAmount);
            Assert.AreEqual(1, o.HeightDifference);
        }

        [Test]
        public void TallGrass_Gives20Evasion_WhenDefenderStandsInIt()
        {
            var map = BattleMap.FromRows(new[] { "0000", "0000", "0000", "0000", "0000" },
                new[] { "....", "....", "....", "...g", "...." });
            var wren = Hero(0, "warrior", 3, 4);
            var husk = Foe(1, "husk", 3, 3, Facing.South);
            var b = Make(map, wren, husk);
            Assert.AreEqual(60, CombatMath.Preview(b.Map, wren, b.Ability("strike"), husk).HitChance);
        }

        [Test]
        public void ShieldWall_CutsDamageAndRemovesFlankBonus()
        {
            var wren = Hero(0, "warrior", 3, 3, Facing.North);
            var husk = Foe(1, "husk", 3, 4); // behind Wren
            var b = Make(Flat(), wren, husk);
            var open = CombatMath.Preview(b.Map, husk, b.Ability("claw"), wren);
            Assert.AreEqual(AttackDirection.Back, open.Direction);
            Assert.AreEqual(9, open.MinAmount);   // 18 - 7.2 = 10.8
            Assert.AreEqual(12, open.MaxAmount);

            wren.IsGuarding = true;
            var guarded = CombatMath.Preview(b.Map, husk, b.Ability("claw"), wren);
            Assert.AreEqual(AttackDirection.Front, guarded.Direction);
            Assert.AreEqual(3, guarded.MinAmount); // 18 x 0.6 - 7.2 = 3.6
            Assert.AreEqual(4, guarded.MaxAmount);
            Assert.Less(guarded.HitChance, open.HitChance);
        }

        [Test]
        public void Magic_UsesIntellectAgainstSpirit()
        {
            var maren = Hero(0, "mage", 0, 0);
            var husk = Foe(1, "husk", 3, 0, Facing.West); // facing Maren: no flank bonus
            var b = Make(Flat(), maren, husk);
            var o = CombatMath.Preview(b.Map, maren, b.Ability("firebolt"), husk);
            // 18 x 2 - 4 x 0.5 = 34
            Assert.AreEqual(30, o.MinAmount);
            Assert.AreEqual(38, o.MaxAmount);
            Assert.AreEqual(93, o.HitChance);
        }

        [Test]
        public void Holy_UsesSpirit()
        {
            var corvin = Hero(0, "priest", 0, 0);
            var husk = Foe(1, "husk", 2, 0);
            var b = Make(Flat(), corvin, husk);
            var o = CombatMath.Preview(b.Map, corvin, b.Ability("smite"), husk);
            // 16 x 1.7 - 2 = 25.2
            Assert.AreEqual(22, o.MinAmount);
            Assert.AreEqual(28, o.MaxAmount);
        }

        [Test]
        public void Ambush_Multiplies_OnlyWhenFlanking()
        {
            var sable = Hero(0, "rogue", 3, 4);
            var husk = Foe(1, "husk", 3, 3, Facing.South);
            var b = Make(Flat(), sable, husk);
            var front = CombatMath.Preview(b.Map, sable, b.Ability("ambush"), husk);
            husk.Facing = Facing.North;
            var back = CombatMath.Preview(b.Map, sable, b.Ability("ambush"), husk);
            // 13 x 1.4 = 18.2 - 4.8 = 13.4; flanked 29.12 - 4.8 = 24.32
            Assert.AreEqual(12, front.MinAmount);
            Assert.AreEqual(21, back.MinAmount);
        }

        [Test]
        public void Heal_IsSpiritTimesPower_PlusMinus10Percent()
        {
            var corvin = Hero(0, "priest", 0, 0);
            var wren = Hero(1, "warrior", 1, 0);
            var b = Make(Flat(), corvin, wren);
            var o = CombatMath.Preview(b.Map, corvin, b.Ability("mend"), wren);
            Assert.AreEqual(29, o.MinAmount); // 32 x 0.9 = 28.8
            Assert.AreEqual(35, o.MaxAmount); // 32 x 1.1 = 35.2
        }

        [Test]
        public void Counter_Is75PercentOfBasicAttack()
        {
            var husk = Foe(0, "husk", 3, 4, Facing.North);
            var wren = Hero(1, "warrior", 3, 3, Facing.South);
            var b = Make(Flat(), husk, wren);
            var c = b.CounterPreview(husk, b.Ability("claw"), wren);
            Assert.IsTrue(c.HasValue);
            Assert.AreEqual(14, c.Value.MinAmount); // 18 x 0.75 = 13.5
            Assert.AreEqual(17, c.Value.MaxAmount); // 23 x 0.75 = 17.25
            Assert.AreEqual(80, c.Value.HitChance);
        }

        [Test]
        public void NoCounter_FromNonCounterClasses_OrRangedOrArea()
        {
            var wren = Hero(0, "warrior", 3, 4);
            var husk = Foe(1, "husk", 3, 3);
            var brute = Foe(2, "brute", 4, 4);
            var b = Make(Flat(), wren, husk, brute);
            Assert.IsNull(b.CounterPreview(wren, b.Ability("strike"), husk));
            Assert.IsNotNull(b.CounterPreview(wren, b.Ability("strike"), brute));
            Assert.IsNull(b.CounterPreview(wren, b.Ability("cleave"), brute));
        }
    }
}
