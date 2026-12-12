using System.Globalization;
using System.Text;

namespace Forklift.Core
{
    /// One quote, and the invoice panel body. Port of Economy.quote plus job_loop.gd _show_invoice.
    public sealed class Invoice
    {
        public double LaborHours;
        public int Labor;
        public int Travel;
        public int Crane;
        public double CraneHours;
        public int Parts;
        public int PartsCost;
        public int Supplies;
        public int ServiceCall;
        public int Total;
        public int Profit;

        public string PanelBody(string customer, string title, int returnVisits)
        {
            string labels;
            string amounts;
            WriteColumns(customer, title, returnVisits, out labels, out amounts);
            var body = new StringBuilder();
            string[] left = labels.Split('\n');
            string[] right = amounts.Split('\n');
            int rows = left.Length > right.Length ? left.Length : right.Length;
            for (int i = 0; i < rows; i++)
            {
                if (i > 0)
                    body.Append('\n');
                string label = i < left.Length ? left[i] : "";
                string amount = i < right.Length ? right[i] : "";
                body.Append(label);
                if (amount.Length > 0)
                {
                    body.Append("  ");
                    body.Append(amount);
                }
            }
            return body.ToString();
        }

        /// Matching lines for a left label column and a right amount column.
        public void WriteColumns(string customer, string title, int returnVisits, out string labels, out string amounts)
        {
            string callLabel = "Service call";
            if (returnVisits > 0)
                callLabel = "Service call x" + (1 + returnVisits).ToString(CultureInfo.InvariantCulture);
            var left = new StringBuilder();
            var right = new StringBuilder();
            AddRow(left, right, customer == null ? "" : customer, "");
            AddRow(left, right, callLabel, Economy.Money(ServiceCall));
            AddRow(left, right, "Labor " + LaborHours.ToString("0.00", CultureInfo.InvariantCulture) + " hr", Economy.Money(Labor));
            AddRow(left, right, "Travel", Economy.Money(Travel));
            AddRow(left, right, "Field supplies", Economy.Money(Supplies));
            AddRow(left, right, title == null ? "" : title, Economy.Money(Parts));
            if (Crane > 0)
                AddRow(left, right, "Crane " + CraneHours.ToString("0.00", CultureInfo.InvariantCulture) + " hr", Economy.Money(Crane));
            AddRow(left, right, "", "");
            AddRow(left, right, "Total", Economy.Money(Total));
            AddRow(left, right, "Parts cost", Economy.Money(PartsCost));
            AddRow(left, right, "Profit", Economy.Money(Profit));
            AddRow(left, right, "", "");
            AddRow(left, right, "The parts cost was already paid from truck stock.", "");
            AddRow(left, right, "E or Esc closes.", "");
            labels = left.ToString();
            amounts = right.ToString();
        }

        static void AddRow(StringBuilder left, StringBuilder right, string label, string amount)
        {
            if (left.Length > 0)
            {
                left.Append('\n');
                right.Append('\n');
            }
            left.Append(label);
            right.Append(amount == null ? "" : amount);
        }
    }
}
