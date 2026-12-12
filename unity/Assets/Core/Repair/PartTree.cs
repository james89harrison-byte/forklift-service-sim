using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Forklift.Core
{
    /// One forklift's parts, copied out of data/parts so a job can wear them. Port of part_tree.gd.
    /// Core does not read files. Pass the JSON text from shared.json and the variant file.
    public sealed class PartTree
    {
        readonly Dictionary<string, PartState> _parts = new Dictionary<string, PartState>();

        public string Variant = "";
        public List<string> Order = new List<string>();
        public Dictionary<string, FluidState> Fluids = new Dictionary<string, FluidState>();
        public List<string> FluidIds = new List<string>();

        public static PartTree Load(string variant, string sharedJson, string variantJson)
        {
            var tree = new PartTree();
            tree.Variant = variant ?? "";
            PartsFile shared = Parse(sharedJson, "shared");
            PartsFile extra = Parse(variantJson, tree.Variant);
            if (shared.Fluids != null)
            {
                for (int i = 0; i < shared.Fluids.Count; i++)
                    tree.AddFluid(shared.Fluids[i]);
            }
            if (shared.Parts != null)
            {
                for (int i = 0; i < shared.Parts.Count; i++)
                    tree.AddPart(shared.Parts[i]);
            }
            if (extra.Parts != null)
            {
                for (int i = 0; i < extra.Parts.Count; i++)
                    tree.AddPart(extra.Parts[i]);
            }
            return tree;
        }

        public bool Has(string partId)
        {
            return partId != null && _parts.ContainsKey(partId);
        }

        public PartState State(string partId)
        {
            PartState state;
            if (partId != null && _parts.TryGetValue(partId, out state))
                return state;
            throw new ArgumentException("No such part: " + partId);
        }

        /// Writes a worn condition onto a part that is on this truck. Unknown ids are ignored.
        public bool InjectFault(string partId, int condition)
        {
            if (!Has(partId))
                return false;
            State(partId).Condition = condition;
            return true;
        }

        static PartsFile Parse(string json, string label)
        {
            if (json == null)
                throw new ArgumentException("Missing part file " + label);
            PartsFile parsed = JsonConvert.DeserializeObject<PartsFile>(json);
            if (parsed == null)
                throw new ArgumentException("Missing part file " + label);
            return parsed;
        }

        void AddFluid(FluidDef raw)
        {
            if (raw == null || string.IsNullOrEmpty(raw.Id))
                throw new ArgumentException("Fluid is missing an id");
            var fluid = new FluidState();
            fluid.Id = raw.Id;
            fluid.Name = raw.Name ?? "";
            fluid.Tools = Copy(raw.Tools);
            fluid.Bleed = raw.Bleed;
            fluid.Drained = false;
            fluid.Filled = true;
            fluid.Bled = true;
            if (!Fluids.ContainsKey(fluid.Id))
                FluidIds.Add(fluid.Id);
            Fluids[fluid.Id] = fluid;
        }

        void AddPart(PartDef raw)
        {
            if (raw == null || string.IsNullOrEmpty(raw.Id))
                throw new ArgumentException("Part is missing an id");
            var state = new PartState();
            state.Id = raw.Id;
            state.Name = raw.Name ?? "";
            state.System = raw.System ?? "";
            state.Assembly = raw.Assembly ?? "";
            state.Condition = raw.Condition;
            state.Removed = false;
            state.Cleaned = false;
            state.GasketFitted = false;
            state.Cover = raw.Cover;
            state.Cleanable = raw.Cleanable;
            state.Replace = raw.Replace;
            state.Gasket = raw.Gasket;
            state.Crane = raw.Crane;
            state.Drain = raw.Drain ?? "";
            state.LiftTool = raw.LiftTool ?? "";
            state.BlockedBy = Copy(raw.BlockedBy);
            state.RemoveTools = CopyOrHand(raw.RemoveTools);
            state.InstallTools = CopyOrHand(raw.InstallTools);
            state.MinutesRemove = raw.MinutesRemove;
            state.MinutesInstall = raw.MinutesInstall;
            state.Fasteners = new List<FastenerState>();
            if (raw.Fasteners != null)
            {
                for (int i = 0; i < raw.Fasteners.Count; i++)
                    state.Fasteners.Add(BuildFastener(raw.Fasteners[i]));
            }
            bool needsTorque = false;
            for (int i = 0; i < state.Fasteners.Count; i++)
            {
                if (state.Fasteners[i].Torque)
                {
                    needsTorque = true;
                    break;
                }
            }
            state.NeedsTorque = needsTorque;
            state.Torqued = true;
            if (!_parts.ContainsKey(state.Id))
                Order.Add(state.Id);
            _parts[state.Id] = state;
        }

        static FastenerState BuildFastener(FastenerDef raw)
        {
            if (raw == null || string.IsNullOrEmpty(raw.Id))
                throw new ArgumentException("Fastener is missing an id");
            var bolt = new FastenerState();
            bolt.Id = raw.Id;
            bolt.Name = string.IsNullOrEmpty(raw.Name) ? raw.Id : raw.Name;
            bolt.Tool = raw.Tool ?? "hand_tools";
            bolt.Also = Copy(raw.Also);
            bolt.Torque = raw.Torque;
            bolt.Kind = string.IsNullOrEmpty(raw.Kind) ? "bolt" : raw.Kind;
            bolt.On = true;
            bolt.Torqued = true;
            return bolt;
        }

        static List<string> Copy(List<string> raw)
        {
            var copy = new List<string>();
            if (raw == null)
                return copy;
            for (int i = 0; i < raw.Count; i++)
                copy.Add(raw[i] ?? "");
            return copy;
        }

        static List<string> CopyOrHand(List<string> raw)
        {
            if (raw == null)
                return new List<string> { "hand_tools" };
            return Copy(raw);
        }

        sealed class PartsFile
        {
            [JsonProperty("fluids")] public List<FluidDef> Fluids { get; set; }
            [JsonProperty("parts")] public List<PartDef> Parts { get; set; }
        }

        sealed class FluidDef
        {
            [JsonProperty("id")] public string Id { get; set; }
            [JsonProperty("name")] public string Name { get; set; }
            [JsonProperty("tools")] public List<string> Tools { get; set; }
            [JsonProperty("bleed")] public bool Bleed { get; set; }
        }

        sealed class PartDef
        {
            [JsonProperty("id")] public string Id { get; set; }
            [JsonProperty("name")] public string Name { get; set; }
            [JsonProperty("system")] public string System { get; set; }
            [JsonProperty("assembly")] public string Assembly { get; set; }
            [JsonProperty("condition")] public int Condition { get; set; } = 100;
            [JsonProperty("cover")] public bool Cover { get; set; }
            [JsonProperty("cleanable")] public bool Cleanable { get; set; }
            [JsonProperty("replace")] public bool Replace { get; set; }
            [JsonProperty("gasket")] public bool Gasket { get; set; }
            [JsonProperty("crane")] public bool Crane { get; set; }
            [JsonProperty("drain")] public string Drain { get; set; }
            [JsonProperty("lift_tool")] public string LiftTool { get; set; }
            [JsonProperty("blocked_by")] public List<string> BlockedBy { get; set; }
            [JsonProperty("remove_tools")] public List<string> RemoveTools { get; set; }
            [JsonProperty("install_tools")] public List<string> InstallTools { get; set; }
            [JsonProperty("fasteners")] public List<FastenerDef> Fasteners { get; set; }
            [JsonProperty("minutes_remove")] public int MinutesRemove { get; set; } = 6;
            [JsonProperty("minutes_install")] public int MinutesInstall { get; set; } = 6;
        }

        sealed class FastenerDef
        {
            [JsonProperty("id")] public string Id { get; set; }
            [JsonProperty("name")] public string Name { get; set; }
            [JsonProperty("tool")] public string Tool { get; set; } = "hand_tools";
            [JsonProperty("also")] public List<string> Also { get; set; }
            [JsonProperty("torque")] public bool Torque { get; set; }
            [JsonProperty("kind")] public string Kind { get; set; } = "bolt";
        }
    }
}
