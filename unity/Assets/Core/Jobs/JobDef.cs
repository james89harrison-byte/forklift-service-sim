using System.Collections.Generic;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// One row of data/jobs/catalog.json. String lists stay so M3a can use them.
    public sealed class JobDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("title")] public string Title;
        [JsonProperty("symptom")] public string Symptom;
        [JsonProperty("category")] public string Category;
        [JsonProperty("weight")] public int Weight;
        [JsonProperty("hours")] public string Hours;
        [JsonProperty("part")] public string Part;
        [JsonProperty("major")] public bool Major;
        [JsonProperty("power")] public string Power;
        [JsonProperty("variant")] public string Variant;
        [JsonProperty("needs_crane")] public bool NeedsCrane;
        [JsonProperty("bad_parts")] public List<string> BadParts;
        [JsonProperty("causes")] public List<string> Causes;
        [JsonProperty("tools")] public List<string> Tools;
        [JsonProperty("tasks")] public List<string> Tasks;
    }
}
