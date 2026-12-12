using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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
        Dictionary<string, string> _pieceNames;

        static readonly string[] SessionGates =
        {
            "hand_tools",
            "ratchet",
            "torque_wrench",
            "grease_gun",
            "battery_beam",
        };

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

        public string TierLabel(string tier)
        {
            if (tier == "lot")
                return BudgetName ?? "";
            return Brand ?? "";
        }

        public int Price(string itemId)
        {
            Offer item = Find(itemId);
            if (item == null)
                return Economy.CatalogPrice(itemId);
            return item.Price;
        }

        public List<Offer> ItemsIn(string categoryId)
        {
            var rows = new List<Offer>();
            for (int i = 0; i < Items.Count; i++)
            {
                Offer item = Items[i];
                if (item != null && item.Category == categoryId)
                    rows.Add(item);
            }
            rows.Sort(CompareShelf);
            return rows;
        }

        /// Steps this item can do alone. A partial step names the pieces still missing.
        public List<string> StepsForItem(string itemId)
        {
            var lines = new List<string>();
            Offer item = Find(itemId);
            if (item == null)
                return lines;
            var have = new Dictionary<string, bool>();
            if (item.Provides != null)
            {
                for (int i = 0; i < item.Provides.Count; i++)
                {
                    string piece = item.Provides[i] ?? "";
                    if (piece != "")
                        have[piece] = true;
                }
            }
            EnsurePieceNames();
            var full = new List<string>();
            var partial = new List<string>();
            if (Steps != null)
            {
                for (int s = 0; s < Steps.Count; s++)
                {
                    Step step = Steps[s];
                    if (step == null || step.Needs == null)
                        continue;
                    int hit = 0;
                    var missing = new List<string>();
                    for (int n = 0; n < step.Needs.Count; n++)
                    {
                        string piece = step.Needs[n] ?? "";
                        if (have.ContainsKey(piece))
                            hit++;
                        else
                            missing.Add(PieceName(piece));
                    }
                    if (hit == 0)
                        continue;
                    string label = step.Label ?? "";
                    if (missing.Count == 0)
                        full.Add(label);
                    else
                        partial.Add(label + " (also needs " + Join(missing) + ")");
                }
            }
            lines.AddRange(full);
            lines.AddRange(partial);
            return lines;
        }

        public string PieceName(string pieceId)
        {
            EnsurePieceNames();
            string name;
            if (pieceId != null && _pieceNames.TryGetValue(pieceId, out name) && !string.IsNullOrEmpty(name))
                return name;
            return pieceId ?? "";
        }

        public static List<string> RequiredGates(params string[] documents)
        {
            var found = new Dictionary<string, bool>();
            if (documents != null)
            {
                for (int i = 0; i < documents.Length; i++)
                {
                    if (string.IsNullOrEmpty(documents[i]))
                        continue;
                    CollectIds(JToken.Parse(documents[i]), found);
                }
            }
            for (int i = 0; i < SessionGates.Length; i++)
                found[SessionGates[i]] = true;
            var ids = new List<string>();
            foreach (KeyValuePair<string, bool> pair in found)
                ids.Add(pair.Key);
            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        public List<string> MissingGrants(IList<string> required)
        {
            var granted = new Dictionary<string, bool>();
            for (int i = 0; i < Items.Count; i++)
            {
                Offer item = Items[i];
                if (item == null || item.Grants == null)
                    continue;
                for (int g = 0; g < item.Grants.Count; g++)
                {
                    string gate = item.Grants[g] ?? "";
                    if (gate != "")
                        granted[gate] = true;
                }
            }
            var missing = new List<string>();
            if (required == null)
                return missing;
            for (int i = 0; i < required.Count; i++)
            {
                string gate = required[i] ?? "";
                if (gate != "" && !granted.ContainsKey(gate))
                    missing.Add(gate);
            }
            return missing;
        }

        static int CompareShelf(Offer a, Offer b)
        {
            int tierA = a != null && a.Tier == "pro" ? 0 : 1;
            int tierB = b != null && b.Tier == "pro" ? 0 : 1;
            if (tierA != tierB)
                return tierA.CompareTo(tierB);
            int priceA = a == null ? 0 : a.Price;
            int priceB = b == null ? 0 : b.Price;
            if (priceA != priceB)
                return priceA.CompareTo(priceB);
            string nameA = a == null || a.Name == null ? "" : a.Name;
            string nameB = b == null || b.Name == null ? "" : b.Name;
            return string.CompareOrdinal(nameA, nameB);
        }

        void EnsurePieceNames()
        {
            if (_pieceNames != null)
                return;
            _pieceNames = new Dictionary<string, string>();
            if (Pieces == null)
                return;
            for (int i = 0; i < Pieces.Count; i++)
            {
                Piece piece = Pieces[i];
                if (piece == null || string.IsNullOrEmpty(piece.Id))
                    continue;
                _pieceNames[piece.Id] = piece.Name ?? "";
            }
        }

        static string Join(List<string> parts)
        {
            string text = "";
            for (int i = 0; i < parts.Count; i++)
            {
                if (i > 0)
                    text += ", ";
                text += parts[i];
            }
            return text;
        }

        static void CollectIds(JToken node, Dictionary<string, bool> into)
        {
            if (node == null)
                return;
            JObject obj = node as JObject;
            if (obj != null)
            {
                foreach (JProperty prop in obj.Properties())
                {
                    string key = prop.Name;
                    JToken val = prop.Value;
                    if (key == "tool" || key == "lift_tool")
                        AddId(val, into);
                    else if (IsToolList(key) && val is JArray)
                    {
                        JArray list = (JArray)val;
                        for (int i = 0; i < list.Count; i++)
                        {
                            JToken entry = list[i];
                            if (entry is JObject || entry is JArray)
                                CollectIds(entry, into);
                            else
                                AddId(entry, into);
                        }
                    }
                    else
                        CollectIds(val, into);
                }
                return;
            }
            JArray array = node as JArray;
            if (array == null)
                return;
            for (int i = 0; i < array.Count; i++)
                CollectIds(array[i], into);
        }

        static bool IsToolList(string key)
        {
            return key == "remove_tools" || key == "install_tools" || key == "tools" || key == "also";
        }

        static void AddId(JToken value, Dictionary<string, bool> into)
        {
            if (value == null || value.Type == JTokenType.Object || value.Type == JTokenType.Array || value.Type == JTokenType.Null)
                return;
            string text = value.Type == JTokenType.String ? (string)value : value.ToString();
            if (text == null)
                return;
            text = text.Trim();
            if (text != "")
                into[text] = true;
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
