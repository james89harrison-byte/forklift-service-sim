using System.Collections;
using Forklift.Core;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Forklift.Tests
{
    public class MechanicRepairTests
    {
        GameObject _truckGo;
        GameObject _jobsGo;
        PlayerController _player;
        FakeInput _input;

        [TearDown]
        public void TearDown()
        {
            if (RepairController.Instance != null)
                RepairController.Instance.Close();
            GameInput.Reset();
            if (_player != null)
                Object.Destroy(_player.gameObject);
            if (_jobsGo != null)
                Object.Destroy(_jobsGo);
            if (_truckGo != null)
                Object.Destroy(_truckGo);
            JobWorld world = Object.FindFirstObjectByType<JobWorld>();
            if (world != null)
                Object.Destroy(world.gameObject);
        }

        [UnityTest]
        public IEnumerator HoseJobOpensTheBayAndInvoicesAfterTheTestRun()
        {
            _input = new FakeInput();
            GameInput.Use(_input);
            _truckGo = VehicleController.BuildRig(null);
            _truckGo.transform.position = new Vector3(0f, 0.5f, 0f);
            VehicleController truck = _truckGo.GetComponent<VehicleController>();
            truck.Owned = true;
            JobWorld world = JobWorld.BuildTest(_truckGo.transform);
            _player = PlayerController.Create(new Vector3(0f, 0.05f, 0f), 0f);
            _jobsGo = new GameObject("Jobs");
            JobController jobs = _jobsGo.AddComponent<JobController>();
            jobs.Configure(world, truck, _player, null, 1, true);
            yield return null;

            jobs.Flow.DebugSeed(new string[] { "hose" });
            Assert.IsTrue(jobs.AcceptOffer(0));
            Vector3 fork = world.ForkliftPoint.position;
            _player.PlaceFeet(new Vector3(fork.x, 0.05f, fork.z - 2.1f));
            _player.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            Collider body = world.Site.GetComponent<Collider>();
            Assert.IsNotNull(body);
            body.isTrigger = false;
            yield return null;
            Assert.IsTrue(jobs.InteractForklift());
            Assert.AreEqual("diagnose", jobs.Flow.Phase);
            Assert.IsTrue(jobs.Flow.GuessFault("hose"));
            Assert.AreEqual("repair", jobs.Flow.Phase);

            InteractProbe probe = _player.GetComponent<InteractProbe>();
            _input.Press(GameInput.Action.Repair);
            yield return null;
            RepairController view = RepairController.Instance;
            Assert.IsNotNull(view, "R on the SITE forklift opens the mechanic view");
            Assert.IsTrue(probe.Prompt.Contains("R: Mechanic view"), probe.Prompt);
            _input.Clear();
            Assert.AreEqual("hose", view.Session.JobId);
            Assert.AreEqual(RepairSession.Bad, view.Session.ConditionOf("mast_hose"));

            view.Session.Tools.Reset();
            // mast_hose drains hydraulic oil, which requires drain_pan. Reset leaves only hand_tools.
            view.Select("mast_hose", "");
            PreviewResult drainGate = view.Session.Preview("drain", "hydraulic");
            PreviewResult removeCover = view.Session.Preview("remove", "service_cover");
            string blocked = view.Ui.ActionText("Drain fluid");
            string labels = view.Ui.ActionTexts()
                + " | drain=" + (drainGate.Requires ?? "")
                + " | cover-remove=" + (removeCover.Requires ?? "");
            Assert.IsFalse(drainGate.Enabled, labels);
            Assert.IsTrue(blocked.Contains("Requires:"), labels);
            Assert.IsTrue(blocked.StartsWith("Drain fluid"), labels);
            view.Session.Tools.AddTool("ratchet");
            view.Session.Tools.AddTool("torque_wrench");
            view.Session.Tools.AddTool("drain_pan");
            view.Session.Tools.AddTool("hyd_gauge");

            // Electric service_cover is blocked by seat_deck. Latches are hand tools.
            view.Select("seat_deck", "latch_l");
            view.Holding = true;
            view.TurnRatchet(1f);
            Assert.IsFalse(view.Session.FastenerOn("seat_deck", "latch_l"));
            Assert.AreEqual("latch_r", view.SelectedFastener);
            view.TurnRatchet(1f);
            Assert.IsFalse(view.Session.FastenerOn("seat_deck", "latch_r"));
            StepResult deckOff = view.RunAction("remove");
            Assert.IsTrue(deckOff.Ok, deckOff.Reason);

            view.Select("service_cover", "b1");
            view.Holding = true;
            view.TurnRatchet(1f);
            Assert.IsFalse(view.Session.FastenerOn("service_cover", "b1"));
            Assert.AreEqual("b2", view.SelectedFastener);
            view.TurnRatchet(1f);
            Assert.IsFalse(view.Session.FastenerOn("service_cover", "b2"));
            StepResult coverOff = view.RunAction("remove");
            Assert.IsTrue(coverOff.Ok, coverOff.Reason);

            view.Select("mast_hose", "");
            StepResult drain = view.RunAction("drain");
            Assert.IsTrue(drain.Ok, drain.Reason);
            view.Select("mast_hose", "fit_a");
            view.Holding = true;
            view.TurnRatchet(1f);
            view.TurnRatchet(1f);
            Assert.IsFalse(view.Session.FastenerOn("mast_hose", "fit_a"));
            Assert.IsFalse(view.Session.FastenerOn("mast_hose", "fit_b"));
            StepResult hoseOff = view.RunAction("remove");
            Assert.IsTrue(hoseOff.Ok, hoseOff.Reason);
            Assert.IsTrue(view.BeginInspect("mast_hose"));
            StepResult spot = view.ConfirmInspect();
            Assert.IsTrue(spot.Fault, spot.Reason);
            Assert.IsTrue(view.Session.Picks.Contains("mast_hose"));
            Assert.IsTrue(view.Ui.ReadoutText.Contains("Fault confirmed"), view.Ui.ReadoutText);
            view.EndInspect();

            view.Select("mast_hose", "");
            StepResult gasket = view.RunAction("gasket");
            Assert.IsTrue(gasket.Ok, gasket.Reason);
            StepResult installed = view.RunAction("install");
            Assert.IsTrue(installed.Ok, installed.Reason);
            Assert.AreEqual(100, view.Session.ConditionOf("mast_hose"));
            view.Select("mast_hose", "fit_a");
            view.Holding = true;
            view.TurnRatchet(1f);
            view.TurnRatchet(1f);
            Assert.IsTrue(view.Session.FastenerOn("mast_hose", "fit_a"));
            Assert.IsTrue(view.Session.FastenerOn("mast_hose", "fit_b"));

            view.Select("service_cover", "");
            StepResult coverOn = view.RunAction("install");
            Assert.IsTrue(coverOn.Ok, coverOn.Reason);
            view.Select("service_cover", "b1");
            view.Holding = true;
            view.TurnRatchet(1f);
            view.TurnRatchet(1f);
            Assert.IsTrue(view.Session.FastenerOn("service_cover", "b1"));
            Assert.IsTrue(view.Session.FastenerOn("service_cover", "b2"));
            view.Select("service_cover", "");
            StepResult torque = view.RunAction("torque");
            Assert.IsTrue(torque.Ok, torque.Reason);
            view.Select("seat_deck", "");
            StepResult deckOn = view.RunAction("install");
            Assert.IsTrue(deckOn.Ok, deckOn.Reason);
            view.Select("seat_deck", "latch_l");
            view.Holding = true;
            view.TurnRatchet(1f);
            view.TurnRatchet(1f);
            Assert.IsTrue(view.Session.FastenerOn("seat_deck", "latch_l"));
            Assert.IsTrue(view.Session.FastenerOn("seat_deck", "latch_r"));
            view.Select("mast_hose", "");
            StepResult fill = view.RunAction("fill");
            Assert.IsTrue(fill.Ok, fill.Reason);
            StepResult ran = view.RunAction("test");
            Assert.IsTrue(ran.Ok, ran.Reason);
            Assert.IsTrue(jobs.Flow.Removed);
            Assert.IsTrue(jobs.Flow.Installed);
            Assert.IsFalse(jobs.Flow.Paid);
            Assert.Greater(jobs.Flow.RepairMinutes, 0);

            view.Close();
            Assert.IsNull(RepairController.Instance);
            Assert.IsTrue(jobs.InteractForklift());
            Assert.AreEqual("invoice", jobs.Flow.Phase);
            Assert.IsNotNull(jobs.Flow.LastInvoice);
            yield return null;
        }
    }
}
