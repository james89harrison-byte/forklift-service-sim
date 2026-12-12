using Forklift.Core;
using NUnit.Framework;

namespace Forklift.Tests
{
    public class GameCalendarTests
    {
        [Test]
        public void DayOneIsMondayWeekOne()
        {
            var calendar = new GameCalendar();
            Assert.AreEqual("Mon  Week 1  Month 1  Year 1", calendar.Text());
        }

        [Test]
        public void DayEightIsTheSecondWeek()
        {
            var calendar = new GameCalendar();
            calendar.Day = 8;
            Assert.AreEqual("Mon  Week 2  Month 1  Year 1", calendar.Text());
        }

        [Test]
        public void DayTwentyEightIsSundayOfWeekFour()
        {
            var calendar = new GameCalendar();
            calendar.Day = 28;
            Assert.AreEqual("Sun  Week 4  Month 1  Year 1", calendar.Text());
        }

        [Test]
        public void DayTwentyNineOpensMonthTwo()
        {
            var calendar = new GameCalendar();
            calendar.Day = 29;
            Assert.AreEqual("Mon  Week 1  Month 2  Year 1", calendar.Text());
            Assert.AreEqual(2, calendar.MonthNumber);
        }

        [Test]
        public void AdvanceFromDayOneStaysInTheMonth()
        {
            var calendar = new GameCalendar();
            Assert.IsFalse(calendar.Advance());
            Assert.AreEqual(2, calendar.Day);
        }

        [Test]
        public void AdvanceFromDayTwentyEightChangesTheMonth()
        {
            var calendar = new GameCalendar();
            calendar.Day = 28;
            Assert.IsTrue(calendar.Advance());
            Assert.AreEqual(29, calendar.Day);
            Assert.AreEqual(2, calendar.MonthSerial);
        }

        [Test]
        public void DayThreeThirtySevenIsYearTwo()
        {
            var calendar = new GameCalendar();
            calendar.Day = 337;
            Assert.AreEqual("Mon  Week 1  Month 1  Year 2", calendar.Text());
        }
    }
}
