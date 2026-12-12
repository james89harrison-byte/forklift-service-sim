using System.Collections.Generic;
using System.IO;
using Forklift.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class Chapter0Tests
    {
        [Test]
        public void OpeningTableMatchesTheChapterZeroFile()
        {
            OpeningTable table = OpeningTable.CreateDefault();
            string path = Path.Combine(RepairFiles.UnityDataDir(), "employer", "opening.json");
            OpeningTable file = OpeningTable.Parse(File.ReadAllText(path));
            Assert.AreEqual("Pellam Lift", file.DealerName);
            Assert.AreEqual(0, file.PocketCash);
            Assert.AreEqual(0, table.PocketCash);
            Assert.AreEqual(30, file.WagePerHour);
            Assert.AreEqual(22, file.WithholdingPercent);
            Assert.AreEqual(370, file.LivingTotal);
            Assert.AreEqual(240, file.Living.Rent);
            Assert.AreEqual(110, file.Living.Food);
            Assert.AreEqual(20, file.Living.Phone);
            Assert.AreEqual(150, file.PartsSupplies);
            Assert.AreEqual(4, file.StartingParts["hose"]);
            Assert.AreEqual(1, file.StartingParts["starter"]);
            Assert.AreEqual(2, file.StartingParts["seal_kit"]);
            Assert.AreEqual(100, file.Startup.GlDownPayment);
            Assert.AreEqual(file.Startup.GlDownPayment, file.GeneralLiabilityMonth);
            Assert.AreEqual(file.Startup.TruckInsuranceDownPayment, file.TruckInsuranceMonth);
            Assert.AreEqual(file.Startup.PhoneLine, file.BusinessPhoneMonth);
            Assert.AreEqual(Economy.StartupInsuranceMonth, file.TruckInsuranceMonth);
            Assert.AreEqual(Economy.StartupPhoneMonth, file.BusinessPhoneMonth);
            CollectionAssert.AreEqual(table.BenchTools, file.BenchTools);
            CollectionAssert.AreEqual(table.MinimumTools, file.MinimumTools);
            CollectionAssert.AreEqual(table.SpecialtyTools, file.SpecialtyTools);
            Assert.IsTrue(file.BenchTools.Contains("ratchet"));
            Assert.IsFalse(file.BenchTools.Contains("torque_wrench"));
            for (int i = 0; i < file.SpecialtyTools.Count; i++)
                Assert.IsFalse(file.BenchTools.Contains(file.SpecialtyTools[i]));
        }

        [Test]
        public void PaycheckFollowsTheHoursAndCapsWithholding()
        {
            OpeningTable table = OpeningTable.CreateDefault();
            PaycheckStub week = Paycheck.Build(40 * 60, table.WagePerHour, table.WithholdingPercent);
            Assert.AreEqual(1200, week.Gross);
            Assert.AreEqual(264, week.Withholding);
            Assert.AreEqual(936, week.Net);
            Assert.AreEqual(40.0, week.Hours, 0.0001);

            PaycheckStub hourAndHalf = Paycheck.Build(90, table.WagePerHour, table.WithholdingPercent);
            Assert.AreEqual(45, hourAndHalf.Gross);
            Assert.AreEqual(10, hourAndHalf.Withholding);
            Assert.AreEqual(35, hourAndHalf.Net);
            Assert.AreNotEqual(week.Gross, hourAndHalf.Gross);

            PaycheckStub none = Paycheck.Build(0, table.WagePerHour, table.WithholdingPercent);
            Assert.AreEqual(0, none.Net);
            PaycheckStub negative = Paycheck.Build(-30, table.WagePerHour, table.WithholdingPercent);
            Assert.AreEqual(0, negative.Gross);

            PaycheckStub capped = Paycheck.Build(60, 100, 250);
            Assert.AreEqual(100, capped.Gross);
            Assert.AreEqual(100, capped.Withholding);
            Assert.AreEqual(0, capped.Net);

            week.Rent = 240;
            week.Food = 110;
            week.Phone = 20;
            week.Living = 370;
            week.CashChange = week.Net - week.Living;
            string text = Paycheck.FormatText(week, table.DealerName);
            StringAssert.Contains("Pellam Lift", text);
            StringAssert.Contains("$1,200", text);
            StringAssert.Contains("$936", text);
            StringAssert.Contains("-$370", text);
        }

        [Test]
        public void ClockLoansTheBenchAndPayWeekKeepsTheNetAfterLiving()
        {
            Office office = NewOffice();
            office.StartChapter0(OpeningTable.CreateDefault(), office.Wallet);
            Assert.AreEqual(0, office.Chapter);
            Assert.IsTrue(office.Employed);
            Assert.AreEqual(0, office.Wallet.Cash);
            Assert.IsTrue(office.HasTool("hand_tools"));
            Assert.IsFalse(office.HasTool("ratchet"));

            office.Clock.Minutes = 8.0 * 60.0;
            Assert.IsTrue(office.ClockIn());
            Assert.IsFalse(office.ClockIn());
            Assert.IsTrue(office.HasTool("ratchet"));
            Assert.IsTrue(office.HasTool("grease_gun"));
            Assert.IsTrue(office.HasTool("multimeter"));
            Assert.IsTrue(office.HasTool("drain_pan"));
            Assert.IsFalse(office.Employer.Owns("ratchet"));
            Assert.IsTrue(office.Employer.Owns("hand_tools"));
            Assert.IsFalse(office.HasTool("torque_wrench"));
            Assert.IsFalse(office.HasTool("impact"));

            office.Clock.Minutes = 8.0 * 60.0 + 90.0;
            office.ClockOut();
            Assert.AreEqual(90, office.Employer.WeekMinutes);
            Assert.IsFalse(office.HasTool("ratchet"));
            Assert.IsFalse(office.HasTool("grease_gun"));
            Assert.IsTrue(office.HasTool("hand_tools"));

            office.Employer.WeekMinutes = 40 * 60;
            int start = office.Calendar.Day;
            for (int i = 0; i < 7; i++)
                office.EndDay();
            Assert.AreEqual(start + 7, office.Calendar.Day);
            Assert.AreEqual(1, office.Calendar.WeekIndex);
            Assert.AreEqual(936 - 370, office.Wallet.Cash);
            Assert.AreEqual(1200, office.Employer.LastStub.Gross);
            Assert.AreEqual(0, office.Employer.WeekMinutes);
            Assert.AreEqual(0, office.Jobs.Offers.Count);
            Assert.AreEqual("stub", office.PendingPaper);
        }

        [Test]
        public void StartupGateNeedsTheLightbodyToolsCashAndAClearBay()
        {
            OpeningTable table = OpeningTable.CreateDefault();
            Assert.AreEqual(800, StartupCosts.PartsCharge(table));
            Assert.AreEqual(1730, StartupCosts.ChargeTotal(table));
            Assert.AreEqual(2000, StartupCosts.Cushion(table));
            Assert.AreEqual(3730, StartupCosts.CashRequired(table));

            StartupCosts.StartupReport blocked = StartupCosts.Evaluate(table, false, new string[0], 0, false);
            Assert.IsFalse(blocked.Ready);
            CollectionAssert.AreEqual(new[] { "service truck", "tools", "cash" }, blocked.Reasons);

            StartupCosts.StartupReport busy = StartupCosts.Evaluate(table, true, table.MinimumTools, 3730, true);
            Assert.IsFalse(busy.Ready);
            CollectionAssert.Contains(busy.Reasons, "open bay ticket");

            StartupCosts.StartupReport shortCash = StartupCosts.Evaluate(table, true, table.MinimumTools, 3729, false);
            Assert.IsFalse(shortCash.Ready);
            CollectionAssert.Contains(shortCash.Reasons, "cash");

            StartupCosts.StartupReport ready = StartupCosts.Evaluate(table, true, table.MinimumTools, 3730, false);
            Assert.IsTrue(ready.Ready);
            Assert.AreEqual(0, ready.Reasons.Count);
            string screen = StartupCosts.FormatScreenText(table, ready);
            StringAssert.Contains("Business filing and license", screen);
            StringAssert.Contains("General liability insurance down payment", screen);
            StringAssert.Contains("Commercial truck insurance down payment", screen);
            StringAssert.Contains("Business phone line", screen);
            StringAssert.Contains("Starting parts stock", screen);
            StringAssert.Contains("Recommended cash cushion", screen);
            StringAssert.Contains("$1,730", screen);
            StringAssert.Contains("$3,730", screen);
            StringAssert.Contains("Service truck: owned", screen);
        }

        [Test]
        public void ShopTicketPaysNothingAndBaysAlternate()
        {
            Office office = NewOffice();
            office.StartChapter0(OpeningTable.CreateDefault(), office.Wallet);
            Assert.IsFalse(office.GiveShopTicket("hose"));
            Assert.IsTrue(office.ClockIn());
            int cash = office.Wallet.Cash;
            Assert.IsTrue(office.GiveShopTicket("hose"));
            Assert.AreEqual("Bay1", office.ActiveBay);
            Assert.IsTrue(office.Jobs.Active.ShopTicket);
            Assert.AreEqual("travel", office.Jobs.Phase);
            office.Jobs.Phase = "diagnose";
            Assert.IsTrue(office.Jobs.GuessFault("hose"));
            Assert.IsTrue(office.Jobs.RemoveOld(true));
            Assert.IsTrue(office.Jobs.TakeFromBin(true, false));
            Assert.AreEqual("hose", office.Jobs.Carrying);
            Assert.IsTrue(office.Jobs.InstallPart(true));
            Assert.IsTrue(office.Jobs.Finish());
            Assert.AreEqual(cash, office.Wallet.Cash);
            Assert.IsNull(office.Jobs.LastInvoice);
            StringAssert.Contains("Ticket closed. Your wage is the hours on the time clock.", office.Wallet.StatusText);
            office.Jobs.CloseInvoice();
            Assert.AreEqual(0, office.Jobs.Offers.Count);
            Assert.IsTrue(office.GiveShopTicket("starter"));
            Assert.AreEqual("Bay2", office.ActiveBay);
            Assert.AreEqual("starter", office.Jobs.Active.Fault);
        }

        [Test]
        public void GoingIndependentBillsStorageFirstThenTheFullCompanyMonth()
        {
            Office office = NewOffice();
            OpeningTable table = OpeningTable.CreateDefault();
            office.StartChapter0(table, office.Wallet);
            Assert.IsTrue(office.ClockIn());
            office.Wallet.Cash = 20000;
            string[] tools = { "socket_38_lot", "multimeter_lot", "torque_lot", "pressure_gauges", "drain_pan" };
            for (int i = 0; i < tools.Length; i++)
                Assert.IsTrue(office.BuyTool(tools[i]), tools[i]);
            office.ClockOut();
            Assert.IsTrue(office.Employer.Owns("ratchet"));
            Assert.IsTrue(office.Employer.Owns("torque_wrench"));
            Assert.IsTrue(office.Employer.Owns("hyd_gauge"));
            Assert.IsTrue(office.Employer.Owns("multimeter"));
            Assert.IsTrue(office.Employer.Owns("drain_pan"));
            Assert.IsTrue(office.HasTool("ratchet"));

            office.OwnsPickup = true;
            Assert.IsFalse(office.StartupReport().Ready);
            office.OwnsWorkTruck = true;
            office.Wallet.Cash = StartupCosts.CashRequired(table) - 1;
            Assert.IsFalse(office.GoIndependent());
            office.Wallet.Cash = StartupCosts.CashRequired(table);
            Assert.IsTrue(office.StartupReport().Ready);
            Assert.IsTrue(office.GoIndependent());
            Assert.IsFalse(office.GoIndependent());
            Assert.IsFalse(office.Employed);
            Assert.AreEqual(1, office.Chapter);
            Assert.AreEqual(StartupCosts.Cushion(table), office.Wallet.Cash);
            Assert.AreEqual(4, office.Jobs.Stock["hose"]);
            Assert.AreEqual(1, office.Jobs.Stock["starter"]);
            Assert.AreEqual(2, office.Purchased["seal_kit"]);
            Assert.AreEqual(1, office.Employer.PrepaidGl);
            Assert.AreEqual(1, office.Employer.PrepaidTruck);
            Assert.AreEqual(1, office.Employer.PrepaidPhone);
            Assert.Greater(office.Jobs.Offers.Count, 0);
            Assert.IsTrue(office.LiabilityBooks);

            int monthCash = office.Wallet.Cash;
            int month = office.Calendar.MonthNumber;
            while (office.Calendar.MonthNumber == month)
                office.EndDay();
            Assert.AreEqual(monthCash - Economy.StorageRentMonth, office.Wallet.Cash);
            Assert.AreEqual(0, office.Employer.PrepaidGl);

            monthCash = office.Wallet.Cash;
            month = office.Calendar.MonthNumber;
            while (office.Calendar.MonthNumber == month)
                office.EndDay();
            int full = Economy.StorageRentMonth + Economy.StartupInsuranceMonth + Economy.StartupPhoneMonth + table.GeneralLiabilityMonth;
            Assert.AreEqual(monthCash - full, office.Wallet.Cash);
        }

        [Test]
        public void SaveRoundTripsChapterZeroAndLegacySavesStayInChapterOne()
        {
            Office office = NewOffice();
            office.StartChapter0(OpeningTable.CreateDefault(), office.Wallet);
            office.Calendar.Day = 11;
            office.Clock.Minutes = 600.0;
            office.Employer.WeekMinutes = 125;
            office.Employer.PrepaidGl = 2;
            office.Employer.PrepaidTruck = 1;
            office.Employer.PrepaidPhone = 0;
            office.Wallet.Cash = 5000;
            Assert.IsTrue(office.BuyTool("socket_38_lot"));
            office.Wallet.Cash = 4242;
            Assert.IsTrue(office.ClockIn());
            Assert.IsTrue(office.HasTool("grease_gun"));
            Assert.IsFalse(office.Employer.Owns("grease_gun"));

            string json = office.ToJson();
            JObject parsed = JObject.Parse(json);
            string[] keys =
            {
                "chapter", "employed", "personal_tools", "week_minutes", "clocked_in", "clock_in_at",
                "prepaid_gl", "prepaid_truck", "prepaid_phone", "last_stub",
            };
            for (int i = 0; i < keys.Length; i++)
                Assert.IsTrue(parsed.ContainsKey(keys[i]), keys[i]);

            office.Chapter = 1;
            office.Employed = false;
            office.Employer.WeekMinutes = 0;
            office.Employer.ClockedIn = false;
            office.Employer.DropBench();
            office.Employer.PrepaidGl = 0;
            office.Wallet.Cash = 1;
            office.Calendar.Day = 1;
            office.Clock.Minutes = 1.0;
            office.Tools.RestoreOwned(new[] { "hand_tools" });
            Assert.IsFalse(office.HasTool("grease_gun"));
            Assert.IsFalse(office.HasTool("ratchet"));

            Assert.IsTrue(office.TryApplyJson(json));
            Assert.AreEqual(0, office.Chapter);
            Assert.IsTrue(office.Employed);
            Assert.AreEqual(125, office.Employer.WeekMinutes);
            Assert.IsTrue(office.Employer.ClockedIn);
            Assert.IsTrue(office.Employer.Owns("ratchet"));
            Assert.IsFalse(office.Employer.Owns("grease_gun"));
            Assert.IsTrue(office.HasTool("grease_gun"));
            Assert.IsTrue(office.HasTool("ratchet"));
            Assert.IsTrue(office.HasTool("hand_tools"));
            Assert.AreEqual(4242, office.Wallet.Cash);
            Assert.AreEqual(11, office.Calendar.Day);
            Assert.AreEqual(600.0, office.Clock.Minutes, 0.0001);
            Assert.AreEqual(2, office.Employer.PrepaidGl);
            Assert.AreEqual(1, office.Employer.PrepaidTruck);

            var legacy = new JObject();
            legacy["cash"] = 900;
            legacy["day"] = 4;
            legacy["labor_rate"] = 85;
            legacy["service_call"] = 75;
            legacy["travel_rate"] = 50;
            legacy["reputation"] = 20;
            Assert.IsTrue(office.TryApplyJson(legacy.ToString()));
            Assert.AreEqual(1, office.Chapter);
            Assert.IsFalse(office.Employed);
            Assert.AreEqual(900, office.Wallet.Cash);
            Assert.AreEqual(4, office.Calendar.Day);
            Assert.IsTrue(office.HasTool("hand_tools"));
        }

        [Test]
        public void OpenFieldBooksRestoresTheChapterOneWallet()
        {
            Office office = NewOffice();
            office.StartChapter0(OpeningTable.CreateDefault(), office.Wallet);
            Assert.IsTrue(office.ClockIn());
            office.OpenFieldBooks(office.Wallet);
            Assert.AreEqual(1, office.Chapter);
            Assert.IsFalse(office.Employed);
            Assert.AreEqual(Economy.StartingCash, office.Wallet.Cash);
            Assert.IsFalse(office.Employer.ClockedIn);
            Assert.Greater(office.Jobs.Offers.Count, 0);
            Assert.AreEqual(6000, Economy.StartingCash);
            Assert.AreEqual(6000, new Wallet().Cash);
        }

        static Office NewOffice()
        {
            RepairFiles.Ensure();
            var wallet = new Wallet(Economy.StartingCash, Economy.StartingLaborRate, Economy.StartingServiceCall, Economy.StartingTravelRate);
            var clock = new GameClock();
            var calendar = new GameCalendar();
            var fuel = new FuelMeter();
            JobCatalog catalog = CatalogFiles.Load();
            var rng = new ScriptedRandom();
            var flow = new JobFlow(wallet, clock, catalog, rng);
            var store = new ToolStore(new ToolInventory(), RepairFiles.Catalog, RepairFiles.Registry);
            return new Office(wallet, calendar, clock, fuel, store, flow, catalog, rng);
        }
    }
}
