using System.Collections;
using Forklift.Core;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Forklift.Tests
{
    public class BoardingFlowTests
    {
        GameObject _plane;
        GameObject _truckGo;
        VehicleController _truck;
        PlayerController _player;
        FakeInput _input;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _plane.transform.localScale = new Vector3(20f, 1f, 20f);
            _input = new FakeInput();
            GameInput.Use(_input);
            _truckGo = VehicleController.BuildRig(null);
            _truckGo.transform.position = new Vector3(0f, 0.5f, 0f);
            _truck = _truckGo.GetComponent<VehicleController>();
            _truck.Owned = true;
            Vector3 door = _truck.DoorWorld;
            door.y = 0.05f;
            _player = PlayerController.Create(door + new Vector3(-1.2f, 0f, 0f), 90f);
            var look = _player.GetComponentInChildren<FirstPersonLook>();
            look.Pitch = 12f;
            look.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            GameInput.Reset();
            if (_player != null)
                Object.Destroy(_player.gameObject);
            if (_truckGo != null)
                Object.Destroy(_truckGo);
            if (_plane != null)
                Object.Destroy(_plane);
        }

        [UnityTest]
        public IEnumerator EnterThenExitWhenSlowAndNotOnTheSamePress()
        {
            _input.Press(GameInput.Action.EnterExit);
            yield return null;
            Assert.IsTrue(_truck.Occupied, "F at the door gets in");
            _input.ClearPressed();
            yield return null;
            Assert.IsTrue(_truck.Occupied, "holding F does not immediately get out");
            _input.Clear();
            yield return null;
            _input.Press(GameInput.Action.EnterExit);
            yield return null;
            Assert.IsFalse(_truck.Occupied, "F gets out under 2 m/s");
            Assert.IsTrue(_truck.ParkingBrake);
            _input.ClearPressed();
            yield return null;
            Assert.IsFalse(_truck.Occupied, "the same press does not get back in");
        }

        [UnityTest]
        public IEnumerator ExitRefusedAtTwoMetersPerSecond()
        {
            _truck.Enter(_player);
            yield return null;
            _input.Clear();
            yield return null;
            _truck.GetComponent<Rigidbody>().linearVelocity = _truck.transform.forward * 3f;
            _input.Press(GameInput.Action.EnterExit);
            yield return null;
            Assert.IsTrue(_truck.Occupied);
            Assert.AreEqual(Boarding.SlowHint, _truck.Rules.Hint);
        }
    }
}
