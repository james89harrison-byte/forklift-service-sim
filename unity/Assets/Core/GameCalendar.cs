namespace Forklift.Core
{
    /// Days, weeks, and 28-day months. Port of scripts/business/calendar.gd. Day 1 is Monday of week 1.
    public sealed class GameCalendar
    {
        static readonly string[] Weekdays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

        public int Day = 1;

        public int Span
        {
            get { return Economy.DaysPerWeek * Economy.WeeksPerMonth; }
        }

        public bool Advance()
        {
            int before = MonthSerial;
            Day += 1;
            return MonthSerial != before;
        }

        /// Zero on day 1. Advances when a week rolls, including the week that also opens a new month.
        public int WeekIndex
        {
            get { return (Day - 1) / Economy.DaysPerWeek; }
        }

        public int MonthSerial
        {
            get { return (Day - 1) / Span + 1; }
        }

        public int MonthNumber
        {
            get { return (MonthSerial - 1) % 12 + 1; }
        }

        public string Text()
        {
            int index = Day - 1;
            int span = Span;
            int serial = index / span + 1;
            int year = (serial - 1) / 12 + 1;
            int month = (serial - 1) % 12 + 1;
            int inMonth = index % span;
            int week = inMonth / Economy.DaysPerWeek + 1;
            string weekday = Weekdays[inMonth % Economy.DaysPerWeek];
            return weekday + "  Week " + week + "  Month " + month + "  Year " + year;
        }
    }
}
