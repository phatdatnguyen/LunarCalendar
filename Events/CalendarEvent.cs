namespace LunarCalendar.Events;

internal enum EventCalendar { Solar, Lunar }
internal enum Frequency { Once, Weekly, Monthly, Yearly }
internal enum MonthPattern { Day, LastDay, NthWeekday, LastDayOfYear }
internal enum LeapPolicy { RegularOnly, Both, LeapOnly, PreferLeap }
internal enum MissingDay { LastDay, Skip }

// Bounds are inclusive civil dates. Day and Month describe the repeating rule in its own calendar.
internal sealed record CalendarEvent
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required EventCalendar Calendar { get; init; }
    public required DateOnly Start { get; init; }
    public DateOnly? End { get; init; }
    public required Frequency Repeat { get; init; }
    public MonthPattern Pattern { get; init; }
    public int Day { get; init; }
    public int Month { get; init; }
    public DayOfWeek Weekday { get; init; }
    public int Ordinal { get; init; } // -1 means last.
    public LeapPolicy LeapMonths { get; init; }
    public MissingDay Missing { get; init; }
    public bool Enabled { get; init; } = true;
    public string Color { get; init; } = "#2266BB";
    public string Notes { get; init; } = "";

    internal const int Vietnam = 7;
    internal static LunarDate Lunar(DateOnly date, int timeZone = Vietnam) =>
        new SolarDate(date.ToDateTime(TimeOnly.MinValue)).ToLunarDate(timeZone);

    internal void Validate()
    {
        if (Id == Guid.Empty || !Enum.IsDefined(Calendar) || !Enum.IsDefined(Repeat)
            || !Enum.IsDefined(Pattern) || !Enum.IsDefined(LeapMonths) || !Enum.IsDefined(Missing))
            throw new ArgumentException("Mã hoặc loại sự kiện không hợp lệ.");
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 150 || Title.Any(char.IsControl))
            throw new ArgumentException("Nhập tên sự kiện trên một dòng, tối đa 150 ký tự.");
        if (Notes is null || Notes.Length > 4000 || Notes.Contains('\0'))
            throw new ArgumentException("Ghi chú không hợp lệ hoặc dài quá 4.000 ký tự.");
        if (Color is not { Length: 7 } || Color[0] != '#' || !Color.Skip(1).All(Uri.IsHexDigit))
            throw new ArgumentException("Màu sự kiện phải có dạng #RRGGBB.");
        if (End < Start)
            throw new ArgumentException("Ngày kết thúc không được trước ngày bắt đầu.");
        if (!Enum.IsDefined(Weekday) || Ordinal is < -1 or > 5 ||
            Day < 0 || Day > (Calendar == EventCalendar.Lunar ? 30 : 31) || Month is < 0 or > 12)
            throw new ArgumentException("Thông số ngày, tháng hoặc thứ không hợp lệ.");
        if (Calendar == EventCalendar.Lunar && Repeat == Frequency.Weekly)
            throw new ArgumentException("Lặp hằng tuần chỉ áp dụng cho dương lịch.");
        if (Repeat is Frequency.Once or Frequency.Weekly)
        {
            if (Pattern != MonthPattern.Day || (Repeat == Frequency.Once && End != null))
                throw new ArgumentException("Quy tắc lặp không hợp lệ.");
            return;
        }
        if (Pattern == MonthPattern.LastDayOfYear)
        {
            if (Repeat != Frequency.Yearly)
                throw new ArgumentException("Ngày cuối năm chỉ áp dụng cho sự kiện hằng năm.");
            return;
        }
        if (Repeat == Frequency.Yearly && Month is < 1 or > 12)
            throw new ArgumentException("Chọn tháng từ 1 đến 12.");
        if (Pattern == MonthPattern.NthWeekday && (Calendar != EventCalendar.Solar || Ordinal == 0))
            throw new ArgumentException("Thứ hoặc số lần xuất hiện không hợp lệ.");
        if (Pattern == MonthPattern.Day)
        {
            int limit = Calendar == EventCalendar.Lunar ? 30 :
                Repeat == Frequency.Yearly ? DateTime.DaysInMonth(2000, Month) : 31;
            if (Day < 1 || Day > limit)
                throw new ArgumentException($"Chọn ngày từ 1 đến {limit}.");
        }
    }
}
