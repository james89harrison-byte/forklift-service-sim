using System.Collections.Generic;

namespace Forklift.Core
{
    /// One bolt, clamp, latch, or clip on a part. Port of the fastener dict in part_tree.gd.
    public sealed class FastenerState
    {
        public string Id = "";
        public string Name = "";
        public string Tool = "hand_tools";
        public List<string> Also = new List<string>();
        public bool Torque;
        public string Kind = "bolt";
        public bool On = true;
        public bool Torqued = true;
    }
}
