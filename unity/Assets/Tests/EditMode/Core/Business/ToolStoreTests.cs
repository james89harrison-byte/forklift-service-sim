using System.Collections.Generic;
using System.IO;
using Forklift.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class ToolStoreTests
    {
        [SetUp]
        public void Load()
        {
            RepairFiles.Ensure();
        }

        [Test]
        public void CatalogStaysFictionalAndPricesMatchTheEconomy()
        {
            string raw = File.ReadAllText(Path.Combine(RepairFiles.UnityDataDir(), "tools", "catalog.json"));
            string lower = raw.ToLowerInvariant();
            string[] banned = { "harbor freight", "snap-on", "milwaukee", "dewalt", "craftsman" };
            for (int i = 0; i < banned.Length; i++)
                Assert.IsFalse(lower.Contains(banned[i]), banned[i]);
            ToolCatalog catalog = RepairFiles.Catalog;
            Assert.AreEqual("Dorrin", catalog.Brand);
            Assert.AreEqual("Dorrin Lot", catalog.BudgetName);
            Assert.AreEqual("Dorrin", catalog.TierLabel("pro"));
            Assert.AreEqual("Dorrin Lot", catalog.TierLabel("lot"));

            JObject parsed = JObject.Parse(raw);
            var seen = new HashSet<string>();
            JArray items = (JArray)parsed["items"];
            for (int i = 0; i < items.Count; i++)
            {
                JObject item = (JObject)items[i];
                string id = (string)item["id"];
                Assert.IsFalse(seen.Contains(id), id);
                seen.Add(id);
                Assert.AreEqual(Economy.CatalogPrice(id), (int)item["price"], id);
                Assert.Greater((int)item["price"], 0, id);
                Assert.Greater(((JArray)item["grants"]).Count, 0, id);
            }
            Assert.IsTrue(seen.Contains("socket_38_sae") && seen.Contains("socket_38_metric"));
            Assert.IsTrue(seen.Contains("socket_12_sae") && seen.Contains("socket_12_metric"));
            Assert.IsTrue(seen.Contains("wrench_sae") && seen.Contains("breaker_12") && seen.Contains("ratchet"));
            Assert.IsTrue(seen.Contains("torque_wrench") && seen.Contains("torque_38"));
            Assert.IsTrue(seen.Contains("screwdriver_set") && seen.Contains("pliers_set"));
            Assert.IsTrue(seen.Contains("multimeter") && seen.Contains("clamp_meter") && seen.Contains("battery_load"));
            Assert.IsTrue(seen.Contains("hydrometer") && seen.Contains("lpg_detector") && seen.Contains("pressure_gauges"));
            Assert.IsTrue(seen.Contains("hyd_gauge") && seen.Contains("pry_set") && seen.Contains("seal_picks"));
            Assert.IsTrue(seen.Contains("jack") && seen.Contains("impact") && seen.Contains("battery_beam"));

            var known = new HashSet<string>();
            for (int i = 0; i < RepairFiles.Registry.Ids.Count; i++)
                known.Add(RepairFiles.Registry.Ids[i]);
            for (int i = 0; i < catalog.Items.Count; i++)
            {
                ToolCatalog.Offer item = catalog.Items[i];
                for (int g = 0; g < item.Grants.Count; g++)
                    Assert.IsTrue(known.Contains(item.Grants[g]), item.Id + " grants " + item.Grants[g]);
            }
            string jobs = File.ReadAllText(CatalogFiles.FindCatalog());
            List<string> required = ToolCatalog.RequiredGates(
                RepairFiles.Shared, RepairFiles.Electric, RepairFiles.Lpg, RepairFiles.Diagnosis, jobs);
            List<string> missing = catalog.MissingGrants(required);
            Assert.AreEqual(0, missing.Count, string.Join(", ", missing.ToArray()));

            int pieces = Economy.CatalogPrice("socket_38_sae") + Economy.CatalogPrice("socket_38_metric");
            pieces += Economy.CatalogPrice("ratchet") + Economy.CatalogPrice("torque_38");
            Assert.Less(Economy.CatalogPrice("drive_38_kit"), pieces);
            Assert.Less(Economy.CatalogPrice("brake_day"), Economy.CatalogPrice("jack") + Economy.CatalogPrice("brake_gauge"));
            Assert.AreEqual(Economy.ToolImpactPrice, catalog.Price("impact"));
            Assert.Greater(catalog.Price("code_reader"), catalog.Price("impact"));
        }

        [Test]
        public void StepsNameWhatAnItemUnlocksByItself()
        {
            ToolCatalog catalog = RepairFiles.Catalog;
            string sae = Join(catalog.StepsForItem("socket_38_sae"));
            StringAssert.Contains("SAE cover bolts", sae);
            Assert.IsFalse(sae.Contains("Metric cover bolts"));
            StringAssert.Contains("Drive axle bolts (also needs 1/2 breaker bar)", Join(catalog.StepsForItem("socket_12_sae")));
            Assert.IsTrue(HasPrefix(catalog.StepsForItem("torque_wrench"), "Torque"));
            StringAssert.Contains("Drive axle bolts", Join(catalog.StepsForItem("impact")));
            StringAssert.Contains("Lift the drive wheel", Join(catalog.StepsForItem("jack")));
            StringAssert.Contains("Hydraulic pressure test", Join(catalog.StepsForItem("hyd_gauge")));
            StringAssert.Contains("LPG leak check", Join(catalog.StepsForItem("lpg_detector")));
            StringAssert.Contains("traction battery", Join(catalog.StepsForItem("battery_beam")));
            StringAssert.Contains("Drain the hydraulic oil", Join(catalog.StepsForItem("drain_pan")));
            StringAssert.Contains("Grease the fittings", Join(catalog.StepsForItem("grease_gun")));
            List<string> kitSteps = catalog.StepsForItem("drive_38_kit");
            List<string> loneSteps = catalog.StepsForItem("ratchet");
            string kit = Join(kitSteps);
            StringAssert.Contains("SAE cover bolts", kit);
            StringAssert.Contains("Torque the cover bolts", kit);
            Assert.IsFalse(kit.Contains("also needs"));
            bool loneMisses = false;
            for (int i = 0; i < kitSteps.Count; i++)
            {
                if (!loneSteps.Contains(kitSteps[i]))
                    loneMisses = true;
            }
            Assert.IsTrue(loneMisses);
            StringAssert.Contains("also needs 3/8 SAE sockets", Join(loneSteps));
            Assert.IsFalse(Join(loneSteps).Contains("Torque the cover bolts"));
        }

        [Test]
        public void BuyingNeedsOnlyCashAndRestoreBringsTheCabinetBack()
        {
            var store = new ToolStore(new ToolInventory(), RepairFiles.Catalog, RepairFiles.Registry);
            var purse = new Wallet(5000, 85, 75, 50);
            Assert.IsTrue(store.HasItem("hand_tools"));
            Assert.IsTrue(store.HasTool("hand_tools"));
            int before = purse.Cash;
            Assert.IsFalse(store.Buy("hand_tools", purse, null));
            Assert.AreEqual(before, purse.Cash);

            purse.Cash = 65;
            Assert.IsTrue(store.Buy("ratchet", purse, null));
            Assert.AreEqual(0, purse.Cash);
            Assert.IsTrue(store.HasTool("ratchet"));
            Assert.IsTrue(store.HasItem("ratchet"));
            Assert.IsFalse(store.HasItem("socket_12_metric"));
            purse.Cash = 64;
            Assert.IsFalse(store.Buy("socket_38_sae", purse, null));
            Assert.AreEqual(64, purse.Cash);
            Assert.IsFalse(store.HasItem("socket_38_sae"));

            purse.Cash = 300;
            var ledger = new Ledger();
            Assert.IsTrue(store.Buy("drive_38_kit", purse, ledger));
            Assert.AreEqual(0, purse.Cash);
            Assert.AreEqual(300, ledger.Expenses);
            Assert.IsTrue(store.HasTool("torque_wrench"));
            Assert.IsTrue(store.HasItem("drive_38_kit"));
            Assert.IsFalse(store.Buy("drive_38_kit", purse, ledger));
            Assert.AreEqual(300, ledger.Expenses);

            purse.Cash = 239;
            Assert.IsFalse(store.Buy("impact", purse, null));
            purse.Cash = 240;
            Assert.IsTrue(store.Buy("impact", purse, null));
            Assert.IsTrue(store.HasTool("impact"));
            int again = purse.Cash;
            Assert.IsFalse(store.Buy("impact", purse, null));
            Assert.AreEqual(again, purse.Cash);

            purse.Cash = 120;
            Assert.IsTrue(store.Buy("pliers_set", purse, null));
            Assert.IsTrue(store.HasItem("pliers_set"));

            List<string> items = store.OwnedItemIds();
            List<string> gates = store.OwnedIds();
            store.RestoreOwned(new[] { "hand_tools" });
            Assert.IsFalse(store.HasTool("impact"));
            Assert.IsFalse(store.HasItem("pliers_set"));
            store.RestoreOwned(gates);
            store.RestoreItems(items);
            Assert.IsTrue(store.HasItem("impact"));
            Assert.IsTrue(store.HasItem("pliers_set"));
            Assert.IsTrue(store.HasTool("torque_wrench"));
        }

        [Test]
        public void TheOfficeSellsOneItemWithNoTruck()
        {
            var wallet = new Wallet(80, 85, 75, 50);
            var store = new ToolStore(new ToolInventory(), RepairFiles.Catalog, RepairFiles.Registry);
            var office = new Office(wallet, new GameCalendar(), new GameClock(), new FuelMeter(), store, null, null, null);
            Assert.IsTrue(office.BuyTool("socket_38_lot"));
            Assert.AreEqual(25, wallet.Cash);
            Assert.IsTrue(office.HasTool("ratchet"));
            Assert.IsTrue(office.Tools.HasItem("socket_38_lot"));
        }

        static string Join(List<string> steps)
        {
            string text = "";
            for (int i = 0; i < steps.Count; i++)
            {
                if (i > 0)
                    text += " ";
                text += steps[i];
            }
            return text;
        }

        static bool HasPrefix(List<string> steps, string prefix)
        {
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i] != null && steps[i].StartsWith(prefix))
                    return true;
            }
            return false;
        }
    }
}
