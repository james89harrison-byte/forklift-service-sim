using System.Collections;
using Forklift.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Forklift.Tests
{
    public class PlayerWalkTests
    {
        GameObject _plane;
        PlayerController _player;
        FakeInput _input;

        [SetUp]
        public void SetUp()
        {
            _plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _plane.transform.localScale = new Vector3(20f, 1f, 20f);
            _input = new FakeInput();
            GameInput.Use(_input);
            _player = PlayerController.Create(new Vector3(0f, 0.05f, 0f), 0f);
        }

        [TearDown]
        public void TearDown()
        {
            GameInput.Reset();
            if (_player != null)
                Object.Destroy(_player.gameObject);
            if (_plane != null)
                Object.Destroy(_plane);
        }

        [UnityTest]
        public IEnumerator WalkSpeedIsAboutFourPointFive()
        {
            _input.Hold(GameInput.Action.MoveForward);
            yield return Travel(2f);
            AssertNear(_player.Body.velocity, PlayerController.WalkSpeed);
        }

        [UnityTest]
        public IEnumerator RunSpeedIsAboutSevenPointEight()
        {
            _input.Hold(GameInput.Action.MoveForward);
            _input.Hold(GameInput.Action.Run);
            yield return Travel(2f);
            AssertNear(_player.Body.velocity, PlayerController.RunSpeed);
        }

        static IEnumerator Travel(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        static void AssertNear(Vector3 velocity, float expect)
        {
            velocity.y = 0f;
            Assert.AreEqual(expect, velocity.magnitude, expect * 0.1f);
        }
    }
}
