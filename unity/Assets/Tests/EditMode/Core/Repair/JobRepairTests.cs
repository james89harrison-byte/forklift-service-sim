using System;
using System.Collections.Generic;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class JobRepairTests
    {
        List<string> _removed;

        [SetUp]
        public void Load()
        {
            RepairFiles.Ensure();
        }

        public static IEnumerable<string> JobIds()
        {
            RepairFiles.Ensure();
            JobCatalog catalog = RepairFiles.Jobs;
            for (int i = 0; i < catalog.Jobs.Count; i++)
                yield return catalog.Jobs[i].Id;
        }

        [TestCaseSource(nameof(JobIds))]
        public void DiagnosisSwapAndInvoice(string jobId)
        {
            JobDef job = RepairFiles.Jobs.Find(jobId);
            var tools = new ToolInventory();
            RepairFiles.OwnAll(tools);
            RepairSession session = RepairFiles.Job(tools, jobId);
            session.CraneAvailable = true;

            string variant = job.Variant;
            if (variant == "any")
                variant = "electric";
            Assert.AreEqual(variant, session.Tree.Variant, jobId);
            Assert.IsTrue(Economy.JobHours.ContainsKey(job.Hours), jobId);
            Assert.Greater(Economy.JobHours[job.Hours], 0.0, jobId);
            Assert.GreaterOrEqual(job.BadParts.Count, 1, jobId);
            for (int i = 0; i < job.BadParts.Count; i++)
            {
                string partId = job.BadParts[i];
                Assert.IsTrue(session.Tree.Has(partId), jobId + " " + partId);
                Assert.Less(session.ConditionOf(partId), RepairSession.Threshold, partId);
            }
            session.PickFaults(job.BadParts);
            Assert.IsTrue(session.CanQuote(), jobId);
            StepResult reading = session.UseDiag(DiagTool(job.BadParts));
            Assert.IsTrue(reading.Ok, jobId + " " + reading.Reason);
            Assert.Greater(reading.Text.Length, 0, jobId);

            var clean = new HashSet<string>();
            for (int i = 0; i < session.Tasks.Count; i++)
            {
                string label = session.Tasks[i] ?? "";
                if (label.StartsWith("clean:", StringComparison.Ordinal))
                    clean.Add(label.Substring(6));
            }
            _removed = new List<string>();
            for (int i = 0; i < job.BadParts.Count; i++)
                TakeOff(session, job.BadParts[i]);
            for (int i = _removed.Count - 1; i >= 0; i--)
                PutBack(session, _removed[i], clean);

            for (int i = 0; i < session.Tree.FluidIds.Count; i++)
            {
                string fluidId = session.Tree.FluidIds[i];
                FluidState fluid = session.Tree.Fluids[fluidId];
                if (!fluid.Filled)
                {
                    StepResult filled = session.Fill(fluidId);
                    Assert.IsTrue(filled.Ok, jobId + " refill " + fluidId + " (" + filled.Reason + ")");
                }
                if (fluid.Bleed && !fluid.Bled)
                {
                    StepResult bled = session.Bleed(fluidId);
                    Assert.IsTrue(bled.Ok, jobId + " bleed " + fluidId + " (" + bled.Reason + ")");
                }
            }
            if (session.Tasks.Contains("grease"))
            {
                StepResult greased = session.Grease();
                Assert.IsTrue(greased.Ok, jobId + " grease (" + greased.Reason + ")");
            }
            TestRunResult done = session.TestRun();
            Assert.IsTrue(done.Ok, jobId + " (" + done.Reasons + ")");
            Assert.IsFalse(done.Callback, jobId + " (" + done.Reasons + ")");
            Assert.Greater(session.LaborMinutes, 0, jobId);

            int cost = Economy.PartCost(job.Part);
            Invoice quoted = Economy.Quote(
                session.DiagMinutes, session.LaborMinutes, 0.0, 0.0, cost,
                Economy.StartingLaborRate, Economy.StartingServiceCall, Economy.StartingTravelRate,
                job.Major, 0);
            int profit;
            int parts;
            int total = ExpectTotal(session.DiagMinutes, session.LaborMinutes, cost, job.Major, out profit, out parts);
            Assert.AreEqual(total, quoted.Total, jobId);
            Assert.AreEqual(profit, quoted.Profit, jobId);
            Assert.AreEqual(Economy.SellPrice(cost, job.Major), quoted.Parts, jobId);
            Assert.AreEqual(parts, quoted.Parts, jobId);
        }

        void TakeOff(RepairSession session, string partId)
        {
            if (session.IsRemoved(partId))
                return;
            PartState state = session.Tree.State(partId);
            for (int i = 0; i < state.BlockedBy.Count; i++)
                TakeOff(session, state.BlockedBy[i]);
            if (state.Drain != "" && !session.Tree.Fluids[state.Drain].Drained)
            {
                StepResult drained = session.Drain(state.Drain);
                Assert.IsTrue(drained.Ok, "drain " + state.Drain + " for " + partId + " (" + drained.Reason + ")");
            }
            RepairFiles.BoltsOff(session, partId);
            StepResult removed = session.RemovePart(partId);
            Assert.IsTrue(removed.Ok, "remove " + partId + " (" + removed.Reason + ")");
            _removed.Add(partId);
        }

        static void PutBack(RepairSession session, string partId, HashSet<string> clean)
        {
            PartState state = session.Tree.State(partId);
            if (clean.Contains(partId))
            {
                StepResult washed = session.CleanPart(partId);
                Assert.IsTrue(washed.Ok, "clean " + partId + " (" + washed.Reason + ")");
            }
            if (state.Gasket)
            {
                StepResult gasket = session.FitGasket(partId);
                Assert.IsTrue(gasket.Ok, "gasket " + partId + " (" + gasket.Reason + ")");
            }
            StepResult installed = session.InstallPart(partId);
            Assert.IsTrue(installed.Ok, "install " + partId + " (" + installed.Reason + ")");
            RepairFiles.BoltsOn(session, partId);
            if (state.NeedsTorque)
            {
                StepResult torqued = session.TorquePart(partId);
                Assert.IsTrue(torqued.Ok, "torque " + partId + " (" + torqued.Reason + ")");
            }
        }

        static string DiagTool(IList<string> bad)
        {
            for (int i = 0; i < bad.Count; i++)
            {
                switch (bad[i])
                {
                    case "battery":
                    case "starter":
                    case "starter_battery":
                    case "contactor":
                    case "fuse":
                        return "multimeter";
                    case "mast_hose":
                    case "lift_cylinder":
                    case "hyd_pump":
                    case "steer_hose":
                        return "hyd_gauge";
                    case "mast_chain":
                        return "chain_gauge";
                    case "brake_shoes":
                        return "brake_gauge";
                    case "lpg_regulator":
                    case "lpg_hose":
                    case "lpg_lockoff":
                        return "lpg_leak";
                    case "drive_tire":
                        return "visual";
                }
            }
            return "visual";
        }

        static int ExpectTotal(double diag, double repair, double cost, bool major, out int profit, out int parts)
        {
            double minutes = Math.Max(diag, 0.0) + Math.Max(repair, 0.0);
            double hours = 0.0;
            if (minutes > 0.0)
                hours = Math.Ceiling(minutes / 15.0) * 0.25;
            int labor = (int)Math.Round(hours * Economy.StartingLaborRate, MidpointRounding.AwayFromZero);
            parts = Economy.SellPrice(cost, major);
            int total = Economy.StartingServiceCall + labor + Economy.FieldSuppliesFee + parts;
            profit = total - (int)Math.Round(cost, MidpointRounding.AwayFromZero);
            return total;
        }
    }
}
