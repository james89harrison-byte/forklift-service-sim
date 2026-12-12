namespace Forklift.Core
{
    /// Tooltip for the part or fastener under the crosshair. M3b prints Text.
    public sealed class LookCard
    {
        public bool Ok;
        public string PartId = "";
        public string FastenerId = "";
        public string Name = "";
        public int Condition;
        public string ToolId = "";
        public string ToolName = "";
        public bool Owned;
        public string Text = "";
    }
}
