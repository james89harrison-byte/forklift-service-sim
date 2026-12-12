using System.Collections;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Forklift.Tests
{
    public class VehicleDriveTests
    {
        GameObject _plane;
        GameObject _truckGo;
        VehicleController _truck;
        FakeInput _input;

        [SetUp]
        public void SetUp()
        {
            _plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _plane.transform.localScale = new Vector3(40f, 1f, 40f);
            _input = new FakeInput();
            GameInput.Use(_input);
            _truckGo = VehicleController.BuildRig(null);
            _truckGo.transform.position = new Vector3(0f, 0.6f, 0f);
            _truck = _truckGo.GetComponent<VehicleController>();
            _truck.Owned = true;
        }

        [TearDown]
        public void TearDown()
        {
            GameInput.Reset();
            if (_truckGo != null)
                Object.Destroy(_truckGo);
            if (_plane != null)
                Object.Destroy(_plane);
        }

        [UnityTest]
        public IEnumerator StartsParkedWithTheEngineOff()
        {
            yield return null;
            Assert.IsFalse(_truck.Model.Power.Running);
            Assert.IsTrue(_truck.ParkingBrake);
            Assert.AreEqual("ENGINE OFF", _truck.Model.EngineState);
        }

        [UnityTest]
        public IEnumerator ThrottlePassesEightMetersPerSecondThenBrakes()
        {
            var player = PlayerController.Create(_truck.DoorWorld + new Vector3(-1.5f, 0f, 0f), 0f);
            _truck.Enter(player);
            yield return new WaitForSeconds(1f);
            _input.Press(GameInput.Action.Engine);
            yield return null;
            _input.ClearPressed();
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(_truck.Model.Power.Running);
            _input.Press(GameInput.Action.ParkingBrake);
            yield return null;
            _input.ClearPressed();
            Assert.IsFalse(_truck.ParkingBrake);
            _input.Hold(GameInput.Action.Throttle);
            yield return FixedSeconds(8f);
            Assert.Greater(_truck.ForwardSpeed, 8f);
            Assert.Greater(Vector3.Dot(_truckGo.transform.up, Vector3.up), 0.6f);
            _input.Release(GameInput.Action.Throttle);
            _input.Hold(GameInput.Action.Brake);
            float t = 0f;
            while (t < 10f && Mathf.Abs(_truck.ForwardSpeed) > 0.5f)
            {
                t += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
            Assert.Less(Mathf.Abs(_truck.ForwardSpeed), 0.8f);
            Object.Destroy(player.gameObject);
        }

        [UnityTest]
        public IEnumerator SteeringChangesHeading()
        {
            var player = PlayerController.Create(_truck.DoorWorld + new Vector3(-1.5f, 0f, 0f), 0f);
            _truck.Enter(player);
            yield return new WaitForSeconds(1f);
            _input.Press(GameInput.Action.Engine);
            yield return null;
            _input.ClearPressed();
            yield return new WaitForSeconds(0.8f);
            _input.Press(GameInput.Action.ParkingBrake);
            yield return null;
            _input.ClearPressed();
            _input.Hold(GameInput.Action.Throttle);
            yield return FixedSeconds(2f);
            float before = _truckGo.transform.eulerAngles.y;
            _input.Hold(GameInput.Action.SteerLeft);
            yield return FixedSeconds(3f);
            float delta = Mathf.DeltaAngle(before, _truckGo.transform.eulerAngles.y);
            Assert.Greater(Mathf.Abs(delta), 2f);
            Assert.Greater(Vector3.Dot(_truckGo.transform.up, Vector3.up), 0.6f);
            Object.Destroy(player.gameObject);
        }

        static IEnumerator FixedSeconds(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
        }
    }
}
