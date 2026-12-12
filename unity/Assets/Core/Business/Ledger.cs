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
            int total = Economy.StorageRentMonth;
            AddExpense("Storage rent", Economy.StorageRentMonth);
            if (ownsWorkTruck)
            {
                AddExpense("Insurance", Economy.StartupInsuranceMonth);
                AddExpense("Phone", Economy.StartupPhoneMonth);
                total += Economy.StartupInsuranceMonth + Economy.StartupPhoneMonth;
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
