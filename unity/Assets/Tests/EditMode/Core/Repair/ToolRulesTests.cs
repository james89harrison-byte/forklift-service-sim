using System.Collections.Generic;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class ToolRulesTests
    {
        [SetUp]
        public void Load()
        {
            RepairFiles.Ensure();
        }

        [Test]
        public void NewGameOwnsOnlyTheHandSet()
        {
            var tools = new ToolInventory();
            Assert.IsTrue(tools.HasTool("hand_tools"));
            Assert.IsTrue(tools.HasItem("hand_tools"));
            Assert.IsFalse(tools.HasTool("ratchet"));
            CollectionAssert.AreEqual(new[] { "hand_tools" }, tools.OwnedIds());
            CollectionAssert.AreEqual(new[] { "hand_tools" }, tools.OwnedItemIds());
        }

        [Test]
        public void PricesComeFromEconomy()
        {
            ToolRegistry registry = RepairFiles.Registry;
            Assert.AreEqual(Economy.HandToolsPrice, registry.Price("hand_tools"));
            Assert.AreEqual(150, registry.Price("multimeter"));
            Assert.AreEqual(240, registry.Price("impact"));
            Assert.AreEqual(2500, registry.Price("hose_crimper"));
            Assert.AreEqual(900, registry.Price("battery_beam"));
            Assert.Greater(registry.Ids.Count, 0);
            for (int i = 0; i < registry.Ids.Count; i++)
                Assert.Greater(registry.Price(registry.Ids[i]), 0, registry.Ids[i]);
            Assert.AreEqual("Ratchet / socket set", registry.DisplayName("ratchet"));
            Assert.AreEqual("Fluid drain pan", registry.DisplayName("drain_pan"));
            Assert.AreEqual("Multimeter", registry.DisplayName("multimeter"));
            Assert.AreEqual("Torque wrench", registry.DisplayName("torque_wrench"));
            Assert.AreEqual("Battery lifting beam", registry.DisplayName("battery_beam"));
        }

        [Test]
        public void UnknownToolKeepsItsIdAndAZeroPrice()
        {
            Assert.AreEqual("not_a_tool", RepairFiles.Registry.DisplayName("not_a_tool"));
            Assert.AreEqual(0, RepairFiles.Registry.Price("not_a_tool"));
        }

        [Test]
        public void CatalogGrantsAreTheRepairGates()
        {
            ToolCatalog catalog = RepairFiles.Catalog;
            Assert.AreEqual("Dorrin", catalog.Brand);
            Assert.Greater(catalog.Items.Count, 0);
            Assert.Greater(catalog.Steps.Count, 0);
            var granted = new HashSet<string>();
            for (int i = 0; i < catalog.Items.Count; i++)
            {
                ToolCatalog.Offer item = catalog.Items[i];
                Assert.IsNotNull(item.Grants, item.Id);
                Assert.Greater(item.Grants.Count, 0, item.Id + " grants a tool");
                Assert.Greater(item.Price, 0, item.Id);
                for (int g = 0; g < item.Grants.Count; g++)
                    granted.Add(item.Grants[g]);
            }
            for (int i = 0; i < RepairFiles.Registry.Ids.Count; i++)
            {
                string toolId = RepairFiles.Registry.Ids[i];
                Assert.IsTrue(granted.Contains(toolId), toolId + " is on a catalog item");
            }
        }

        [Test]
        public void BuyingAnItemOpensItsGates()
        {
            var tools = new ToolInventory();
            ToolCatalog.Offer kit = RepairFiles.Catalog.Find("drive_38_kit");
            tools.AddItem(kit.Id, kit.Grants);
            Assert.IsTrue(tools.HasItem("drive_38_kit"));
            Assert.IsTrue(tools.HasTool("ratchet"));
            Assert.IsTrue(tools.HasTool("torque_wrench"));
            tools.AddItem("", new[] { "impact" });
            Assert.IsFalse(tools.HasTool("impact"));
            tools.ClearItems();
            Assert.IsFalse(tools.HasItem("drive_38_kit"));
            Assert.IsFalse(tools.HasItem("hand_tools"));
            Assert.IsTrue(tools.HasTool("torque_wrench"), "clearing the cabinet drops item ids and leaves the gates");
            var sorted = tools.OwnedIds();
            CollectionAssert.IsOrdered(sorted);
        }

        [Test]
        public void HandToolsOnlyWarnsOnEveryJob()
        {
            var tools = new ToolInventory();
            JobCatalog jobs = RepairFiles.Jobs;
            Assert.GreaterOrEqual(jobs.Jobs.Count, 11);
            for (int i = 0; i < jobs.Jobs.Count; i++)
            {
                JobDef job = jobs.Jobs[i];
                List<string> missing = tools.MissingToolNames(job, RepairFiles.Registry);
                Assert.Greater(missing.Count, 0, job.Id + " warns about a missing tool");
            }
        }
    }
}
