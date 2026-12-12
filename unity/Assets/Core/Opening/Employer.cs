using System.Collections.Generic;

namespace Forklift.Core
{
    /// Chapter 0 time clock, weekly pay, and the dealer tool bench.
    /// Bench tools are loaned only while clocked in. Bought tools stay personal.
    public sealed class Employer
    {
        public readonly OpeningTable Table;
        public readonly ToolStore Tools;
        public bool Employed;
        public int WeekMinutes;
        public bool ClockedIn;
        public int ClockInAt;
        public int PrepaidGl;
        public int PrepaidTruck;
        public int PrepaidPhone;
        public PaycheckStub LastStub;

        readonly Dictionary<string, bool> _personal = new Dictionary<string, bool>();
        bool _benchOn;

        public Employer(OpeningTable table, ToolStore tools)
        {
            Table = table == null ? OpeningTable.CreateDefault() : table;
            Tools = tools;
        }

        public bool Owns(string toolId)
        {
            bool on;
            return toolId != null && _personal.TryGetValue(toolId, out on) && on;
        }

        public List<string> PersonalIds()
        {
            var ids = new List<string>();
            foreach (KeyValuePair<string, bool> pair in _personal)
            {
                if (pair.Value && pair.Key != "")
                    ids.Add(pair.Key);
            }
            ids.Sort(System.StringComparer.Ordinal);
            return ids;
        }

        public void SeedPersonalFromStore()
        {
            _personal.Clear();
            if (Tools == null)
                return;
            List<string> ids = Tools.OwnedIds();
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] != "")
                    _personal[ids[i]] = true;
            }
        }

        public void NoteBought(string itemId)
        {
            if (Tools == null || Tools.Catalog == null || string.IsNullOrEmpty(itemId))
                return;
            ToolCatalog.Offer item = Tools.Catalog.Find(itemId);
            if (item == null || item.Grants == null)
                return;
            for (int i = 0; i < item.Grants.Count; i++)
            {
                string gate = item.Grants[i] ?? "";
                if (gate != "")
                    _personal[gate] = true;
            }
        }

        public bool ClockIn(int gameMinute)
        {
            if (!Employed || ClockedIn)
                return false;
            ClockedIn = true;
            ClockInAt = gameMinute;
            LoanBench();
            return true;
        }

        public void ClockOut(int gameMinute)
        {
            if (!ClockedIn)
                return;
            int delta = gameMinute - ClockInAt;
            if (delta < 0)
                delta = 0;
            WeekMinutes += delta;
            ClockedIn = false;
            DropBench();
        }

        public PaycheckStub PayWeek(Wallet wallet, Ledger ledger, OpeningTable table)
        {
            OpeningTable book = table == null ? Table : table;
            PaycheckStub stub = Paycheck.Build(WeekMinutes, book.WagePerHour, book.WithholdingPercent);
            stub.Rent = book.Living.Rent;
            stub.Food = book.Living.Food;
            stub.Phone = book.Living.Phone;
            stub.Living = book.LivingTotal;
            stub.CashChange = stub.Net - stub.Living;
            if (ledger != null)
            {
                if (stub.Gross > 0)
                    ledger.AddIncome("Paycheck", stub.Gross);
                if (stub.Withholding > 0)
                    ledger.AddExpense("Tax and withholding", stub.Withholding);
                ledger.AddExpense("Rent", stub.Rent);
                ledger.AddExpense("Food", stub.Food);
                ledger.AddExpense("Personal phone", stub.Phone);
            }
            if (wallet != null)
                wallet.Cash += stub.CashChange;
            WeekMinutes = 0;
            LastStub = stub;
            return stub;
        }

        public bool TakePrepaidGl()
        {
            if (PrepaidGl <= 0)
                return false;
            PrepaidGl -= 1;
            return true;
        }

        public bool TakePrepaidTruck()
        {
            if (PrepaidTruck <= 0)
                return false;
            PrepaidTruck -= 1;
            return true;
        }

        public bool TakePrepaidPhone()
        {
            if (PrepaidPhone <= 0)
                return false;
            PrepaidPhone -= 1;
            return true;
        }

        public void Restore(
            IList<string> personalTools,
            int weekMinutes,
            bool clockedIn,
            int clockInAt,
            int prepaidGl,
            int prepaidTruck,
            int prepaidPhone,
            PaycheckStub lastStub)
        {
            _personal.Clear();
            if (personalTools != null)
            {
                for (int i = 0; i < personalTools.Count; i++)
                {
                    string id = personalTools[i] ?? "";
                    if (id != "")
                        _personal[id] = true;
                }
            }
            WeekMinutes = weekMinutes;
            ClockInAt = clockInAt;
            PrepaidGl = prepaidGl;
            PrepaidTruck = prepaidTruck;
            PrepaidPhone = prepaidPhone;
            LastStub = lastStub;
            ClockedIn = false;
            _benchOn = false;
            if (!Employed)
                return;
            ApplyPersonalInventory();
            if (clockedIn)
            {
                ClockedIn = true;
                LoanBench();
            }
        }

        public void LoanBench()
        {
            if (Tools == null)
                return;
            for (int i = 0; i < Table.BenchTools.Count; i++)
                Tools.AddTool(Table.BenchTools[i]);
            _benchOn = true;
        }

        public void DropBench()
        {
            if (!_benchOn)
                return;
            ApplyPersonalInventory();
            _benchOn = false;
        }

        void ApplyPersonalInventory()
        {
            if (Tools == null)
                return;
            List<string> items = Tools.OwnedItemIds();
            Tools.RestoreOwned(PersonalIds());
            Tools.RestoreItems(items);
        }
    }
}
