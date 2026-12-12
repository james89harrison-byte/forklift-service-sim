using System;
using System.Globalization;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// Hourly pay. Gross is wage times hours on the clock. A shop ticket is not a flat rate.
    public static class Paycheck
    {
        public static PaycheckStub Build(int minutes, int wagePerHour, int withholdingPercent)
        {
            int mins = minutes < 0 ? 0 : minutes;
            int wage = wagePerHour < 0 ? 0 : wagePerHour;
            int percent = withholdingPercent < 0 ? 0 : withholdingPercent;
            int gross = Round(mins / 60.0 * wage);
            int tax = Round(gross * (percent / 100.0));
            if (tax > gross)
                tax = gross;
            if (tax < 0)
                tax = 0;
            return new PaycheckStub
            {
                Minutes = mins,
                Hours = mins / 60.0,
                Wage = wage,
                Percent = percent,
                Gross = gross,
                Withholding = tax,
                Net = gross - tax,
            };
        }

        public static string FormatText(PaycheckStub stub, string dealerName)
        {
            if (stub == null)
                stub = new PaycheckStub();
            string dealer = string.IsNullOrEmpty(dealerName) ? "Dealer" : dealerName;
            string body = dealer + "\nPaycheck\n\n";
            body += "Pay is hourly. A shop ticket is not a flat rate.\n\n";
            body += "Hours worked                 " + stub.Hours.ToString("0.0", CultureInfo.InvariantCulture) + "\n";
            body += "Hourly wage                  " + Economy.Money(stub.Wage) + "\n";
            body += "Gross                        " + Economy.Money(stub.Gross) + "\n";
            body += "Tax and withholding (" + stub.Percent.ToString(CultureInfo.InvariantCulture) + "%)   " + Economy.Money(-stub.Withholding) + "\n";
            body += "Net pay                      " + Economy.Money(stub.Net) + "\n\n";
            body += "Living expenses\n";
            body += "Rent                         " + Economy.Money(-stub.Rent) + "\n";
            body += "Food                         " + Economy.Money(-stub.Food) + "\n";
            body += "Phone                        " + Economy.Money(-stub.Phone) + "\n";
            body += "Living total                 " + Economy.Money(-stub.Living) + "\n\n";
            body += "Cash this week               " + Economy.Money(stub.CashChange) + "\n";
            return body;
        }

        static int Round(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }

    public sealed class PaycheckStub
    {
        [JsonProperty("minutes")] public int Minutes;
        [JsonProperty("hours")] public double Hours;
        [JsonProperty("wage")] public int Wage;
        [JsonProperty("percent")] public int Percent;
        [JsonProperty("gross")] public int Gross;
        [JsonProperty("withholding")] public int Withholding;
        [JsonProperty("net")] public int Net;
        [JsonProperty("rent")] public int Rent;
        [JsonProperty("food")] public int Food;
        [JsonProperty("phone")] public int Phone;
        [JsonProperty("living")] public int Living;
        [JsonProperty("cash_change")] public int CashChange;
    }
}
