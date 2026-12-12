using System;
using System.Collections.Generic;

namespace Forklift.Core
{
    /// One job at a time. Port of job_loop.gd, with the M2 repair stub in place of the three-step swap.
    public sealed class JobFlow
    {
        public const double CheckMinutes = 4.0;
        public const double WrongMinutes = 10.0;
        public const float ForkliftRange = 2.5f;
        public const float WorkRange = 1.5f;
        public const float BinRange = 1.8f;
        public const float TerminalRange = 2.0f;

        public readonly Wallet Wallet;
        public readonly GameClock Clock;
        public readonly JobCatalog Catalog;
        public readonly IGameRandom Rng;

        public List<JobOffer> Offers = new List<JobOffer>();
        public JobOffer Active;
        public string Phase = "none";
        public Dictionary<string, string> Findings = new Dictionary<string, string>();
        public bool Removed;
        public bool Installed;
        public string Carrying = "";
        public bool Paid;
        public int Reputation = Economy.StartingReputation;
        public double DiagnosisMinutes;
        public double RepairMinutes;
        public double DriveMinutes;
        public Dictionary<string, int> Stock = new Dictionary<string, int>();
        public bool StockIsReal;
        public Func<string, bool> MissingPart;
        public Invoice LastInvoice;
        public string LastMessage = "";
        public bool PanelOpen;
        public string PanelTitle = "";
        public string PanelBody = "";

        public JobFlow(Wallet wallet, GameClock clock, JobCatalog catalog, IGameRandom rng)
        {
            Wallet = wallet;
            Clock = clock;
            Catalog = catalog;
            Rng = rng;
        }

        public void RollOffers()
        {
            Offers = JobBoard.Roll(Catalog, Rng, Wallet);
        }

        public void DebugSeed(string[] faults)
        {
            Offers = new List<JobOffer>();
            if (faults == null)
                return;
            for (int i = 0; i < faults.Length; i++)
                Offers.Add(JobBoard.MakeOffer(Catalog.Find(faults[i]), "Hale Cold Storage", Wallet));
        }

        public bool Accept(int index)
        {
            if (Active != null && Phase != "none")
            {
                Say("Finish the current job first");
                return false;
            }
            if (Offers == null || index < 0 || index >= Offers.Count)
                return false;
            Active = Offers[index].Clone();
            Offers.Clear();
            Phase = "travel";
            Findings.Clear();
            Removed = false;
            Installed = false;
            Carrying = "";
            Paid = false;
            DiagnosisMinutes = 0;
            RepairMinutes = 0;
            DriveMinutes = 0;
            // M2 stub: the truck already has the part. Once the counter has sold stock, the bin keeps what was bought.
            if (!StockIsReal && !Active.ShopTicket && !string.IsNullOrEmpty(Active.Part))
                Stock[Active.Part] = 1;
            PanelOpen = false;
            if (Active.ShopTicket)
                Say("Ticket taken. The bay forklift is marked. Pay is your hourly wage.");
            else
                Say("Job accepted. The marker is at SITE.");
            return true;
        }

        public string RunCheck(string checkId)
        {
            if (Phase != "diagnose" || Active == null)
                return "";
            string text = JobText.Finding(Active.Fault, checkId);
            if (!Findings.ContainsKey(checkId))
            {
                Findings[checkId] = text;
                DiagnosisMinutes += CheckMinutes;
                Clock.Skip(CheckMinutes);
            }
            ShowDiagnose();
            return text;
        }

        public bool GuessFault(string id)
        {
            if (Phase != "diagnose" || Active == null)
                return false;
            if (id == Active.Fault)
            {
                Phase = "repair";
                PanelOpen = false;
                Say("That's the fault. Remove the old part.");
                return true;
            }
            DiagnosisMinutes += WrongMinutes;
            Clock.Skip(WrongMinutes);
            Reputation = Math.Max(Reputation - Economy.WrongGuessReputation, 0);
            Say("Wrong fault. -" + Economy.WrongGuessReputation.ToString() + " rep.");
            ShowDiagnose();
            return false;
        }

        /// The active fault plus the first three other non-crane jobs, shown in catalog order.
        public List<JobDef> FaultChoices()
        {
            var choices = new List<JobDef>();
            if (Active == null || Catalog == null)
                return choices;
            JobDef active = Catalog.Find(Active.Fault);
            var others = new List<JobDef>();
            for (int i = 0; i < Catalog.Jobs.Count; i++)
            {
                JobDef job = Catalog.Jobs[i];
                if (job.NeedsCrane || job.Id == active.Id)
                    continue;
                others.Add(job);
                if (others.Count == 3)
                    break;
            }
            choices.Add(active);
            choices.AddRange(others);
            choices.Sort(delegate (JobDef a, JobDef b) { return Catalog.IndexOf(a.Id).CompareTo(Catalog.IndexOf(b.Id)); });
            return choices;
        }

        public string FaultChoiceId(int index)
        {
            List<JobDef> choices = FaultChoices();
            if (index < 0 || index >= choices.Count)
                return "";
            return choices[index].Id;
        }

        public bool Interact(bool nearForklift, bool nearTerminal, bool panelOpen, bool ownedTruck)
        {
            if (Phase == "invoice")
            {
                CloseInvoice();
                return true;
            }
            if (panelOpen || PanelOpen)
                return true;
            if ((Phase == "travel" || Phase == "diagnose") && nearForklift)
            {
                Phase = "diagnose";
                ShowDiagnose();
                return true;
            }
            if ((Phase == "repair" || Phase == "waiting_parts") && nearForklift && !Removed)
                return StubSwap(ownedTruck);
            if (Phase == "repair" && Installed && nearForklift)
                return Finish();
            if (nearTerminal)
            {
                ShowBoard();
                return true;
            }
            return false;
        }

        /// M2: one press does remove, take, and install, and bills the placeholder hours.
        public bool StubSwap(bool ownedTruck)
        {
            if ((Phase != "repair" && Phase != "waiting_parts") || Active == null || Removed)
                return false;
            if (!ownedTruck)
            {
                Say("Need a truck you can use.");
                return false;
            }
            int have;
            Stock.TryGetValue(Active.Part, out have);
            if (have <= 0)
            {
                if (MissingPart != null)
                    return MissingPart(Active.Part);
                Say("No " + Active.Part + " on the truck.");
                return false;
            }
            if (Phase == "waiting_parts")
                Phase = "repair";
            Removed = true;
            Stock[Active.Part] = have - 1;
            Installed = true;
            Carrying = "";
            double hours = Economy.JobHours[Active.Hours];
            RepairMinutes = Math.Max(0, hours * 60.0 - DiagnosisMinutes);
            Clock.Skip(RepairMinutes);
            Say("Part is in. Test run the forklift.");
            return true;
        }

        public bool RemoveOld(bool nearWork)
        {
            if (Phase != "repair" || Active == null || Active.NeedsCrane)
                return false;
            if (Removed || !nearWork)
                return false;
            Removed = true;
            Say("Old part is off. Get the new one from the truck.");
            return true;
        }

        public bool TakeFromBin(bool nearBin, bool ownedTruck)
        {
            if ((Phase != "repair" && Phase != "waiting_parts") || Active == null)
                return false;
            if (!Removed || !string.IsNullOrEmpty(Carrying) || !nearBin)
                return false;
            if (Active.ShopTicket)
            {
                Carrying = Active.Part;
                Say("Carrying the new part.");
                return true;
            }
            if (!ownedTruck)
            {
                Say("Need a truck you can use.");
                return false;
            }
            int have;
            Stock.TryGetValue(Active.Part, out have);
            if (have <= 0)
            {
                if (MissingPart != null)
                    return MissingPart(Active.Part);
                Say("No " + Active.Part + " on the truck.");
                return false;
            }
            if (Phase == "waiting_parts")
                Phase = "repair";
            Stock[Active.Part] = have - 1;
            Carrying = Active.Part;
            Say("Carrying the new part.");
            return true;
        }

        public bool InstallPart(bool nearWork)
        {
            if (Phase != "repair" || Active == null)
                return false;
            if (string.IsNullOrEmpty(Carrying) || !nearWork)
                return false;
            Carrying = "";
            Installed = true;
            Say("Part is in. Test run the forklift.");
            return true;
        }

        /// Mechanic test run. Diag and labor replace the job totals and the clock moves by the increase.
        /// A passing run is removed, installed, and ready to invoice. Interact is unchanged.
        public void NoteSession(TestRunResult result)
        {
            if (result == null || Active == null)
                return;
            double previous = DiagnosisMinutes + RepairMinutes;
            DiagnosisMinutes = result.Diag;
            RepairMinutes = result.Labor;
            double next = DiagnosisMinutes + RepairMinutes;
            if (next > previous && Clock != null)
                Clock.Skip(next - previous);
            if (!result.Ok)
                return;
            Removed = true;
            Installed = true;
        }

        public bool Finish()
        {
            if (Paid || Active == null || !Installed)
                return false;
            if (Active.ShopTicket)
            {
                Paid = true;
                LastInvoice = null;
                Phase = "invoice";
                PanelTitle = "Shop ticket";
                PanelBody = (string.IsNullOrEmpty(Active.Customer) ? "Dealer" : Active.Customer)
                    + "\n\nTicket closed. Your wage is the hours on the time clock.\n\nE or Esc closes.";
                PanelOpen = true;
                Say("Ticket closed. Your wage is the hours on the time clock.");
                return true;
            }
            Paid = true;
            LastInvoice = Economy.Quote(
                DiagnosisMinutes,
                RepairMinutes,
                DriveMinutes,
                0,
                Active.PartCost,
                Wallet.LaborRate,
                Wallet.ServiceCallFee,
                Wallet.TravelRate,
                Active.Major,
                Active.ReturnVisits);
            Wallet.Cash += LastInvoice.Profit;
            Phase = "invoice";
            Reputation = Math.Min(100, Reputation + 3);
            ShowInvoice();
            Say("Job complete \u2014 invoice ready.");
            return true;
        }

        public void CloseInvoice()
        {
            bool shop = Active != null && Active.ShopTicket;
            Active = null;
            Phase = "none";
            Removed = false;
            Installed = false;
            Paid = false;
            Carrying = "";
            Findings.Clear();
            if (!StockIsReal)
                Stock.Clear();
            PanelOpen = false;
            if (!shop)
                RollOffers();
        }

        public void DismissPanel()
        {
            if (Phase == "invoice")
            {
                CloseInvoice();
                return;
            }
            PanelOpen = false;
        }

        public void ShowBoard()
        {
            PanelTitle = "Job board";
            PanelBody = JobBoard.PanelBody(Offers, Active, Phase);
            PanelOpen = true;
        }

        public void ShowDiagnose()
        {
            if (Active == null)
                return;
            PanelTitle = "Diagnose";
            PanelBody = JobText.DiagnoseBody(Active, Findings, FaultChoices());
            PanelOpen = true;
        }

        public void ShowInvoice()
        {
            if (Active == null || LastInvoice == null)
                return;
            PanelTitle = "Invoice";
            PanelBody = LastInvoice.PanelBody(Active.Customer, Active.Title, 0);
            PanelOpen = true;
        }

        public void Tick(double dt, bool panelOpen, bool truckMoving)
        {
            if (!panelOpen)
                Clock.Advance(dt);
            if (panelOpen || Active == null || Phase == "none" || Phase == "invoice")
                return;
            if (truckMoving)
                DriveMinutes += dt;
            else if (Phase == "repair")
                RepairMinutes += dt;
        }

        public string HintFor(bool nearForklift, bool nearTerminal)
        {
            return JobText.Hint(PanelOpen, nearForklift, nearTerminal, Active, Phase, Removed, Installed, Carrying);
        }

        public string HudJob()
        {
            return JobText.HudJob(Active, Phase);
        }

        public void EndDay(GameCalendar calendar, FuelMeter fuel)
        {
            int fuelCost = fuel.Settle();
            Wallet.Charge(fuelCost);
            calendar.Advance();
            Clock.ResetToMorning();
            if (Active == null || Phase == "none")
                RollOffers();
            Say("Day ended. " + calendar.Text());
        }

        public void Sleep(GameCalendar calendar, FuelMeter fuel)
        {
            EndDay(calendar, fuel);
            Say("You sleep at the storage unit. " + calendar.Text());
        }

        void Say(string text)
        {
            LastMessage = text;
            if (Wallet != null)
                Wallet.Note(text);
        }
    }
}
