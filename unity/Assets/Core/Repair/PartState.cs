using System.Collections.Generic;

namespace Forklift.Core
{
    /// One part on the forklift being repaired. Fields match the dict built in part_tree.gd.
    public sealed class PartState
    {
        public string Id = "";
        public string Name = "";
        public string System = "";
        public string Assembly = "";
        public int Condition = 100;
        public bool Removed;
        public bool Cleaned;
        public bool GasketFitted;
        public bool Torqued = true;
        public bool NeedsTorque;
        public bool Cover;
        public bool Cleanable;
        public bool Replace;
        public bool Gasket;
        public bool Crane;
        public string Drain = "";
        public string LiftTool = "";
        public List<string> BlockedBy = new List<string>();
        public List<string> RemoveTools = new List<string>();
        public List<string> InstallTools = new List<string>();
        public List<FastenerState> Fasteners = new List<FastenerState>();
        public int MinutesRemove = 6;
        public int MinutesInstall = 6;

        public FastenerState Fastener(string fastenerId)
        {
            for (int i = 0; i < Fasteners.Count; i++)
            {
                if (Fasteners[i].Id == fastenerId)
                    return Fasteners[i];
            }
            return null;
        }
    }
}
