using System;
using System.Collections.Generic;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class JobCatalogTests
    {
        static readonly string[] Ids =
        {
            "hose", "cylinder", "hyd_combo", "pm", "no_start", "brakes", "starter",
            "cooling", "steering", "battery", "tires", "mast_chain", "lpg",
        };

        static readonly string[] Titles =
        {
            "Hydraulic hose", "Cylinder seals", "Hose and cylinder seals", "PM kit", "Contactor",
            "Brake shoes", "Starter", "Water pump", "Steering hose", "Battery", "Press-on tire",
            "Mast chain", "LPG regulator",
        };

        [Test]
        public void SyncedCatalogParsesThirteenJobsInOrder()
        {
            JobCatalog catalog = CatalogFiles.Load();
            Assert.AreEqual(13, catalog.Jobs.Count);
            for (int i = 0; i < Ids.Length; i++)
            {
                Assert.AreEqual(Ids[i], catalog.Jobs[i].Id);
                Assert.AreEqual(Titles[i], catalog.Jobs[i].Title);
            }
        }

        [Test]
        public void CraneFlagsAndMajorFlag()
        {
            JobCatalog catalog = CatalogFiles.Load();
            Assert.IsTrue(catalog.Find("battery").NeedsCrane);
            Assert.IsTrue(catalog.Find("mast_chain").NeedsCrane);
            for (int i = 0; i < catalog.Jobs.Count; i++)
            {
                JobDef job = catalog.Jobs[i];
                if (job.Id != "battery" && job.Id != "mast_chain")
                    Assert.IsFalse(job.NeedsCrane, job.Id);
                Assert.AreEqual(job.Id == "tires", job.Major, job.Id);
            }
        }

        [Test]
        public void CategoryWeights()
        {
            JobCatalog catalog = CatalogFiles.Load();
            Assert.AreEqual(120, catalog.CategoryWeight("hydraulic"));
            Assert.AreEqual(98, catalog.CategoryWeight("pm"));
            Assert.AreEqual(24, catalog.CategoryWeight("no_start"));
            Assert.AreEqual(20, catalog.CategoryWeight("brakes"));
            Assert.AreEqual(16, catalog.CategoryWeight("starter_alternator"));
            Assert.AreEqual(14, catalog.CategoryWeight("cooling"));
            Assert.AreEqual(12, catalog.CategoryWeight("steering"));
            Assert.AreEqual(10, catalog.CategoryWeight("battery"));
            Assert.AreEqual(8, catalog.CategoryWeight("tires"));
            Assert.AreEqual(6, catalog.CategoryWeight("mast_chain"));
            Assert.AreEqual(4, catalog.CategoryWeight("lpg_fuel"));
        }

        [Test]
        public void PowerMatchesTheCatalog()
        {
            JobCatalog catalog = CatalogFiles.Load();
            Assert.AreEqual("any", catalog.Find("hose").Power);
            Assert.AreEqual("electric", catalog.Find("no_start").Power);
            Assert.AreEqual("electric", catalog.Find("battery").Power);
            Assert.AreEqual("lpg", catalog.Find("starter").Power);
            Assert.AreEqual("lpg", catalog.Find("cooling").Power);
            Assert.AreEqual("lpg", catalog.Find("lpg").Power);
            Assert.AreEqual("any", catalog.Find("tires").Power);
            Assert.AreEqual("leaking oil, mast slow", catalog.Find("hose").Symptom);
            Assert.AreEqual("won't crank", catalog.Find("starter").Symptom);
            Assert.AreEqual("dies after an hour", catalog.Find("battery").Symptom);
            Assert.Greater(catalog.Find("hose").Tools.Count, 0);
            Assert.IsNotNull(catalog.Find("pm").Tasks);
            Assert.IsNotNull(catalog.Find("hose").BadParts);
            Assert.IsNotNull(catalog.Find("hose").Causes);
        }

        [Test]
        public void ElectricRollZeroPicksTheFrontOfThePool()
        {
            JobCatalog catalog = CatalogFiles.Load();
            List<string> ids = catalog.Pick("electric", 3, new ScriptedRandom());
            CollectionAssert.AreEqual(new[] { "hose", "cylinder", "hyd_combo" }, ids);
        }

        [Test]
        public void ElectricRollAtTheTopWalksThePoolBackward()
        {
            JobCatalog catalog = CatalogFiles.Load();
            var rng = new ScriptedRandom();
            rng.AlwaysLast = true;
            List<string> ids = catalog.Pick("electric", 3, rng);
            CollectionAssert.AreEqual(new[] { "tires", "steering", "brakes" }, ids);
        }

        [Test]
        public void LpgRollAtTheTopPicksLpgThenTiresThenSteering()
        {
            JobCatalog catalog = CatalogFiles.Load();
            var rng = new ScriptedRandom();
            rng.AlwaysLast = true;
            List<string> ids = catalog.Pick("lpg", 3, rng);
            CollectionAssert.AreEqual(new[] { "lpg", "tires", "steering" }, ids);
        }

        [Test]
        public void PickDoesNotRepeatAndStopsAtThePool()
        {
            JobCatalog catalog = CatalogFiles.Load();
            List<string> ids = catalog.Pick("electric", 100, new ScriptedRandom());
            Assert.AreEqual(8, ids.Count);
            Assert.AreEqual(8, new HashSet<string>(ids).Count);
            List<string> lpg = catalog.Pick("lpg", 100, new ScriptedRandom());
            Assert.AreEqual(10, lpg.Count);
        }

        [Test]
        public void NoCraneJobForAnyRoll()
        {
            JobCatalog catalog = CatalogFiles.Load();
            AssertNoCrane(catalog, "electric", 282);
            AssertNoCrane(catalog, "lpg", 292);
        }

        static void AssertNoCrane(JobCatalog catalog, string power, int total)
        {
            for (int roll = 0; roll < total; roll++)
            {
                var rng = new ScriptedRandom();
                rng.Ints.Enqueue(roll);
                List<string> ids = catalog.Pick(power, 1, rng);
                Assert.AreEqual(1, ids.Count);
                Assert.AreNotEqual("battery", ids[0]);
                Assert.AreNotEqual("mast_chain", ids[0]);
            }
            var top = new ScriptedRandom();
            top.AlwaysLast = true;
            List<string> three = catalog.Pick(power, 3, top);
            for (int i = 0; i < three.Count; i++)
            {
                Assert.AreNotEqual("battery", three[i]);
                Assert.AreNotEqual("mast_chain", three[i]);
            }
        }
    }
}
