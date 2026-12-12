using System;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class EconomyTests
    {
        [Test]
        public void StartingCashAndTruckPrices()
        {
            Assert.AreEqual(6000, Economy.StartingCash);
            Assert.AreEqual(4500, Economy.PickupPrice);
            Assert.AreEqual(75000, Economy.UsedServiceTruckPrice);
            Assert.AreEqual(250000, Economy.NewServiceTruckPrice);
        }

        [Test]
        public void StartingRatesAreTheCheapCompany()
        {
            Assert.AreEqual(85, Economy.StartingLaborRate);
            Assert.AreEqual(75, Economy.StartingServiceCall);
            Assert.AreEqual(50, Economy.StartingTravelRate);
        }

        [Test]
        public void EstablishedRatesAreTheMatureShop()
        {
            Assert.AreEqual(160, Economy.EstablishedLaborRate);
            Assert.AreEqual(180, Economy.EstablishedServiceCall);
            Assert.AreEqual(120, Economy.EstablishedTravelRate);
        }

        [Test]
        public void SuppliesAndCraneFees()
        {
            Assert.AreEqual(20, Economy.FieldSuppliesFee);
            Assert.AreEqual(40, Economy.CraneHourlyFee);
        }

        [Test]
        public void PlaceholderHoursForBrakesAndCylinder()
        {
            Assert.AreEqual(3.5, Economy.JobHours["brakes"], 0.0001);
            Assert.AreEqual(4.0, Economy.JobHours["cylinder_reseal"], 0.0001);
            Assert.AreEqual(12, Economy.JobHours.Count);
        }

        [Test]
        public void PartsMultiplierTiersAndMajorOverride()
        {
            Assert.AreEqual(1.9, Economy.PartsMultiplier(20, false), 0.0001);
            Assert.AreEqual(1.45, Economy.PartsMultiplier(370, false), 0.0001);
            Assert.AreEqual(1.3, Economy.PartsMultiplier(5000, false), 0.0001);
            Assert.AreEqual(1.25, Economy.PartsMultiplier(400, true), 0.0001);
        }

        [Test]
        public void PartsMultiplierBoundaries()
        {
            Assert.AreEqual(1.9, Economy.PartsMultiplier(24.99, false), 0.0001);
            Assert.AreEqual(1.6, Economy.PartsMultiplier(25, false), 0.0001);
            Assert.AreEqual(1.6, Economy.PartsMultiplier(250, false), 0.0001);
            Assert.AreEqual(1.45, Economy.PartsMultiplier(250.01, false), 0.0001);
            Assert.AreEqual(1.45, Economy.PartsMultiplier(1000, false), 0.0001);
            Assert.AreEqual(1.3, Economy.PartsMultiplier(1000.01, false), 0.0001);
        }

        [Test]
        public void SellPriceRoundsHalvesAwayFromZero()
        {
            Assert.AreEqual(1407, Economy.SellPrice(970));
            Assert.AreEqual(537, Economy.SellPrice(370));
            Assert.AreEqual(96, Economy.SellPrice(60));
        }

        [Test]
        public void TwoAndAHalfHoursAtEightyFiveRoundsTo213()
        {
            Invoice row = Economy.Quote(0, 150, 0, 0, 0, 85, 75, 50);
            Assert.AreEqual(213, row.Labor);
        }

        [TestCase(6000, "$6,000")]
        [TestCase(4500, "$4,500")]
        [TestCase(150000, "$150,000")]
        [TestCase(0, "$0")]
        [TestCase(-1234, "-$1,234")]
        [TestCase(999, "$999")]
        [TestCase(1000000, "$1,000,000")]
        public void MoneyGroupsThousands(int amount, string text)
        {
            Assert.AreEqual(text, Economy.Money(amount));
        }

        [Test]
        public void BilledLaborHoursRoundsUpToTheQuarterHour()
        {
            Assert.AreEqual(0, Economy.BilledLaborHours(0, 0), 0.0001);
            Assert.AreEqual(0.25, Economy.BilledLaborHours(1, 0), 0.0001);
            Assert.AreEqual(0.25, Economy.BilledLaborHours(15, 0), 0.0001);
            Assert.AreEqual(0.5, Economy.BilledLaborHours(16, 0), 0.0001);
            Assert.AreEqual(0.75, Economy.BilledLaborHours(20, 25), 0.0001);
            Assert.AreEqual(0, Economy.BilledLaborHours(-10, -4), 0.0001);
        }

        [Test]
        public void HoseQuoteAtStartingRates()
        {
            Invoice row = Economy.Quote(20, 25, 30, 0, 60, 85, 75, 50);
            Assert.AreEqual(0.75, row.LaborHours, 0.0001);
            Assert.AreEqual(64, row.Labor);
            Assert.AreEqual(25, row.Travel);
            Assert.AreEqual(96, row.Parts);
            Assert.AreEqual(280, row.Total);
            Assert.AreEqual(220, row.Profit);
        }

        [Test]
        public void StarterQuoteAtStartingRates()
        {
            Invoice row = Economy.Quote(20, 25, 30, 0, 250, 85, 75, 50);
            Assert.AreEqual(400, row.Parts);
            Assert.AreEqual(584, row.Total);
            Assert.AreEqual(334, row.Profit);
        }

        [Test]
        public void BatteryQuoteIncludesCraneMinutes()
        {
            Invoice row = Economy.Quote(20, 25, 30, 45, 5000, 85, 75, 50);
            Assert.AreEqual(6500, row.Parts);
            Assert.AreEqual(30, row.Crane);
            Assert.AreEqual(6714, row.Total);
            Assert.AreEqual(1714, row.Profit);
        }

        [Test]
        public void ReturnVisitDoublesTheServiceCall()
        {
            Invoice row = Economy.Quote(20, 25, 30, 0, 60, 85, 75, 50, false, 1);
            Assert.AreEqual(150, row.ServiceCall);
            Assert.AreEqual(280 - 75 + 150, row.Total);
        }

        [Test]
        public void QuoteMatchesTheIndependentFormula()
        {
            const double diag = 20;
            const double repair = 25;
            const double drive = 30;
            const double craneMin = 0;
            const int partCost = 60;
            Invoice row = Economy.Quote(diag, repair, drive, craneMin, partCost, 85, 75, 50);
            double minutes = Math.Max(diag, 0) + Math.Max(repair, 0);
            double hours = Math.Ceiling(minutes / 15.0) * 0.25;
            int labor = (int)Math.Round(hours * 85, MidpointRounding.AwayFromZero);
            int travel = (int)Math.Round(drive / 60.0 * 50, MidpointRounding.AwayFromZero);
            int crane = (int)Math.Round(craneMin / 60.0 * Economy.CraneHourlyFee, MidpointRounding.AwayFromZero);
            int parts = Economy.SellPrice(partCost);
            int total = Economy.StartingServiceCall + labor + travel + Economy.FieldSuppliesFee + parts + crane;
            int profit = total - partCost;
            Assert.AreEqual(64, labor);
            Assert.AreEqual(64, row.Labor);
            Assert.AreEqual(25, travel);
            Assert.AreEqual(25, row.Travel);
            Assert.AreEqual(96, parts);
            Assert.AreEqual(96, row.Parts);
            Assert.AreEqual(20, row.Supplies);
            Assert.AreEqual(75, row.ServiceCall);
            Assert.AreEqual(280, total);
            Assert.AreEqual(280, row.Total);
            Assert.AreEqual(220, profit);
            Assert.AreEqual(220, row.Profit);
        }

        [Test]
        public void FuelCostAndCardFee()
        {
            Assert.AreEqual(3, Economy.FuelCost(1.0, 0.0));
            Assert.AreEqual(4, Economy.FuelCost(0.0, 1.0));
            Assert.AreEqual(3, Economy.CardFee(280));
        }

        [Test]
        public void PartCostsMatchTheCatalogIds()
        {
            Assert.AreEqual(60, Economy.PartCost("hose"));
            Assert.AreEqual(60, Economy.PartCost("mast_hose"));
            Assert.AreEqual(20, Economy.PartCost("oring"));
            Assert.AreEqual(250, Economy.PartCost("starter"));
            Assert.AreEqual(5000, Economy.PartCost("battery"));
            Assert.AreEqual(970, Economy.PartCost("brake_shoes"));
            Assert.AreEqual(200, Economy.PartCost("steer_hose"));
            Assert.AreEqual(300, Economy.PartCost("drive_tire"));
        }

        [Test]
        public void UnknownPartIdThrows()
        {
            Assert.Throws<ArgumentException>(delegate { Economy.PartCost("flux_capacitor"); });
        }

        [Test]
        public void ToolAndCatalogPricesAreCopied()
        {
            Assert.AreEqual(16, Economy.ToolPrices.Count);
            Assert.AreEqual(31, Economy.CatalogPrices.Count);
            Assert.AreEqual(1500, Economy.ToolPrice("hand_tools"));
            Assert.AreEqual(65, Economy.ToolPrice("ratchet"));
            Assert.AreEqual(0, Economy.ToolPrice("not_a_tool"));
            Assert.AreEqual(100, Economy.CatalogPrice("socket_38_sae"));
            Assert.AreEqual(300, Economy.CatalogPrice("drive_38_kit"));
            Assert.AreEqual(65, Economy.CatalogPrice("ratchet"));
            Assert.AreEqual(10, Economy.RepairTypesByFrequency.Length);
            Assert.AreEqual("hydraulic", Economy.RepairTypesByFrequency[0]);
        }
    }
}
