using System.Collections.Generic;

namespace Forklift.Core
{
    /// What the player owns. Gates are what a repair step checks. Catalog item ids are what the store marks owned.
    /// A new game owns the basic hand tool set and nothing else. Port of tool_inventory.gd.
    public sealed class ToolInventory
    {
        readonly Dictionary<string, bool> _owned = new Dictionary<string, bool>();
        readonly Dictionary<string, bool> _items = new Dictionary<string, bool>();

        public ToolInventory()
        {
            Reset();
        }

        public void Reset()
        {
            _owned.Clear();
            _items.Clear();
            _owned["hand_tools"] = true;
            _items["hand_tools"] = true;
        }

        public bool HasTool(string toolId)
        {
            bool on;
            return toolId != null && _owned.TryGetValue(toolId, out on) && on;
        }

        public void AddTool(string toolId)
        {
            if (toolId == null)
                return;
            _owned[toolId] = true;
        }

        public bool HasItem(string itemId)
        {
            bool on;
            return itemId != null && _items.TryGetValue(itemId, out on) && on;
        }

        public void AddItem(string itemId, IList<string> grants)
        {
            if (string.IsNullOrEmpty(itemId))
                return;
            _items[itemId] = true;
            if (grants == null)
                return;
            for (int i = 0; i < grants.Count; i++)
            {
                string gate = grants[i] ?? "";
                if (gate != "")
                    _owned[gate] = true;
            }
        }

        public void ClearItems()
        {
            _items.Clear();
        }

        public List<string> OwnedIds()
        {
            return TrueKeys(_owned);
        }

        public List<string> OwnedItemIds()
        {
            return TrueKeys(_items);
        }

        /// Board warning. Names of job tools the player has not bought. Port of JobData.missing_tool_names.
        public List<string> MissingToolNames(JobDef job, ToolRegistry registry)
        {
            var names = new List<string>();
            if (job == null || job.Tools == null || registry == null)
                return names;
            for (int i = 0; i < job.Tools.Count; i++)
            {
                string key = job.Tools[i] ?? "";
                if (HasTool(key))
                    continue;
                names.Add(registry.DisplayName(key));
            }
            return names;
        }

        static List<string> TrueKeys(Dictionary<string, bool> map)
        {
            var ids = new List<string>();
            foreach (KeyValuePair<string, bool> pair in map)
            {
                if (pair.Value)
                    ids.Add(pair.Key);
            }
            ids.Sort(System.StringComparer.Ordinal);
            return ids;
        }
    }
}
