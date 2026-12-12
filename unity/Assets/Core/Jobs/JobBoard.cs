using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Forklift.Core
{
    /// Offers and the job-board text. Port of job_loop.gd _roll_offers, _make_offer, and _offer_block.
    public static class JobBoard
    {
        public static readonly string[] Customers =
        {
            "Hale Cold Storage",
            "Red Kettle Foods",
            "Oak Street Lumber",
            "Bright Carton Co.",
            "North Pier Warehouse",
            "Little Mesa Grocers",
            "Paper Lantern Printing",
            "West Bend Tile",
        };

        public static JobOffer MakeOffer(JobDef job, string customer, Wallet wallet)
        {
            if (job == null)
                throw new ArgumentException("Missing job");
            int partCost = Economy.PartCost(job.Part);
            double hours = Economy.JobHours[job.Hours];
            int labor = (int)Math.Round(hours * wallet.LaborRate, MidpointRounding.AwayFromZero);
            int estimate = wallet.ServiceCallFee + labor + Economy.FieldSuppliesFee + Economy.SellPrice(partCost, job.Major);
            return new JobOffer
            {
                Fault = job.Id,
                Customer = customer,
                Symptom = job.Symptom,
                NeedsCrane = job.NeedsCrane,
                Part = job.Part,
                PartCost = partCost,
                Title = job.Title,
                Estimate = estimate,
                Major = job.Major,
                Hours = job.Hours,
            };
        }

        public static List<JobOffer> Roll(JobCatalog catalog, IGameRandom rng, Wallet wallet)
        {
            string power = rng.Value() < 0.5 ? "electric" : "lpg";
            var ids = catalog.Pick(power, rng.Range(1, 3), rng);
            if (ids.Count == 0)
            {
                var fallback = new List<string> { "hose", "starter" };
                rng.Shuffle(fallback);
                int n = rng.Range(1, 3);
                if (n > fallback.Count)
                    n = fallback.Count;
                ids = fallback.GetRange(0, n);
            }
            var names = new List<string>(Customers);
            rng.Shuffle(names);
            var offers = new List<JobOffer>();
            for (int i = 0; i < ids.Count; i++)
            {
                string customer = i < names.Count ? names[i] : Customers[0];
                offers.Add(MakeOffer(catalog.Find(ids[i]), customer, wallet));
            }
            return offers;
        }

        public static string OfferBlock(JobOffer offer, int number)
        {
            return number.ToString(CultureInfo.InvariantCulture) + "  " + offer.Customer
                + "\n   SITE\n   " + offer.Symptom
                + "\n   Est. " + Economy.Money(offer.Estimate);
        }

        public static string PanelBody(IReadOnlyList<JobOffer> offers, JobOffer active, string phase)
        {
            if (active != null && phase != "none")
                return "Active job: " + active.Customer + "\n" + active.Symptom + "\nFinish it before taking another.";
            if (offers == null || offers.Count == 0)
                return "No calls today.";
            var body = new StringBuilder();
            for (int i = 0; i < offers.Count; i++)
            {
                if (i > 0)
                    body.Append("\n\n");
                body.Append(OfferBlock(offers[i], i + 1));
            }
            body.Append("\n\n");
            if (offers.Count <= 1)
                body.Append("Press 1 to accept.");
            else
            {
                body.Append("Press 1\u2013");
                body.Append(offers.Count.ToString(CultureInfo.InvariantCulture));
                body.Append(" to accept.");
            }
            return body.ToString();
        }
    }
}
