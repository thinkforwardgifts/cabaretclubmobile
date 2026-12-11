using NUnit.Framework;
using UnityEngine;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.Tests.EditMode
{
    public class DrinkServiceTests
    {
        private GameObject gmGo;
        private GameObject progGo;
        private GameObject tableGo;
        private ClubGameManager gm;
        private ClubProgressionManager prog;
        private TableController table;

        [SetUp]
        public void SetUp()
        {
            progGo = new GameObject("TestProg");
            prog = progGo.AddComponent<ClubProgressionManager>();
            prog.inventory.Clear();
            prog.inventory.Add(new InventoryItem { id = "sake", itemName = "Junmai Sake", category = "Liquor", unlocked = true, stock = 5, unitCost = 800, sellPrice = 3000 });
            prog.inventory.Add(new InventoryItem { id = "wine", itemName = "Vintage Wine", category = "Liquor", unlocked = true, stock = 3, unitCost = 1500, sellPrice = 6000 });

            gmGo = new GameObject("TestGM");
            gm = gmGo.AddComponent<ClubGameManager>();
            gm.progression = prog;
            gm.isShiftRunning = true;
            gm.isClosingShift = false;

            tableGo = new GameObject("TestTable");
            table = tableGo.AddComponent<TableController>();
            table.currentState = TableState.ActiveService;
            table.isGuestWalkingIn = false;
            table.isRowdyEvent = false;
            table.customerMood = 60f;
            gm.tables.Add(table);
        }

        [TearDown]
        public void TearDown()
        {
            if (tableGo != null) Object.DestroyImmediate(tableGo);
            if (gmGo != null) Object.DestroyImmediate(gmGo);
            if (progGo != null) Object.DestroyImmediate(progGo);
        }

        [Test]
        public void TryServeBarItem_PerfectMatch_ConsumesStock_AndIncrementsStreak()
        {
            var wine = gm.FindBarItem("wine");
            table.activeDrinkOrder = wine;
            table.drinkOrderState = DrinkOrderState.Requested;
            table.drinkOrderTimeRemaining = 12f;

            var res = table.TryServeBarItem("wine");

            Assert.AreEqual(DrinkServeOutcome.PerfectMatch, res.outcome);
            Assert.AreEqual(2, wine.stock);
            Assert.AreEqual("wine", table.servedBarItemId);
            Assert.AreEqual(DrinkOrderState.None, table.drinkOrderState);
            Assert.AreEqual(1, res.newStreak);
            Assert.Greater(table.customerMood, 60f);
        }

        [Test]
        public void TryServeBarItem_WrongItem_ConsumesAttemptedStock_ResetsStreak_KeepsOrderOpen()
        {
            var wine = gm.FindBarItem("wine");
            var sake = gm.FindBarItem("sake");
            gm.IncrementDrinkServeStreak();
            table.activeDrinkOrder = wine;
            table.drinkOrderState = DrinkOrderState.Requested;

            var res = table.TryServeBarItem("sake");

            Assert.AreEqual(DrinkServeOutcome.WrongItem, res.outcome);
            Assert.AreEqual(4, sake.stock);
            Assert.AreEqual(3, wine.stock);
            Assert.AreEqual(0, gm.GetDrinkServeStreak());
            Assert.AreEqual(DrinkOrderState.Requested, table.drinkOrderState);
            Assert.Less(table.customerMood, 60f);
        }

        [Test]
        public void TryServeBarItem_SeatedNoOrder_ConsumesStock_AddsComplimentaryMood()
        {
            var sake = gm.FindBarItem("sake");
            table.activeDrinkOrder = null;
            table.drinkOrderState = DrinkOrderState.None;

            var res = table.TryServeBarItem("sake");

            Assert.AreEqual(DrinkServeOutcome.NoOrder, res.outcome);
            Assert.AreEqual(4, sake.stock);
            Assert.AreEqual("sake", table.servedBarItemId);
            Assert.AreEqual(64f, table.customerMood, 0.01f);
        }

        [Test]
        public void TryServeBarItem_OutOfStock_ReturnsOutOfStock()
        {
            var wine = gm.FindBarItem("wine");
            wine.stock = 0;
            table.activeDrinkOrder = wine;
            table.drinkOrderState = DrinkOrderState.Requested;

            var res = table.TryServeBarItem("wine");

            Assert.AreEqual(DrinkServeOutcome.OutOfStock, res.outcome);
            Assert.AreEqual(0, wine.stock);
            Assert.AreEqual(DrinkOrderState.Requested, table.drinkOrderState);
        }

        [Test]
        public void GetDrinkStreakMultiplier_CapsAtTwoX()
        {
            gm.ResetDrinkServeStreak();
            Assert.AreEqual(1.0f, gm.GetDrinkStreakMultiplier(), 0.001f);
            gm.IncrementDrinkServeStreak();
            Assert.AreEqual(1.25f, gm.GetDrinkStreakMultiplier(), 0.001f);
            gm.IncrementDrinkServeStreak();
            Assert.AreEqual(1.50f, gm.GetDrinkStreakMultiplier(), 0.001f);
            gm.IncrementDrinkServeStreak();
            Assert.AreEqual(2.0f, gm.GetDrinkStreakMultiplier(), 0.001f);
            gm.IncrementDrinkServeStreak();
            Assert.AreEqual(2.0f, gm.GetDrinkStreakMultiplier(), 0.001f);
        }
    }
}
