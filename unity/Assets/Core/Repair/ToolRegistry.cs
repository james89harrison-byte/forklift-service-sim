using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// Names for data/tools/tools.json. The dollar amount comes from Economy. Port of tool_registry.gd.
    public sealed class ToolRegistry
    {
        readonly Dictionary<string, Entry> _byId = new Dictionary<string, Entry>();
        readonly List<string> _ids = new List<string>();

        public IReadOnlyList<string> Ids
        {
            get { return _ids; }
        }

        public static ToolRegistry Parse(string json)
        {
            if (json == null)
                throw new ArgumentException("Tool list did not parse");
            FileDto parsed = JsonConvert.DeserializeObject<FileDto>(json);
            if (parsed == null || parsed.Tools == null)
                throw new ArgumentException("Tool list did not parse");
            var registry = new ToolRegistry();
            for (int i = 0; i < parsed.Tools.Count; i++)
            {
                Entry tool = parsed.Tools[i];
                if (tool == null || string.IsNullOrEmpty(tool.Id))
                    throw new ArgumentException("Tool row is missing an id");
                int real = Economy.ToolPrice(tool.Id);
                if (tool.Price != real)
                    throw new ArgumentException("Tool price drift for " + tool.Id + ": list " + tool.Price + ", economy " + real);
                registry._byId[tool.Id] = tool;
                registry._ids.Add(tool.Id);
            }
            return registry;
        }

        public bool Has(string toolId)
        {
            return toolId != null && _byId.ContainsKey(toolId);
        }

        public string DisplayName(string toolId)
        {
            Entry tool;
            if (toolId != null && _byId.TryGetValue(toolId, out tool) && !string.IsNullOrEmpty(tool.Name))
                return tool.Name;
            return toolId ?? "";
        }

        public string Category(string toolId)
        {
            Entry tool;
            if (toolId != null && _byId.TryGetValue(toolId, out tool))
                return tool.Category ?? "";
            return "";
        }

        public int Price(string toolId)
        {
            return Economy.ToolPrice(toolId);
        }

        sealed class FileDto
        {
            [JsonProperty("tools")] public List<Entry> Tools { get; set; }
        }

        sealed class Entry
        {
            [JsonProperty("id")] public string Id { get; set; }
            [JsonProperty("name")] public string Name { get; set; }
            [JsonProperty("category")] public string Category { get; set; }
            [JsonProperty("price")] public int Price { get; set; }
        }
    }
}
