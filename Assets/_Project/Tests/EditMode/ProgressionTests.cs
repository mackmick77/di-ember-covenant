using System;
using System.Linq;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Progression;
using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class LevelingTests
    {
        [Test]
        public void Xp_100_RaisesCharacterLevelWithClassGrowth_AndClassLevelGivesATalentPoint()
        {
            var h = new HeroRecord("wren", "Wren", "warrior");
            var up = Leveling.GainXp(h, 100);

            Assert.AreEqual(2, h.Level);
            Assert.AreEqual(0, h.Xp);
            Assert.AreEqual(1, up.CharacterLevels);
            Assert.AreEqual(PrototypeContent.Classes["warrior"].Growth, h.Gains);
            // Class level 1 -> 2 costs 50; the other 50 counts toward level 3 (needs 100).
            Assert.AreEqual(2, h.ActiveClassLevel);
            Assert.AreEqual(50, h.ClassXpOf("warrior"));
            Assert.AreEqual(1, up.TalentPoints);
            Assert.AreEqual(1, TalentRules.PointsAvailable(h, PrototypeTalents.TreeFor("warrior")));
        }

        [Test]
        public void Xp_CanCrossSeveralLevelsAtOnce()
        {
            var h = new HeroRecord("maren", "Maren", "mage");
            var up = Leveling.GainXp(h, 300);
            Assert.AreEqual(4, h.Level);
            Assert.AreEqual(3, up.CharacterLevels);
            Assert.AreEqual(4, h.ActiveClassLevel); // 50 + 100 + 150 = 300
            Assert.AreEqual(0, h.ClassXpOf("mage"));
            var g = PrototypeContent.Classes["mage"].Growth;
            Assert.AreEqual(g.Intellect * 3, h.Gains.Intellect);
            Assert.AreEqual(PrototypeContent.Classes["mage"].Intellect + g.Intellect * 3, HeroFactory.BattleStats(h).Intellect);
        }

        [Test]
        public void Levels_StopAtTheCaps()
        {
            var h = new HeroRecord("sable", "Sable", "rogue");
            Leveling.GainXp(h, 1000000);
            Assert.AreEqual(Leveling.MaxCharacterLevel, h.Level);
            Assert.AreEqual(Leveling.MaxClassLevel, h.ActiveClassLevel);
            Assert.AreEqual(0, h.Xp);
            Assert.AreEqual(19, TalentRules.PointsEarned(h, "rogue"));
            Assert.IsTrue(h.HasMastered("rogue"));
        }

        [Test]
        public void ClassXpCurve_Is50TimesLevel()
        {
            Assert.AreEqual(50, Leveling.ClassXpToNext(1));
            Assert.AreEqual(100, Leveling.ClassXpToNext(2));
            Assert.AreEqual(0, Leveling.ClassXpToNext(20));
            Assert.AreEqual(150, Leveling.ClassXpTotalFor(3));
        }
    }

    public class BattleRewardTests
    {
        private static ScriptedRandom HitNoCrit(int attacks = 1) =>
            new ScriptedRandom(Enumerable.Repeat(new[] { 0.0, 99.99 }, attacks).SelectMany(x => x));

        [Test]
        public void Battle_TalliesDamageAndKnockouts_ForTheAttacker()
        {
            var wren = Hero(0, "warrior", 0, 0, Facing.East);
            var hound = Foe(1, "hound", 1, 0, Facing.West);
            hound.Hp = 5;
            var b = Make(Flat(), wren, hound);
            wren.Ct = 100;
            b.BeginTurn(wren).Act("strike", hound.Position, HitNoCrit());

            Assert.AreEqual(1, wren.Tally.Kills);
            Assert.AreEqual(5, wren.Tally.DamageDealt); // overkill doesn't count
            Assert.AreEqual(1, wren.Tally.Actions);
        }

        [Test]
        public void Xp_Victory_PlusKillsDamageHealingAndRekindles()
        {
            var u = Hero(0, "priest", 0, 0);
            u.Tally.Kills = 2;
            u.Tally.DamageDealt = 45;
            u.Tally.HealingDone = 32;
            u.Tally.Rekindles = 1;
            var lines = BattleRewards.XpFor(u, BattleOutcome.Victory);
            Assert.AreEqual(60 + 24 + 4 + 6 + 15, lines.Sum(l => l.Xp));
        }

        [Test]
        public void Xp_DefeatStillPays_AndAFadedEmberGetsHalf()
        {
            var u = Hero(0, "warrior", 0, 0);
            u.Tally.Kills = 1;
            u.IsDown = u.IsFaded = true;
            var lines = BattleRewards.XpFor(u, BattleOutcome.Defeat);
            Assert.AreEqual((25 + 12) / 2, lines.Sum(l => l.Xp));
        }

        [Test]
        public void Award_LevelsTheSavedHeroes_AndCountsTheBattle()
        {
            var party = PartyProgress.NewGame();
            var wren = HeroFactory.Create(party.Find("wren"), 0, Team.Heroes, new GridPos(0, 0), Facing.East);
            var corvin = HeroFactory.Create(party.Find("corvin"), 1, Team.Heroes, new GridPos(0, 3), Facing.East);
            var hound = Foe(2, "hound", 1, 0, Facing.West);
            hound.Hp = 1;
            var b = Make(Flat(), wren, corvin, hound);
            wren.Ct = 100;
            b.BeginTurn(wren).Act("strike", hound.Position, HitNoCrit());
            Assert.AreEqual(BattleOutcome.Victory, b.Outcome);

            var report = BattleRewards.Award(party, b);
            Assert.AreEqual(2, report.Heroes.Count, "only heroes who fought");
            var r = report.Heroes.Single(x => x.HeroId == "wren");
            Assert.AreEqual(60 + 12, r.Xp);
            Assert.AreEqual(1, r.LevelBefore);
            Assert.AreEqual(1, r.LevelAfter);
            Assert.AreEqual(2, r.ClassLevelAfter);   // 72 class XP: level 2 costs 50
            Assert.AreEqual(1, r.TalentPointsGained);
            Assert.AreEqual(1, r.UnspentPoints);
            Assert.AreEqual(60, report.Heroes.Single(x => x.HeroId == "corvin").Xp);
            Assert.AreEqual(1, party.BattlesFought);
            Assert.AreEqual(1, party.Victories);

            // A second win pushes Wren over 100 XP: character level 2 with Warrior growth.
            hound = Foe(2, "hound", 1, 0, Facing.West);
            hound.Hp = 1;
            wren = HeroFactory.Create(party.Find("wren"), 0, Team.Heroes, new GridPos(0, 0), Facing.East);
            b = Make(Flat(), wren, hound);
            wren.Ct = 100;
            b.BeginTurn(wren).Act("strike", hound.Position, HitNoCrit());
            r = BattleRewards.Award(party, b).Heroes.Single();
            Assert.IsTrue(r.LeveledUp);
            Assert.AreEqual(129, r.StatsAfter.MaxHp);
            Assert.AreEqual(120, r.StatsBefore.MaxHp);

            // The next Saltmarsh Ford fields the stronger Wren.
            var next = PrototypeContent.SaltmarshFord(party);
            Assert.AreEqual(129, next.Units.First(u => u.HeroId == "wren").MaxHp);
        }

        [Test]
        public void FullBattle_PlayedByTheAi_AwardsXpThatSurvivesASaveAndShowsNextBattle()
        {
            var party = PartyProgress.NewGame();
            for (int round = 0; round < 3; round++)
            {
                var b = PrototypeContent.SaltmarshFord(party);
                var rng = new SystemRandom(1234 + round);
                for (int i = 0; i < 600 && b.Outcome == BattleOutcome.InProgress; i++)
                {
                    var u = b.NextActor();
                    var t = b.BeginTurn(u);
                    if (t.IsOver) continue;
                    var plan = EnemyAi.Plan(b, u); // the AI drives the heroes too
                    if (plan.MoveTo.HasValue) t.Move(plan.MoveTo.Value);
                    if (plan.AbilityId != null && plan.Target.HasValue && b.UnitAt(plan.Target.Value)?.IsAlive == true)
                        t.Act(plan.AbilityId, plan.Target.Value, rng);
                    if (!t.IsOver) t.End();
                }
                Assert.AreNotEqual(BattleOutcome.InProgress, b.Outcome, "battle should finish");
                var report = BattleRewards.Award(party, b);
                Assert.AreEqual(4, report.Heroes.Count);
                Assert.IsTrue(report.Heroes.All(h => h.Xp > 0));
                party = SaveFormat.Read(SaveFormat.Write(party));
            }
            Assert.AreEqual(3, party.BattlesFought);
            Assert.IsTrue(party.Heroes.All(h => h.ActiveClassLevel >= 2), "everyone has a talent point after 3 battles");
            var next = PrototypeContent.SaltmarshFord(party);
            foreach (var h in party.Heroes)
                Assert.AreEqual(HeroFactory.BattleStats(h).MaxHp, next.Units.First(u => u.HeroId == h.Id).MaxHp);
        }

        [Test]
        public void ForceVictory_EndsTheBattle_AndPaysVictoryXp()
        {
            var party = PartyProgress.NewGame();
            var b = PrototypeContent.SaltmarshFord(party);
            b.ForceVictory();
            Assert.AreEqual(BattleOutcome.Victory, b.Outcome);
            Assert.IsTrue(b.Units.Where(u => u.Team == Team.Enemies).All(u => u.IsFaded && !u.IsAlive));
            Assert.IsNull(b.UnitAt(new GridPos(9, 2)), "crumbled enemies leave their tiles");
            var report = BattleRewards.Award(party, b);
            Assert.IsTrue(report.Heroes.All(h => h.Xp == BattleRewards.VictoryXp));
            Assert.AreEqual(1, party.Victories);
            Assert.Throws<InvalidOperationException>(() => b.ForceVictory());
        }

        [Test]
        public void Award_ThrowsWhileTheBattleIsRunning()
        {
            var party = PartyProgress.NewGame();
            Assert.Throws<InvalidOperationException>(() => BattleRewards.Award(party, PrototypeContent.SaltmarshFord(party)));
        }
    }

    public class SaveFormatTests
    {
        [Test]
        public void RoundTrip_KeepsEverything()
        {
            var party = PartyProgress.NewGame();
            party.BattlesFought = 3;
            party.Victories = 2;
            var wren = party.Find("wren");
            Leveling.GainXp(wren, 260);
            wren.Talents["warrior.bulwark"] = 2;

            var copy = SaveFormat.Read(SaveFormat.Write(party));
            Assert.AreEqual(3, copy.BattlesFought);
            Assert.AreEqual(2, copy.Victories);
            Assert.AreEqual(4, copy.Heroes.Count);
            var w = copy.Find("wren");
            Assert.AreEqual(wren.Level, w.Level);
            Assert.AreEqual(wren.Xp, w.Xp);
            Assert.AreEqual(wren.Gains, w.Gains);
            Assert.AreEqual(wren.ActiveClassLevel, w.ActiveClassLevel);
            Assert.AreEqual(wren.ClassXpOf("warrior"), w.ClassXpOf("warrior"));
            Assert.AreEqual(2, w.TalentRank("warrior.bulwark"));
            Assert.AreEqual("Wren", w.Name);
        }

        [Test]
        public void Read_IgnoresUnknownKeys_AndAddsMissingHeroes()
        {
            var p = SaveFormat.Read("version=9\nfuture=1\n\n[hero wren]\nname=Wren\nclass=warrior\nlevel=3\nshiny=yes\n");
            Assert.AreEqual(3, p.Find("wren").Level);
            Assert.IsNotNull(p.Find("sable"));
            Assert.AreEqual(4, p.Heroes.Count);
        }

        [Test]
        public void Read_EmptyText_IsANewGame()
        {
            var p = SaveFormat.Read("");
            Assert.AreEqual(4, p.Heroes.Count);
            Assert.IsTrue(p.Heroes.All(h => h.Level == 1));
        }

        [Test]
        public void Read_RejectsBrokenSaves()
        {
            Assert.Throws<FormatException>(() => SaveFormat.Read("[hero wren]\nclass=warrior\nlevel=three\n"));
            Assert.Throws<FormatException>(() => SaveFormat.Read("[hero wren]\nclass=dragon\n"));
            Assert.Throws<FormatException>(() => SaveFormat.Read("just some words\n"));
        }
    }
}
