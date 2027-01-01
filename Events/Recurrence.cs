namespace LunarCalendar.Events;

internal static class Recurrence
{
    // Generate candidates from the original rule so a short month never shifts later dates.
    public static IEnumerable<DateOnly> Dates(CalendarEvent item, DateOnly from, DateOnly to, int timeZone = CalendarEvent.Vietnam)
    {
        if (!item.Enabled) yield break;
        if (from < item.Start) from = item.Start;
        if (item.End is DateOnly end && end < to) to = end;
        if (from > to) yield break;

        if (item.Repeat == Frequency.Once)
        {
            if (from == item.Start) yield return from;
            yield break;
        }
        if (item.Repeat == Frequency.Weekly)
        {
            int offset = ((int)item.Start.DayOfWeek - (int)from.DayOfWeek + 7) % 7;
            for (int day = from.DayNumber + offset; day <= to.DayNumber; day += 7)
                yield return DateOnly.FromDayNumber(day);
            yield break;
        }

        var candidates = item.Calendar == EventCalendar.Solar ? Solar(item, from, to) : Lunar(item, from, to, timeZone);
        foreach (var date in candidates)
            if (date >= from && date <= to)
                yield return date;
    }

    public static Dictionary<DateOnly, List<CalendarEvent>> InRange(IEnumerable<CalendarEvent> events,
        DateOnly from, DateOnly to, int timeZone = CalendarEvent.Vietnam)
    {
        Dictionary<DateOnly, List<CalendarEvent>> result = [];
        foreach (var item in events)
            foreach (var date in Dates(item, from, to, timeZone))
            {
                if (!result.TryGetValue(date, out var entries))
                    result[date] = entries = [];
                entries.Add(item);
            }
        return result;
    }

    private static int DayInMonth(CalendarEvent item, int length)
    {
        if (item.Pattern is MonthPattern.LastDay or MonthPattern.LastDayOfYear)
            return length;
        if (item.Day <= length) return item.Day;
        return item.Missing == MissingDay.LastDay ? length : 0;
    }

    private static IEnumerable<DateOnly> Solar(CalendarEvent item, DateOnly from, DateOnly to)
    {
        for (int year = from.Year; year <= to.Year; year++)
        {
            int first = year == from.Year ? from.Month : 1;
            int last = year == to.Year ? to.Month : 12;
            for (int month = first; month <= last; month++)
            {
                if (item.Repeat == Frequency.Yearly &&
                    month != (item.Pattern == MonthPattern.LastDayOfYear ? 12 : item.Month)) continue;

                int length = DateTime.DaysInMonth(year, month);
                int day = DayInMonth(item, length);
                if (item.Pattern == MonthPattern.NthWeekday)
                {
                    int weekday = (int)item.Weekday;
                    if (item.Ordinal == -1)
                    {
                        var final = new DateOnly(year, month, length);
                        day = length - ((int)final.DayOfWeek - weekday + 7) % 7;
                    }
                    else
                    {
                        var start = new DateOnly(year, month, 1);
                        day = 1 + (weekday - (int)start.DayOfWeek + 7) % 7 + 7 * (item.Ordinal - 1);
                    }
                }
                // A missing fifth weekday is always skipped.
                if (day > 0 && day <= length) yield return new DateOnly(year, month, day);
            }
        }
    }

    private static IEnumerable<DateOnly> Lunar(CalendarEvent item, DateOnly from, DateOnly to, int zone)
    {
        LunarDate first = CalendarEvent.Lunar(from, zone);
        LunarDate last = CalendarEvent.Lunar(to, zone);
        for (int year = first.Year; year <= last.Year; year++)
        {
            int start = year == first.Year ? first.Month : 1;
            int end = year == last.Year ? last.Month : 12;
            for (int month = start; month <= end; month++)
            {
                bool yearEnd = item.Pattern == MonthPattern.LastDayOfYear;
                if (item.Repeat == Frequency.Yearly && month != (yearEnd ? 12 : item.Month)) continue;

                var info = CalendarConversion.GetLunarMonthInfo(month, year, zone);
                var policy = yearEnd ? LeapPolicy.PreferLeap : item.LeapMonths;
                for (int extra = 0; extra <= (info.HasLeapMonth ? 1 : 0); extra++)
                {
                    if (extra == 0 && (policy == LeapPolicy.LeapOnly ||
                        (policy == LeapPolicy.PreferLeap && info.HasLeapMonth))) continue;
                    if (extra == 1 && policy == LeapPolicy.RegularOnly) continue;

                    long k = info.Index + extra;
                    long firstDay = CalendarConversion.GetNewMoonDay(k, zone);
                    int length = (int)(CalendarConversion.GetNewMoonDay(k + 1, zone) - firstDay);
                    int day = DayInMonth(item, length);
                    if (day == 0) continue;

                    long number = firstDay - SolarDate.MinValue.JulianDayNumber + day - 1;
                    if (number >= from.DayNumber && number <= to.DayNumber)
                        yield return DateOnly.FromDayNumber((int)number);
                }
            }
        }
    }
}
