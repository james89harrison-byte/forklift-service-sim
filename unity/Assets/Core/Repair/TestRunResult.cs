namespace Forklift.Core
{
    /// Result of RepairSession.TestRun. Comeback and Callback are the same flag, matching repair_session.gd.
    public sealed class TestRunResult
    {
        public bool Ok;
        public bool Comeback;
        public bool Callback;
        public int Labor;
        public int Diag;
        public string Reasons = "";
        public bool Torque;
    }
}
