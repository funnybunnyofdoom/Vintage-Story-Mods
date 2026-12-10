using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace calendar.src
{
    /// <summary>The date a calendar shows: month, day of month and the local season.</summary>
    public readonly struct CalendarDate
    {
        /// <summary>Highest day that has a texture (blocktypes/calendarblock.json, textures/block/1..30.png).</summary>
        public const int MaxDay = 30;

        public readonly string Month;  // "january" .. "december"
        public readonly int Day;       // 1 .. MaxDay
        public readonly string Season; // "spring", "summer", "fall", "winter"

        public CalendarDate(string month, int day, string season)
        {
            Month = month;
            Day = day;
            Season = season;
        }

        public string Key => Month + "-" + Day + "-" + Season;

        public static CalendarDate Now(IWorldAccessor world, BlockPos pos)
        {
            IGameCalendar calendar = world.Calendar;
            int day = (calendar.DayOfYear % calendar.DaysPerMonth) + 1;
            day = Math.Clamp(day, 1, MaxDay);
            string month = calendar.MonthName.ToString().ToLowerInvariant();
            string season = calendar.GetSeason(pos).ToString().ToLowerInvariant();
            return new CalendarDate(month, day, season);
        }
    }
}
