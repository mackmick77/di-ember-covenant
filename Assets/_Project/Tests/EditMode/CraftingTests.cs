using System;
using System.Collections.Generic;
using System.Linq;
using EmberCovenant.Combat.Content;
using EmberCovenant.Combat.Crafting;
using EmberCovenant.Combat.Progression;
using NUnit.Framework;

namespace EmberCovenant.Combat.Tests
{
    public class CraftingTests
    {
        private static Recipe R(string id) => PrototypeCrafting.Recipes[id];
        /// <summary>Rolls that never trigger masterworks or traits.</summary>
        private static IRandom Plain => new ScriptedRandom(fallbackPercent: 99);

        private static TownState Rich()
        {
            var t = new TownState();
            foreach (var id in PrototypeCrafting.Materials.Keys) t.Materials[id] = 50;
            return t;
        }

        [Test]
        public void Content_IsConsistent()
        {
            foreach (var r in PrototypeCrafting.Recipes.Values)
            {
                Assert.IsTrue(PrototypeCrafting.Crafters.ContainsKey(r.CrafterId), r.Id);
                Assert.IsTrue(r.Cost.All(c => c.amount > 0 && PrototypeCrafting.Materials.ContainsKey(c.material)), r.Id);
                if (r.IsGear) Assert.IsTrue(r.ClassIds.Count > 0 && r.ClassIds.All(PrototypeContent.Classes.ContainsKey), r.Id);
                else Assert.AreEqual(r.ItemId, PrototypeContent.Abilities[r.ItemId].ItemId, r.Id);
            }
            foreach (var m in PrototypeCrafting.Modifiers.Values)
                Assert.IsTrue(m.Cost.All(c => c.amount > 0 && PrototypeCrafting.Materials.ContainsKey(c.material)), m.Id);
            foreach (var d in PrototypeCrafting.Drops)
            {
                Assert.IsTrue(PrototypeContent.Classes.ContainsKey(d.Key));
                Assert.IsTrue(d.Value.All(x => PrototypeCrafting.Materials.ContainsKey(x.Material)));
            }
            foreach (var (_, _, cls, _, _) in PrototypeContent.StartingHeroes)
                foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
                    Assert.AreEqual(2, PrototypeCrafting.Recipes.Values.Count(r => r.Slot == slot && r.ClassIds.Contains(cls)), $"{cls} {slot}");
            foreach (var s in PrototypeScenarios.All)
                Assert.IsTrue(s.Enemies.All(e => PrototypeCrafting.Drops.ContainsKey(e.classId)), s.Id);
        }

        [Test]
        public void ANewTown_CanCraftRightAway()
        {
            var town = TownState.NewTown();
            Assert.AreEqual(CraftCheck.CanCraft, Workshop.Check(town, R("ironsword"), new[] { "keen" }));
            Assert.AreEqual(CraftCheck.CanCraft, Workshop.Check(town, R("leathers")));
            Assert.AreEqual(CraftCheck.CanCraft, Workshop.Check(town, R("tonics")));
        }

        [Test]
        public void Craft_SpendsMaterials_AndPutsGearInTheArmory()
        {
            var town = Rich();
            var res = Workshop.Craft(town, R("ironsword"), Plain, new[] { "keen" });
            Assert.AreSame(res.Gear, town.Armory.Single());
            Assert.AreEqual("Keen Iron Longsword", res.Gear.Name);
            Assert.AreEqual(3, res.Gear.Stats.Strength);
            Assert.AreEqual(50 - 4 - 1, town.MaterialCount("iron"));
            Assert.AreEqual(50 - 1, town.MaterialCount("hide"));
            Assert.AreEqual(50 - 1, town.MaterialCount("essence"));
            Assert.AreEqual(10 + Workshop.XpPerModifier, town.Crafter(PrototypeCrafting.Blacksmith).Xp);
        }

        [Test]
        public void Check_ExplainsWhatIsMissing()
        {
            var town = Rich();
            Assert.AreEqual(CraftCheck.CrafterLevelTooLow, Workshop.Check(town, R("steelsword")));
            Assert.AreEqual(CraftCheck.NoOpenSlot, Workshop.Check(town, R("ironsword"), new[] { "keen", "mighty" }));
            Assert.AreEqual(CraftCheck.ModifierDoesNotFit, Workshop.Check(town, R("ironsword"), new[] { "vital" }));
            Assert.AreEqual(CraftCheck.CrafterLevelTooLow, Workshop.Check(town, R("ironsword"), new[] { "swift" }));
            Assert.AreEqual(CraftCheck.NoOpenSlot, Workshop.Check(town, R("tonics"), new[] { "keen" }));
            town.Materials["iron"] = 4; // enough for the sword, not for the sword plus Keen
            Assert.AreEqual(CraftCheck.CanCraft, Workshop.Check(town, R("ironsword")));
            Assert.AreEqual(CraftCheck.NotEnoughMaterials, Workshop.Check(town, R("ironsword"), new[] { "keen" }));
            Assert.Throws<InvalidOperationException>(() => Workshop.Craft(town, R("ironsword"), Plain, new[] { "keen" }));
            Assert.AreEqual(4, town.MaterialCount("iron"), "a refused craft costs nothing");
        }

        [Test]
        public void Masterwork_HasBetterStats_AnOpenSlot_AndTheCraftersName()
        {
            var town = Rich();
            // Roll 0 = masterwork, 99 = no refund.
            var g = Workshop.Craft(town, R("ironplate"), new ScriptedRandom(new double[] { 0, 99 }), new[] { "vital" }).Gear;
            Assert.IsTrue(g.IsMasterwork);
            Assert.AreEqual("Hilde's Vital Iron Plate", g.Name);
            Assert.AreEqual(12 + 1 + 12, g.Stats.MaxHp);
            Assert.AreEqual(3 + 1, g.Stats.Toughness);
            Assert.AreEqual(1, g.OpenSlots);
            Workshop.AddModifier(town, g, "climbers");
            Assert.AreEqual(1, g.Stats.Jump);
            Assert.AreEqual(CraftCheck.NoOpenSlot, Workshop.CheckAddModifier(town, g, "sturdy"));
            Workshop.RemoveModifier(g, "vital");
            Assert.AreEqual(CraftCheck.CanCraft, Workshop.CheckAddModifier(town, g, "sturdy"));
            Assert.AreEqual(CraftCheck.ModifierDoesNotFit, Workshop.CheckAddModifier(town, g, "climbers"));
        }

        [Test]
        public void MasterworkChance_GrowsWithLevel_AndBramsTrait()
        {
            var town = new TownState();
            Assert.AreEqual(2.5, Workshop.MasterworkChance(town.Crafter(PrototypeCrafting.Blacksmith)), 1e-9);
            Assert.AreEqual(5.5, Workshop.MasterworkChance(town.Crafter(PrototypeCrafting.Leatherworker)), 1e-9);
            town.Crafter(PrototypeCrafting.Blacksmith).Level = 10;
            Assert.AreEqual(7, Workshop.MasterworkChance(town.Crafter(PrototypeCrafting.Blacksmith)), 1e-9);
        }

        [Test]
        public void Traits_RefundAndPourExtra()
        {
            var town = Rich();
            var sword = Workshop.Craft(town, R("ironsword"), new ScriptedRandom(new double[] { 99, 0 }));
            Assert.AreEqual("iron", sword.Refunded);
            Assert.AreEqual(47, town.MaterialCount("iron"));
            var tonics = Workshop.Craft(town, R("tonics"), new ScriptedRandom(new double[] { 0 }));
            Assert.IsTrue(tonics.ExtraItem);
            Assert.AreEqual(3, town.ItemCount(PrototypeContent.HealingTonic));
        }

        [Test]
        public void Crafters_LevelUp_AndOpenRecipesAndSlots()
        {
            var town = Rich();
            var hilde = town.Crafter(PrototypeCrafting.Blacksmith);
            for (int i = 0; i < 5; i++) Workshop.Craft(town, R("ironmace"), Plain);
            Assert.AreEqual(3, hilde.Level); // 50 XP = 20 + 25, 5 left
            Assert.AreEqual(5, hilde.Xp);
            Assert.AreEqual(CraftCheck.CanCraft, Workshop.Check(town, R("steelsword")));
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 3, 4 }, new[] { 1, 9, 10, 20, 30 }.Select(Workshop.SlotsAt));
            Workshop.GainXp(hilde, 100000);
            Assert.AreEqual(Workshop.MaxCrafterLevel, hilde.Level);
            Assert.AreEqual(0, hilde.Xp);
        }

        [Test]
        public void Salvage_ReturnsHalf_AndOnlyFromTheArmory()
        {
            var party = PartyProgress.NewGame();
            party.Town = Rich();
            var g = Workshop.Craft(party.Town, R("ironsword"), Plain).Gear;
            Equipment.Equip(party, party.Find("wren"), g);
            Assert.Throws<InvalidOperationException>(() => Workshop.Salvage(party.Town, g));
            Equipment.Unequip(party, party.Find("wren"), GearSlot.Weapon);
            Workshop.Salvage(party.Town, g);
            Assert.AreEqual(48, party.Town.MaterialCount("iron"));
            Assert.AreEqual(49, party.Town.MaterialCount("hide"), "half of 1 rounds down to nothing");
            Assert.AreEqual(0, party.Town.Armory.Count);
        }
    }

    public class EquipmentTests
    {
        [Test]
        public void GearChangesTheNextBattle()
        {
            var party = PartyProgress.NewGame();
            var wren = party.Find("wren");
            var plain = PrototypeContent.SaltmarshFord(party).Units.First(u => u.HeroId == "wren");
            foreach (var g in new[] { new GearItem("ironsword", 1, false, new[] { "keen" }), new GearItem("ironplate", 1, false, new[] { "climbers" }) })
            {
                party.Town.Armory.Add(g);
                Equipment.Equip(party, wren, g);
            }
            var b = PrototypeContent.SaltmarshFord(party);
            var u = b.Units.First(x => x.HeroId == "wren");
            Assert.AreEqual(plain.Stats.Strength + 3, u.Stats.Strength);
            Assert.AreEqual(plain.MaxHp + 12, u.MaxHp);
            Assert.AreEqual(u.MaxHp, u.Hp);
            Assert.AreEqual(plain.Stats.Jump + 1, u.Stats.Jump);
            Assert.AreEqual(5, u.Mods.CritBonus);

            var foe = b.Units.First(x => x.Team == Team.Enemies);
            var strike = b.Ability("strike");
            Assert.Greater(CombatMath.Preview(b.Map, u, strike, foe).MaxAmount, CombatMath.Preview(b.Map, plain, strike, foe).MaxAmount);
            Assert.AreEqual(CombatMath.Preview(b.Map, plain, strike, foe).CritChance + 5, CombatMath.Preview(b.Map, u, strike, foe).CritChance);
        }

        [Test]
        public void TalentPercentages_ApplyOnTopOfGear()
        {
            var h = TestBattles.Record("warrior", ("warrior.bulwark", 2));
            h.Gear[GearSlot.Armor] = new GearItem("ironplate", 1);
            Assert.AreEqual(132, HeroFactory.GearedStats(h).MaxHp);
            Assert.AreEqual(145, HeroFactory.BattleStats(h).MaxHp); // 132 x 1.1 = 145.2
        }

        [Test]
        public void Equip_SwapsWithTheArmory_AndChecksClass()
        {
            var party = PartyProgress.NewGame();
            var wren = party.Find("wren");
            GearItem a = new GearItem("ironsword", 1), b = new GearItem("steelsword", 1), mace = new GearItem("ironmace", 1);
            party.Town.Armory.AddRange(new[] { a, b, mace });
            Equipment.Equip(party, wren, a);
            Assert.AreEqual(HeroFactory.BattleStats(wren).Strength + 3, Equipment.StatsWith(wren, b).Strength);
            Assert.AreSame(a, wren.Gear[GearSlot.Weapon], "previewing changes nothing");
            Equipment.Equip(party, wren, b);
            CollectionAssert.AreEquivalent(new[] { a, mace }, party.Town.Armory);
            Assert.Throws<InvalidOperationException>(() => Equipment.Equip(party, wren, mace));
            Assert.Throws<InvalidOperationException>(() => Equipment.Equip(party, wren, b), "already worn, so not in the armory");
            Assert.AreSame(b, wren.Gear[GearSlot.Weapon]);
        }
    }

    public class BattleSuppliesTests
    {
        [Test]
        public void CraftedItems_JoinTheBag_AndOnlyUsedOnesAreLost()
        {
            var party = PartyProgress.NewGame();
            party.Town.Items[PrototypeContent.HealingTonic] = 3;
            party.Town.Items[PrototypeContent.Firepot] = 2;
            var b = PrototypeContent.SaltmarshFord(party);
            Assert.AreEqual(4, b.Bag[PrototypeContent.HealingTonic], "1 free + 3 crafted");
            Assert.AreEqual(2, b.Bag[PrototypeContent.Firepot]);
            Assert.AreEqual(3, party.Town.ItemCount(PrototypeContent.HealingTonic), "nothing is spent until the battle ends");
            b.Bag[PrototypeContent.HealingTonic] -= 2;
            b.Bag[PrototypeContent.Firepot] -= 1;
            b.ForceVictory();
            BattleSupplies.BringHome(party, b, new SystemRandom(1));
            Assert.AreEqual(2, party.Town.ItemCount(PrototypeContent.HealingTonic), "the free one is used first");
            Assert.AreEqual(1, party.Town.ItemCount(PrototypeContent.Firepot));
            Assert.AreEqual(1, party.Town.ItemCount(PrototypeContent.KindlingDraught));
        }

        [Test]
        public void Victory_BringsMaterials_FromEveryEnemy()
        {
            var party = PartyProgress.NewGame();
            int iron = party.Town.MaterialCount("iron");
            var b = PrototypeContent.SaltmarshFord(party);
            Assert.Throws<InvalidOperationException>(() => BattleSupplies.BringHome(party, b, new ScriptedRandom()));
            b.ForceVictory();
            // Every chance roll fails and amounts are minimal: brute 2 + husk 1 iron.
            var found = BattleSupplies.BringHome(party, b, new ScriptedRandom(fallbackPercent: 99)).ToDictionary(x => x.material, x => x.amount);
            Assert.AreEqual(3, found["iron"]);
            Assert.AreEqual(3, found["hide"]);
            Assert.AreEqual(2, found["cloth"]);
            Assert.AreEqual(2, found["essence"]);
            Assert.IsFalse(found.ContainsKey("steel"));
            Assert.AreEqual(iron + 3, party.Town.MaterialCount("iron"));
        }

        [Test]
        public void Defeat_BringsNothing()
        {
            var foe = TestBattles.Foe(1, "brute", 1, 2);
            var hero = TestBattles.Hero(0, "mage", 1, 1);
            hero.Hp = 1;
            var b = TestBattles.Make(TestBattles.Flat(), hero, foe);
            foe.Ct = 100;
            b.BeginTurn(foe).Act("slam", hero.Position, new ScriptedRandom());
            Assert.AreEqual(BattleOutcome.Defeat, b.Outcome);
            var party = PartyProgress.NewGame();
            Assert.AreEqual(0, BattleSupplies.BringHome(party, b, new ScriptedRandom()).Count);
            Assert.AreEqual(6, party.Town.MaterialCount("iron"));
        }

        [Test]
        public void Firepot_HitsAnArea_ForFlatDamage_WhoeverThrowsIt()
        {
            var mage = TestBattles.Talented(0, "mage", 1, 1, Facing.South, ("mage.chill", 3));
            var warrior = TestBattles.Hero(1, "warrior", 0, 0);
            var husk = TestBattles.Foe(2, "husk", 1, 4);
            var husk2 = TestBattles.Foe(3, "husk", 2, 4);
            var b = new Battle(TestBattles.Flat(), new[] { mage, warrior, husk, husk2 }, PrototypeContent.Abilities,
                new Dictionary<string, int> { [PrototypeContent.Firepot] = 1 });
            var pot = b.Ability(PrototypeContent.Firepot);
            husk.Facing = husk2.Facing = Facing.North; // both throwers are in front
            Assert.AreEqual(CombatMath.Preview(b.Map, warrior, pot, husk).MaxAmount, CombatMath.Preview(b.Map, mage, pot, husk).MaxAmount);
            husk.Ct = 50;
            int ep = mage.Ep;
            b.BeginTurn(mage).Act(PrototypeContent.Firepot, husk.Position, new ScriptedRandom(fallbackPercent: 50));
            Assert.AreEqual(80 - 28, husk.Hp); // (34 - 2) x 0.9 = 28.8, rounded down
            Assert.Less(husk2.Hp, 80);
            Assert.AreEqual(50, husk.Ct, "Chill is for spells, not thrown pots");
            Assert.AreEqual(0, b.Bag[PrototypeContent.Firepot]);
            Assert.AreEqual(ep, mage.Ep);
        }
    }

    public class TownSaveTests
    {
        [Test]
        public void RoundTrip_KeepsTheTownAndGear()
        {
            var party = PartyProgress.NewGame();
            party.Town.Materials["steel"] = 7;
            party.Town.Items[PrototypeContent.Firepot] = 2;
            party.Town.Crafter(PrototypeCrafting.Alchemist).Level = 4;
            party.Town.Crafter(PrototypeCrafting.Alchemist).Xp = 9;
            party.Town.Armory.Add(new GearItem("ironsword", 1));
            party.Town.Armory.Add(new GearItem("ironsword", 1));
            party.Find("wren").Gear[GearSlot.Armor] = new GearItem("ironplate", 2, true, new[] { "vital", "climbers" });

            var text = SaveFormat.Write(party);
            var copy = SaveFormat.Read(text);
            Assert.AreEqual(text, SaveFormat.Write(copy));
            Assert.AreEqual(7, copy.Town.MaterialCount("steel"));
            Assert.AreEqual(2, copy.Town.ItemCount(PrototypeContent.Firepot));
            Assert.AreEqual(4, copy.Town.Crafter(PrototypeCrafting.Alchemist).Level);
            Assert.AreEqual(2, copy.Town.Armory.Count);
            var plate = copy.Find("wren").Gear[GearSlot.Armor];
            Assert.IsTrue(plate.IsMasterwork);
            Assert.AreEqual("Hilde's Vital Climber's Iron Plate", plate.Name);
            Assert.AreEqual(HeroFactory.BattleStats(party.Find("wren")), HeroFactory.BattleStats(copy.Find("wren")));
        }

        [Test]
        public void SavesFromBeforeTheTown_KeepHeroes_AndGetAFreshTown()
        {
            var p = SaveFormat.Read("version=1\nbattles=3\nvictories=2\n\n[hero wren]\nname=Wren\nclass=warrior\nlevel=4\ntalent.warrior.bulwark=2\n");
            Assert.AreEqual(4, p.Find("wren").Level);
            Assert.AreEqual(3, p.BattlesFought);
            Assert.AreEqual(6, p.Town.MaterialCount("iron"));
            Assert.AreEqual(1, p.Town.ItemCount(PrototypeContent.HealingTonic));
        }

        [Test]
        public void SpentMaterials_StaySpentAfterLoading()
        {
            var party = PartyProgress.NewGame();
            party.Town.Materials["iron"] = 0;
            party.Town.Items.Clear();
            var copy = SaveFormat.Read(SaveFormat.Write(party));
            Assert.AreEqual(0, copy.Town.MaterialCount("iron"));
            Assert.AreEqual(0, copy.Town.ItemCount(PrototypeContent.HealingTonic));
        }

        [Test]
        public void OddGear_IsHandledGently()
        {
            var p = SaveFormat.Read("version=2\nmaterial.unobtainium=5\ngear=lasersword|1|normal|\ngear=ironsword|1|normal|keen,vital,mighty\n" +
                                    "\n[hero wren]\nclass=warrior\nwears=ironmace|1|normal|\n");
            Assert.AreEqual(2, p.Town.Armory.Count, "unknown gear is skipped, a mace on a warrior goes to the armory");
            CollectionAssert.AreEqual(new[] { "keen" }, p.Town.Armory[0].Modifiers);
            Assert.AreEqual(0, p.Find("wren").Gear.Count);
            Assert.Throws<FormatException>(() => SaveFormat.Read("version=2\ngear=ironsword\n"));
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var party = PartyProgress.NewGame();
            party.Town.Armory.Add(new GearItem("ironsword", 1));
            var c = party.Clone();
            c.Town.Armory[0].Modifiers.Add("keen");
            c.Town.AddMaterial("iron", 10);
            Assert.AreEqual(0, party.Town.Armory[0].Modifiers.Count);
            Assert.AreEqual(6, party.Town.MaterialCount("iron"));
        }
    }
}
