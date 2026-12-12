using System;
using System.Collections.Generic;
using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class JobFlowTests
    {
        JobFlow Flow()
        {
            return new JobFlow(new Wallet(), new GameClock(), CatalogFiles.Load(), new ScriptedRandom());
        }

        JobFlow Hose()
        {
            JobFlow flow = Flow();
            flow.DebugSeed(new[] { "hose" });
            Assert.IsTrue(flow.Accept(0));
            return flow;
        }

        [Test]
        public void AcceptSetsTravelAndStocksThePart()
        {
            JobFlow flow = Hose();
            Assert.AreEqual("travel", flow.Phase);
            Assert.AreEqual("hose", flow.Active.Fault);
            Assert.AreEqual(1, flow.Stock["hose"]);
            Assert.AreEqual("Job accepted. The marker is at SITE.", flow.LastMessage);
            Assert.AreEqual(0, flow.Offers.Count);
        }

        [Test]
        public void AcceptingWhileAJobIsActiveFails()
        {
            JobFlow flow = Hose();
            flow.DebugSeed(new[] { "starter" });
            Assert.IsFalse(flow.Accept(0));
            Assert.AreEqual("Finish the current job first", flow.LastMessage);
            Assert.AreEqual("hose", flow.Active.Fault);
        }

        [Test]
        public void ACheckCostsFourMinutesOnce()
        {
            JobFlow flow = Hose();
            Assert.IsTrue(flow.Interact(true, false, false, true));
            Assert.AreEqual("diagnose", flow.Phase);
            double before = flow.Clock.Minutes;
            string text = flow.RunCheck("leaks");
            Assert.AreEqual("Oil is dripping at the mast hose.", text);
            Assert.AreEqual(before + 4, flow.Clock.Minutes, 0.0001);
            Assert.AreEqual(4, flow.DiagnosisMinutes, 0.0001);
            flow.RunCheck("leaks");
            Assert.AreEqual(before + 4, flow.Clock.Minutes, 0.0001);
            Assert.AreEqual(4, flow.DiagnosisMinutes, 0.0001);
        }

        [Test]
        public void WrongFaultCostsTenMinutesAndTwoReputation()
        {
            JobFlow flow = Hose();
            flow.Interact(true, false, false, true);
            double clock = flow.Clock.Minutes;
            double diag = flow.DiagnosisMinutes;
            Assert.IsFalse(flow.GuessFault("starter"));
            Assert.AreEqual(18, flow.Reputation);
            Assert.AreEqual(diag + 10, flow.DiagnosisMinutes, 0.0001);
            Assert.AreEqual(clock + 10, flow.Clock.Minutes, 0.0001);
            Assert.AreEqual("Wrong fault. -2 rep.", flow.LastMessage);
            Assert.AreEqual("diagnose", flow.Phase);
        }

        [Test]
        public void ReputationNeverDropsBelowZero()
        {
            JobFlow flow = Hose();
            flow.Interact(true, false, false, true);
            flow.Reputation = 1;
            flow.GuessFault("starter");
            flow.GuessFault("pm");
            Assert.AreEqual(0, flow.Reputation);
        }

        [Test]
        public void RightFaultOpensRepair()
        {
            JobFlow flow = Hose();
            flow.Interact(true, false, false, true);
            Assert.IsTrue(flow.GuessFault("hose"));
            Assert.AreEqual("repair", flow.Phase);
            Assert.IsFalse(flow.PanelOpen);
            Assert.AreEqual("That's the fault. Remove the old part.", flow.LastMessage);
        }

        [Test]
        public void StubSwapNeedsAnOwnedTruck()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            Assert.IsFalse(flow.StubSwap(false));
            Assert.AreEqual("Need a truck you can use.", flow.LastMessage);
            Assert.IsFalse(flow.Removed);
            Assert.IsFalse(flow.Installed);
            Assert.AreEqual(1, flow.Stock["hose"]);
        }

        [Test]
        public void StubSwapBillsThePlaceholderRepairMinutes()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            flow.DiagnosisMinutes = 4;
            Assert.IsTrue(flow.StubSwap(true));
            Assert.AreEqual(Math.Max(0, 1.5 * 60 - 4), flow.RepairMinutes, 0.0001);
            Assert.IsTrue(flow.Installed);
            Assert.AreEqual(0, flow.Stock["hose"]);
            Assert.AreEqual("", flow.Carrying);
            Assert.AreEqual("Part is in. Test run the forklift.", flow.LastMessage);
        }

        [Test]
        public void FinishPaysProfitNotTheTotal()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            flow.Installed = true;
            flow.DiagnosisMinutes = 20;
            flow.RepairMinutes = 25;
            flow.DriveMinutes = 30;
            int before = flow.Wallet.Cash;
            Assert.IsTrue(flow.Finish());
            Assert.AreEqual(280, flow.LastInvoice.Total);
            Assert.AreEqual(220, flow.LastInvoice.Profit);
            Assert.AreEqual(before + 220, flow.Wallet.Cash);
            Assert.AreEqual("invoice", flow.Phase);
            Assert.IsFalse(flow.Finish());
            Assert.AreEqual(before + 220, flow.Wallet.Cash);
        }

        [Test]
        public void ReputationGainCapsAtOneHundred()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            flow.Installed = true;
            flow.Reputation = 99;
            Assert.IsTrue(flow.Finish());
            Assert.AreEqual(100, flow.Reputation);
            flow.Paid = false;
            flow.Installed = true;
            flow.Reputation = 100;
            Assert.IsTrue(flow.Finish());
            Assert.AreEqual(100, flow.Reputation);
        }

        [Test]
        public void CloseInvoiceClearsTheJobAndRerolls()
        {
            JobFlow flow = Hose();
            flow.Phase = "invoice";
            flow.CloseInvoice();
            Assert.IsNull(flow.Active);
            Assert.AreEqual("none", flow.Phase);
            Assert.IsFalse(flow.Removed);
            Assert.IsFalse(flow.Installed);
            Assert.GreaterOrEqual(flow.Offers.Count, 1);
            Assert.LessOrEqual(flow.Offers.Count, 3);
        }

        [Test]
        public void OpenPanelPausesTheClock()
        {
            JobFlow flow = Hose();
            double before = flow.Clock.Minutes;
            flow.Tick(5, true, true);
            Assert.AreEqual(before, flow.Clock.Minutes, 0.0001);
            Assert.AreEqual(0, flow.DriveMinutes, 0.0001);
        }

        [Test]
        public void DriveMinutesAccrueOnlyWhileTheTruckMoves()
        {
            JobFlow flow = Hose();
            flow.Tick(5, false, true);
            Assert.AreEqual(5, flow.DriveMinutes, 0.0001);
            flow.Tick(4, false, false);
            Assert.AreEqual(5, flow.DriveMinutes, 0.0001);
            Assert.AreEqual(0, flow.RepairMinutes, 0.0001);
        }

        [Test]
        public void RepairMinutesAccrueOnlyWhileStandingInRepair()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            flow.Tick(3, false, false);
            Assert.AreEqual(3, flow.RepairMinutes, 0.0001);
            flow.Tick(2, false, true);
            Assert.AreEqual(3, flow.RepairMinutes, 0.0001);
            Assert.AreEqual(2, flow.DriveMinutes, 0.0001);
            flow.Phase = "travel";
            flow.Tick(2, false, false);
            Assert.AreEqual(3, flow.RepairMinutes, 0.0001);
        }

        [Test]
        public void FindingsMatchHoseStarterAndTheFallback()
        {
            Assert.AreEqual("Hydraulic fluid is low.", JobText.Finding("hose", "fluid"));
            Assert.AreEqual("Voltage is normal.", JobText.Finding("hose", "voltage"));
            Assert.AreEqual("The starter spins.", JobText.Finding("hose", "starter"));
            Assert.AreEqual("Oil is dripping at the mast hose.", JobText.Finding("hose", "leaks"));
            Assert.AreEqual("Fluid level is fine.", JobText.Finding("starter", "fluid"));
            Assert.AreEqual("Battery voltage is good.", JobText.Finding("starter", "voltage"));
            Assert.AreEqual("No crank. The solenoid only clicks.", JobText.Finding("starter", "starter"));
            Assert.AreEqual("No leaks.", JobText.Finding("starter", "leaks"));
            Assert.AreEqual("Voltage falls away under load. The battery is dead.", JobText.Finding("battery", "voltage"));
            Assert.AreEqual("Fluid is at the mark.", JobText.Finding("pm", "fluid"));
            Assert.AreEqual("Looks serviceable.", JobText.Finding("pm", "other"));
            Assert.AreEqual("Nothing stands out.", JobText.Finding("brakes", "leaks"));
            Assert.AreEqual("Nothing stands out.", JobText.Finding("cooling", "fluid"));
        }

        [Test]
        public void FaultChoicesAreTheActiveJobPlusThreeOthersInCatalogOrder()
        {
            JobFlow hose = Hose();
            List<JobDef> choices = hose.FaultChoices();
            Assert.AreEqual(4, choices.Count);
            Assert.AreEqual("hose", choices[0].Id);
            Assert.AreEqual("cylinder", choices[1].Id);
            Assert.AreEqual("hyd_combo", choices[2].Id);
            Assert.AreEqual("pm", choices[3].Id);

            JobFlow lpg = Flow();
            lpg.DebugSeed(new[] { "lpg" });
            lpg.Accept(0);
            choices = lpg.FaultChoices();
            Assert.AreEqual("hose", choices[0].Id);
            Assert.AreEqual("cylinder", choices[1].Id);
            Assert.AreEqual("hyd_combo", choices[2].Id);
            Assert.AreEqual("lpg", choices[3].Id);
        }

        [Test]
        public void IndividualStepsKeepTheGodotGuards()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            Assert.IsFalse(flow.RemoveOld(false));
            Assert.IsTrue(flow.RemoveOld(true));
            Assert.IsTrue(flow.Removed);
            Assert.IsFalse(flow.TakeFromBin(true, false));
            Assert.AreEqual("", flow.Carrying);
            Assert.AreEqual(1, flow.Stock["hose"]);
            Assert.IsTrue(flow.TakeFromBin(true, true));
            Assert.AreEqual("hose", flow.Carrying);
            Assert.AreEqual(0, flow.Stock["hose"]);
            Assert.IsFalse(flow.InstallPart(false));
            Assert.IsTrue(flow.InstallPart(true));
            Assert.IsTrue(flow.Installed);
            Assert.AreEqual("", flow.Carrying);
        }

        [Test]
        public void RemoveOldRefusesACraneJob()
        {
            JobFlow flow = Flow();
            flow.DebugSeed(new[] { "battery" });
            flow.Accept(0);
            flow.Phase = "repair";
            Assert.IsFalse(flow.RemoveOld(true));
            Assert.IsFalse(flow.Removed);
        }

        [Test]
        public void HudJobUsesAnEmDash()
        {
            JobFlow flow = Hose();
            Assert.AreEqual("Job: Hale Cold Storage \u2014 leaking oil, mast slow", flow.HudJob());
            Assert.AreEqual("Drive to the SITE marker", flow.HintFor(false, false));
            Assert.AreEqual("E: Diagnose the forklift", flow.HintFor(true, false));
            flow.ShowBoard();
            Assert.AreEqual("Esc closes", flow.HintFor(true, true));
        }

        [Test]
        public void NoteSessionRecordsTimeAndAPassIsReadyToInvoice()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            flow.DiagnosisMinutes = 4;
            double clock = flow.Clock.Minutes;
            flow.NoteSession(new TestRunResult { Ok = true, Diag = 8, Labor = 22, Reasons = "" });
            Assert.AreEqual(8, flow.DiagnosisMinutes, 0.0001);
            Assert.AreEqual(22, flow.RepairMinutes, 0.0001);
            Assert.AreEqual(clock + 26, flow.Clock.Minutes, 0.0001);
            Assert.IsTrue(flow.Removed);
            Assert.IsTrue(flow.Installed);
            Assert.IsFalse(flow.Paid);
            Assert.AreEqual("repair", flow.Phase);
            Assert.IsTrue(flow.Interact(true, false, false, true));
            Assert.AreEqual("invoice", flow.Phase);
            Assert.IsNotNull(flow.LastInvoice);
        }

        [Test]
        public void NoteSessionFailureKeepsTheStubAndRefusesTheInvoice()
        {
            JobFlow flow = Hose();
            flow.Phase = "repair";
            double clock = flow.Clock.Minutes;
            flow.NoteSession(new TestRunResult { Ok = false, Diag = 3, Labor = 9, Reasons = "Mast hose is still bad" });
            Assert.AreEqual(3, flow.DiagnosisMinutes, 0.0001);
            Assert.AreEqual(9, flow.RepairMinutes, 0.0001);
            Assert.AreEqual(clock + 12, flow.Clock.Minutes, 0.0001);
            Assert.IsFalse(flow.Removed);
            Assert.IsFalse(flow.Installed);
            Assert.IsFalse(flow.Finish());
            Assert.AreEqual("repair", flow.Phase);
            Assert.IsTrue(flow.Interact(true, false, false, true));
            Assert.IsTrue(flow.Installed);
            Assert.AreEqual("repair", flow.Phase);
        }

        [Test]
        public void NoteSessionIgnoresANullResult()
        {
            JobFlow flow = Hose();
            double clock = flow.Clock.Minutes;
            flow.NoteSession(null);
            Assert.AreEqual(0, flow.DiagnosisMinutes, 0.0001);
            Assert.AreEqual(0, flow.RepairMinutes, 0.0001);
            Assert.AreEqual(clock, flow.Clock.Minutes, 0.0001);
            Assert.IsFalse(flow.Installed);
        }
    }
}
