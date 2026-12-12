namespace Forklift.Core
{
    /// Whether a button can run. Text is "Requires: …" when a tool is missing.
    public sealed class PreviewResult
    {
        public bool Enabled;
        public string Requires = "";
        public string Text = "";
    }
}
