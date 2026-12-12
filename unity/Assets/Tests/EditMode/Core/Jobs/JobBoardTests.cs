using System.Collections.Generic;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class JobBoardTests
    {
        static readonly Dictionary<string, int> Estimates = new Dictionary<string, int>
        {
            { "hose", 319 },
            { "cylinder", 563 },
            { "hyd_combo", 563 },
            { "pm", 319 },
            { "no_start", 479 },
            { "brakes", 1800 },
            { "starter", 623 },
            { "cooling", 548 },
            { "steering", 628 },
            { "tires", 598 },
            { "lpg", 511 },
        };

        [Test]
        public void EstimatesAtTheStartingRates()
        {
            JobCatalog catalog = CatalogFiles.Load();
            var wallet = new Wallet();
            int seen = 0;
            for (int i = 0; i < catalog.Jobs.Count; i++)
            {
                JobDef job = catalog.Jobs[i];
                if (job.NeedsCrane)
                    continue;
                JobOffer offer = JobBoard.MakeOffer(job, "Hale Cold Storage", wallet);
                Assert.AreEqual(Estimates[job.Id], offer.Estimate, job.Id);
                seen++;
            }
            Assert.AreEqual(11, seen);
        }

        [Test]
        public void BatteryEstimateIsNotOfferedButTheMathHolds()
        {
            JobCatalog catalog = CatalogFiles.Load();
            JobOffer offer = JobBoard.MakeOffer(catalog.Find("battery"), "Hale Cold Storage", new Wallet());
            Assert.AreEqual(6680, offer.Estimate);
            Assert.IsTrue(offer.NeedsCrane);
        }

        [Test]
        public void EstimateChangesWhenRatesChange()
        {
            JobCatalog catalog = CatalogFiles.Load();
            var raised = new Wallet(6000, 160, 180, 120);
            JobOffer offer = JobBoard.MakeOffer(catalog.Find("hose"), "Hale Cold Storage", raised);
            Assert.AreNotEqual(319, offer.Estimate);
            Assert.Greater(offer.Estimate, 319);
        }

        [Test]
        public void RollReturnsOneToThreeDistinctCustomers()
        {
            JobCatalog catalog = CatalogFiles.Load();
            var rng = new ScriptedRandom();
            rng.Doubles.Enqueue(0.1);
            rng.Ints.Enqueue(3);
            List<JobOffer> offers = JobBoard.Roll(catalog, rng, new Wallet());
            Assert.GreaterOrEqual(offers.Count, 1);
            Assert.LessOrEqual(offers.Count, 3);
            var names = new HashSet<string>();
            for (int i = 0; i < offers.Count; i++)
            {
                Assert.Contains(offers[i].Customer, JobBoard.Customers);
                names.Add(offers[i].Customer);
            }
            Assert.AreEqual(offers.Count, names.Count);
        }

        [Test]
        public void SeededHoseBlockNamesSiteAndTheEstimate()
        {
            JobCatalog catalog = CatalogFiles.Load();
            JobOffer offer = JobBoard.MakeOffer(catalog.Find("hose"), "Hale Cold Storage", new Wallet());
            string block = JobBoard.OfferBlock(offer, 1);
            Assert.IsTrue(block.Contains("SITE"));
            Assert.IsTrue(block.Contains("Est. $319"));
            Assert.IsTrue(block.Contains("leaking oil, mast slow"));
            Assert.IsTrue(block.StartsWith("1  Hale Cold Storage"));
        }

        [Test]
        public void BoardPressLineUsesAnEnDash()
        {
            JobCatalog catalog = CatalogFiles.Load();
            var wallet = new Wallet();
            var offers = new List<JobOffer>
            {
                JobBoard.MakeOffer(catalog.Find("hose"), "Hale Cold Storage", wallet),
                JobBoard.MakeOffer(catalog.Find("pm"), "Red Kettle Foods", wallet),
                JobBoard.MakeOffer(catalog.Find("brakes"), "Oak Street Lumber", wallet),
            };
            string body = JobBoard.PanelBody(offers, null, "none");
            Assert.IsTrue(body.Contains("Press 1\u20133 to accept."));
            Assert.IsTrue(body.Contains("\u2013"));
            string one = JobBoard.PanelBody(new List<JobOffer> { offers[0] }, null, "none");
            Assert.IsTrue(one.Contains("Press 1 to accept."));
            Assert.IsFalse(one.Contains("Press 1\u2013"));
        }

        [Test]
        public void ActiveJobAndEmptyBoardText()
        {
            JobCatalog catalog = CatalogFiles.Load();
            JobOffer offer = JobBoard.MakeOffer(catalog.Find("hose"), "Hale Cold Storage", new Wallet());
            string active = JobBoard.PanelBody(new List<JobOffer>(), offer, "travel");
            Assert.AreEqual("Active job: Hale Cold Storage\nleaking oil, mast slow\nFinish it before taking another.", active);
            Assert.AreEqual("No calls today.", JobBoard.PanelBody(new List<JobOffer>(), null, "none"));
        }
    }
}
