using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class PowertrainTests
    {
        Powertrain _power;

        [SetUp]
        public void SetUp()
        {
            _power = new Powertrain();
            _power.SetupPickup();
        }

        [Test]
        public void PickupHasFourForwardGearsAndAFullTank()
        {
            Assert.AreEqual(4, _power.ForwardGearCount());
            Assert.AreEqual(76f, _power.FuelCapacity, 0.001f);
            Assert.AreEqual(76f, _power.FuelLiters, 0.001f);
            Assert.AreEqual("D1", _power.GearLabel());
        }

        [Test]
        public void EngineStaysOffUntilTheKey()
        {
            Assert.IsFalse(_power.Running);
            Assert.IsFalse(_power.Cranking);
            _power.Step(0.1f, 1f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.AreEqual(0f, _power.DriveForce, 0.001f);
            Assert.IsFalse(_power.Running);
        }

        [Test]
        public void IgnitionCranksThenIdles()
        {
            _power.RequestIgnition();
            Assert.IsTrue(_power.Cranking);
            Assert.AreEqual(80f, _power.Rpm, 0.01f);
            _power.Step(0.2f, 0f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.IsTrue(_power.Cranking);
            Assert.AreEqual(0f, _power.DriveForce, 0.001f);
            _power.Step(0.4f, 0f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.IsTrue(_power.Running);
            Assert.IsFalse(_power.Cranking);
            Assert.AreEqual(680f, _power.Rpm, 0.01f);
        }

        [Test]
        public void SecondKeyStopsTheEngine()
        {
            _power.RequestIgnition();
            _power.Step(0.6f, 0f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.IsTrue(_power.Running);
            _power.RequestIgnition();
            Assert.IsFalse(_power.Running);
            _power.Step(0.2f, 1f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.AreEqual(0f, _power.DriveForce, 0.001f);
        }

        [Test]
        public void EmptyTankDoesNotCrank()
        {
            _power.FuelLiters = 0f;
            _power.RequestIgnition();
            Assert.IsFalse(_power.Cranking);
            Assert.IsFalse(_power.Running);
        }

        [Test]
        public void TorqueCurveInterpolatesBetweenKnots()
        {
            Assert.AreEqual(0.42f, _power.TorqueMultiplier(600f), 0.0001f);
            Assert.AreEqual(0.56f, _power.TorqueMultiplier(900f), 0.0001f);
            Assert.AreEqual(1f, _power.TorqueMultiplier(2500f), 0.0001f);
            Assert.AreEqual(0.48f, _power.TorqueMultiplier(5000f), 0.0001f);
            Assert.AreEqual(0.42f, _power.TorqueMultiplier(100f), 0.0001f);
        }

        [Test]
        public void NeutralDoesNotDrive()
        {
            Run();
            _power.SelectNeutral();
            Assert.AreEqual(0, _power.Gear);
            Assert.AreEqual("N", _power.GearLabel());
            _power.Step(0.2f, 1f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.AreEqual(0f, _power.DriveForce, 0.001f);
            Assert.AreEqual(0, _power.Gear);
        }

        [Test]
        public void PageDownSelectsReverseAndPageUpReturnsToDrive()
        {
            Run();
            _power.AutoRange(-1);
            Assert.AreEqual(0, _power.Gear);
            _power.AutoRange(-1);
            Assert.AreEqual(-1, _power.Gear);
            Assert.AreEqual("R", _power.GearLabel());
            _power.Step(0.3f, 1f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.Less(_power.DriveForce, 0f);
            _power.AutoRange(1);
            Assert.AreEqual(0, _power.Gear);
            _power.AutoRange(1);
            Assert.Greater(_power.Gear, 0);
            Assert.AreEqual("D" + _power.Gear, _power.GearLabel());
        }

        [Test]
        public void AutomaticUpshiftsOnceRoadSpeedPassesTheShiftPoint()
        {
            Run();
            Assert.AreEqual(1, _power.Gear);
            // Gear 1 kinematic rpm crosses 2550 near 9 m/s. 12 m/s is past it and above 3 m/s.
            _power.Step(0.2f, 1f, 12f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.AreEqual(2, _power.Gear);
            Assert.AreEqual("D2", _power.GearLabel());
        }

        [Test]
        public void AutomaticDownshiftsWhenTheGearRpmFallsToTheDownshiftPoint()
        {
            Run();
            _power.Step(0.2f, 1f, 12f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.AreEqual(2, _power.Gear);
            for (int i = 0; i < 12; i++)
                _power.Step(0.1f, 0.2f, 2f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.AreEqual(1, _power.Gear);
        }

        [Test]
        public void ManualShiftsOneGearAtATime()
        {
            Run();
            _power.ToggleAuto();
            Assert.IsFalse(_power.Auto);
            _power.ManualShift(1);
            Assert.AreEqual(2, _power.Gear);
            Assert.AreEqual("2", _power.GearLabel());
            _power.ManualShift(-1);
            Assert.AreEqual(1, _power.Gear);
            _power.ToggleAuto();
            Assert.IsTrue(_power.Auto);
        }

        [Test]
        public void DriveForceDropsToZeroAboveTheSpeedCap()
        {
            Run();
            _power.Step(0.2f, 1f, 40f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.LessOrEqual(_power.DriveForce, 0f);
        }

        [Test]
        public void ReverseIsRefusedWhileRollingForward()
        {
            Run();
            _power.AutoRange(-1);
            Assert.AreEqual(0, _power.Gear);
            _power.Step(0.05f, 0f, 5f, 0.357f, 2300f, 34.5f, 5.4f);
            _power.AutoRange(-1);
            Assert.AreEqual(0, _power.Gear);
            Assert.IsTrue(_power.ShiftDenied);
        }

        void Run()
        {
            _power.RequestIgnition();
            _power.Step(0.6f, 0f, 0f, 0.357f, 2300f, 34.5f, 5.4f);
            Assert.IsTrue(_power.Running);
        }
    }
}
