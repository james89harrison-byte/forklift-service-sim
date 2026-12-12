using System.Collections.Generic;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// chapter1.json. Keys match the Godot office save.
    public sealed class ChapterSave
    {
        [JsonProperty("cash")] public int Cash;
        [JsonProperty("day")] public int Day;
        [JsonProperty("minutes")] public double Minutes;
        [JsonProperty("labor_rate")] public int LaborRate;
        [JsonProperty("service_call")] public int ServiceCall;
        [JsonProperty("travel_rate")] public int TravelRate;
        [JsonProperty("reputation")] public int Reputation;
        [JsonProperty("pickup")] public bool Pickup;
        [JsonProperty("service_truck")] public bool ServiceTruck;
        [JsonProperty("stock")] public StockSave Stock;
        [JsonProperty("purchased")] public Dictionary<string, int> Purchased;
        [JsonProperty("stock_is_real")] public bool StockIsReal;
        [JsonProperty("customers")] public List<CustomerSave> Customers;
        [JsonProperty("tools")] public List<string> Tools;
        [JsonProperty("tool_items")] public List<string> ToolItems;
        [JsonProperty("days_in_red")] public int DaysInRed;
        [JsonProperty("lot_bought")] public bool LotBought;
        [JsonProperty("chapter_complete")] public bool ChapterComplete;
        [JsonProperty("card_pending")] public int CardPending;
        [JsonProperty("income")] public int Income;
        [JsonProperty("expenses")] public int Expenses;

        public static string Write(ChapterSave save)
        {
            return JsonConvert.SerializeObject(save);
        }

        public static ChapterSave Read(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;
            return JsonConvert.DeserializeObject<ChapterSave>(json);
        }

        public sealed class StockSave
        {
            [JsonProperty("hose")] public int Hose;
            [JsonProperty("starter")] public int Starter;
        }

        public sealed class CustomerSave
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("satisfaction")] public int Satisfaction;
            [JsonProperty("left")] public bool Left;
            [JsonProperty("pm_due")] public bool PmDue;
            [JsonProperty("months_left")] public int MonthsLeft;
            [JsonProperty("seen_labor")] public int SeenLabor;
            [JsonProperty("seen_call")] public int SeenCall;
            [JsonProperty("seen_travel")] public int SeenTravel;
        }
    }
}
