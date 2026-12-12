using System.Collections.Generic;

namespace Forklift.Core
{
    /// Buying one catalog item. Names and prices come from ToolCatalog. Gates land on ToolInventory.
    /// Cash is the only requirement. Port of tool_store.gd.
    public sealed class ToolStore
    {
        public readonly ToolInventory Inventory;
        public readonly ToolCatalog Catalog;
        public readonly ToolRegistry Registry;

        public ToolStore(ToolInventory inventory, ToolCatalog catalog, ToolRegistry registry)
        {
            Inventory = inventory == null ? new ToolInventory() : inventory;
            Catalog = catalog;
            Registry = registry;
        }

        public bool HasTool(string id)
        {
            return Inventory.HasTool(id);
        }

        public bool HasItem(string id)
        {
            return Inventory.HasItem(id);
        }

        public void AddTool(string id)
        {
            if (!string.IsNullOrEmpty(id) && !Inventory.HasTool(id))
                Inventory.AddTool(id);
        }

        public string CategoryOf(string id)
        {
            if (Registry == null)
                return "";
            return Registry.Category(id);
        }

        public int PriceOf(string id)
        {
            if (Catalog == null)
                return Economy.CatalogPrice(id);
            return Catalog.Price(id);
        }

        public string ToolName(string id)
        {
            if (Catalog != null)
            {
                ToolCatalog.Offer item = Catalog.Find(id);
                if (item != null && !string.IsNullOrEmpty(item.Name))
                    return item.Name;
            }
            if (Registry != null)
                return Registry.DisplayName(id);
            return id ?? "";
        }

        public List<Row> Rows(string categoryId)
        {
            var list = new List<Row>();
            if (Catalog == null)
                return list;
            List<ToolCatalog.Offer> items = Catalog.ItemsIn(categoryId);
            for (int i = 0; i < items.Count; i++)
            {
                ToolCatalog.Offer item = items[i];
                list.Add(new Row
                {
                    Id = item.Id,
                    Name = item.Name ?? "",
                    TierLabel = Catalog.TierLabel(item.Tier ?? ""),
                    Price = item.Price,
                    Detail = item.Detail ?? "",
                    Steps = Catalog.StepsForItem(item.Id),
                    Owned = HasItem(item.Id),
                });
            }
            return list;
        }

        public bool Buy(string id, Wallet wallet, Ledger ledger)
        {
            if (Catalog == null || wallet == null || HasItem(id))
                return false;
            ToolCatalog.Offer item = Catalog.Find(id);
            if (item == null)
                return false;
            int price = item.Price;
            if (price < 0 || wallet.Cash < price)
                return false;
            if (price > 0)
            {
                wallet.Cash -= price;
                if (ledger != null)
                    ledger.AddExpense(item.Name ?? id, price);
            }
            Inventory.AddItem(id, item.Grants);
            return true;
        }

        public List<string> OwnedIds()
        {
            return Inventory.OwnedIds();
        }

        public List<string> OwnedItemIds()
        {
            return Inventory.OwnedItemIds();
        }

        public void RestoreOwned(IList<string> ids)
        {
            Inventory.Reset();
            if (ids == null)
                return;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i] ?? "";
                if (id != "" && !Inventory.HasTool(id))
                    Inventory.AddTool(id);
            }
        }

        public void RestoreItems(IList<string> ids)
        {
            Inventory.ClearItems();
            if (ids == null)
                return;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i] ?? "";
                if (id == "")
                    continue;
                IList<string> grants = null;
                if (Catalog != null)
                {
                    ToolCatalog.Offer item = Catalog.Find(id);
                    if (item != null)
                        grants = item.Grants;
                }
                Inventory.AddItem(id, grants);
            }
        }

        public string MissingFor(JobDef job)
        {
            if (job == null || Registry == null)
                return "";
            List<string> names = Inventory.MissingToolNames(job, Registry);
            if (names.Count == 0)
                return "";
            string text = "";
            for (int i = 0; i < names.Count; i++)
            {
                if (i > 0)
                    text += ", ";
                text += names[i];
            }
            return text;
        }

        public sealed class Row
        {
            public string Id;
            public string Name;
            public string TierLabel;
            public int Price;
            public string Detail;
            public List<string> Steps;
            public bool Owned;
        }
    }
}
