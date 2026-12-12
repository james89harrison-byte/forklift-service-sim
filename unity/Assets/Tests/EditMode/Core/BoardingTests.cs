using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class BoardingTests
    {
        [Test]
        public void ExitFromCabHoodAndChase()
        {
            string[] cameras = { "CAB", "HOOD", "CHASE" };
            for (int i = 0; i < cameras.Length; i++)
            {
                string camera = cameras[i];
                var boarding = new Boarding();
                string entered = boarding.Decide(false, 0f, false, camera);
                Assert.AreEqual("enter", entered);
                boarding.Commit(entered);
                boarding.ReleaseF();
                string left = boarding.Decide(true, 0f, false, camera);
                Assert.AreEqual("exit", left);
                boarding.Commit(left);
                Assert.AreEqual("held", boarding.Decide(false, 0f, false, camera));
            }
        }

        [Test]
        public void SamePressDoesNotReenterOrExit()
        {
            var boarding = new Boarding();
            string entered = boarding.Decide(false, 0f, false, "CAB");
            Assert.AreEqual("enter", entered);
            boarding.Commit(entered);
            Assert.AreEqual("held", boarding.Decide(true, 0f, false, "CAB"));
            boarding.ReleaseF();
            string left = boarding.Decide(true, 0f, false, "HOOD");
            Assert.AreEqual("exit", left);
            boarding.Commit(left);
            Assert.AreEqual("held", boarding.Decide(false, 0f, false, "HOOD"));
            boarding.ReleaseF();
            Assert.AreEqual("enter", boarding.Decide(false, 0f, false, "HOOD"));
        }

        [Test]
        public void ExitRefusedWhenTheTruckIsNotSlow()
        {
            var boarding = new Boarding();
            boarding.Commit(boarding.Decide(false, 0f, false));
            boarding.ReleaseF();
            string fast = boarding.Decide(true, Boarding.ExitSpeedMps, false, "CHASE");
            Assert.AreEqual("too_fast", fast);
            boarding.Commit(fast);
            Assert.AreEqual(Boarding.SlowHint, boarding.Hint);
            string slow = boarding.Decide(true, Boarding.ExitSpeedMps - 0.01f, false, "CAB");
            Assert.AreEqual("exit", slow);
            string reversing = boarding.Decide(true, -Boarding.ExitSpeedMps, false, "CAB");
            Assert.AreEqual("too_fast", reversing);
        }

        [Test]
        public void CraneHookOnlyWhileOnFoot()
        {
            var boarding = new Boarding();
            Assert.AreEqual("hook", boarding.Decide(false, 0f, true, "CAB"));
            boarding.Commit(boarding.Decide(false, 0f, false));
            boarding.ReleaseF();
            Assert.AreEqual("exit", boarding.Decide(true, 0f, true, "CAB"));
        }

        [Test]
        public void ExitSpotIsBesideTheDoorOnTheGround()
        {
            var center = new Float3(0f, 1.15f, 0.15f);
            var half = new Float3(1.025f, 0.85f, 2.65f);
            var outside = new Float3(-2.05f, 0.05f, 1.25f);
            Float3 kept = Boarding.BesideDoor(outside, center, half, 0.4f, 0.2f);
            Assert.AreEqual(outside.X, kept.X, 0.0001f);
            Assert.AreEqual(outside.Y, kept.Y, 0.0001f);
            Assert.AreEqual(outside.Z, kept.Z, 0.0001f);
            var inside = new Float3(0.4f, 0.7f, 1.2f);
            Float3 pushed = Boarding.BesideDoor(inside, center, half, 0.4f, 0.2f);
            Assert.Less(pushed.X, center.X - half.X - 0.4f);
            Float3 feet = Boarding.FeetOnGround(new Float3(-2.05f, -0.4f, 1.25f), 0f);
            Assert.AreEqual(Boarding.FootLift, feet.Y, 0.001f);
            Assert.AreEqual(-2.05f, feet.X, 0.001f);
        }
    }
}
