using System.Collections.Generic;
using System.IO;
using Forklift.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class MilestoneBusinessTests
    {
        Office _office;

        [SetUp]
        public void SetUp()
        {
            RepairFiles.Ensure();
            _office = NewOffice(Economy.StartingCash);
        }

        [Test]
        public void DayOneStartsWithTheHandSetAndADatedHud()
        {
            Assert.AreEqual(1, _office.Calendar.Day);
            Assert.AreEqual(Economy.StartingCash, _office.Wallet.Cash);
            StringAssert.Contains("Week", _office.DateText());
            StringAssert.Contains("Month", _office.DateText());
            Assert.IsTrue(_office.HasTool("hand_tools"));
            Assert.IsFalse(_office.HasTool("impact"));
            Assert.AreEqual("diag", _office.Tools.CategoryOf("code_reader"));
        }

        [Test]
        public void RivalScorePrefersTheCheaperShopAndTheCleanerCallback()
        {
            double cheap = Rivals.Score(70, 60, 0.10, 0);
            double pricey = Rivals.Score(140, 160, 0.10, 0);
            Assert.Greater(cheap, pricey);
            double good = Rivals.Score(100, 100, 0.04, 1);
            double sloppy = Rivals.Score(100, 100, 0.20, 1);
            Assert.Greater(good, sloppy);
            Assert.AreEqual("Lantern Lift", Rivals.Pick(160, 180, 20, Shop("Lantern Lift")));
            Assert.AreEqual("You", Rivals.Pick(85, 75, 20, Shop("Mile Marker Service")));
        }

        [Test]
        public void SleepAndSixPmEndTheDayAtEight()
        {
            int sleptFrom = _office.Calendar.Day;
            _office.Clock.Minutes = 10.0 * 60.0;
            _office.Sleep();
            Assert.AreEqual(sleptFrom + 1, _office.Calendar.Day);
            Assert.AreEqual(Economy.DayStartMinutes, _office.Clock.Minutes, 0.0001);
            Assert.AreEqual("You sleep at the storage unit. Tue  Week 1  Month 1  Year 1", _office.Wallet.StatusText);

            _office.Clock.Minutes = Economy.DayEndMinutes;
            int autoDay = _office.Calendar.Day;
            Assert.IsTrue(_office.CatchDayEnd(false));
            Assert.AreEqual(autoDay + 1, _office.Calendar.Day);
            Assert.AreEqual(Economy.DayStartMinutes, _office.Clock.Minutes, 0.0001);
            Assert.IsFalse(_office.CatchDayEnd(true));
        }

        [Test]
        public void FuelSettlesAtTheEndOfTheDay()
        {
            _office.Wallet.Cash = 6000;
            _office.Ledger.AddTravel(false, 10.0 * Economy.PickupMpg * Economy.MetersPerMile);
            _office.EndDay();
            Assert.AreEqual(6000 - 32, _office.Wallet.Cash);
            Assert.AreEqual(38, Economy.FuelCost(0.0, 10.0));
            Assert.AreEqual(0.0, _office.Ledger.Fuel.GasGallons, 0.0000001);
        }

        [Test]
        public void MonthEndChargesRentAndInsuranceOnlyWithTheWorkTruck()
        {
            _office.Wallet.Cash = 6000;
            _office.Ledger.CardPending = 0;
            int month = _office.Calendar.MonthNumber;
            while (_office.Calendar.MonthNumber == month)
                _office.EndDay();
            Assert.AreEqual(5800, _office.Wallet.Cash);
            Assert.IsFalse(_office.OwnsWorkTruck);

            _office.Ledger.CardPending = 0;
            int cashBeforeFee = _office.Wallet.Cash;
            _office.OnInvoice(new Invoice { Total = 1000, PartsCost = 0 }, new JobOffer { Customer = "Hale Cold Storage", Part = "" });
            Assert.AreEqual(10, _office.Ledger.CardPending);
            Assert.AreEqual(cashBeforeFee, _office.Wallet.Cash);

            _office.OwnsWorkTruck = true;
            _office.Wallet.Cash = 20000;
            month = _office.Calendar.MonthNumber;
            while (_office.Calendar.MonthNumber == month)
                _office.EndDay();
            int truckBill = Economy.StorageRentMonth + Economy.StartupInsuranceMonth + Economy.StartupPhoneMonth + 10;
            Assert.AreEqual(20000 - truckBill, _office.Wallet.Cash);
        }

        [Test]
        public void ImpactGunBuysAndAShortWalletIsRefused()
        {
            int gun = _office.ToolPrice("impact");
            int reader = _office.ToolPrice("code_reader");
            Assert.Greater(gun, 0);
            Assert.Greater(reader, gun);
            int expensesBefore = _office.Ledger.Expenses;
            _office.Wallet.Cash = gun;
            Assert.IsTrue(_office.BuyTool("impact"));
            Assert.AreEqual(0, _office.Wallet.Cash);
            Assert.IsTrue(_office.HasTool("impact"));
            Assert.IsTrue(_office.Tools.Inventory.HasTool("impact"));
            Assert.AreEqual(expensesBefore + gun, _office.Ledger.Expenses);
            _office.Wallet.Cash = reader - 1;
            Assert.IsFalse(_office.BuyTool("code_reader"));
            Assert.IsFalse(_office.HasTool("code_reader"));
            Assert.AreEqual(reader - 1, _office.Wallet.Cash);
        }

        [Test]
        public void ABigRateJumpDrawsComplaintsAndLosesRequests()
        {
            Invoice low = Economy.Quote(20.0, 25.0, 30.0, 0.0, Economy.PartHoseCost, 85, 75, 50);
            _office.Notices.Clear();
            _office.SetRates(90, 75, 50);
            Assert.AreEqual(0, _office.Notices.Count);
            _office.SetRates(160, 180, 120);
            Assert.AreEqual(160, _office.Wallet.LaborRate);
            Assert.AreEqual(180, _office.Wallet.ServiceCallFee);
            Assert.AreEqual(120, _office.Wallet.TravelRate);
            Invoice high = Economy.Quote(
                20.0, 25.0, 30.0, 0.0, Economy.PartHoseCost,
                _office.Wallet.LaborRate, _office.Wallet.ServiceCallFee, _office.Wallet.TravelRate);
            Assert.Greater(high.Total, low.Total);
            Assert.Greater(high.Labor, low.Labor);
            Assert.Greater(high.ServiceCall, low.ServiceCall);
            Assert.Greater(high.Travel, low.Travel);
            bool complained = false;
            int left = 0;
            for (int i = 0; i < _office.Notices.Count; i++)
            {
                if (_office.Notices[i].Contains("complained"))
                    complained = true;
            }
            for (int i = 0; i < _office.Customers.Rows.Count; i++)
            {
                if (_office.Customers.Rows[i].Left)
                    left += 1;
            }
            Assert.IsTrue(complained);
            Assert.GreaterOrEqual(left, 1);
            Office.Roll rolled = _office.RollRequests(4);
            Assert.GreaterOrEqual(rolled.Lost.Count, 1);
            StringAssert.StartsWith("Lost to ", rolled.Lost[0]);
        }

        [Test]
        public void AThreeMonthPmComesDueAndIsOffered()
        {
            Customers.Row hale = _office.Customers.ById("hale");
            hale.MonthsLeft = 1;
            _office.Customers.OnMonth();
            Assert.IsTrue(hale.PmDue);
            Office.Roll pm = _office.RollRequests(0);
            Assert.GreaterOrEqual(pm.Won.Count, 1);
            Assert.AreEqual("pm", pm.Won[0].Fault);
            Assert.AreEqual("site", pm.Won[0].Site);
        }

        [Test]
        public void ADeliveredBatteryIsAnExpenseAndTheCardFeeWaits()
        {
            Invoice quoted = Economy.Quote(0.0, 60.0, 0.0, 0.0, Economy.PartBatteryCost, 85, 75, 50);
            Assert.AreEqual(5000, quoted.PartsCost);
            Assert.AreEqual(quoted.Total - 5000, quoted.Profit);
            int partsBefore = _office.Ledger.Expenses;
            int sat = _office.Customers.ById("hale").Satisfaction;
            _office.OnInvoice(quoted, new JobOffer { Customer = "Hale Cold Storage", Part = "battery" });
            Assert.AreEqual(partsBefore + 5000, _office.Ledger.Expenses);
            Assert.AreEqual(sat + 4, _office.Customers.ById("hale").Satisfaction);
            Assert.AreEqual(10, Economy.CardFee(1000));
        }

        [Test]
        public void ThirtyDaysInTheRedIsGameOver()
        {
            _office.GameOver = false;
            _office.ChapterComplete = false;
            _office.DaysInRed = 0;
            _office.Wallet.Cash = -50;
            for (int i = 0; i < 29; i++)
                _office.EndDay();
            Assert.AreEqual(29, _office.DaysInRed);
            Assert.IsFalse(_office.GameOver);
            Assert.IsTrue(_office.IsWarning());
            _office.EndDay();
            Assert.IsTrue(_office.GameOver);
            StringAssert.Contains("30", _office.ScreenText());
        }

        [Test]
        public void BuyingTheOpenLotEndsChapterOne()
        {
            _office.GameOver = false;
            _office.Wallet.Cash = Economy.OpenLotPrice;
            Assert.IsTrue(_office.CanBuyLot());
            StringAssert.Contains("Buy the open lot", _office.BannerText());
            Assert.IsTrue(_office.BuyLot());
            Assert.AreEqual(0, _office.Wallet.Cash);
            Assert.IsTrue(_office.ChapterComplete);
            StringAssert.Contains("Chapter 1", _office.ScreenText());
        }

        [Test]
        public void SaveAndLoadRoundTripTheChapterSlot()
        {
            _office.SetRates(99, 88, 77);
            _office.Wallet.Cash = 4321;
            _office.Jobs.Reputation = 55;
            _office.Clock.Minutes = 540.0;
            _office.Jobs.Stock["hose"] = 4;
            _office.Jobs.Stock["starter"] = 2;
            _office.OwnsPickup = true;
            _office.OwnsWorkTruck = false;
            _office.Calendar.Day = 19;
            _office.Customers.Rows[0].Satisfaction = 11;
            _office.Customers.Rows[0].Left = true;
            _office.Wallet.Cash = _office.ToolPrice("impact");
            Assert.IsTrue(_office.BuyTool("impact"));
            _office.Wallet.Cash = 4321;
            Assert.IsTrue(_office.HasTool("impact"));

            string json = _office.ToJson();
            JObject parsed = JObject.Parse(json);
            string[] keys =
            {
                "cash", "day", "minutes", "labor_rate", "service_call", "travel_rate", "reputation",
                "pickup", "service_truck", "stock", "purchased", "stock_is_real", "customers",
                "tools", "tool_items", "days_in_red", "lot_bought", "chapter_complete",
                "card_pending", "income", "expenses",
            };
            for (int i = 0; i < keys.Length; i++)
                Assert.IsTrue(parsed.ContainsKey(keys[i]), keys[i]);

            _office.Wallet.Cash = 1;
            _office.Jobs.Reputation = 1;
            _office.Jobs.Stock["hose"] = 0;
            _office.Jobs.Stock["starter"] = 0;
            _office.OwnsPickup = false;
            _office.Calendar.Day = 1;
            _office.Wallet.LaborRate = 1;
            _office.Wallet.ServiceCallFee = 1;
            _office.Wallet.TravelRate = 1;
            _office.Customers.Rows[0].Satisfaction = 70;
            _office.Customers.Rows[0].Left = false;
            _office.Tools.RestoreOwned(new[] { "hand_tools" });
            Assert.IsFalse(_office.HasTool("impact"));
            Assert.IsTrue(_office.TryApplyJson(json));
            Assert.AreEqual(4321, _office.Wallet.Cash);
            Assert.AreEqual(19, _office.Calendar.Day);
            Assert.IsTrue(_office.OwnsPickup);
            Assert.IsFalse(_office.OwnsWorkTruck);
            Assert.AreEqual(4, _office.Jobs.Stock["hose"]);
            Assert.AreEqual(2, _office.Jobs.Stock["starter"]);
            Assert.AreEqual(99, _office.Wallet.LaborRate);
            Assert.AreEqual(88, _office.Wallet.ServiceCallFee);
            Assert.AreEqual(77, _office.Wallet.TravelRate);
            Assert.AreEqual(11, _office.Customers.Rows[0].Satisfaction);
            Assert.IsTrue(_office.Customers.Rows[0].Left);
            Assert.AreEqual(55, _office.Jobs.Reputation);
            Assert.IsTrue(_office.HasTool("impact"));
            Assert.IsTrue(_office.HasTool("hand_tools"));
            Assert.AreEqual(540.0, _office.Clock.Minutes, 0.0001);
        }

        [Test]
        public void PartsCounterStocksTheTruckAndAPrepaidPartIsNotBilledTwice()
        {
            _office.Jobs.Phase = "repair";
            _office.Jobs.DebugSeed(new[] { "hose" });
            Assert.IsTrue(_office.Jobs.Accept(0));
            _office.Jobs.Phase = "repair";
            _office.Jobs.Removed = true;
            _office.Jobs.Stock["hose"] = 0;
            int before = _office.Wallet.Cash;
            Assert.IsTrue(_office.Jobs.TakeFromBin(true, true));
            Assert.AreEqual("waiting_parts", _office.Jobs.Phase);
            Assert.AreEqual(1, _office.Jobs.Active.ReturnVisits);
            StringAssert.Contains("Waiting on Parts", _office.Wallet.StatusText);
            Assert.IsTrue(_office.BuyPart("hose"));
            Assert.AreEqual(before - Economy.PartHoseCost, _office.Wallet.Cash);
            Assert.AreEqual(1, _office.Jobs.Stock["hose"]);
            Assert.IsTrue(_office.StockIsReal);
            Assert.IsTrue(_office.Jobs.TakeFromBin(true, true));
            Assert.AreEqual("hose", _office.Jobs.Carrying);
            Assert.AreEqual("repair", _office.Jobs.Phase);

            _office.Jobs.Installed = true;
            int beforePay = _office.Wallet.Cash;
            Assert.IsTrue(_office.Jobs.Finish());
            int rep = _office.Jobs.Reputation;
            _office.Jobs.Reputation = rep - 3;
            _office.OnInvoice(_office.Jobs.LastInvoice, _office.Jobs.Active);
            Assert.AreEqual(Economy.StartingServiceCall * 2, _office.Jobs.LastInvoice.ServiceCall);
            int profit = _office.Jobs.LastInvoice.Profit;
            int cost = _office.Jobs.LastInvoice.PartsCost;
            Assert.AreEqual(beforePay + profit + cost, _office.Wallet.Cash);
        }

        [Test]
        public void BuyingThePartARepairIsWaitingOnFillsTheSession()
        {
            RepairSession session = RepairFiles.Session(new ToolInventory(), "electric");
            session.Stock["oring"] = 0;
            session.Waiting.Add("oring");
            _office.OnWaitingParts(new List<string> { "oring" }, session);
            Assert.IsTrue(_office.WaitingPartIds.Contains("oring"));
            int before = _office.Wallet.Cash;
            Assert.IsTrue(_office.BuyPart("oring"));
            Assert.AreEqual(before - Economy.PartOringCost, _office.Wallet.Cash);
            Assert.AreEqual(1, session.Stock["oring"]);
            Assert.IsFalse(session.Waiting.Contains("oring"));
        }

        static Office NewOffice(int cash)
        {
            var wallet = new Wallet(cash, Economy.StartingLaborRate, Economy.StartingServiceCall, Economy.StartingTravelRate);
            var clock = new GameClock();
            var calendar = new GameCalendar();
            var fuel = new FuelMeter();
            JobCatalog catalog = CatalogFiles.Load();
            var rng = new ScriptedRandom();
            var flow = new JobFlow(wallet, clock, catalog, rng);
            var store = new ToolStore(new ToolInventory(), RepairFiles.Catalog, RepairFiles.Registry);
            return new Office(wallet, calendar, clock, fuel, store, flow, catalog, rng);
        }

        static Rivals.Shop Shop(string name)
        {
            for (int i = 0; i < Rivals.Shops.Length; i++)
            {
                if (Rivals.Shops[i].Name == name)
                    return Rivals.Shops[i];
            }
            Assert.Fail("missing shop " + name);
            return null;
        }
    }
}
