using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Progression;
using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class TalentRuleTests
    {
        private static TalentTree Warrior => PrototypeTalents.TreeFor("warrior");

        [Test]
        public void EveryPrototypeTree_Has3BranchesOf5Tiers_WithTiers1To3Playable()
        {
            var ids = new HashSet<string>();
            foreach (var cls in new[] { "warrior", "priest", "mage", "rogue" })
            {
                var t = PrototypeTalents.TreeFor(cls);
                Assert.AreEqual(3, t.Branches.Count, cls);
                foreach (var b in t.Branches)
                {
                    Assert.AreEqual(new[] { 1, 2, 3, 4, 5 }, b.Nodes.Select(n => n.Tier).ToArray(), b.Name);
                    Assert.AreEqual(TalentRules.TierMaxRank, b.Nodes.Select(n => n.MaxRank).ToArray(), b.Name);
                    Assert.IsTrue(b.Nodes.Where(n => n.Tier <= 3).All(n => !n.IsPlanned), b.Name);
                    foreach (var n in b.Nodes)
                    {
                        Assert.IsTrue(ids.Add(n.Id), "duplicate id " + n.Id);
                        Assert.IsTrue(n.Id.StartsWith(cls + "."), n.Id);
                        Assert.IsNotEmpty(n.Effect(1));
                    }
                }
            }
        }

        [Test]
        public void EveryPlayableTalent_ChangesTheUnitsModifiers()
        {
            foreach (var t in PrototypeTalents.Trees.Values)
            foreach (var n in t.AllNodes.Where(x => !x.IsPlanned))
            {
                var none = TalentRules.BuildModifiers(new HeroRecord("x", "x", t.ClassId), t);
                var h = Record(t.ClassId, (n.Id, n.MaxRank));
                var m = TalentRules.BuildModifiers(h, t);
                Assert.AreNotEqual(Describe(none), Describe(m), n.Id + " has no effect");
            }
        }

        private static string Describe(UnitModifiers m)
        {
            var props = typeof(UnitModifiers).GetProperties().Where(p => p.PropertyType != typeof(IReadOnlyDictionary<string, AbilityTweak>));
            var s = string.Join(";", props.Select(p => $"{p.Name}={p.GetValue(m)}"));
            foreach (var kv in m.Abilities.OrderBy(k => k.Key))
                s += $";{kv.Key}:" + string.Join(",", typeof(AbilityTweak).GetProperties().Select(p => p.GetValue(kv.Value)));
            return s;
        }

        [Test]
        public void Learn_NeedsAnUnspentPoint()
        {
            var h = new HeroRecord("wren", "Wren", "warrior");
            var bulwark = Warrior.Node("warrior.bulwark");
            Assert.AreEqual(TalentCheck.NoPoints, TalentRules.Check(h, bulwark));
            h.ClassLevels["warrior"] = 2;
            Assert.AreEqual(TalentCheck.CanLearn, TalentRules.Check(h, bulwark));
            TalentRules.Learn(h, bulwark);
            Assert.AreEqual(1, h.TalentRank("warrior.bulwark"));
            Assert.AreEqual(0, TalentRules.PointsAvailable(h, Warrior));
            Assert.Throws<System.InvalidOperationException>(() => TalentRules.Learn(h, bulwark));
        }

        [Test]
        public void Tier2_Needs3PointsInTheSameBranch_Tier3Needs6()
        {
            var h = Record("warrior", ("warrior.bloodlust", 3));
            var steadfast = Warrior.Node("warrior.steadfast");
            Assert.AreEqual(TalentCheck.NeedsBranchPoints, TalentRules.Check(h, steadfast), "points in another branch don't count");
            Assert.AreEqual(TalentCheck.CanLearn, TalentRules.Check(h, Warrior.Node("warrior.bloodrush")));

            h.Talents["warrior.bulwark"] = 3;
            Assert.AreEqual(TalentCheck.CanLearn, TalentRules.Check(h, steadfast));
            Assert.AreEqual(TalentCheck.NeedsBranchPoints, TalentRules.Check(h, Warrior.Node("warrior.holdtheline")));
            h.Talents["warrior.steadfast"] = 3;
            Assert.AreEqual(TalentCheck.CanLearn, TalentRules.Check(h, Warrior.Node("warrior.holdtheline")));
        }

        [Test]
        public void Check_ReportsMaxRank_PlannedTalents_AndOtherClasses()
        {
            var h = Record("warrior", ("warrior.bulwark", 3), ("warrior.steadfast", 3), ("warrior.holdtheline", 4));
            Assert.AreEqual(TalentCheck.MaxRank, TalentRules.Check(h, Warrior.Node("warrior.bulwark")));
            Assert.AreEqual(TalentCheck.NotInThisBuild, TalentRules.Check(h, Warrior.Node("warrior.taunt")));
            Assert.AreEqual(TalentCheck.WrongClass, TalentRules.Check(h, PrototypeTalents.TreeFor("priest").Node("priest.gentlehands")));
        }

        [Test]
        public void OnlyOneCapstone_Even_WithEnoughPoints()
        {
            // A test tree where capstones are playable.
            TalentNode Node(string id, int tier) => new TalentNode(id, id, tier, TalentRules.TierMaxRank[tier - 1], r => "x", (m, r) => m.HitBonus += r);
            TalentBranch Branch(string id) => new TalentBranch(id, id, id,
                Node(id + "1", 1), Node(id + "2", 2), Node(id + "3", 3), Node(id + "4", 4), Node(id + "5", 5));
            var tree = new TalentTree("warrior", Branch("a"), Branch("b"), Branch("c"));
            var h = new HeroRecord("w", "w", "warrior");
            h.ClassLevels["warrior"] = 40; // more points than the game allows, to test the rule alone
            foreach (var b in new[] { "a", "b" })
            {
                h.Talents[b + "1"] = 3;
                h.Talents[b + "2"] = 3;
                h.Talents[b + "3"] = 4;
                h.Talents[b + "4"] = 4;
            }
            TalentRules.Learn(h, tree.Node("a5"));
            Assert.AreEqual(TalentCheck.OneCapstoneOnly, TalentRules.Check(h, tree.Node("b5")));
        }

        [Test]
        public void Reset_RefundsEveryPoint()
        {
            var h = Record("warrior", ("warrior.bulwark", 3), ("warrior.steadfast", 1));
            Assert.AreEqual(15, TalentRules.PointsAvailable(h, Warrior));
            TalentRules.Reset(h, Warrior);
            Assert.AreEqual(19, TalentRules.PointsAvailable(h, Warrior));
            Assert.AreEqual(0, h.TalentRank("warrior.bulwark"));
        }
    }

    /// <summary>Talents change real battle numbers.</summary>
    public class TalentEffectTests
    {
        private static ScriptedRandom HitNoCrit(int attacks = 1) =>
            new ScriptedRandom(Enumerable.Repeat(new[] { 0.0, 99.99 }, attacks).SelectMany(x => x));

        [Test]
        public void Bulwark_RaisesToughnessAndMaxHp()
        {
            var plain = Hero(0, "warrior", 0, 0);
            var w = Talented(0, "warrior", 0, 0, Facing.North, ("warrior.bulwark", 2));
            Assert.AreEqual(132, w.MaxHp);      // 120 x 1.10
            Assert.AreEqual(13, w.Stats.Toughness); // 12 x 1.10 = 13.2
            Assert.AreEqual(w.MaxHp, w.Hp);
            Assert.AreEqual(120, plain.MaxHp);
        }

        [Test]
        public void Bloodlust_HitsHarderWhenHurt()
        {
            var w = Talented(0, "warrior", 0, 0, Facing.East, ("warrior.bloodlust", 3));
            var husk = Foe(1, "husk", 1, 0, Facing.West);
            var b = Make(Flat(), w, husk);
            var full = CombatMath.Preview(b.Map, w, b.Ability("strike"), husk);
            w.Hp = w.MaxHp / 2; // 5 tenths missing: +30%
            var hurt = CombatMath.Preview(b.Map, w, b.Ability("strike"), husk);
            Assert.Greater(hurt.MaxAmount, full.MaxAmount);
            // 16 x 1.6 = 25.6 x 1.3 = 33.28 - 4.8 = 28.48 -> max ceil(31.3) = 32
            Assert.AreEqual(32, hurt.MaxAmount);
        }

        [Test]
        public void Steadfast_MakesShieldWallBlockMore()
        {
            var w = Talented(0, "warrior", 0, 0, Facing.North, ("warrior.steadfast", 3));
            Assert.AreEqual(0.36, CombatMath.GuardMultiplier(w), 1e-9);
        }

        [Test]
        public void HoldTheLine_AndFrostArmor_ReduceDamageTaken()
        {
            var husk = Foe(1, "husk", 1, 0, Facing.West);
            var plain = Hero(0, "mage", 0, 0, Facing.East);
            var armored = Talented(0, "mage", 0, 0, Facing.East, ("mage.frostarmor", 3));
            var b = Make(Flat(), plain, husk);
            var p1 = CombatMath.Preview(b.Map, husk, b.Ability("claw"), plain);
            var p2 = CombatMath.Preview(b.Map, husk, b.Ability("claw"), armored);
            Assert.Less(p2.MaxAmount, p1.MaxAmount);
        }

        [Test]
        public void Riposte_StrengthensTheWarriorsCounter()
        {
            var husk = Foe(1, "husk", 1, 0, Facing.West);
            var plain = Hero(0, "warrior", 0, 0, Facing.East);
            var w = Talented(0, "warrior", 0, 0, Facing.East, ("warrior.riposte", 3));
            var b = Make(Flat(), plain, husk);
            Assert.AreEqual(0.75, CombatMath.CounterMultiplierOf(plain), 1e-9);
            Assert.AreEqual(1.05, CombatMath.CounterMultiplierOf(w), 1e-9);
            var c1 = b.CounterPreview(husk, b.Ability("claw"), plain).Value;
            var c2 = b.CounterPreview(husk, b.Ability("claw"), w).Value;
            Assert.Greater(c2.MaxAmount, c1.MaxAmount);
        }

        [Test]
        public void Parry_LetsTheRogueCounter()
        {
            var husk = Foe(1, "husk", 1, 0, Facing.West);
            var plain = Hero(0, "rogue", 0, 0, Facing.East);
            var s = Talented(2, "rogue", 0, 0, Facing.East, ("rogue.parry", 1));
            var b = Make(Flat(), plain, husk);
            Assert.IsNull(b.CounterPreview(husk, b.Ability("claw"), plain));
            Assert.IsNotNull(b.CounterPreview(husk, b.Ability("claw"), s));
            Assert.AreEqual(0.4, CombatMath.CounterMultiplierOf(s), 1e-9);
        }

        [Test]
        public void Bloodrush_GivesCtBackOnAKnockout()
        {
            var w = Talented(0, "warrior", 0, 0, Facing.East, ("warrior.bloodrush", 2));
            var hound = Foe(1, "hound", 1, 0, Facing.West);
            var other = Foe(2, "husk", 7, 7);
            hound.Hp = 1;
            var b = Make(Flat(), w, hound, other);
            w.Ct = 100;
            var t = b.BeginTurn(w);
            var r = t.Act("strike", hound.Position, HitNoCrit());
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.Rushed && e.Amount == 30));
            t.End();
            Assert.AreEqual(30, w.Ct);
        }

        [Test]
        public void GentleHands_HealsMore()
        {
            var plain = Hero(0, "priest", 0, 0);
            var p = Talented(0, "priest", 0, 0, Facing.North, ("priest.gentlehands", 3));
            var ally = Hero(1, "warrior", 1, 0);
            var b = Make(Flat(), plain, ally);
            var h1 = CombatMath.Preview(b.Map, plain, b.Ability("mend"), ally);
            var h2 = CombatMath.Preview(b.Map, p, b.Ability("mend"), ally);
            Assert.AreEqual(32 * 1.15, h2.AverageAmount, 0.6);
            Assert.Greater(h2.MaxAmount, h1.MaxAmount);
        }

        [Test]
        public void HealingCircle_HealsNeighbours_AndPurgingLight_BurnsAdjacentFoes()
        {
            var p = Talented(0, "priest", 0, 0, Facing.East,
                ("priest.gentlehands", 3), ("priest.swiftmend", 3), ("priest.healingcircle", 2),
                ("priest.fervor", 3), ("priest.purginglight", 3));
            var target = Hero(1, "warrior", 2, 0);
            var neighbour = Hero(2, "rogue", 3, 0);
            var husk = Foe(3, "husk", 2, 1);
            target.Hp = 10;
            neighbour.Hp = 10;
            var b = Make(Flat(), p, target, neighbour, husk);
            p.Ct = 100;
            int huskHp = husk.Hp;
            var r = b.BeginTurn(p).Act("mend", target.Position, new ScriptedRandom());
            // Roll = min of 32 x 1.15 = 36.8 -> 33. Splash 40% = 13. Burn 45% = 15.
            Assert.AreEqual(10 + 33, target.Hp);
            Assert.AreEqual(10 + 13, neighbour.Hp);
            Assert.AreEqual(huskHp - 15, husk.Hp);
            Assert.AreEqual(33 + 13, p.Tally.HealingDone);
            Assert.AreEqual(15, p.Tally.DamageDealt);
            Assert.AreEqual(3, r.Events.Count(e => e.Type == CombatEventType.Healed || e.Type == CombatEventType.Damaged));
            Assert.AreEqual(p.MaxEp - 4, p.Ep); // Swift Mend: 10 - 6 = 4 EP
        }

        [Test]
        public void WarmEmbers_AndQuickKindle_ImproveRekindle_ButNotTheDraught()
        {
            var p = Talented(0, "priest", 0, 0, Facing.East, ("priest.emberwatch", 3), ("priest.warmembers", 3), ("priest.quickkindle", 4));
            var w = Hero(1, "warrior", 1, 0);
            w.IsDown = true;
            w.Hp = 0;
            w.EmberCountdown = 3;
            var b = Make(Flat(), p, w, Foe(2, "husk", 7, 7));
            Assert.AreEqual(48, CombatMath.ReviveHp(w, p, b.Ability("rekindle")));  // 40% of 120
            Assert.AreEqual(30, CombatMath.ReviveHp(w, p, b.Ability(PrototypeContent.KindlingDraught)));
            Assert.AreEqual(0, b.DelayFor(p, b.Ability("rekindle")));
            Assert.AreEqual(16, b.EpCostFor(p, b.Ability("rekindle")));

            p.Ct = 100;
            var r = b.BeginTurn(p).Act("rekindle", w.Position, new ScriptedRandom());
            Assert.AreEqual(48, w.Hp);
            Assert.AreEqual(0, r.Delay);
            Assert.AreEqual(1, p.Tally.Rekindles);
        }

        [Test]
        public void EmberWatch_GivesANearbyFallenAllyAnExtraTurn()
        {
            var p = Talented(0, "priest", 0, 0, Facing.North, ("priest.emberwatch", 1)); // radius 2
            var w = Hero(1, "warrior", 2, 0, Facing.East);
            var far = Hero(3, "rogue", 6, 6, Facing.East);
            var brute = Foe(2, "brute", 3, 0, Facing.West);
            var archer = Foe(4, "archer", 6, 7, Facing.South);
            var b = Make(Flat(), p, w, far, brute, archer);
            w.Hp = 1;
            far.Hp = 1;
            brute.Ct = 100;
            b.BeginTurn(brute).Act("slam", w.Position, HitNoCrit());
            Assert.AreEqual(4, w.EmberCountdown);
            archer.Ct = 100;
            archer.Position = new GridPos(6, 8 - 5); // 3 tiles away, in bow range
            b.BeginTurn(archer).Act("arrow", far.Position, HitNoCrit());
            Assert.AreEqual(3, far.EmberCountdown);
        }

        [Test]
        public void Chill_PushesSpellTargetsBack()
        {
            var m = Talented(0, "mage", 0, 0, Facing.East, ("mage.chill", 3));
            var husk = Foe(1, "husk", 3, 0, Facing.West);
            var b = Make(Flat(), m, husk);
            husk.Ct = 60;
            m.Ct = 100;
            var r = b.BeginTurn(m).Act("firebolt", husk.Position, HitNoCrit());
            Assert.AreEqual(60 - 24, husk.Ct);
            Assert.IsTrue(r.Events.Any(e => e.Type == CombatEventType.Chilled && e.Amount == 24));
        }

        [Test]
        public void Arcanist_ExtendsRangeAndCutsCost()
        {
            var plain = Hero(0, "mage", 0, 0, Facing.East);
            var m = Talented(0, "mage", 0, 0, Facing.East, ("mage.efficiency", 3), ("mage.longreach", 2));
            var b = Make(Flat(), plain, Foe(1, "husk", 7, 7));
            var fb = b.Ability("firebolt");
            var six = new GridPos(6, 0);
            Assert.AreEqual(RangeCheck.OutOfReach, b.CheckRange(plain, fb, six));
            Assert.AreEqual(RangeCheck.InRange, b.CheckRange(m, fb, six));
            Assert.AreEqual(6, b.MaxRangeFor(m, fb));
            Assert.AreEqual(10, b.EpCostFor(plain, fb));
            Assert.AreEqual(8, b.EpCostFor(m, fb)); // 10 x 0.82 = 8.2
            Assert.AreEqual(20, b.DelayFor(Talented(0, "mage", 0, 0, Facing.East, ("mage.pyre", 2)), b.Ability("burst")));
        }

        [Test]
        public void Backstab_AndAmbushMastery_AddFlankDamage()
        {
            var husk = Foe(1, "husk", 1, 0, Facing.East); // Sable at (0,0) is behind it
            var plain = Hero(0, "rogue", 0, 0, Facing.East);
            var s = Talented(0, "rogue", 0, 0, Facing.East, ("rogue.backstab", 3), ("rogue.ambushmastery", 4));
            var b = Make(Flat(), plain, husk);
            var p1 = CombatMath.Preview(b.Map, plain, b.Ability("ambush"), husk);
            var p2 = CombatMath.Preview(b.Map, s, b.Ability("ambush"), husk);
            Assert.AreEqual(AttackDirection.Back, p2.Direction);
            // 13 x 1.4 = 18.2; x2.0 x1.15 = 41.86 - 4.8 = 37.06 -> max 41 (plain: x1.6 = 29.12 - 4.8 = 24.32 -> 27)
            Assert.AreEqual(27, p1.MaxAmount);
            Assert.AreEqual(41, p2.MaxAmount);
            Assert.AreEqual(10, b.EpCostFor(s, b.Ability("ambush")));
        }

        [Test]
        public void FieldMedic_BoostsItemHeals_Only()
        {
            var s = Talented(0, "rogue", 0, 0, Facing.North, ("rogue.fieldmedic", 2));
            var ally = Hero(1, "warrior", 1, 0);
            var b = Make(Flat(), s, ally);
            Assert.AreEqual(52, CombatMath.Preview(b.Map, s, b.Ability(PrototypeContent.HealingTonic), ally).AverageAmount, 0.6);
        }

        [Test]
        public void SaltmarshFord_WithAParty_FieldsTalentedHeroes()
        {
            var party = PartyProgress.NewGame();
            var wren = party.Find("wren");
            wren.ClassLevels["warrior"] = 3;
            wren.Talents["warrior.bulwark"] = 2;
            var b = PrototypeContent.SaltmarshFord(party);
            var unit = b.Units.First(u => u.HeroId == "wren");
            Assert.AreEqual(132, unit.MaxHp);
            Assert.AreEqual("Wren", unit.Name);
            Assert.AreEqual(9, b.Units.Count);
        }
    }
}
