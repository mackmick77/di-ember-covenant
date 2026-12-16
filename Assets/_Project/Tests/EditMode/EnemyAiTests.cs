using EmberCovenant.Combat.Content;
using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class EnemyAiTests
    {
        [Test]
        public void AttacksAnAdjacentHero()
        {
            var husk = Foe(0, "husk", 3, 3);
            var corvin = Hero(1, "priest", 3, 4);
            var b = Make(Flat(), husk, corvin);
            var plan = EnemyAi.Plan(b, husk);
            Assert.AreEqual("claw", plan.AbilityId);
            Assert.AreEqual(corvin.Position, plan.Target);
        }

        [Test]
        public void WalksTowardHeroesWhenNothingIsInReach()
        {
            var husk = Foe(0, "husk", 0, 0);
            var wren = Hero(1, "warrior", 15, 15);
            var b = Make(Flat(16, 16), husk, wren);
            var plan = EnemyAi.Plan(b, husk);
            Assert.IsNull(plan.AbilityId);
            Assert.IsTrue(plan.MoveTo.HasValue);
            Assert.AreEqual(4, plan.MoveTo.Value.ManhattanTo(husk.Position));
            Assert.AreEqual(new GridPos(0, 0), husk.Position, "planning must not move the unit");
        }

        [Test]
        public void TakeTurn_MovesActsAndEndsTheTurn()
        {
            var husk = Foe(0, "husk", 0, 0);
            var corvin = Hero(1, "priest", 3, 0);
            var b = Make(Flat(), husk, corvin);
            husk.Ct = 100;
            var turn = b.BeginTurn(husk);
            var result = EnemyAi.TakeTurn(turn, b, new SystemRandom(1));
            Assert.IsTrue(turn.IsOver);
            Assert.IsNotNull(result);
            Assert.AreEqual(1, husk.Position.ManhattanTo(corvin.Position));
            Assert.AreEqual(0, husk.Ct);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void SaltmarshFord_PlaysToAnEnd_WithAiOnBothSides(int seed)
        {
            var b = PrototypeContent.SaltmarshFord();
            var rng = new SystemRandom(seed);
            int turns = 0;
            while (b.Outcome == BattleOutcome.InProgress && turns++ < 2000)
            {
                var u = b.NextActor();
                var t = b.BeginTurn(u);
                if (!t.IsOver) EnemyAi.TakeTurn(t, b, rng);
            }
            Assert.AreNotEqual(BattleOutcome.InProgress, b.Outcome, $"no result after {turns} turns");
        }
    }
}
