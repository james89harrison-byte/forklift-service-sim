using System;
using System.Collections.Generic;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class RepairSessionTests
    {
        static readonly string[] CategoryOrder =
        {
            "hydraulic", "pm", "no_start", "brakes", "starter_alternator",
            "cooling", "steering", "battery", "tires", "mast_chain", "lpg_fuel",
        };

        [SetUp]
        public void Load()
        {
            RepairFiles.Ensure();
        }

        [Test]
        public void PartTreeCopiesSharedAndVariantAndInjectsFaults()
        {
            var tools = new ToolInventory();
            RepairSession electric = RepairFiles.Session(tools, "electric");
            PartTree tree = electric.Tree;
            Assert.AreEqual("electric", tree.Variant);
            Assert.AreEqual("service_cover", tree.Order[0]);
            Assert.AreEqual("Hydraulic service cover", tree.State("service_cover").Name);
            Assert.IsTrue(tree.State("service_cover").Cover);
            Assert.Contains("service_cover", tree.State("mast_hose").BlockedBy);
            Assert.AreEqual("impact", tree.State("drive_wheel").Fastener("lug1").Also[0]);
            Assert.IsNotNull(tree.State("mast_hose").Fastener("fit_a"));
            Assert.AreEqual(4, tree.FluidIds.Count);
            Assert.IsTrue(tree.Fluids["hydraulic"].Filled);
            Assert.IsFalse(tree.Fluids["hydraulic"].Drained);
            Assert.IsFalse(tree.Fluids["hydraulic"].Bleed);
            Assert.IsTrue(tree.Fluids["brake"].Bleed);
            Assert.IsTrue(tree.Has("battery"));
            Assert.IsFalse(tree.Has("starter"));
            Assert.AreEqual(100, tree.State("mast_hose").Condition);
            Assert.IsTrue(tree.InjectFault("mast_hose", RepairSession.Bad));
            Assert.AreEqual(RepairSession.Bad, tree.State("mast_hose").Condition);
            Assert.IsFalse(tree.InjectFault("no_such_part", 1));
            int covers = 0;
            for (int i = 0; i < tree.Order.Count; i++)
            {
                if (tree.Order[i] == "service_cover")
                    covers++;
            }
            Assert.AreEqual(1, covers);

            RepairSession lpg = RepairFiles.Session(new ToolInventory(), "lpg");
            Assert.AreEqual("Engine side cover", lpg.Tree.State("service_cover").Name);
            Assert.IsTrue(lpg.Tree.Has("starter"));
            Assert.IsFalse(lpg.Tree.Has("battery"));
            Assert.AreEqual(4, lpg.Stock["oring"]);
            Assert.AreEqual(1, electric.Stock["mast_hose"]);
        }

        [Test]
        public void CatalogWeightsFallAndJobsNameTheirFaults()
        {
            JobCatalog jobs = RepairFiles.Jobs;
            int prev = 9999;
            for (int i = 0; i < CategoryOrder.Length; i++)
            {
                int weight = jobs.CategoryWeight(CategoryOrder[i]);
                Assert.Greater(weight, 0, CategoryOrder[i]);
                Assert.Less(weight, prev, CategoryOrder[i]);
                prev = weight;
            }
            Assert.AreEqual(2, jobs.Find("hyd_combo").BadParts.Count);
            Assert.GreaterOrEqual(jobs.Find("hose").Causes.Count, 3);
            Assert.AreEqual("lpg", jobs.Find("lpg").Power);
            Assert.AreEqual("electric", jobs.Find("battery").Power);
        }

        [Test]
        public void CoversToolsDrainAndCraneGateTheWork()
        {
            var tools = new ToolInventory();
            RepairSession session = RepairFiles.Session(tools, "electric");
            StepResult blocked = session.RemovePart("battery_cables");
            Assert.IsFalse(blocked.Ok);
            StringAssert.Contains("first", blocked.Reason);

            StepResult bolt = session.RemoveFastener("floorplate", "b1");
            Assert.IsFalse(bolt.Ok);
            Assert.AreEqual("Ratchet / socket set", bolt.Requires);

            tools.AddTool("ratchet");
            RepairFiles.Off(session, "seat_deck");
            Assert.IsTrue(session.RemoveFastener("floorplate", "b1").Ok);
            RepairFiles.Off(session, "floorplate");
            RepairFiles.Off(session, "battery_cover");
            RepairFiles.Off(session, "battery_retainer");
            RepairFiles.Off(session, "battery_cables");
            Assert.IsTrue(session.IsRemoved("battery_cables"));
            Assert.IsFalse(session.ReadyForCrane());
            tools.AddTool("battery_beam");
            Assert.IsFalse(session.ReadyForCrane());
            session.CraneAvailable = true;
            Assert.IsTrue(session.ReadyForCrane());
            Assert.IsTrue(session.RemovePart("battery").Ok);

            tools.Reset();
            tools.AddTool("ratchet");
            session = RepairFiles.Session(tools, "electric");
            RepairFiles.Off(session, "seat_deck");
            RepairFiles.Off(session, "service_cover");
            int before = session.LaborMinutes;
            StepResult wet = session.RemovePart("mast_hose");
            Assert.IsFalse(wet.Ok);
            StringAssert.Contains("Drain", wet.Reason);
            Assert.AreEqual(before + RepairSession.MinMess, session.LaborMinutes);
            Assert.IsFalse(session.IsRemoved("mast_hose"));
            StepResult pan = session.Drain("hydraulic");
            Assert.IsFalse(pan.Ok);
            Assert.AreEqual("Fluid drain pan", pan.Requires);
            tools.AddTool("drain_pan");
            Assert.IsTrue(session.Drain("hydraulic").Ok);
            RepairFiles.Off(session, "mast_hose");
            Assert.IsTrue(session.IsRemoved("mast_hose"));
        }

        [Test]
        public void ReadingsRespectTheToolAndTheForklift()
        {
            var tools = new ToolInventory();
            RepairSession session = RepairFiles.Session(tools, "electric");
            StepResult denied = session.UseDiag("multimeter");
            Assert.IsFalse(denied.Ok);
            Assert.AreEqual("Multimeter", denied.Requires);

            RepairFiles.Arm(tools, "multimeter", "hyd_gauge", "chain_gauge", "code_reader", "brake_gauge", "lpg_detector");
            session.MarkBad("battery");
            StepResult volts = session.UseDiag("multimeter");
            Assert.IsTrue(volts.Ok, volts.Reason);
            StringAssert.Contains("V", volts.Text);
            StringAssert.Contains("falling", volts.Text);
            Assert.AreEqual(RepairSession.MinDiag, session.DiagMinutes);

            session.MarkBad("mast_hose");
            StepResult psi = session.UseDiag("hyd_gauge");
            Assert.IsTrue(psi.Ok, psi.Reason);
            StringAssert.Contains("PSI", psi.Text);
            StringAssert.Contains("below", psi.Text);

            session.MarkBad("drive_tire");
            StepResult look = session.UseDiag("visual");
            Assert.IsTrue(look.Ok, look.Reason);
            StringAssert.Contains("wear", look.Text);

            session.MarkBad("mast_chain");
            StepResult chain = session.UseDiag("chain_gauge");
            Assert.IsTrue(chain.Ok, chain.Reason);
            StringAssert.Contains("%", chain.Text);

            session.MarkBad("contactor");
            StepResult code = session.UseDiag("code_reader");
            Assert.IsTrue(code.Ok, code.Reason);
            StringAssert.Contains("code", code.Text.ToLowerInvariant());

            session.MarkBad("brake_shoes");
            StepResult shoes = session.UseDiag("brake_gauge");
            Assert.IsTrue(shoes.Ok, shoes.Reason);
            StringAssert.Contains("mm", shoes.Text);
            Assert.IsFalse(session.UseDiag("lpg_leak").Ok);

            RepairSession lpg = RepairFiles.Session(tools, "lpg");
            lpg.MarkBad("lpg_regulator");
            StepResult soap = lpg.UseDiag("lpg_leak");
            Assert.IsTrue(soap.Ok, soap.Reason);
            StringAssert.Contains("bubbles", soap.Text.ToLowerInvariant());
            Assert.IsFalse(lpg.UseDiag("code_reader").Ok);
            lpg.PickFaults(new[] { "lpg_regulator", "lpg_hose" });
            Assert.IsTrue(lpg.CanQuote());
            Assert.AreEqual(2, lpg.Picks.Count);
        }

        [Test]
        public void CleaningAndGreaseFinishAPm()
        {
            var tools = new ToolInventory();
            RepairFiles.Arm(tools, "ratchet", "torque_wrench", "grease_gun");
            RepairSession session = RepairFiles.Job(tools, "pm");
            int stock = session.Stock["hyd_filter_screen"];
            RepairFiles.Off(session, "seat_deck");
            RepairFiles.Off(session, "service_cover");
            RepairFiles.Off(session, "hyd_filter_screen");
            Assert.IsTrue(session.CleanPart("hyd_filter_screen").Ok);
            Assert.IsTrue(session.Tree.State("hyd_filter_screen").Cleaned);
            Assert.GreaterOrEqual(session.ConditionOf("hyd_filter_screen"), RepairSession.Threshold);
            RepairFiles.On(session, "hyd_filter_screen");
            Assert.AreEqual(stock, session.Stock["hyd_filter_screen"]);
            RepairFiles.On(session, "service_cover");
            RepairFiles.On(session, "seat_deck");
            TestRunResult early = session.TestRun();
            Assert.IsFalse(early.Ok);
            StringAssert.Contains("Grease", early.Reasons);
            Assert.IsTrue(session.Grease().Ok);
            TestRunResult done = session.TestRun();
            Assert.IsTrue(done.Ok, done.Reasons);
            Assert.IsFalse(done.Callback, done.Reasons);
        }

        [Test]
        public void TwoFaultsTorqueAndASnugComeback()
        {
            var tools = new ToolInventory();
            RepairFiles.Arm(tools, "ratchet", "drain_pan", "torque_wrench");
            RepairSession session = RepairFiles.Job(tools, "hyd_combo");
            OpenHydraulics(session);
            Assert.IsTrue(session.Drain("hydraulic").Ok);
            RepairFiles.Off(session, "mast_hose");
            Assert.IsTrue(session.FitGasket("mast_hose").Ok);
            RepairFiles.On(session, "mast_hose");
            RepairFiles.On(session, "service_cover");
            RepairFiles.On(session, "seat_deck");
            Assert.IsTrue(session.Fill("hydraulic").Ok);
            TestRunResult missed = session.TestRun();
            Assert.IsFalse(missed.Ok);
            Assert.IsTrue(missed.Callback);
            StringAssert.Contains("Lift cylinder", missed.Reasons);

            session = RepairFiles.Job(tools, "hyd_combo");
            OpenHydraulics(session);
            Assert.IsTrue(session.Drain("hydraulic").Ok);
            RepairFiles.Off(session, "mast_hose");
            RepairFiles.Off(session, "lift_cylinder");
            Assert.IsTrue(session.FitGasket("mast_hose").Ok);
            Assert.IsTrue(session.FitGasket("lift_cylinder").Ok);
            RepairFiles.On(session, "lift_cylinder");
            RepairFiles.On(session, "mast_hose");
            RepairFiles.On(session, "service_cover");
            RepairFiles.On(session, "seat_deck");
            Assert.IsTrue(session.Fill("hydraulic").Ok);
            TestRunResult fixedRun = session.TestRun();
            Assert.IsTrue(fixedRun.Ok, fixedRun.Reasons);
            Assert.IsFalse(fixedRun.Callback, fixedRun.Reasons);

            session = RepairFiles.Job(tools, "hose");
            OpenHydraulics(session);
            Assert.IsTrue(session.Drain("hydraulic").Ok);
            RepairFiles.Off(session, "mast_hose");
            Assert.IsTrue(session.FitGasket("mast_hose").Ok);
            RepairFiles.On(session, "mast_hose");
            Assert.IsTrue(session.InstallPart("service_cover").Ok);
            RepairFiles.BoltsOn(session, "service_cover");
            Assert.IsTrue(session.SnugPart("service_cover").Ok);
            RepairFiles.On(session, "seat_deck");
            Assert.IsTrue(session.Fill("hydraulic").Ok);
            TestRunResult loose = session.TestRun();
            Assert.IsTrue(loose.Ok, loose.Reasons);
            Assert.IsTrue(loose.Callback);
            Assert.IsTrue(loose.Torque);
            Assert.IsTrue(loose.Comeback);
        }

        [Test]
        public void HoodWillNotCloseOverALoosePartAndStockCanWait()
        {
            var tools = new ToolInventory();
            RepairFiles.Arm(tools, "ratchet", "torque_wrench");
            RepairSession session = RepairFiles.Session(tools, "lpg");
            RepairFiles.Off(session, "engine_hood");
            RepairFiles.Off(session, "starter");
            StepResult shut = session.InstallPart("engine_hood");
            Assert.IsFalse(shut.Ok);
            StringAssert.Contains("Starter", shut.Reason);
            RepairFiles.On(session, "starter");
            RepairFiles.On(session, "engine_hood");
            TestRunResult ran = session.TestRun();
            Assert.IsTrue(ran.Ok, ran.Reasons);

            tools.Reset();
            RepairFiles.Arm(tools, "ratchet", "drain_pan");
            session = RepairFiles.Session(tools, "electric");
            RepairFiles.Off(session, "seat_deck");
            RepairFiles.Off(session, "floorplate");
            RepairFiles.Off(session, "battery_cover");
            RepairFiles.Off(session, "battery_retainer");
            RepairFiles.Off(session, "battery_cables");
            session.Stock["mast_hose"] = 0;
            RepairFiles.Off(session, "service_cover");
            Assert.IsTrue(session.Drain("hydraulic").Ok);
            RepairFiles.Off(session, "mast_hose");
            Assert.IsTrue(session.FitGasket("mast_hose").Ok);
            IReadOnlyList<string> waiting = null;
            session.WaitingOnParts += list => waiting = list;
            StepResult held = session.InstallPart("mast_hose");
            Assert.IsFalse(held.Ok);
            StringAssert.Contains("waiting", held.Reason);
            Assert.Contains("mast_hose", session.Waiting);
            Assert.IsNotNull(waiting);
            Assert.Contains("mast_hose", (System.Collections.ICollection)waiting);
        }

        [Test]
        public void StepMinutesBillAsLabor()
        {
            var tools = new ToolInventory();
            RepairSession session = RepairFiles.Session(tools, "electric");
            StepResult step = session.RemoveFastener("seat_deck", "latch_l");
            Assert.IsTrue(step.Ok, step.Reason);
            Assert.AreEqual(RepairSession.MinBolt, step.Minutes);
            Assert.AreEqual(RepairSession.MinBolt, session.LaborMinutes);
            Invoice quoted = Economy.Quote(
                0.0, session.LaborMinutes, 0.0, 0.0, Economy.PartHoseCost,
                Economy.StartingLaborRate, Economy.StartingServiceCall, Economy.StartingTravelRate);
            double hours = Math.Ceiling(RepairSession.MinBolt / 15.0) * 0.25;
            int labor = (int)Math.Round(hours * Economy.StartingLaborRate, MidpointRounding.AwayFromZero);
            int parts = Economy.SellPrice(Economy.PartHoseCost);
            int total = Economy.StartingServiceCall + labor + Economy.FieldSuppliesFee + parts;
            Assert.AreEqual(labor, quoted.Labor);
            Assert.Greater(quoted.LaborHours, 0.0);
            Assert.AreEqual(total, quoted.Total);
            Assert.AreEqual(total - Economy.PartHoseCost, quoted.Profit);
        }

        [Test]
        public void RemoveStaysBlockedUntilTheRatchetIsOwned()
        {
            var tools = new ToolInventory();
            RepairSession session = RepairFiles.Job(tools, "hose");
            PreviewResult blocked = session.Preview("remove", "service_cover");
            Assert.IsFalse(blocked.Enabled);
            StringAssert.Contains("Requires:", blocked.Text);
            tools.AddTool("ratchet");
            PreviewResult open = session.Preview("remove", "service_cover");
            Assert.IsTrue(open.Enabled, open.Text);
            Assert.AreEqual("", open.Requires);
        }

        static void OpenHydraulics(RepairSession session)
        {
            RepairFiles.Off(session, "seat_deck");
            RepairFiles.Off(session, "service_cover");
        }
    }
}
