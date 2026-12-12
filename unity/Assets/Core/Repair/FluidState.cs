using System.Collections.Generic;

namespace Forklift.Core
{
    /// Oil, coolant, or brake fluid on one forklift. Starts full and bled.
    public sealed class FluidState
    {
        public string Id = "";
        public string Name = "";
        public List<string> Tools = new List<string>();
        public bool Bleed;
        public bool Drained;
        public bool Filled = true;
        public bool Bled = true;
    }
}
