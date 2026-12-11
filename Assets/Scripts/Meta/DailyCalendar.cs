using System;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Day numbers for daily content (Daily Run, missions, login streak). Days change at
    /// midnight UTC so every player shares the same day. Day 0 means "never".
    /// </summary>
    public static class DailyCalendar
    {
        private static readonly DateTime Epoch = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Day number for a UTC time. 2026-01-01 is day 1.</summary>
        public static int Day(DateTime utcNow)
        {
            return (int)(utcNow.Date - Epoch).TotalDays + 1;
        }

        public static int Today()
        {
            return Day(DateTime.UtcNow);
        }

        /// <summary>The UTC date of a day number.</summary>
        public static DateTime Date(int day)
        {
            return Epoch.AddDays(day - 1);
        }

        /// <summary>Time left until the next day starts.</summary>
        public static TimeSpan UntilNextDay(DateTime utcNow)
        {
            return utcNow.Date.AddDays(1) - utcNow;
        }

        /// <summary>"5H 12M" style countdown for menus.</summary>
        public static string FormatCountdown(TimeSpan time)
        {
            if (time.TotalHours >= 1) return (int)time.TotalHours + "H " + time.Minutes + "M";
            return Math.Max(1, time.Minutes) + "M";
        }
    }

}
