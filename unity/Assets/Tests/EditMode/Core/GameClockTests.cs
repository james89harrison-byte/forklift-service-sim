using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class GameClockTests
    {
        [Test]
        public void MorningIsEightAm()
        {
            var clock = new GameClock();
            Assert.AreEqual(480, clock.Minutes, 0.0001);
            Assert.AreEqual("8:00 AM", clock.Text());
        }

        [Test]
        public void ClockTextAroundNoonAndMidnight()
        {
            var clock = new GameClock();
            clock.Minutes = 0;
            Assert.AreEqual("12:00 AM", clock.Text());
            clock.Minutes = 719;
            Assert.AreEqual("11:59 AM", clock.Text());
            clock.Minutes = 720;
            Assert.AreEqual("12:00 PM", clock.Text());
            clock.Minutes = 1080;
            Assert.AreEqual("6:00 PM", clock.Text());
            clock.Minutes = 1500;
            Assert.AreEqual("1:00 AM", clock.Text());
        }

        [Test]
        public void DayOverStartsAtSixPm()
        {
            var clock = new GameClock();
            clock.Minutes = 1079.9;
            Assert.IsFalse(clock.DayOver);
            clock.Minutes = 1080;
            Assert.IsTrue(clock.DayOver);
        }

        [Test]
        public void AdvanceAddsRealSecondsAsMinutes()
        {
            var clock = new GameClock();
            clock.Advance(10);
            Assert.AreEqual(490, clock.Minutes, 0.0001);
        }

        [Test]
        public void PausedClockDoesNotMove()
        {
            var clock = new GameClock();
            clock.Paused = true;
            clock.Advance(10);
            Assert.AreEqual(480, clock.Minutes, 0.0001);
        }

        [Test]
        public void SkipAddsMinutesEvenWhenUsedByACheck()
        {
            var clock = new GameClock();
            clock.Skip(4);
            Assert.AreEqual(484, clock.Minutes, 0.0001);
        }

        [Test]
        public void ResetToMorningReturnsToEight()
        {
            var clock = new GameClock();
            clock.Minutes = 900;
            clock.ResetToMorning();
            Assert.AreEqual(480, clock.Minutes, 0.0001);
            Assert.AreEqual("8:00 AM", clock.Text());
        }
    }
}
