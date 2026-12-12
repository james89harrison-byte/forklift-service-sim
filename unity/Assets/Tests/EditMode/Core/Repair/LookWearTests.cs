using System.Collections.Generic;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class LookWearTests
    {
        [SetUp]
        public void Load()
        {
            RepairFiles.Ensure();
        }

        [Test]
        public void TooltipUsesJobConditionAndTheToolThePlayerOwns()
        {
            var tools = new ToolInventory();
            RepairSession session = RepairFiles.Job(tools, "hose");
            Assert.AreEqual(RepairSession.Bad, session.ConditionOf("mast_hose"));
            Assert.AreEqual(100, session.ConditionOf("lift_cylinder"));

            LookCard hose = LookTooltip.Card(session, "mast_hose", "");
            Assert.AreEqual(RepairSession.Bad, hose.Condition);
            StringAssert.Contains("28%", hose.Text);
            StringAssert.Contains("Mast hose", hose.Text);
            StringAssert.Contains("Tool:", hose.Text);

            LookCard bolt = LookTooltip.Card(session, "floorplate", "b1");
            Assert.IsFalse(bolt.Owned);
            StringAssert.Contains("Requires: Ratchet / socket set", bolt.Text);
            StringAssert.Contains("floor bolt 1", bolt.Text);
            StringAssert.Contains("%", bolt.Text);

            tools.AddTool("impact");
            LookCard lug = LookTooltip.Card(session, "drive_wheel", "lug1");
            Assert.IsTrue(lug.Owned);
            Assert.AreEqual("impact", lug.ToolId);

            StepResult early = session.SpotFault("mast_hose");
            Assert.IsFalse(early.Ok);
            StringAssert.Contains("off", early.Reason);

            LookCard missing = LookTooltip.Card(null, "mast_hose", "");
            Assert.IsFalse(missing.Ok);
            Assert.AreEqual("", missing.Text);
        }

        [Test]
        public void WearKindsFollowTheFaultLine()
        {
            Assert.AreEqual(RepairSession.Threshold, WearLook.FaultBelow);
            WearReport seal = WearLook.Describe("Lift cylinder", RepairSession.Bad, true, false);
            Assert.AreEqual("scored_seal", seal.Kind);
            Assert.IsTrue(seal.Fault);
            WearReport contact = WearLook.Describe("Contactor", RepairSession.Bad, false, false);
            Assert.AreEqual("burnt_contact", contact.Kind);
            Assert.IsTrue(contact.Fault);
            WearReport line = WearLook.Describe("Mast hose", RepairSession.Bad, true, false);
            Assert.AreEqual("cracked_hose", line.Kind);
            Assert.IsTrue(line.Fault);
            Assert.AreEqual("Cracked hose", line.Label);
            WearReport sound = WearLook.Describe("Mast hose", 100, false, false);
            Assert.AreEqual("sound", sound.Kind);
            Assert.IsFalse(sound.Fault);
            Assert.AreEqual("Looks serviceable", sound.Label);
            WearLook.Image image = WearLook.Paint("cracked_hose");
            Assert.IsFalse(image.SameRgb(0, 0, 0, 18));
        }

        [Test]
        public void OilLeakReadingAndDirtyWearStayDistinct()
        {
            var tools = new ToolInventory();
            RepairFiles.Arm(tools, "multimeter");
            RepairSession session = RepairFiles.Session(tools, "electric");
            session.MarkBad("mast_hose");
            StepResult leak = session.UseDiag("visual");
            Assert.IsTrue(leak.Ok, leak.Reason);
            StringAssert.Contains("Oil is leaking", leak.Text);
            WearReport dirty = WearLook.Describe("Hydraulic filter screen", RepairSession.Bad, false, true);
            Assert.AreEqual("dirty", dirty.Kind);
            Assert.AreEqual("Dirt packed in", dirty.Label);
            WearReport worn = WearLook.Describe("Traction battery", RepairSession.Bad, false, false);
            Assert.AreEqual("worn", worn.Kind);
        }

        [Test]
        public void BoltOrderAndPerBoltTorque()
        {
            var tools = new ToolInventory();
            tools.AddTool("ratchet");
            RepairSession session = RepairFiles.Job(tools, "hose");
            var order = new List<string>();
            string fid = "latch_l";
            while (fid != "")
            {
                StepResult step = session.RemoveFastener("seat_deck", fid);
                Assert.IsTrue(step.Ok, fid + " " + step.Reason);
                order.Add(fid);
                fid = session.NextFastener("seat_deck", fid, true);
            }
            CollectionAssert.AreEqual(new[] { "latch_l", "latch_r" }, order);
            Assert.IsTrue(session.Tray[0].Contains("left"), session.Tray[0]);
            Assert.IsTrue(session.Tray[1].Contains("right"), session.Tray[1]);
            Assert.IsTrue(session.RemovePart("seat_deck").Ok);

            RepairFiles.BoltsOff(session, "floorplate");
            Assert.IsTrue(session.RemovePart("floorplate").Ok);
            Assert.IsTrue(session.InstallPart("floorplate").Ok);
            Assert.IsTrue(session.InstallFastener("floorplate", "b1").Ok);
            Assert.IsTrue(session.InstallFastener("floorplate", "b2").Ok);
            StepResult denied = session.TorqueFastener("floorplate", "b1");
            Assert.IsFalse(denied.Ok);
            Assert.AreEqual("Torque wrench", denied.Requires);
            tools.AddTool("torque_wrench");
            Assert.IsTrue(session.TorqueFastener("floorplate", "b1").Ok);
            Assert.IsTrue(session.FastenerTorqued("floorplate", "b1"));
            Assert.IsFalse(session.FastenerTorqued("floorplate", "b2"));
            Assert.IsFalse(session.Tree.State("floorplate").Torqued);
            Assert.IsTrue(session.TorqueFastener("floorplate", "b2").Ok);
            Assert.IsTrue(session.Tree.State("floorplate").Torqued);
        }

        [Test]
        public void InspectWritesOnlyARealFaultOntoTheSheet()
        {
            var tools = new ToolInventory();
            tools.AddTool("ratchet");
            tools.AddTool("drain_pan");
            RepairSession session = RepairFiles.Job(tools, "hose");
            RepairFiles.BoltsOff(session, "seat_deck");
            Assert.IsTrue(session.RemovePart("seat_deck").Ok);
            RepairFiles.Off(session, "service_cover");
            Assert.IsTrue(session.Drain("hydraulic").Ok);
            RepairFiles.Off(session, "mast_hose");

            StepResult clean = session.SpotFault("seat_deck");
            Assert.IsTrue(clean.Ok);
            Assert.IsFalse(clean.Fault);
            Assert.IsFalse(session.Picks.Contains("seat_deck"));

            StepResult hose = session.SpotFault("mast_hose");
            Assert.IsTrue(hose.Fault);
            Assert.AreEqual("cracked_hose", hose.Wear);
            Assert.AreEqual(RepairSession.Bad, hose.Condition);
            Assert.AreEqual("Cracked hose", hose.Text);
            Assert.Contains("mast_hose", session.Picks);
        }
    }
}
