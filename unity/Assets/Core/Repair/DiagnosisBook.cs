using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// data/parts/diagnosis.json. Each tool reads part condition. The session turns that into volts, PSI, or thickness.
    public sealed class DiagnosisBook
    {
        readonly List<Entry> _tools = new List<Entry>();

        public static DiagnosisBook Parse(string json)
        {
            var book = new DiagnosisBook();
            if (json == null)
                throw new ArgumentException("Diagnosis file did not parse");
            FileDto parsed = JsonConvert.DeserializeObject<FileDto>(json);
            if (parsed == null)
                throw new ArgumentException("Diagnosis file did not parse");
            if (parsed.Tools == null)
                return book;
            for (int i = 0; i < parsed.Tools.Count; i++)
            {
                Entry entry = parsed.Tools[i];
                if (entry == null || string.IsNullOrEmpty(entry.Id))
                    throw new ArgumentException("Diagnosis tool is missing an id");
                if (entry.Readings == null)
                    entry.Readings = new List<Probe>();
                book._tools.Add(entry);
            }
            return book;
        }

        public Entry Find(string toolId)
        {
            for (int i = 0; i < _tools.Count; i++)
            {
                if (_tools[i].Id == toolId)
                    return _tools[i];
            }
            return null;
        }

        public sealed class Entry
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("tool")] public string Tool;
            [JsonProperty("name")] public string Name;
            [JsonProperty("variant")] public string Variant;
            [JsonProperty("readings")] public List<Probe> Readings;
        }

        public sealed class Probe
        {
            [JsonProperty("part")] public string Part;
            [JsonProperty("kind")] public string Kind;
        }

        sealed class FileDto
        {
            [JsonProperty("tools")] public List<Entry> Tools { get; set; }
        }
    }
}
