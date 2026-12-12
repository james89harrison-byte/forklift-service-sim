using System;
using System.Collections.Generic;

namespace Forklift.Core
{
    /// Books for Chapter 0 at the dealer and Chapter 1 in the field. A new Office is Chapter 1.
    /// Port of office.gd. The Game layer owns the screens and the file.
    public sealed class Office
    {
        public const int NoticeCap = 8;

        public GameCalendar Calendar;
        public Ledger Ledger;
        public Customers Customers;
        public ToolStore Tools;
        public Wallet Wallet;
        public GameClock Clock;
        public JobFlow Jobs;
        public JobCatalog Catalog;
        public IGameRandom Rng;
        public bool OwnsPickup;
        public bool OwnsWorkTruck;
        public Dictionary<string, int> Purchased = new Dictionary<string, int>();
        public List<string> WaitingPartIds = new List<string>();
        public List<string> Notices = new List<string>();
        public int DaysInRed;
        public bool GameOver;
        public bool ChapterComplete;
        public bool LotBought;
        public int Chapter = 1;
        public bool Employed;
        public bool LiabilityBooks;
        public OpeningTable Table;
        public Employer Employer;
        public string ActiveBay = "";
        public string PendingPaper = "";
        public string Mode = "office";
        public RepairSession PartsSession;

        bool _stockIsReal;
        bool _ending;
        bool _nextBayIsTwo;

        public Office(Wallet wallet, GameCalendar calendar, GameClock clock, FuelMeter fuel, ToolStore tools, JobFlow jobs, JobCatalog catalog, IGameRandom rng)
        {
            Wallet = wallet;
            Calendar = calendar == null ? new GameCalendar() : calendar;
            Clock = clock;
            Ledger = new Ledger(fuel);
            Customers = new Customers();
            Tools = tools;
            Jobs = jobs;
            Catalog = catalog;
            Rng = rng;
            Purchased["hose"] = 0;
            Purchased["starter"] = 0;
            Purchased["battery"] = 0;
            if (Jobs != null)
                Jobs.MissingPart = OnMissingPart;
        }

        public bool StockIsReal
        {
            get { return _stockIsReal; }
            set
            {
                _stockIsReal = value;
                if (Jobs != null)
                    Jobs.StockIsReal = value;
            }
        }

        public bool HasTool(string id)
        {
            return Tools != null && Tools.HasTool(id);
        }

        public int ToolPrice(string id)
        {
            if (Tools == null)
                return 0;
            return Tools.PriceOf(id);
        }

        public bool BuyTool(string id)
        {
            if (Tools == null || Wallet == null)
                return false;
            int price = Tools.PriceOf(id);
            bool ok = Tools.Buy(id, Wallet, Ledger);
            if (ok)
            {
                if (Employed && Employer != null)
                    Employer.NoteBought(id);
                Note("Bought " + Tools.ToolName(id));
            }
            else if (!Tools.HasItem(id) && price > 0 && Wallet.Cash < price)
                Note("Not enough cash");
            return ok;
        }

        public bool BuyPart(string partId)
        {
            int cost;
            try
            {
                cost = Economy.PartCost(partId);
            }
            catch (ArgumentException)
            {
                Note("That part is not on the counter");
                return false;
            }
            if (cost <= 0 || Wallet == null)
            {
                Note("That part is not on the counter");
                return false;
            }
            if (Wallet.Cash < cost)
            {
                Note("Not enough cash");
                return false;
            }
            Wallet.Cash -= cost;
            int count;
            Purchased.TryGetValue(partId, out count);
            Purchased[partId] = count + 1;
            Ledger.AddExpense(PartLabel(partId), cost);
            if (partId == "hose" || partId == "starter")
            {
                StockIsReal = true;
                if (Jobs != null)
                {
                    int have;
                    Jobs.Stock.TryGetValue(partId, out have);
                    Jobs.Stock[partId] = have + 1;
                }
            }
            FillWaiting(partId);
            Note("Bought " + PartLabel(partId));
            return true;
        }

        public void OnWaitingParts(IReadOnlyList<string> partIds, RepairSession session)
        {
            WaitingPartIds = new List<string>();
            if (partIds != null)
            {
                for (int i = 0; i < partIds.Count; i++)
                    WaitingPartIds.Add(partIds[i] ?? "");
            }
            if (session != null)
                PartsSession = session;
            if (WaitingPartIds.Count == 0)
                return;
            string label = "";
            for (int i = 0; i < WaitingPartIds.Count; i++)
            {
                if (i > 0)
                    label += ", ";
                label += WaitingPartIds[i];
            }
            PushNotice("Waiting on Parts: " + label);
            Note("Waiting on Parts: " + label);
        }

        public void FillWaiting(string partId)
        {
            if (PartsSession != null && !string.IsNullOrEmpty(partId))
            {
                int have;
                PartsSession.Stock.TryGetValue(partId, out have);
                PartsSession.Stock[partId] = have + 1;
                PartsSession.Waiting.Remove(partId);
            }
            WaitingPartIds.Remove(partId);
        }

        public bool OnMissingPart(string part)
        {
            if (Jobs == null)
                return false;
            if (Jobs.Phase != "waiting_parts")
            {
                Jobs.Phase = "waiting_parts";
                if (Jobs.Active != null)
                    Jobs.Active.ReturnVisits += 1;
            }
            string name = string.IsNullOrEmpty(part) ? "part" : part;
            Note("Waiting on Parts. Buy the " + name + ". The return visit is another service call.");
            return true;
        }

        public void OnInvoice(Invoice invoice, JobOffer job)
        {
            if (invoice == null)
                return;
            string customer = job != null && !string.IsNullOrEmpty(job.Customer) ? job.Customer : "Job";
            string part = job == null || job.Part == null ? "" : job.Part;
            int cost = invoice.PartsCost;
            int bought;
            Purchased.TryGetValue(part, out bought);
            bool prepaid = cost > 0 && part != "" && bought > 0;
            Ledger.AddIncome(customer, invoice.Total);
            if (cost > 0 && !prepaid)
            {
                string expense = part == "battery" ? "Delivered battery" : "Parts";
                Ledger.AddExpense(expense, cost);
            }
            if (prepaid)
            {
                Purchased[part] = bought - 1;
                if (Wallet != null)
                    Wallet.Cash += cost;
            }
            Ledger.CardPending += Economy.CardFee(invoice.Total);
            if (Jobs != null)
                Jobs.Reputation = Math.Min(100, Jobs.Reputation + 3);
            Satisfy(customer, 4);
        }

        public string Finding(string faultId, string checkId)
        {
            if (faultId != "pm")
                return "Nothing stands out.";
            if (checkId == "fluid")
                return "Fluid is at the mark.";
            if (checkId == "voltage")
                return "Voltage is fine.";
            if (checkId == "starter")
                return "The starter sounds normal.";
            if (checkId == "leaks")
                return "No new leaks. This is a scheduled PM.";
            return "Looks serviceable.";
        }

        public void SetRates(int labor, int callFee, int travel)
        {
            if (labor < 1)
                labor = 1;
            if (callFee < 1)
                callFee = 1;
            if (travel < 1)
                travel = 1;
            int rep = Jobs != null ? Jobs.Reputation : Economy.StartingReputation;
            List<Customers.Note> notes = Customers.OnRates(labor, callFee, travel, rep, OwnsPickup, OwnsWorkTruck);
            if (Wallet != null)
            {
                Wallet.LaborRate = labor;
                Wallet.ServiceCallFee = callFee;
                Wallet.TravelRate = travel;
            }
            for (int i = 0; i < notes.Count; i++)
            {
                PushNotice(notes[i].Text);
                if (notes[i].Left && Jobs != null)
                    Jobs.Reputation = Math.Max(0, Jobs.Reputation - notes[i].Rep);
            }
        }

        public Roll RollRequests(int count)
        {
            var roll = new Roll();
            List<Customers.Row> due = Customers.TakeDue();
            for (int i = 0; i < due.Count; i++)
                roll.Won.Add(OfferFor(due[i], "pm"));
            List<Customers.Row> pool = Customers.Active();
            if (pool.Count == 0 || count <= 0 || Rng == null || Wallet == null)
                return roll;
            for (int i = 0; i < count; i++)
            {
                Customers.Row row = pool[Rng.Below(pool.Count)];
                string fault = RollFault(row);
                Rivals.Shop rival = Rivals.Shops[i % Rivals.Shops.Length];
                int rep = Jobs != null ? Jobs.Reputation : Economy.StartingReputation;
                string winner = Rivals.Pick(Wallet.LaborRate, Wallet.ServiceCallFee, rep, rival);
                if (winner == "You")
                    roll.Won.Add(OfferFor(row, fault));
                else
                    roll.Lost.Add("Lost to " + winner);
            }
            return roll;
        }

        public string BoardNotices()
        {
            return Join(Notices);
        }

        public bool CanBuyLot()
        {
            return !LotBought && Wallet != null && Wallet.Cash >= Economy.OpenLotPrice;
        }

        public bool BuyLot()
        {
            if (!CanBuyLot())
                return false;
            Wallet.Cash -= Economy.OpenLotPrice;
            LotBought = true;
            ChapterComplete = true;
            Mode = "chapter";
            Note("Chapter 1 complete");
            return true;
        }

        public void Sleep()
        {
            EndDay();
            Note("You sleep at the storage unit. " + Calendar.Text());
        }

        public bool CatchDayEnd(bool blocked)
        {
            if (GameOver || ChapterComplete || blocked)
                return false;
            if (Clock == null || !Clock.DayOver)
                return false;
            EndDay();
            return true;
        }

        public void EndDay()
        {
            if (_ending || GameOver || ChapterComplete)
                return;
            _ending = true;
            if (Employed && Employer != null && Employer.ClockedIn)
                Employer.ClockOut(GameMinute());
            int fuel = Ledger.SettleFuel();
            if (fuel > 0 && Wallet != null)
                Wallet.Charge(fuel);
            int weekBefore = Calendar.WeekIndex;
            bool rolled = Calendar.Advance();
            if (Employed)
            {
                if (Calendar.WeekIndex != weekBefore && Employer != null)
                {
                    OpeningTable book = Table != null ? Table : OpeningTable.CreateDefault();
                    Employer.PayWeek(Wallet, Ledger, book);
                    PendingPaper = "stub";
                }
                if (Jobs != null)
                    Jobs.Offers.Clear();
            }
            else if (rolled)
            {
                Ledger.CloseMonth();
                int bill = IndependentBill();
                if (Wallet != null)
                    Wallet.Charge(bill);
                Customers.OnMonth();
            }
            if (Jobs != null && Jobs.Clock != null)
                Jobs.Clock.ResetToMorning();
            else if (Clock != null)
                Clock.ResetToMorning();
            if (Wallet != null && Wallet.Cash < 0)
            {
                DaysInRed += 1;
                if (DaysInRed >= Economy.InsolvencyDays)
                {
                    GameOver = true;
                    Mode = "gameover";
                    _ending = false;
                    return;
                }
            }
            else
                DaysInRed = 0;
            bool idle = Jobs == null || Jobs.Active == null || Jobs.Phase == "none";
            if (!Employed && idle)
                PostBoard();
            Note("Day ended. " + Calendar.Text());
            _ending = false;
        }

        public string DateText()
        {
            string clock = "";
            if (Clock != null)
                clock = "  " + Clock.Text();
            return Calendar.Text() + clock;
        }

        public string BannerText()
        {
            var lines = new List<string>();
            if (GameOver)
                lines.Add("Game over");
            else if (Wallet != null && Wallet.Cash < 0)
                lines.Add("Cash is negative");
            if (Employed)
            {
                lines.Add(DealerName());
                lines.Add(Employer != null && Employer.ClockedIn ? "Clocked in" : "Clocked out");
            }
            else if (CanBuyLot())
                lines.Add("Buy the open lot");
            return Join(lines);
        }

        public bool IsWarning()
        {
            return Wallet != null && Wallet.Cash < 0 && !GameOver;
        }

        public string ScreenText()
        {
            if (Mode == "gameover")
                return "Game over\n\nThe account stayed negative for 30 days.";
            if (Mode == "chapter")
                return "Chapter 1 complete\n\nThe open lot is yours.";
            if (Wallet == null)
                return "";
            string text = "Rates\n";
            text += "Labor " + Economy.Money(Wallet.LaborRate) + "/hr\n";
            text += "Service call " + Economy.Money(Wallet.ServiceCallFee) + "\n";
            text += "Travel " + Economy.Money(Wallet.TravelRate) + "/hr\n";
            text += "Income " + Economy.Money(Ledger.Income) + "\n";
            text += "Expenses " + Economy.Money(Ledger.Expenses) + "\n";
            text += "Profit " + Economy.Money(Ledger.Profit()) + "\n";
            return text;
        }

        public string ToJson()
        {
            return ChapterSave.Write(Capture());
        }

        public bool TryApplyJson(string json)
        {
            ChapterSave save;
            try
            {
                save = ChapterSave.Read(json);
            }
            catch (Exception)
            {
                return false;
            }
            if (save == null)
                return false;
            Apply(save);
            return true;
        }

        public ChapterSave Capture()
        {
            var save = new ChapterSave();
            save.Cash = Wallet == null ? 0 : Wallet.Cash;
            save.Day = Calendar.Day;
            save.Minutes = Clock == null ? 0.0 : Clock.Minutes;
            save.LaborRate = Wallet == null ? Economy.StartingLaborRate : Wallet.LaborRate;
            save.ServiceCall = Wallet == null ? Economy.StartingServiceCall : Wallet.ServiceCallFee;
            save.TravelRate = Wallet == null ? Economy.StartingTravelRate : Wallet.TravelRate;
            save.Reputation = Jobs == null ? Economy.StartingReputation : Jobs.Reputation;
            save.Pickup = OwnsPickup;
            save.ServiceTruck = OwnsWorkTruck;
            save.Stock = StockSave();
            save.Purchased = new Dictionary<string, int>(Purchased);
            save.StockIsReal = StockIsReal;
            save.Customers = Customers.ToSave();
            save.Tools = Tools == null ? new List<string>() : Tools.OwnedIds();
            save.ToolItems = Tools == null ? new List<string>() : Tools.OwnedItemIds();
            save.DaysInRed = DaysInRed;
            save.LotBought = LotBought;
            save.ChapterComplete = ChapterComplete;
            save.CardPending = Ledger.CardPending;
            save.Income = Ledger.Income;
            save.Expenses = Ledger.Expenses;
            save.Chapter = Chapter;
            save.Employed = Employed;
            save.LiabilityBooks = LiabilityBooks;
            save.PersonalTools = Employer == null ? new List<string>() : Employer.PersonalIds();
            save.WeekMinutes = Employer == null ? 0 : Employer.WeekMinutes;
            save.ClockedIn = Employer != null && Employer.ClockedIn;
            save.ClockInAt = Employer == null ? 0 : Employer.ClockInAt;
            save.PrepaidGl = Employer == null ? 0 : Employer.PrepaidGl;
            save.PrepaidTruck = Employer == null ? 0 : Employer.PrepaidTruck;
            save.PrepaidPhone = Employer == null ? 0 : Employer.PrepaidPhone;
            save.LastStub = Employer == null ? null : Employer.LastStub;
            return save;
        }

        public void Apply(ChapterSave save)
        {
            if (save == null || Wallet == null)
                return;
            Wallet.Cash = save.Cash;
            Wallet.LaborRate = save.LaborRate;
            Wallet.ServiceCallFee = save.ServiceCall;
            Wallet.TravelRate = save.TravelRate;
            Calendar.Day = save.Day;
            DaysInRed = save.DaysInRed;
            LotBought = save.LotBought;
            ChapterComplete = save.ChapterComplete;
            GameOver = false;
            Mode = ChapterComplete ? "chapter" : "office";
            StockIsReal = save.StockIsReal;
            Ledger.CardPending = save.CardPending;
            Ledger.Income = save.Income;
            Ledger.Expenses = save.Expenses;
            if (save.Purchased != null)
            {
                Purchased = new Dictionary<string, int>();
                foreach (KeyValuePair<string, int> pair in save.Purchased)
                    Purchased[pair.Key] = pair.Value;
            }
            if (Clock != null)
                Clock.Minutes = save.Minutes;
            if (Jobs != null)
            {
                if (Jobs.Clock != null)
                    Jobs.Clock.Minutes = save.Minutes;
                Jobs.Reputation = save.Reputation;
                if (save.Stock != null)
                {
                    Jobs.Stock["hose"] = save.Stock.Hose;
                    Jobs.Stock["starter"] = save.Stock.Starter;
                }
            }
            OwnsPickup = save.Pickup;
            OwnsWorkTruck = save.ServiceTruck;
            Chapter = save.Chapter;
            Employed = save.Employed;
            LiabilityBooks = save.LiabilityBooks;
            if (save.Customers != null)
                Customers.LoadRows(save.Customers);
            if (Tools != null && save.Tools != null)
                Tools.RestoreOwned(save.Tools);
            if (Tools != null && save.ToolItems != null)
                Tools.RestoreItems(save.ToolItems);
            if (Employer == null)
                Employer = new Employer(Table != null ? Table : OpeningTable.CreateDefault(), Tools);
            Employer.Employed = Employed;
            Employer.Restore(
                save.PersonalTools,
                save.WeekMinutes,
                save.ClockedIn,
                save.ClockInAt,
                save.PrepaidGl,
                save.PrepaidTruck,
                save.PrepaidPhone,
                save.LastStub);
        }

        public void Note(string text)
        {
            if (Wallet != null)
                Wallet.Note(text);
        }

        public string DealerName()
        {
            if (Table != null && !string.IsNullOrEmpty(Table.DealerName))
                return Table.DealerName;
            return "Pellam Lift";
        }

        public void StartChapter0(OpeningTable table, Wallet wallet)
        {
            Table = table == null ? OpeningTable.CreateDefault() : table;
            if (wallet != null)
                Wallet = wallet;
            Chapter = 0;
            Employed = true;
            LiabilityBooks = false;
            ActiveBay = "";
            PendingPaper = "";
            if (Wallet != null)
                Wallet.Cash = Table.PocketCash;
            Employer = new Employer(Table, Tools);
            Employer.Employed = true;
            Employer.SeedPersonalFromStore();
            if (Jobs != null)
                Jobs.Offers.Clear();
        }

        public void OpenFieldBooks(Wallet wallet)
        {
            if (Employed && Employer != null && Employer.ClockedIn)
                ClockOut();
            Employed = false;
            Chapter = 1;
            LiabilityBooks = false;
            PendingPaper = "";
            if (Employer != null)
                Employer.Employed = false;
            Wallet target = wallet != null ? wallet : Wallet;
            if (target != null)
            {
                Wallet = target;
                Wallet.Cash = Economy.StartingCash;
            }
            if (Jobs != null)
                Jobs.RollOffers();
        }

        public bool ClockIn()
        {
            if (!Employed || Employer == null)
                return false;
            bool ok = Employer.ClockIn(GameMinute());
            if (ok)
                Note("Clocked in at " + DealerName() + ".");
            return ok;
        }

        public void ClockOut()
        {
            if (Employer == null || !Employer.ClockedIn)
                return;
            Employer.ClockOut(GameMinute());
            Note("Clocked out.");
        }

        public bool ToggleClock()
        {
            if (!Employed)
            {
                Note("You don't work at " + DealerName() + " anymore.");
                return false;
            }
            if (Employer != null && Employer.ClockedIn)
            {
                ClockOut();
                return true;
            }
            return ClockIn();
        }

        public bool GiveShopTicket(string fault)
        {
            if (!Employed)
            {
                Note("You don't work at " + DealerName() + " anymore.");
                return false;
            }
            if (Employer == null || !Employer.ClockedIn)
            {
                Note("Clock in first.");
                return false;
            }
            if (Jobs == null || Catalog == null || Wallet == null)
                return false;
            if (Jobs.Active != null && Jobs.Phase != "none" && Jobs.Phase != "invoice")
            {
                Note("Finish the bay ticket first.");
                return false;
            }
            if (fault != "hose" && fault != "starter")
                fault = "hose";
            string bay = _nextBayIsTwo ? "Bay2" : "Bay1";
            _nextBayIsTwo = !_nextBayIsTwo;
            JobOffer offer = JobBoard.MakeOffer(Catalog.Find(fault), DealerName(), Wallet);
            offer.ShopTicket = true;
            offer.Customer = DealerName();
            offer.Site = bay;
            Jobs.Offers = new List<JobOffer> { offer };
            if (!Jobs.Accept(0))
            {
                _nextBayIsTwo = !_nextBayIsTwo;
                return false;
            }
            ActiveBay = bay;
            return true;
        }

        public StartupCosts.StartupReport StartupReport()
        {
            OpeningTable book = Table != null ? Table : OpeningTable.CreateDefault();
            IEnumerable<string> owned = Employer == null ? new List<string>() : Employer.PersonalIds();
            int cash = Wallet == null ? 0 : Wallet.Cash;
            return StartupCosts.Evaluate(book, OwnsWorkTruck, owned, cash, HasOpenTicket());
        }

        public bool GoIndependent()
        {
            if (!Employed || Wallet == null)
                return false;
            StartupCosts.StartupReport report = StartupReport();
            if (!report.Ready)
            {
                Note("You can't open the company yet.");
                return false;
            }
            if (Employer != null && Employer.ClockedIn)
                ClockOut();
            OpeningTable book = Table != null ? Table : OpeningTable.CreateDefault();
            Ledger.CloseMonth();
            List<StartupCosts.ChargeLine> lines = StartupCosts.ChargeLines(book);
            for (int i = 0; i < lines.Count; i++)
                Ledger.AddExpense(lines[i].Label, lines[i].Amount);
            Wallet.Cash -= StartupCosts.ChargeTotal(book);
            StockStartupParts(book);
            if (Employer == null)
                Employer = new Employer(book, Tools);
            Employer.Employed = false;
            Employer.PrepaidGl = 1;
            Employer.PrepaidTruck = 1;
            Employer.PrepaidPhone = 1;
            Employed = false;
            Chapter = 1;
            LiabilityBooks = true;
            ActiveBay = "";
            if (Jobs != null && (Jobs.Active == null || Jobs.Phase == "none"))
                Jobs.RollOffers();
            Note("You left " + book.DealerName + ". The company is yours.");
            return true;
        }

        public bool HasOpenTicket()
        {
            return Jobs != null && Jobs.Active != null && Jobs.Phase != "none";
        }

        int IndependentBill()
        {
            if (!LiabilityBooks || Employer == null)
                return Ledger.MonthBills(OwnsWorkTruck);
            OpeningTable book = Table != null ? Table : OpeningTable.CreateDefault();
            bool skipTruck = Employer.TakePrepaidTruck();
            bool skipPhone = Employer.TakePrepaidPhone();
            bool skipGl = Employer.TakePrepaidGl();
            return Ledger.MonthBills(OwnsWorkTruck, skipTruck, skipPhone, skipGl, book.GeneralLiabilityMonth);
        }

        void StockStartupParts(OpeningTable book)
        {
            foreach (KeyValuePair<string, int> pair in book.StartingParts)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0)
                    continue;
                int have;
                Purchased.TryGetValue(pair.Key, out have);
                Purchased[pair.Key] = have + pair.Value;
                if (Jobs != null && (pair.Key == "hose" || pair.Key == "starter"))
                {
                    Jobs.Stock[pair.Key] = pair.Value;
                    StockIsReal = true;
                }
            }
        }

        int GameMinute()
        {
            if (Clock == null)
                return Economy.DayStartMinutes;
            return (int)Math.Floor(Clock.Minutes);
        }

        void PostBoard()
        {
            if (Jobs == null || Rng == null)
                return;
            Roll rolled = RollRequests(Rng.Range(2, 4));
            Jobs.Offers = rolled.Won;
            for (int i = 0; i < rolled.Lost.Count; i++)
                PushNotice(rolled.Lost[i]);
        }

        JobOffer OfferFor(Customers.Row row, string fault)
        {
            if (fault == "pm")
            {
                double hours = Economy.JobHours["pm"];
                int labor = (int)Math.Round(hours * Wallet.LaborRate, MidpointRounding.AwayFromZero);
                return new JobOffer
                {
                    Fault = "pm",
                    Customer = row.Name,
                    Site = row.Site,
                    Symptom = "scheduled PM",
                    NeedsCrane = false,
                    Part = "",
                    PartCost = 0,
                    Title = "PM inspection",
                    Estimate = Wallet.ServiceCallFee + labor + Economy.FieldSuppliesFee,
                    InspectOnly = true,
                    ReturnVisits = 0,
                    Hours = "pm",
                };
            }
            JobOffer offer = JobBoard.MakeOffer(Catalog.Find(fault), row.Name, Wallet);
            offer.Site = row.Site;
            offer.InspectOnly = false;
            offer.ReturnVisits = 0;
            return offer;
        }

        string RollFault(Customers.Row row)
        {
            if (Rng.Value() < Economy.PmJobShare && row.PmMonths > 0)
                return "pm";
            string[] types = Economy.RepairTypesByFrequency;
            var bag = new List<string>();
            for (int i = 0; i < types.Length; i++)
            {
                string fault = "hose";
                if (types[i] == "starter_alternator")
                    fault = "starter";
                else if (types[i] == "battery")
                    fault = "battery";
                int copies = types.Length - i;
                for (int n = 0; n < copies; n++)
                    bag.Add(fault);
            }
            if (bag.Count == 0)
                return "hose";
            return bag[Rng.Below(bag.Count)];
        }

        void Satisfy(string customerName, int amount)
        {
            for (int i = 0; i < Customers.Rows.Count; i++)
            {
                Customers.Row row = Customers.Rows[i];
                if (row.Left || row.Name != customerName)
                    continue;
                row.Satisfaction = Math.Min(100, row.Satisfaction + amount);
                return;
            }
        }

        ChapterSave.StockSave StockSave()
        {
            var stock = new ChapterSave.StockSave();
            if (Jobs == null)
                return stock;
            int hose;
            int starter;
            Jobs.Stock.TryGetValue("hose", out hose);
            Jobs.Stock.TryGetValue("starter", out starter);
            stock.Hose = hose;
            stock.Starter = starter;
            return stock;
        }

        void PushNotice(string text)
        {
            Notices.Add(text ?? "");
            while (Notices.Count > NoticeCap)
                Notices.RemoveAt(0);
        }

        static string PartLabel(string partId)
        {
            if (partId == "hose")
                return "Hydraulic hose";
            if (partId == "starter")
                return "Starter";
            if (partId == "battery")
                return "Battery";
            return partId ?? "";
        }

        static string Join(List<string> parts)
        {
            string text = "";
            for (int i = 0; i < parts.Count; i++)
            {
                if (text.Length > 0)
                    text += "\n";
                text += parts[i];
            }
            return text;
        }

        public sealed class Roll
        {
            public readonly List<JobOffer> Won = new List<JobOffer>();
            public readonly List<string> Lost = new List<string>();
        }
    }
}
