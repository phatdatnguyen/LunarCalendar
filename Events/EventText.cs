using System.Globalization;

namespace LunarCalendar.Events;

internal static class EventText
{
    internal static readonly string[] Weekdays =
        ["Chủ nhật", "Thứ hai", "Thứ ba", "Thứ tư", "Thứ năm", "Thứ sáu", "Thứ bảy"];
    public static string CalendarName(EventCalendar kind) => kind == EventCalendar.Lunar ? "Âm lịch" : "Dương lịch";
    public static string Solar(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    public static string Lunar(DateOnly date, int timeZone)
    {
        var lunar = CalendarEvent.Lunar(date, timeZone);
        return $"{lunar.Day:00}/{lunar.Month:00}/{lunar.Year:0000}" + (lunar.IsLeapMonth ? " nhuận" : "");
    }

    public static string Rule(CalendarEvent item, int timeZone)
    {
        bool lunar = item.Calendar == EventCalendar.Lunar;
        if (item.Repeat == Frequency.Once)
            return "Một lần · " + (lunar ? Lunar(item.Start, timeZone) : Solar(item.Start));
        if (item.Repeat == Frequency.Weekly)
            return Weekdays[(int)item.Start.DayOfWeek] + " hằng tuần";
        if (item.Pattern == MonthPattern.LastDayOfYear)
            return "Ngày cuối năm";
        string when = item.Pattern switch
        {
            MonthPattern.LastDay => "Ngày cuối",
            MonthPattern.NthWeekday => Weekdays[(int)item.Weekday] +
                (item.Ordinal == -1 ? " cuối" : $" lần {item.Ordinal}"),
            _ => $"Ngày {item.Day:00}"
        };
        when += item.Repeat == Frequency.Yearly ? $" tháng {item.Month:00} hằng năm" : " mỗi tháng";
        if (lunar)
            when += item.LeapMonths switch
            {
                LeapPolicy.Both => " · cả tháng nhuận",
                LeapPolicy.LeapOnly => " · chỉ tháng nhuận",
                LeapPolicy.PreferLeap => " · ưu tiên tháng nhuận",
                _ => " · tháng thường"
            };
        return when;
    }

    public static string DatePair(DateOnly date, int timeZone) =>
        $"{Solar(date)}  (DL)     {Lunar(date, timeZone)}  (ÂL)";
}
