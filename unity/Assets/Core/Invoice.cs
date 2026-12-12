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
            string callLabel = "Service call";
            if (returnVisits > 0)
                callLabel = "Service call x" + (1 + returnVisits).ToString(CultureInfo.InvariantCulture);
            var body = new StringBuilder();
            body.Append(customer);
            body.Append(string.Format(CultureInfo.InvariantCulture, "\n{0}          {1}", callLabel, Economy.Money(ServiceCall)));
            body.Append(string.Format(CultureInfo.InvariantCulture, "\nLabor {0:0.00} hr         {1}", LaborHours, Economy.Money(Labor)));
            body.Append(string.Format(CultureInfo.InvariantCulture, "\nTravel                {0}", Economy.Money(Travel)));
            body.Append(string.Format(CultureInfo.InvariantCulture, "\nField supplies        {0}", Economy.Money(Supplies)));
            body.Append(string.Format(CultureInfo.InvariantCulture, "\n{0}          {1}", title, Economy.Money(Parts)));
            if (Crane > 0)
                body.Append(string.Format(CultureInfo.InvariantCulture, "\nCrane {0:0.00} hr         {1}", CraneHours, Economy.Money(Crane)));
            body.Append(string.Format(CultureInfo.InvariantCulture, "\n\nTotal                 {0}", Economy.Money(Total)));
            body.Append(string.Format(CultureInfo.InvariantCulture, "\nParts cost            {0}", Economy.Money(PartsCost)));
            body.Append(string.Format(CultureInfo.InvariantCulture, "\nProfit                {0}", Economy.Money(Profit)));
            body.Append("\n\nThe parts cost was already paid from truck stock.");
            body.Append("\nE or Esc closes.");
            return body.ToString();
        }
    }
}
