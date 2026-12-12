using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Forklift.Core
{
    /// Chapter 0 numbers from employer/opening.json. CreateDefault matches that file for tests with no disk.
    public sealed class OpeningTable
    {
        public string DealerName = "Pellam Lift";
        public int PocketCash;
        public int WagePerHour = 30;
        public int WithholdingPercent = 22;
        public LivingCost Living = new LivingCost();
        public List<string> BenchTools = new List<string>();
        public List<string> SpecialtyTools = new List<string>();
        public List<string> MinimumTools = new List<string>();
        public StartupFee Startup = new StartupFee();
        public MonthlyBill Monthly = new MonthlyBill();
        public Dictionary<string, int> StartingParts = new Dictionary<string, int>();
        public int PartsSupplies = 150;

        public int LivingTotal
        {
            get { return Living.Rent + Living.Food + Living.Phone; }
        }

        public int GeneralLiabilityMonth
        {
            get { return Monthly.GeneralLiability; }
        }

        public int TruckInsuranceMonth
        {
            get { return Monthly.TruckInsurance; }
        }

        public int BusinessPhoneMonth
        {
            get { return Monthly.BusinessPhone; }
        }

        public static OpeningTable CreateDefault()
        {
            var table = new OpeningTable();
            table.DealerName = "Pellam Lift";
            table.PocketCash = 0;
            table.WagePerHour = 30;
            table.WithholdingPercent = 22;
            table.Living = new LivingCost { Rent = 240, Food = 110, Phone = 20 };
            table.BenchTools = new List<string> { "hand_tools", "ratchet", "drain_pan", "grease_gun", "multimeter" };
            table.SpecialtyTools = new List<string>
            {
                "torque_wrench", "hyd_gauge", "code_reader", "impact", "jack", "hose_crimper",
                "battery_beam", "chain_gauge", "lpg_detector", "brake_gauge", "tire_press",
            };
            table.MinimumTools = new List<string> { "ratchet", "multimeter", "torque_wrench", "hyd_gauge", "drain_pan" };
            table.Startup = new StartupFee
            {
                FilingAndLicense = 500,
                GlDownPayment = 100,
                TruckInsuranceDownPayment = 250,
                PhoneLine = 80,
                CashCushion = 2000,
            };
            table.Monthly = new MonthlyBill
            {
                GeneralLiability = 100,
                TruckInsurance = 250,
                BusinessPhone = 80,
            };
            table.StartingParts = new Dictionary<string, int>
            {
                { "hose", 4 },
                { "starter", 1 },
                { "seal_kit", 2 },
            };
            table.PartsSupplies = 150;
            return table;
        }

        public static OpeningTable Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
                throw new ArgumentException("Opening table is empty");
            JObject obj = JObject.Parse(json);
            var table = new OpeningTable();
            table.DealerName = StringOf(obj, "dealer_name", "Pellam Lift");
            table.PocketCash = IntOf(obj, "pocket_cash");
            table.WagePerHour = IntOf(obj, "wage_per_hour");
            table.WithholdingPercent = IntOf(obj, "withholding_percent");
            table.Living = ReadLiving(obj["living"] as JObject);
            table.BenchTools = ReadStrings(obj["bench_tools"] as JArray);
            table.SpecialtyTools = ReadStrings(obj["specialty_tools"] as JArray);
            table.MinimumTools = ReadStrings(obj["minimum_tools"] as JArray);
            table.Startup = ReadStartup(obj["startup"] as JObject);
            table.Monthly = ReadMonthly(obj["monthly"] as JObject);
            table.StartingParts = ReadParts(obj["starting_parts"] as JObject);
            table.PartsSupplies = IntOf(obj, "parts_supplies");
            return table;
        }

        static LivingCost ReadLiving(JObject row)
        {
            var living = new LivingCost();
            if (row == null)
                return living;
            living.Rent = IntOf(row, "rent");
            living.Food = IntOf(row, "food");
            living.Phone = IntOf(row, "phone");
            return living;
        }

        static StartupFee ReadStartup(JObject row)
        {
            var fee = new StartupFee();
            if (row == null)
                return fee;
            fee.FilingAndLicense = IntOf(row, "filing_and_license");
            fee.GlDownPayment = IntOf(row, "gl_down_payment");
            fee.TruckInsuranceDownPayment = IntOf(row, "truck_insurance_down_payment");
            fee.PhoneLine = IntOf(row, "phone_line");
            fee.CashCushion = IntOf(row, "cash_cushion");
            return fee;
        }

        static MonthlyBill ReadMonthly(JObject row)
        {
            var bill = new MonthlyBill();
            if (row == null)
                return bill;
            bill.GeneralLiability = IntOf(row, "general_liability");
            bill.TruckInsurance = IntOf(row, "truck_insurance");
            bill.BusinessPhone = IntOf(row, "business_phone");
            return bill;
        }

        static Dictionary<string, int> ReadParts(JObject row)
        {
            var parts = new Dictionary<string, int>();
            if (row == null)
                return parts;
            foreach (JProperty prop in row.Properties())
            {
                if (string.IsNullOrEmpty(prop.Name))
                    continue;
                parts[prop.Name] = prop.Value.Type == JTokenType.Integer ? prop.Value.Value<int>() : 0;
            }
            return parts;
        }

        static List<string> ReadStrings(JArray raw)
        {
            var ids = new List<string>();
            if (raw == null)
                return ids;
            for (int i = 0; i < raw.Count; i++)
            {
                string id = raw[i] == null ? "" : raw[i].ToString();
                if (id != "")
                    ids.Add(id);
            }
            return ids;
        }

        static int IntOf(JObject obj, string key)
        {
            if (obj == null)
                return 0;
            JToken token = obj[key];
            if (token == null || token.Type == JTokenType.Null)
                return 0;
            return token.Value<int>();
        }

        static string StringOf(JObject obj, string key, string fallback)
        {
            if (obj == null)
                return fallback;
            JToken token = obj[key];
            if (token == null || token.Type == JTokenType.Null)
                return fallback;
            string text = token.ToString();
            return string.IsNullOrEmpty(text) ? fallback : text;
        }

        public sealed class LivingCost
        {
            public int Rent;
            public int Food;
            public int Phone;
        }

        public sealed class StartupFee
        {
            public int FilingAndLicense;
            public int GlDownPayment;
            public int TruckInsuranceDownPayment;
            public int PhoneLine;
            public int CashCushion;
        }

        public sealed class MonthlyBill
        {
            public int GeneralLiability;
            public int TruckInsurance;
            public int BusinessPhone;
        }
    }
}
