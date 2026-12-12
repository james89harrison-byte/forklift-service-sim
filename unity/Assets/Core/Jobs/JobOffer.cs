namespace Forklift.Core
{
    /// One card on the job board. Port of the dictionary built by job_loop.gd _make_offer.
    public sealed class JobOffer
    {
        public string Fault;
        public string Customer;
        public string Symptom;
        public bool NeedsCrane;
        public string Part;
        public int PartCost;
        public string Title;
        public int Estimate;
        public bool Major;
        public string Hours;
        public string Site = "";
        public bool InspectOnly;
        public int ReturnVisits;
        public bool ShopTicket;

        public JobOffer Clone()
        {
            return new JobOffer
            {
                Fault = Fault,
                Customer = Customer,
                Symptom = Symptom,
                NeedsCrane = NeedsCrane,
                Part = Part,
                PartCost = PartCost,
                Title = Title,
                Estimate = Estimate,
                Major = Major,
                Hours = Hours,
                Site = Site,
                InspectOnly = InspectOnly,
                ReturnVisits = ReturnVisits,
                ShopTicket = ShopTicket,
            };
        }
    }
}
