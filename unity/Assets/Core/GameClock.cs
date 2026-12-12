using System;
using System.Globalization;

namespace Forklift.Core
{
    /// One real second is one game minute. The shift starts at 8:00 AM and ends at 6:00 PM.
    public sealed class GameClock
    {
        public double Minutes = Economy.DayStartMinutes;
        public bool Paused;

        public void Advance(double realSeconds)
        {
            if (Paused)
                return;
            Minutes += realSeconds;
        }

        public void Skip(double minutes)
        {
            Minutes += minutes;
        }

        public void ResetToMorning()
        {
            Minutes = Economy.DayStartMinutes;
        }

        public bool DayOver
        {
            get { return Math.Floor(Minutes) % 1440 >= Economy.DayEndMinutes; }
        }

        public string Text()
        {
            int minutes = (int)Math.Floor(Minutes) % 1440;
            if (minutes < 0)
                minutes += 1440;
            int hour = minutes / 60;
            int minute = minutes % 60;
            string suffix = hour < 12 ? "AM" : "PM";
            int hour12 = hour % 12;
            if (hour12 == 0)
                hour12 = 12;
            return hour12.ToString(CultureInfo.InvariantCulture) + ":" + minute.ToString("00", CultureInfo.InvariantCulture) + " " + suffix;
        }
    }
}
