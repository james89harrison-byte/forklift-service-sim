using System.Collections;
using Forklift.Core;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Forklift.Tests
{
    public class JobsLoopTests
    {
        GameObject _truckGo;
        GameObject _jobsGo;
        PlayerController _player;
        FakeInput _input;

        [TearDown]
        public void TearDown()
        {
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
        public IEnumerator BuyAcceptDriveDiagnoseInvoiceAndEndTheDay()
        {
            _input = new FakeInput();
            GameInput.Use(_input);
            _truckGo = VehicleController.BuildRig(null);
            _truckGo.transform.position = new Vector3(0f, 0.5f, 0f);
            _truckGo.transform.rotation = Quaternion.identity;
            VehicleController truck = _truckGo.GetComponent<VehicleController>();
            JobWorld world = JobWorld.BuildTest(_truckGo.transform);
            _player = PlayerController.Create(truck.DoorWorld + new Vector3(-1.5f, 0f, 0f), 0f);
            _jobsGo = new GameObject("Jobs");
            JobController jobs = _jobsGo.AddComponent<JobController>();
            jobs.Configure(world, truck, _player, null, 1, true);
            yield return null;

            Assert.AreEqual(6000, jobs.Wallet.Cash);
            jobs.Wallet.Cash = 4000;
            Assert.IsFalse(jobs.TryBuyTruck(truck));
            Assert.AreEqual(4000, jobs.Wallet.Cash);
            Assert.AreEqual("Not enough cash", jobs.Wallet.StatusText);
            Assert.IsFalse(truck.Owned);

            jobs.Wallet.Cash = 6000;
            _player.PlaceFeet(truck.DoorWorld + new Vector3(-1.5f, 0f, 0f));
            Assert.IsTrue(jobs.TryBuyTruck(truck));
            Assert.IsTrue(truck.Owned);
            Assert.AreEqual(1500, jobs.Wallet.Cash);

            _player.PlaceFeet(world.TerminalSpot.position);
            yield return null;
            Assert.IsTrue(jobs.InteractTerminal());
            Assert.IsTrue(jobs.PanelIsOpen);
            jobs.Flow.DebugSeed(new string[] { "hose" });
            Assert.IsTrue(jobs.AcceptOffer(0));
            Assert.AreEqual("travel", jobs.Flow.Phase);
            yield return null;
            Assert.IsTrue(world.Marker.gameObject.activeSelf);

            truck.Enter(_player);
            yield return new WaitForSeconds(0.2f);
            _input.Press(GameInput.Action.Engine);
            yield return null;
            _input.ClearPressed();
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(truck.Model.Power.Running);
            _input.Press(GameInput.Action.ParkingBrake);
            yield return null;
            _input.ClearPressed();
            Assert.IsFalse(truck.ParkingBrake);
            _input.Hold(GameInput.Action.Throttle);
            Vector3 fork = world.ForkliftPoint.position;
            float t = 0f;
            while (t < 40f && Flat(_truckGo.transform.position, fork) > 3f)
            {
                Vector3 to = fork - _truckGo.transform.position;
                to.y = 0f;
                float right = Vector3.Dot(_truckGo.transform.right, to);
                _input.Release(GameInput.Action.SteerLeft);
                _input.Release(GameInput.Action.SteerRight);
                if (right > 1.2f)
                    _input.Hold(GameInput.Action.SteerRight);
                else if (right < -1.2f)
                    _input.Hold(GameInput.Action.SteerLeft);
                t += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            _input.Release(GameInput.Action.Throttle);
            Assert.LessOrEqual(Flat(_truckGo.transform.position, fork), 3f, "truck reached the SITE forklift");
            Assert.Greater(jobs.Flow.DriveMinutes, 0.0);
            Assert.Greater(jobs.Fuel.GasGallons, 0.0);
            _input.Hold(GameInput.Action.Brake);
            float stop = 0f;
            while (stop < 8f && Mathf.Abs(truck.ForwardSpeed) > 0.4f)
            {
                stop += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            _input.Clear();
            truck.Exit(_player);
            yield return null;
            Assert.IsFalse(truck.Occupied);

            _player.PlaceFeet(new Vector3(fork.x + 1.5f, 0.05f, fork.z));
            yield return null;
            double clockBefore = jobs.Clock.Minutes;
            int rep = jobs.Flow.Reputation;
            Assert.IsTrue(jobs.InteractForklift());
            Assert.AreEqual("diagnose", jobs.Flow.Phase);
            jobs.Flow.RunCheck("leaks");
            Assert.AreEqual(clockBefore + 4.0, jobs.Clock.Minutes, 0.05);
            Assert.IsFalse(jobs.Flow.GuessFault("starter"));
            Assert.AreEqual(rep - 2, jobs.Flow.Reputation);
            Assert.AreEqual(1500, jobs.Wallet.Cash);
            Assert.IsTrue(jobs.Flow.GuessFault("hose"));
            Assert.IsTrue(jobs.InteractForklift());
            Assert.IsTrue(jobs.Flow.Installed);
            Assert.IsTrue(jobs.InteractForklift());
            Assert.AreEqual("invoice", jobs.Flow.Phase);
            Invoice expect = Economy.Quote(
                jobs.Flow.DiagnosisMinutes,
                jobs.Flow.RepairMinutes,
                jobs.Flow.DriveMinutes,
                0,
                jobs.Flow.Active.PartCost,
                jobs.Wallet.LaborRate,
                jobs.Wallet.ServiceCallFee,
                jobs.Wallet.TravelRate,
                jobs.Flow.Active.Major,
                0);
            Assert.AreEqual(1500 + jobs.Flow.LastInvoice.Profit, jobs.Wallet.Cash);
            Assert.AreEqual(expect.Total, jobs.Flow.LastInvoice.Total);
            Assert.AreEqual(expect.Profit, jobs.Flow.LastInvoice.Profit);
            Assert.AreEqual(expect.Labor, jobs.Flow.LastInvoice.Labor);
            Assert.AreEqual(expect.Travel, jobs.Flow.LastInvoice.Travel);
            yield return null;
            Assert.IsTrue(jobs.PanelText.Contains(Economy.Money(jobs.Flow.LastInvoice.Total)));

            jobs.CloseCurrentPanel();
            Assert.AreEqual("none", jobs.Flow.Phase);
            Assert.IsNull(jobs.Flow.Active);
            Assert.GreaterOrEqual(jobs.Flow.Offers.Count, 1);
            Assert.LessOrEqual(jobs.Flow.Offers.Count, 3);

            int cash = jobs.Wallet.Cash;
            int fuelCost = Economy.FuelCost(jobs.Fuel.GasGallons, jobs.Fuel.DieselGallons);
            int day = jobs.Calendar.Day;
            if (jobs.Clock.Minutes < 1080.0)
                jobs.Clock.Skip(1080.0 - jobs.Clock.Minutes);
            yield return null;
            Assert.AreEqual(day + 1, jobs.Calendar.Day);
            Assert.AreEqual(480.0, jobs.Clock.Minutes, 0.01);
            Assert.AreEqual("8:00 AM", jobs.Clock.Text());
            Assert.AreEqual(cash - fuelCost, jobs.Wallet.Cash);
            Assert.AreEqual(0.0, jobs.Fuel.GasGallons, 0.0000001);
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
