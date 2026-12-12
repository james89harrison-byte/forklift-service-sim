namespace Forklift.Core
{
    /// One repair step. Ok is false when the step was refused. Requires is the tool display name when the gate is shut.
    public sealed class StepResult
    {
        public bool Ok;
        public string Reason = "";
        public string Requires = "";
        public int Minutes;
        public string Text = "";
        public bool Fault;
        public string Wear = "";
        public int Condition;
    }
}
