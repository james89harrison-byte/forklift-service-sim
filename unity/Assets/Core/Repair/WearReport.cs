namespace Forklift.Core
{
    /// How a removed part looks in the hand. Color is RGB in 0–1, engine-free.
    public sealed class WearReport
    {
        public string Kind = "";
        public string Label = "";
        public bool Fault;
        public Float3 Color;
        public int Condition;
    }
}
