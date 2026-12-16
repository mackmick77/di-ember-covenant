using System.Linq;
using EmberCovenant.Combat.Content;
using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class BattleFlowTests
    {
        // Rolls: hit 0 always hits; crit roll 99.99 never crits.
        private static ScriptedRandom HitNoCrit(int attacks = 1) =>
            new ScriptedRandom(Enumerable.Repeat(new[] { 0.0, 99.99 }, attacks).SelectMany(x => x));

        [Test]
        public void Timeline_FasterUnitActsFirst_AndPredictionDoesNotChangeState()
        {
            var maren = Hero(0, "mage", 0, 0);   // Speed 6
            var sable = Hero(1, "rogue", 1, 0);  // Speed 9
            var husk = Foe(2, "husk", 7, 7);     // Speed 6
            var b = Make(Flat(), maren, sable, husk);

            var predicted = b.PredictTurnOrder(5);
            Assert.AreEqual(0, maren.Ct);
            Assert.AreEqual(sable, predicted[0]);
            Assert.AreEqual(sable, b.NextActor());
            Assert.AreEqual(108, sable.Ct);
            Assert.AreEqual(72, maren.Ct);
        }

        [Test]
        public void Timeline_TiesGoToFasterUnitThenLowerId()
        {
            var a = Hero(0, "warrior", 0, 0);  // Speed 7
            var c = Hero(1, "priest", 1, 0);   // Speed 7
            var husk = Foe(2, "husk", 7, 7);
            var b = Make(Flat(), a, c, husk);
            a.Ct = c.Ct = 100;
            Assert.AreEqual(a, b.NextActor());
        }

        [Test]
        public void EndTurn_Costs75IfIdle_100IfActed_PlusHeavyDelay()
        {
            var maren = Hero(0, "mage", 0, 0);
            var husk = Foe(1, "husk", 4, 0);
            var b = Make(Flat(), maren, husk);

            maren.Ct = 100;
            b.BeginTurn(maren).End();
            Assert.AreEqual(25, maren.Ct);

            maren.Ct = 100;
            var t = b.BeginTurn(maren);
            t.Act("firebolt", husk.Position, HitNoCrit());
            t.End();
            Assert.AreEqual(0, maren.Ct);

            maren.Ct = 100;
            t = b.BeginTurn(maren);
            t.Act("burst", husk.Position, HitNoCrit());
            t.End();
            Assert.AreEqual(-40, maren.Ct);
        }

        [Test]
        public void BeginTurn_Regenerates10PercentEp_AndDropsGuard()
        {
            var maren = Hero(0, "mage", 0, 0);
            var husk = Foe(1, "husk", 5, 5);
            var b = Make(Flat(), maren, husk);
            maren.Ep = 0;
            maren.IsGuarding = true;
            b.BeginTurn(maren);
            Assert.AreEqual(8, maren.Ep);
            Assert.IsFalse(maren.IsGuarding);
        }

        [Test]
        public void Act_SpendsEp_AndFailsWhenShort()
        {
            var maren = Hero(0, "mage", 0, 0);
            var husk = Foe(1, "husk", 4, 0);
            var b = Make(Flat(), maren, husk);
            var t = b.BeginTurn(maren);
            t.Act("firebolt", husk.Position, HitNoCrit());
            Assert.AreEqual(70, maren.Ep);

            maren.Ep = 0;
            t = b.BeginTurn(maren); // regains 8, Firebolt costs 10
            Assert.Throws<System.InvalidOperationException>(() => t.Act("firebolt", husk.Position, HitNoCrit()));
        }

        [Test]
        public void Attack_HitsMissesAndCrits()
        {
            var wren = Hero(0, "warrior", 3, 4);
            var husk = Foe(1, "husk", 3, 3, Facing.South);
            var b = Make(Flat(), wren, husk);

            var r = b.BeginTurn(wren).Act("strike", husk.Position, HitNoCrit());
            Assert.AreEqual(80 - 18, husk.Hp);
            Assert.AreEqual(Facing.North, wren.Facing);
            Assert.AreEqual(CombatEventType.Damaged, r.Events[0].Type);

            r = b.BeginTurn(wren).Act("strike", husk.Position, new ScriptedRandom(new[] { 80.0 })); // hit is 80
            Assert.AreEqual(CombatEventType.Missed, r.Events[0].Type);
            Assert.AreEqual(62, husk.Hp);

            r = b.BeginTurn(wren).Act("strike", husk.Position, new ScriptedRandom(new[] { 0.0, 0.0 }));
            Assert.IsTrue(r.Events[0].IsCrit);
            Assert.AreEqual(62 - 27, husk.Hp); // 18 x 1.5
        }

        [Test]
        public void Counter_HitsBackAfterAMeleeAttack()
        {
            var husk = Foe(0, "husk", 3, 4, Facing.North);
            var wren = Hero(1, "warrior", 3, 3, Facing.South);
            var b = Make(Flat(), husk, wren);
            // claw hit, no crit, counter hit
            var r = b.BeginTurn(husk).Act("claw", wren.Position, new ScriptedRandom(new[] { 0.0, 99.99, 0.0 }));
            Assert.AreEqual(120 - 9, wren.Hp);
            Assert.AreEqual(80 - 14, husk.Hp);
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.Countered && e.Source == wren));
        }

        [Test]
        public void Cleave_HitsEveryAdjacentFoe_NotAllies_AndIsNotCountered()
        {
            var wren = Hero(0, "warrior", 3, 3);
            var corvin = Hero(1, "priest", 2, 3);
            var husk = Foe(2, "husk", 3, 2);
            var brute = Foe(3, "brute", 4, 3);
            var b = Make(Flat(), wren, corvin, husk, brute);
            var r = b.BeginTurn(wren).Act("cleave", husk.Position, new ScriptedRandom(fallbackPercent: 0));
            Assert.Less(husk.Hp, 80);
            Assert.Less(brute.Hp, 130);
            Assert.AreEqual(85, corvin.Hp);
            Assert.AreEqual(120, wren.Hp);
            Assert.IsFalse(r.Events.Any(e => e.Type == CombatEventType.Countered));
        }

        [Test]
        public void Cinderburst_HitsAlliesInTheArea()
        {
            var maren = Hero(0, "mage", 0, 0);
            var wren = Hero(1, "warrior", 4, 1);
            var husk = Foe(2, "husk", 4, 0);
            var b = Make(Flat(), maren, wren, husk);
            b.BeginTurn(maren).Act("burst", husk.Position, new ScriptedRandom(fallbackPercent: 0));
            Assert.Less(husk.Hp, 80);
            Assert.Less(wren.Hp, 120);
        }

        [Test]
        public void FallenHero_BecomesEmber_FadesAfterThreeOfItsTurns()
        {
            var husk = Foe(0, "husk", 3, 4, Facing.North);
            var wren = Hero(1, "warrior", 3, 3, Facing.North); // husk is behind: no counter needed
            var corvin = Hero(2, "priest", 7, 7);
            var b = Make(Flat(), husk, wren, corvin);
            wren.Hp = 1;
            var r = b.BeginTurn(husk).Act("claw", wren.Position, HitNoCrit());
            Assert.IsTrue(wren.IsEmber);
            Assert.AreEqual(3, wren.EmberCountdown);
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.BecameEmber));
            Assert.AreEqual(BattleOutcome.InProgress, b.Outcome);

            for (int i = 0; i < 2; i++)
            {
                var t = b.BeginTurn(wren);
                Assert.IsTrue(t.WasEmberTick);
                Assert.IsFalse(wren.IsFaded);
            }
            b.BeginTurn(wren);
            Assert.IsTrue(wren.IsFaded);
            Assert.IsNull(b.UnitAt(new GridPos(3, 3)));
        }

        [Test]
        public void Rekindle_ReturnsEmberAt25PercentHp_WithDelay()
        {
            var corvin = Hero(0, "priest", 3, 5);
            var wren = Hero(1, "warrior", 3, 3);
            var husk = Foe(2, "husk", 7, 7);
            var b = Make(Flat(), corvin, wren, husk);
            wren.Hp = 0;
            wren.IsDown = true;
            wren.EmberCountdown = 2;

            corvin.Ct = 100;
            var t = b.BeginTurn(corvin);
            var r = t.Act("rekindle", wren.Position, new ScriptedRandom());
            t.End();
            Assert.IsTrue(wren.IsAlive);
            Assert.AreEqual(30, wren.Hp);
            Assert.AreEqual(20, r.Delay);
            Assert.AreEqual(-20, corvin.Ct);
        }

        [Test]
        public void KindlingDraught_UsesABagItem()
        {
            var sable = Hero(0, "rogue", 3, 4);
            var wren = Hero(1, "warrior", 3, 3);
            var husk = Foe(2, "husk", 7, 7);
            var b = Make(Flat(), sable, wren, husk);
            wren.Hp = 0;
            wren.IsDown = true;
            wren.EmberCountdown = 3;
            b.BeginTurn(sable).Act(PrototypeContent.KindlingDraught, wren.Position, new ScriptedRandom());
            Assert.IsTrue(wren.IsAlive);
            Assert.AreEqual(1, b.Bag[PrototypeContent.KindlingDraught]);
            Assert.AreEqual(50, sable.Ep); // items cost no EP
        }

        [Test]
        public void Heal_IsCappedAtMissingHp()
        {
            var corvin = Hero(0, "priest", 0, 0);
            var wren = Hero(1, "warrior", 1, 0);
            var husk = Foe(2, "husk", 7, 7);
            var b = Make(Flat(), corvin, wren, husk);
            wren.Hp = 110;
            var r = b.BeginTurn(corvin).Act("mend", wren.Position, new ScriptedRandom());
            Assert.AreEqual(120, wren.Hp);
            Assert.AreEqual(10, r.Events[0].Amount);
        }

        [Test]
        public void EmberVent_BurnsHeroesWhoEndTheirTurnOnIt()
        {
            var map = BattleMap.FromRows(new[] { "000" }, new[] { ".v." });
            var wren = Hero(0, "warrior", 1, 0);
            var husk = Foe(1, "husk", 2, 0);
            var b = Make(map, wren, husk);
            var burn = b.BeginTurn(wren).End();
            Assert.IsTrue(burn.HasValue);
            Assert.AreEqual(120 - 14, wren.Hp);

            // Enemies are not burned.
            var map2 = BattleMap.FromRows(new[] { "000" }, new[] { "v.." });
            var husk2 = Foe(0, "husk", 0, 0);
            var b2 = Make(map2, husk2, Hero(1, "warrior", 2, 0));
            Assert.IsFalse(b2.BeginTurn(husk2).End().HasValue);
            Assert.AreEqual(80, husk2.Hp);
        }

        [Test]
        public void KillingTheLastEnemy_WinsTheBattle()
        {
            var wren = Hero(0, "warrior", 3, 4);
            var husk = Foe(1, "husk", 3, 3);
            var b = Make(Flat(), wren, husk);
            husk.Hp = 1;
            var r = b.BeginTurn(wren).Act("strike", husk.Position, HitNoCrit());
            Assert.IsTrue(husk.IsFaded);
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.Crumbled));
            Assert.AreEqual(BattleOutcome.Victory, b.Outcome);
        }

        [Test]
        public void AllHeroesDown_LosesTheBattle_EvenAsEmbers()
        {
            var husk = Foe(0, "husk", 3, 4, Facing.North);
            var wren = Hero(1, "warrior", 3, 3, Facing.North);
            var b = Make(Flat(), husk, wren);
            wren.Hp = 1;
            b.BeginTurn(husk).Act("claw", wren.Position, HitNoCrit());
            Assert.AreEqual(BattleOutcome.Defeat, b.Outcome);
        }
    }
}
