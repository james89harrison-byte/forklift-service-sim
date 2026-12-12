using System.Collections.Generic;

namespace Forklift.Core
{
    /// Eight fictional accounts. Every site id is "site" until more lots exist. Port of customers.gd.
    public sealed class Customers
    {
        public const int PickupBonus = 15;
        public const int WorkTruckBonus = 40;

        public readonly List<Row> Rows = new List<Row>();

        public Customers()
        {
            Add("hale", "Hale Cold Storage", 0.55, 70, 3, 4);
            Add("kettle", "Red Kettle Foods", 0.35, 55, 0, 3);
            Add("oak", "Oak Street Lumber", 0.80, 75, 6, 5);
            Add("carton", "Bright Carton Co.", 0.25, 40, 0, 3);
            Add("pier", "North Pier Warehouse", 0.60, 65, 3, 4);
            Add("mesa", "Little Mesa Grocers", 0.45, 60, 0, 2);
            Add("lantern", "Paper Lantern Printing", 0.70, 72, 6, 4);
            Add("tile", "West Bend Tile", 0.30, 45, 0, 3);
        }

        public Row ById(string id)
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                if (Rows[i].Id == id)
                    return Rows[i];
            }
            return null;
        }

        public List<Row> Active()
        {
            var list = new List<Row>();
            for (int i = 0; i < Rows.Count; i++)
            {
                if (!Rows[i].Left)
                    list.Add(Rows[i]);
            }
            return list;
        }

        public void OnMonth()
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                Row row = Rows[i];
                if (row.Left || row.PmMonths <= 0)
                    continue;
                row.MonthsLeft -= 1;
                if (row.MonthsLeft <= 0)
                {
                    row.PmDue = true;
                    row.MonthsLeft = row.PmMonths;
                }
            }
        }

        public List<Row> TakeDue()
        {
            var due = new List<Row>();
            for (int i = 0; i < Rows.Count; i++)
            {
                Row row = Rows[i];
                if (row.Left || !row.PmDue)
                    continue;
                due.Add(row);
                row.PmDue = false;
            }
            return due;
        }

        public List<Note> OnRates(int labor, int callFee, int travel, int reputation, bool hasPickup, bool hasWorkTruck)
        {
            int laborCap = JustifiedLabor(reputation, hasPickup, hasWorkTruck);
            int callCap = Along(Economy.StartingServiceCall, Economy.EstablishedServiceCall, laborCap);
            int travelCap = Along(Economy.StartingTravelRate, Economy.EstablishedTravelRate, laborCap);
            var notes = new List<Note>();
            for (int i = 0; i < Rows.Count; i++)
            {
                Row row = Rows[i];
                if (row.Left)
                    continue;
                bool over = false;
                if (Jumped(row.SeenLabor, labor) && labor > laborCap)
                    over = true;
                if (Jumped(row.SeenCall, callFee) && callFee > callCap)
                    over = true;
                if (Jumped(row.SeenTravel, travel) && travel > travelCap)
                    over = true;
                row.SeenLabor = labor;
                row.SeenCall = callFee;
                row.SeenTravel = travel;
                if (!over)
                    continue;
                int loss = 20 + (int)((1.0 - row.Tolerance) * 30.0);
                row.Satisfaction -= loss;
                notes.Add(new Note { Text = row.Name + " complained about the rate jump.", Left = false, Rep = 0 });
                if (row.Satisfaction <= Economy.SatisfactionLeave)
                {
                    row.Left = true;
                    row.Satisfaction = 0;
                    notes.Add(new Note
                    {
                        Text = row.Name + " left for another shop.",
                        Left = true,
                        Rep = row.Rep,
                    });
                }
            }
            return notes;
        }

        public int JustifiedLabor(int reputation, bool hasPickup, bool hasWorkTruck)
        {
            int bonus = 0;
            if (hasWorkTruck)
                bonus = WorkTruckBonus;
            else if (hasPickup)
                bonus = PickupBonus;
            return Economy.StartingLaborRate + (int)(reputation * 0.5) + bonus;
        }

        public List<ChapterSave.CustomerSave> ToSave()
        {
            var saved = new List<ChapterSave.CustomerSave>();
            for (int i = 0; i < Rows.Count; i++)
            {
                Row row = Rows[i];
                saved.Add(new ChapterSave.CustomerSave
                {
                    Id = row.Id,
                    Satisfaction = row.Satisfaction,
                    Left = row.Left,
                    PmDue = row.PmDue,
                    MonthsLeft = row.MonthsLeft,
                    SeenLabor = row.SeenLabor,
                    SeenCall = row.SeenCall,
                    SeenTravel = row.SeenTravel,
                });
            }
            return saved;
        }

        public void LoadRows(IList<ChapterSave.CustomerSave> saved)
        {
            if (saved == null)
                return;
            for (int i = 0; i < saved.Count; i++)
            {
                ChapterSave.CustomerSave item = saved[i];
                if (item == null)
                    continue;
                for (int r = 0; r < Rows.Count; r++)
                {
                    Row row = Rows[r];
                    if (row.Id != item.Id)
                        continue;
                    row.Satisfaction = item.Satisfaction;
                    row.Left = item.Left;
                    row.PmDue = item.PmDue;
                    row.MonthsLeft = item.MonthsLeft;
                    row.SeenLabor = item.SeenLabor;
                    row.SeenCall = item.SeenCall;
                    row.SeenTravel = item.SeenTravel;
                }
            }
        }

        void Add(string id, string name, double tolerance, int satisfaction, int pmMonths, int rep)
        {
            Rows.Add(new Row
            {
                Id = id,
                Name = name,
                Site = "site",
                Tolerance = tolerance,
                Satisfaction = satisfaction,
                PmMonths = pmMonths,
                Rep = rep,
                MonthsLeft = pmMonths,
                SeenLabor = Economy.StartingLaborRate,
                SeenCall = Economy.StartingServiceCall,
                SeenTravel = Economy.StartingTravelRate,
            });
        }

        static bool Jumped(int oldRate, int newRate)
        {
            if (newRate <= oldRate || oldRate <= 0)
                return false;
            return (double)(newRate - oldRate) / oldRate > Economy.RateJumpFraction;
        }

        static int Along(int startRate, int established, int laborCap)
        {
            int span = Economy.EstablishedLaborRate - Economy.StartingLaborRate;
            double t = (double)(laborCap - Economy.StartingLaborRate) / span;
            if (t < 0.0)
                t = 0.0;
            if (t > 1.5)
                t = 1.5;
            return startRate + (int)((established - startRate) * t);
        }

        public sealed class Row
        {
            public string Id;
            public string Name;
            public string Site;
            public double Tolerance;
            public int Satisfaction;
            public int PmMonths;
            public int Rep;
            public int MonthsLeft;
            public bool PmDue;
            public bool Left;
            public int SeenLabor;
            public int SeenCall;
            public int SeenTravel;
        }

        public sealed class Note
        {
            public string Text;
            public bool Left;
            public int Rep;
        }
    }
}
