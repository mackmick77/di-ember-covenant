using NUnit.Framework;
using static EmberCovenant.Combat.Tests.TestBattles;

namespace EmberCovenant.Combat.Tests
{
    public class MovementTests
    {
        private static BattleMap Row(string heights, string terrain) =>
            BattleMap.FromRows(new[] { heights }, new[] { terrain });

        [Test]
        public void FlatGround_ReachIsADiamondOfMoveRadius()
        {
            var wren = Hero(0, "warrior", 4, 4);
            var b = Make(Flat(9, 9), wren);
            var reach = b.ReachableTiles(wren);
            Assert.AreEqual(41, reach.Count); // Manhattan radius 4
            Assert.IsTrue(reach.ContainsKey(new GridPos(4, 4)));
            Assert.AreEqual(4, reach[new GridPos(8, 4)].Cost);
            Assert.AreEqual(5, reach[new GridPos(8, 4)].Path().Count);
        }

        [Test]
        public void Water_CostsTwo_ExceptForFliers()
        {
            var map = Row("0000000", ".ww....");
            var wren = Hero(0, "warrior", 0, 0);
            Assert.AreEqual(3, Make(map, wren).ReachableTiles(wren).Count);

            var wisp = Foe(0, "wisp", 0, 0);
            Assert.AreEqual(5, Make(map, wisp).ReachableTiles(wisp).Count);
        }

        [Test]
        public void Rock_IsImpassable()
        {
            var wren = Hero(0, "warrior", 0, 0);
            Assert.AreEqual(2, Make(Row("00000", "..r.."), wren).ReachableTiles(wren).Count);
        }

        [Test]
        public void Jump_LimitsClimbing()
        {
            var wren = Hero(0, "warrior", 0, 0); // Jump 2
            Assert.AreEqual(1, Make(Row("03000", "....."), wren).ReachableTiles(wren).Count);
            wren.Position = new GridPos(0, 0);
            Assert.AreEqual(5, Make(Row("02000", "....."), wren).ReachableTiles(wren).Count);
        }

        [Test]
        public void Drops_AllowJumpPlusOne()
        {
            var wren = Hero(0, "warrior", 0, 0); // Jump 2: can drop 3
            Assert.AreEqual(5, Make(Row("30000", "....."), wren).ReachableTiles(wren).Count);
            var corvin = Hero(0, "priest", 0, 0); // Jump 1: can drop 2
            Assert.AreEqual(1, Make(Row("30000", "....."), corvin).ReachableTiles(corvin).Count);
        }

        [Test]
        public void ZoneOfControl_EndsMoveWhenLeavingAnEnemyAdjacentTile()
        {
            var wren = Hero(0, "warrior", 4, 4);
            var husk = Foe(1, "husk", 4, 3);
            var b = Make(Flat(9, 9), wren, husk);
            Assert.AreEqual(4, b.ReachableTiles(wren).Count); // stay, or one step to 3 free neighbors
        }

        [Test]
        public void Rogue_IgnoresZoneOfControl()
        {
            var sable = Hero(0, "rogue", 4, 4);
            var husk = Foe(1, "husk", 4, 3);
            var b = Make(Flat(9, 9), sable, husk);
            Assert.Greater(b.ReachableTiles(sable).Count, 40);
        }

        [Test]
        public void Allies_CanBePassedButNotStoppedOn()
        {
            var wren = Hero(0, "warrior", 0, 0);
            var corvin = Hero(1, "priest", 1, 0);
            var b = Make(Row("00000", "....."), wren, corvin);
            var reach = b.ReachableTiles(wren);
            Assert.AreEqual(4, reach.Count);
            Assert.IsFalse(reach.ContainsKey(new GridPos(1, 0)));
            Assert.IsTrue(reach.ContainsKey(new GridPos(4, 0)));
        }

        [Test]
        public void Enemies_BlockMovement()
        {
            var wren = Hero(0, "warrior", 0, 0);
            var husk = Foe(1, "husk", 2, 0);
            var b = Make(Row("00000", "....."), wren, husk);
            Assert.AreEqual(2, b.ReachableTiles(wren).Count);
        }

        [Test]
        public void Turn_MoveCanBeUndoneUntilActing()
        {
            var wren = Hero(0, "warrior", 0, 0, Facing.North);
            var husk = Foe(1, "husk", 5, 5);
            var b = Make(Flat(), wren, husk);
            var turn = b.BeginTurn(wren);
            turn.Move(new GridPos(2, 0));
            Assert.AreEqual(new GridPos(2, 0), wren.Position);
            turn.UndoMove();
            Assert.AreEqual(new GridPos(0, 0), wren.Position);
            Assert.AreEqual(Facing.North, wren.Facing);
            Assert.IsTrue(turn.CanMove);

            turn.Move(new GridPos(1, 0));
            turn.Act("wall", wren.Position, new ScriptedRandom());
            Assert.IsFalse(turn.CanUndoMove);
            Assert.Throws<System.InvalidOperationException>(() => turn.UndoMove());
        }

        [Test]
        public void Turn_CanActThenMove()
        {
            var wren = Hero(0, "warrior", 0, 0);
            var husk = Foe(1, "husk", 5, 5);
            var b = Make(Flat(), wren, husk);
            var turn = b.BeginTurn(wren);
            turn.Act("wall", wren.Position, new ScriptedRandom());
            Assert.IsTrue(turn.CanMove);
            turn.Move(new GridPos(0, 3));
            Assert.AreEqual(new GridPos(0, 3), wren.Position);
        }
    }
}
