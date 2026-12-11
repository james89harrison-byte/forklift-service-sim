using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class TruckModelTests
    {
        TruckModel _truck;
        VehicleSpec _spec;

        [SetUp]
        public void SetUp()
        {
            _spec = VehicleSpec.Lightbody();
            _truck = new TruckModel(_spec);
        }

        [Test]
        public void ParkingBrakeHoldsWithNoDriveTorque()
        {
            Start();
            _truck.Step(0.05f, 1f, 0f, 0f, true, 0f);
            Assert.AreEqual(0f, _truck.MotorTorquePerWheel, 0.001f);
            float expected = _spec.Mass * _spec.ParkDecel * _spec.WheelRadius / _spec.BrakeWheels;
            Assert.AreEqual(expected, _truck.BrakeTorquePerWheel, 0.05f);
            Assert.Greater(_truck.BrakeTorquePerWheel, 1000f);
        }

        [Test]
        public void ServiceBrakeDecelMatchesThePickupPreset()
        {
            Start();
            _truck.Step(0.25f, 0f, 1f, 0f, false, 10f);
            float expected = _spec.Mass * _spec.ServiceDecel * _spec.WheelRadius / _spec.BrakeWheels;
            Assert.AreEqual(expected, _truck.BrakeTorquePerWheel, 0.05f);
            Assert.AreEqual(0f, _truck.MotorTorquePerWheel, 0.001f);
        }

        [Test]
        public void SteerAngleReachesTheLowSpeedLock()
        {
            for (int i = 0; i < 60; i++)
                _truck.Step(0.05f, 0f, 0f, 1f, true, 0f);
            Assert.AreEqual(_spec.MaxSteerDegrees, _truck.SteerAngleDegrees, 0.4f);
        }

        [Test]
        public void SteerAngleShrinksWithSpeed()
        {
            for (int i = 0; i < 80; i++)
                _truck.Step(0.05f, 0f, 0f, 1f, true, _spec.MaxSpeed);
            float locked = _spec.MaxSteerDegrees * _spec.HighSpeedSteerRatio;
            Assert.AreEqual(locked, _truck.SteerAngleDegrees, 0.4f);
            Assert.Less(_truck.SteerAngleDegrees, _spec.MaxSteerDegrees * 0.5f);
        }

        [Test]
        public void SpeedCapProducesNoForwardMotorTorque()
        {
            Start();
            _truck.Step(0.2f, 1f, 0f, 0f, false, _spec.MaxSpeed + 5f);
            Assert.LessOrEqual(_truck.MotorTorquePerWheel, 0f);
        }

        [Test]
        public void DriveForceIsSplitAcrossTheRearWheels()
        {
            Start();
            _truck.Step(0.3f, 1f, 0f, 0f, false, 0f);
            Assert.Greater(_truck.Power.DriveForce, 0f);
            float perWheel = _truck.Power.DriveForce * _spec.WheelRadius / _spec.DriveWheels;
            Assert.AreEqual(perWheel, _truck.MotorTorquePerWheel, 0.05f);
            Assert.AreEqual(2, _spec.DriveWheels);
            Assert.AreEqual(0f, _truck.BrakeTorquePerWheel, 0.001f);
        }

        [Test]
        public void GripScalesDownAtTheGovernorSpeed()
        {
            _truck.Step(0.05f, 0f, 0f, 0f, true, 0f);
            Assert.AreEqual(_spec.FrontGrip, _truck.FrontGripScale, 0.001f);
            Assert.AreEqual(_spec.RearGrip, _truck.RearGripScale, 0.001f);
            _truck.Step(0.05f, 0f, 0f, 0f, true, _spec.MaxSpeed);
            Assert.AreEqual(_spec.FrontGripFast, _truck.FrontGripScale, 0.001f);
            Assert.AreEqual(_spec.RearGripFast, _truck.RearGripScale, 0.001f);
        }

        [Test]
        public void DragIsZeroAtACreepAndPositiveAtSpeed()
        {
            _truck.Step(0.05f, 0f, 0f, 0f, true, 0f);
            Assert.AreEqual(0f, _truck.DragForce, 0.001f);
            _truck.Step(0.05f, 0f, 0f, 0f, true, 20f);
            Assert.Greater(_truck.DragForce, 100f);
        }

        [Test]
        public void BrakeKeyIsSAndReverseIsPageDown()
        {
            Assert.AreEqual("S", ControlBindings.Brake);
            Assert.AreEqual("W", ControlBindings.Throttle);
            Assert.AreEqual("PageDown", ControlBindings.RangeDown);
            Assert.AreEqual("PageUp", ControlBindings.RangeUp);
            Assert.AreEqual("K", ControlBindings.Neutral);
            Assert.AreEqual("I", ControlBindings.Engine);
            Assert.AreEqual("Space", ControlBindings.ParkingBrake);
            Assert.AreEqual("F", ControlBindings.EnterExit);
            Assert.AreNotEqual(ControlBindings.Brake, ControlBindings.RangeDown);
        }

        void Start()
        {
            _truck.Power.RequestIgnition();
            _truck.Step(0.6f, 0f, 0f, 0f, true, 0f);
            Assert.IsTrue(_truck.Power.Running);
            Assert.AreEqual("RUNNING", _truck.EngineState);
        }
    }
}
