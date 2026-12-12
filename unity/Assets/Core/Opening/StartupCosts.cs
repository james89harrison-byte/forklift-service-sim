using System.Collections.Generic;

namespace Forklift.Core
{
    /// What it costs to leave the dealer and open the company. The cushion is kept. It is not a fee.
    public static class StartupCosts
    {
        public static int PartsCharge(OpeningTable table)
        {
            if (table == null)
                return 0;
            int total = table.PartsSupplies;
            foreach (KeyValuePair<string, int> pair in table.StartingParts)
            {
                if (pair.Value <= 0 || string.IsNullOrEmpty(pair.Key))
                    continue;
                total += Economy.PartCost(pair.Key) * pair.Value;
            }
            return total;
        }

        public static List<ChargeLine> ChargeLines(OpeningTable table)
        {
            var lines = new List<ChargeLine>();
            if (table == null)
                return lines;
            lines.Add(Line("filing", "Business filing and license", table.Startup.FilingAndLicense));
            lines.Add(Line("gl", "General liability insurance down payment", table.Startup.GlDownPayment));
            lines.Add(Line("truck_insurance", "Commercial truck insurance down payment", table.Startup.TruckInsuranceDownPayment));
            lines.Add(Line("phone", "Business phone line", table.Startup.PhoneLine));
            lines.Add(Line("parts", "Starting parts stock", PartsCharge(table)));
            return lines;
        }

        public static int ChargeTotal(OpeningTable table)
        {
            List<ChargeLine> lines = ChargeLines(table);
            int total = 0;
            for (int i = 0; i < lines.Count; i++)
                total += lines[i].Amount;
            return total;
        }

        public static int Cushion(OpeningTable table)
        {
            if (table == null)
                return 0;
            return table.Startup.CashCushion;
        }

        public static int CashRequired(OpeningTable table)
        {
            return ChargeTotal(table) + Cushion(table);
        }

        public static List<string> MissingTools(OpeningTable table, IEnumerable<string> ownedTools)
        {
            var missing = new List<string>();
            if (table == null)
                return missing;
            var owned = new Dictionary<string, bool>();
            if (ownedTools != null)
            {
                foreach (string id in ownedTools)
                {
                    if (!string.IsNullOrEmpty(id))
                        owned[id] = true;
                }
            }
            for (int i = 0; i < table.MinimumTools.Count; i++)
            {
                string id = table.MinimumTools[i] ?? "";
                bool has;
                if (id != "" && (!owned.TryGetValue(id, out has) || !has))
                    missing.Add(id);
            }
            return missing;
        }

        public static StartupReport Evaluate(OpeningTable table, bool ownsServiceTruck, IEnumerable<string> ownedTools, int cash, bool hasOpenTicket)
        {
            List<string> missing = MissingTools(table, ownedTools);
            int charges = ChargeTotal(table);
            int cushion = Cushion(table);
            int need = charges + cushion;
            var reasons = new List<string>();
            if (!ownsServiceTruck)
                reasons.Add("service truck");
            if (missing.Count > 0)
                reasons.Add("tools");
            if (cash < need)
                reasons.Add("cash");
            if (hasOpenTicket)
                reasons.Add("open bay ticket");
            return new StartupReport
            {
                Ready = reasons.Count == 0,
                Reasons = reasons,
                MissingTools = missing,
                Charges = charges,
                Cushion = cushion,
                CashRequired = need,
                Cash = cash,
                OwnsServiceTruck = ownsServiceTruck,
                OpenTicket = hasOpenTicket,
            };
        }

        public static string FormatScreenText(OpeningTable table, StartupReport report)
        {
            if (table == null)
                table = OpeningTable.CreateDefault();
            if (report == null)
                report = Evaluate(table, false, null, 0, false);
            string body = "Start your business\n";
            body += "Leave " + table.DealerName + " and open the company.\n\n";
            List<ChargeLine> lines = ChargeLines(table);
            for (int i = 0; i < lines.Count; i++)
                body += lines[i].Label + "    " + Economy.Money(lines[i].Amount) + "\n";
            body += "Recommended cash cushion (kept)    " + Economy.Money(report.Cushion) + "\n\n";
            body += "Charges " + Economy.Money(report.Charges);
            body += "    You need " + Economy.Money(report.CashRequired);
            body += "    Your cash " + Economy.Money(report.Cash) + "\n";
            body += report.OwnsServiceTruck ? "Service truck: owned\n" : "Service truck: not yet\n";
            if (report.MissingTools == null || report.MissingTools.Count == 0)
                body += "Minimum tool set: owned\n";
            else
            {
                string names = "";
                for (int i = 0; i < report.MissingTools.Count; i++)
                {
                    if (i > 0)
                        names += ", ";
                    names += ToolLabel(report.MissingTools[i]);
                }
                body += "Tools still to buy: " + names + "\n";
            }
            if (report.OpenTicket)
                body += "Finish the bay ticket first.\n";
            body += "\nThe dealer bench covers basic tools only while you are clocked in. Specialty tools have to be yours.\n";
            if (report.Ready)
                body += "Open the company when you are ready. E quits the dealer job.\n";
            else
                body += "Locked until you own the service truck, the tool set, and this cash.\n";
            return body;
        }

        static ChargeLine Line(string id, string label, int amount)
        {
            return new ChargeLine { Id = id, Label = label, Amount = amount };
        }

        static string ToolLabel(string id)
        {
            switch (id)
            {
                case "ratchet": return "Ratchet";
                case "multimeter": return "Multimeter";
                case "torque_wrench": return "Torque wrench";
                case "hyd_gauge": return "Hydraulic gauge";
                case "drain_pan": return "Drain pan";
                default: return id ?? "";
            }
        }

        public sealed class ChargeLine
        {
            public string Id;
            public string Label;
            public int Amount;
        }

        public sealed class StartupReport
        {
            public bool Ready;
            public List<string> Reasons = new List<string>();
            public List<string> MissingTools = new List<string>();
            public int Charges;
            public int Cushion;
            public int CashRequired;
            public int Cash;
            public bool OwnsServiceTruck;
            public bool OpenTicket;
        }
    }
}
