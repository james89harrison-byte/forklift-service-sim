using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class CruiseControlTests
    {
        [Test]
        public void TwelveMphIsAboutFivePointThreeSixMetersPerSecond()
        {
            Assert.AreEqual(12f / Units.MpsToMph, CruiseControl.MinMps, 0.0001f);
            Assert.Greater(CruiseControl.MinMps, 5.3f);
            Assert.Less(CruiseControl.MinMps, 5.4f);
        }

        [Test]
        public void EngageRequiresEngineForwardGearParkOffAndTwelveMph()
        {
            var cruise = new CruiseControl();
            Assert.IsFalse(cruise.TryToggle(false, 1, false, CruiseControl.MinMps));
            Assert.IsFalse(cruise.Engaged);
            Assert.IsFalse(cruise.TryToggle(true, 0, false, CruiseControl.MinMps));
            Assert.IsFalse(cruise.TryToggle(true, -1, false, CruiseControl.MinMps + 2f));
            Assert.IsFalse(cruise.TryToggle(true, 2, true, CruiseControl.MinMps + 1f));
            Assert.IsFalse(cruise.TryToggle(true, 2, false, CruiseControl.MinMps - 0.05f));
            Assert.IsFalse(cruise.Engaged);

            Assert.IsTrue(cruise.TryToggle(true, 1, false, CruiseControl.MinMps));
            Assert.IsTrue(cruise.Engaged);
            Assert.AreEqual(CruiseControl.MinMps, cruise.TargetSpeedMps, 0.0001f);
        }

        [Test]
        public void ToggleAgainTurnsCruiseOff()
        {
            var cruise = EngagedAt(10f);
            Assert.IsFalse(cruise.TryToggle(true, 3, false, 10f));
            Assert.IsFalse(cruise.Engaged);
        }

        [Test]
        public void ThrottleIsTheMaxOfPedalAndSpeedError()
        {
            var cruise = EngagedAt(10f);
            Assert.AreEqual(0.56f, cruise.Throttle(0.1f, 8f, true, 2, false, 0f), 0.0001f);
            Assert.IsTrue(cruise.Engaged);
            Assert.AreEqual(0.9f, cruise.Throttle(0.9f, 8f, true, 2, false, 0f), 0.0001f);
            Assert.AreEqual(0.3f, cruise.Throttle(0.3f, 10f, true, 2, false, 0f), 0.0001f);
            Assert.AreEqual(1f, cruise.Throttle(0f, 0f, true, 2, false, 0f), 0.0001f);
        }

        [Test]
        public void DisengagedThrottleIsThePedal()
        {
            var cruise = new CruiseControl();
            Assert.AreEqual(0.25f, cruise.Throttle(0.25f, 20f, true, 3, false, 0f), 0.0001f);
            Assert.AreEqual(0f, cruise.Throttle(-1f, 4f, true, 1, false, 0f), 0.0001f);
            Assert.AreEqual(1f, cruise.Throttle(2f, 4f, true, 1, false, 0f), 0.0001f);
        }

        [Test]
        public void BrakeAbovePointZeroFiveCancels()
        {
            var cruise = EngagedAt(12f);
            Assert.AreEqual(0.4f, cruise.Throttle(0.4f, 12f, true, 2, false, 0.05f), 0.0001f);
            Assert.IsTrue(cruise.Engaged);
            Assert.AreEqual(0.4f, cruise.Throttle(0.4f, 12f, true, 2, false, 0.06f), 0.0001f);
            Assert.IsFalse(cruise.Engaged);
        }

        [Test]
        public void OverspeedAboveTwoPointEightCancels()
        {
            var cruise = EngagedAt(10f);
            float atLimit = 10f + CruiseControl.OverspeedMps - 0.02f;
            Assert.AreEqual(0f, cruise.Throttle(0f, atLimit, true, 3, false, 0f), 0.0001f);
            Assert.IsTrue(cruise.Engaged);
            Assert.AreEqual(0.2f, cruise.Throttle(0.2f, 10f + CruiseControl.OverspeedMps + 0.05f, true, 3, false, 0f), 0.0001f);
            Assert.IsFalse(cruise.Engaged);
        }

        [Test]
        public void ParkingBrakeEngineOffNeutralAndReverseCancel()
        {
            AssertCancels(true, 2, true, 0f);
            AssertCancels(false, 2, false, 0f);
            AssertCancels(true, 0, false, 0f);
            AssertCancels(true, -1, false, 0f);
        }

        static void AssertCancels(bool running, int gear, bool park, float brake)
        {
            var cruise = EngagedAt(12f);
            float pedal = 0.35f;
            Assert.AreEqual(pedal, cruise.Throttle(pedal, 12f, running, gear, park, brake), 0.0001f);
            Assert.IsFalse(cruise.Engaged);
        }

        static CruiseControl EngagedAt(float speed)
        {
            var cruise = new CruiseControl();
            Assert.IsTrue(cruise.TryToggle(true, 2, false, speed));
            return cruise;
        }
    }
}
