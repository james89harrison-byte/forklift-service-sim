using System.Collections.Generic;

namespace Forklift.Core
{
    /// One month of income and expenses. Cash moves in the office, not here. Port of ledger.gd.
    public sealed class Ledger
    {
        public int Income;
        public int Expenses;
        public int CardPending;
        public readonly FuelMeter Fuel;
        public readonly List<Line> Lines = new List<Line>();

        public Ledger()
            : this(null)
        {
        }

        public Ledger(FuelMeter fuel)
        {
            Fuel = fuel == null ? new FuelMeter() : fuel;
        }

        public void AddIncome(string label, int amount)
        {
            if (amount == 0)
                return;
            Income += amount;
            Lines.Add(new Line { Label = label ?? "", Amount = amount });
        }

        public void AddExpense(string label, int amount)
        {
            if (amount <= 0)
                return;
            Expenses += amount;
            Lines.Add(new Line { Label = label ?? "", Amount = -amount });
        }

        public void AddTravel(bool diesel, double meters)
        {
            Fuel.AddTravel(diesel, meters);
        }

        public int SettleFuel()
        {
            int cost = Fuel.Settle();
            if (cost > 0)
                AddExpense("Fuel", cost);
            return cost;
        }

        public int MonthBills(bool ownsWorkTruck)
        {
            return MonthBills(ownsWorkTruck, false, false, true, 0);
        }

        /// skipGl defaults through the one-argument call so Chapter 1 books stay storage, insurance, and phone.
        /// generalLiability is the Chapter 0 liability bill, charged only when the company has opened and the month is not prepaid.
        public int MonthBills(bool ownsWorkTruck, bool skipTruckInsurance, bool skipPhone, bool skipGl, int generalLiability)
        {
            int total = Economy.StorageRentMonth;
            AddExpense("Storage rent", Economy.StorageRentMonth);
            if (ownsWorkTruck && !skipTruckInsurance)
            {
                AddExpense("Insurance", Economy.StartupInsuranceMonth);
                total += Economy.StartupInsuranceMonth;
            }
            if (ownsWorkTruck && !skipPhone)
            {
                AddExpense("Phone", Economy.StartupPhoneMonth);
                total += Economy.StartupPhoneMonth;
            }
            if (!skipGl && generalLiability > 0)
            {
                AddExpense("General liability", generalLiability);
                total += generalLiability;
            }
            int fee = CardPending;
            CardPending = 0;
            if (fee > 0)
            {
                AddExpense("Card processing", fee);
                total += fee;
            }
            return total;
        }

        public int Profit()
        {
            return Income - Expenses;
        }

        public void CloseMonth()
        {
            Income = 0;
            Expenses = 0;
            Lines.Clear();
        }

        public sealed class Line
        {
            public string Label;
            public int Amount;
        }
    }
}
