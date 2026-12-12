using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// Fictional store catalog. Item ids are what the cabinet marks owned. Grants are the repair gates.
    /// Port of the data in data/tools/catalog.json. Prices are checked against Economy.CatalogPrice.
    public sealed class ToolCatalog
    {
        public string Brand = "";
        public string BudgetName = "";
        public List<Piece> Pieces = new List<Piece>();
        public List<Step> Steps = new List<Step>();
        public List<Category> Categories = new List<Category>();
        public List<Offer> Items = new List<Offer>();

        readonly Dictionary<string, Offer> _byId = new Dictionary<string, Offer>();

        public static ToolCatalog Parse(string json)
        {
            if (json == null)
                throw new ArgumentException("Tool catalog did not parse");
            FileDto parsed = JsonConvert.DeserializeObject<FileDto>(json);
            if (parsed == null || parsed.Items == null)
                throw new ArgumentException("Tool catalog did not parse");
            var catalog = new ToolCatalog();
            catalog.Brand = parsed.Brand ?? "";
            catalog.BudgetName = parsed.BudgetName ?? "";
            catalog.Pieces = parsed.Pieces ?? new List<Piece>();
            catalog.Steps = parsed.Steps ?? new List<Step>();
            catalog.Categories = parsed.Categories ?? new List<Category>();
            for (int i = 0; i < parsed.Items.Count; i++)
            {
                Offer item = parsed.Items[i];
                if (item == null || string.IsNullOrEmpty(item.Id))
                    throw new ArgumentException("Catalog row is missing an id");
                if (item.Grants == null)
                    item.Grants = new List<string>();
                if (item.Provides == null)
                    item.Provides = new List<string>();
                int real = Economy.CatalogPrice(item.Id);
                if (item.Price != real)
                    throw new ArgumentException("Catalog price drift for " + item.Id + ": list " + item.Price + ", economy " + real);
                catalog.Items.Add(item);
                catalog._byId[item.Id] = item;
            }
            return catalog;
        }

        public bool Has(string itemId)
        {
            return itemId != null && _byId.ContainsKey(itemId);
        }

        public Offer Find(string itemId)
        {
            Offer item;
            if (itemId != null && _byId.TryGetValue(itemId, out item))
                return item;
            return null;
        }

        public sealed class Piece
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("name")] public string Name;
        }

        public sealed class Step
        {
            [JsonProperty("label")] public string Label;
            [JsonProperty("needs")] public List<string> Needs;
        }

        public sealed class Category
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("name")] public string Name;
        }

        public sealed class Offer
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("name")] public string Name;
            [JsonProperty("tier")] public string Tier;
            [JsonProperty("category")] public string Category;
            [JsonProperty("price")] public int Price;
            [JsonProperty("grants")] public List<string> Grants;
            [JsonProperty("provides")] public List<string> Provides;
            [JsonProperty("detail")] public string Detail;
        }

        sealed class FileDto
        {
            [JsonProperty("brand")] public string Brand { get; set; }
            [JsonProperty("budget_name")] public string BudgetName { get; set; }
            [JsonProperty("pieces")] public List<Piece> Pieces { get; set; }
            [JsonProperty("steps")] public List<Step> Steps { get; set; }
            [JsonProperty("categories")] public List<Category> Categories { get; set; }
            [JsonProperty("items")] public List<Offer> Items { get; set; }
        }
    }
}
