namespace LunarCalendar.Events;

// Numeric fields cover the whole app range, including lunar year 0 and leap months.
internal sealed class CalendarDateBox : FlowLayoutPanel
{
    private readonly EventCalendar kind;
    private readonly int timeZone;
    private readonly DateNumberBox day;
    private readonly DateNumberBox month;
    private readonly DateNumberBox year;
    private readonly CheckBox leap;
    public event Action? DateEdited;
    public int? Day => day.Number;
    public int? Month => month.Number;
    public bool IsLeap => leap.Checked;

    public CalendarDateBox(string prefix, EventCalendar kind, DateOnly initial, int timeZone)
    {
        Name = prefix;
        this.kind = kind;
        this.timeZone = timeZone;
        WrapContents = false;
        Width = 310;
        Height = 32;
        Margin = Padding.Empty;
        bool lunar = kind == EventCalendar.Lunar;
        var value = lunar ? CalendarEvent.Lunar(initial, timeZone) : null;
        day = Number("Day", 1, lunar ? 30 : 31, value?.Day ?? initial.Day, 48);
        month = Number("Month", 1, 12, value?.Month ?? initial.Month, 48);
        year = Number("Year", lunar ? 0 : 1, 9999, value?.Year ?? initial.Year, 72);
        leap = new CheckBox
        {
            Name = prefix + "Leap", AutoSize = true, Text = "Nhuận",
            Checked = value?.IsLeapMonth ?? false, Visible = lunar
        };
        Controls.AddRange([day, Slash(), month, Slash(), year, leap]);
        leap.CheckedChanged += (_, _) => DateEdited?.Invoke();

        DateNumberBox Number(string suffix, int min, int max, int current, int width)
        {
            DateNumberBox field = new()
            {
                Name = prefix + suffix, Minimum = min, Maximum = max, Value = current,
                Width = width, Margin = new Padding(0, 2, 0, 0),
                AccessibleName = suffix switch { "Day" => "Ngày", "Month" => "Tháng", _ => "Năm" }
            };
            field.TextChanged += (_, _) => DateEdited?.Invoke();
            return field;
        }

        static Label Slash() => new() { Text = "/", AutoSize = true, Margin = new Padding(1, 4, 1, 0) };
    }

    public DateOnly ReadDate()
    {
        int d = day.Read(), m = month.Read(), y = year.Read();
        if (kind == EventCalendar.Solar)
        {
            if (d > DateTime.DaysInMonth(y, m))
                throw new ArgumentException("Ngày dương lịch không tồn tại trong tháng đã chọn.");
            return new DateOnly(y, m, d);
        }
        if (IsLeap && !CalendarConversion.GetLunarMonthInfo(m, y, timeZone).HasLeapMonth)
            throw new ArgumentException("Năm này không có tháng nhuận đã chọn.");
        if (d > LunarDate.GetNumberOfDaysInMonth(m, IsLeap, y, timeZone))
            throw new ArgumentException("Tháng âm lịch này chỉ có 29 ngày.");
        var date = new LunarDate(d, m, IsLeap, y, timeZone);
        if (date.JulianDayNumber < SolarDate.MinValue.JulianDayNumber ||
            date.JulianDayNumber > SolarDate.MaxValue.JulianDayNumber)
            throw new ArgumentException("Ngày nằm ngoài phạm vi lịch dương từ năm 1 đến 9999.");
        return DateOnly.FromDateTime(date.ToSolarDate().ToDateTime());
    }
}

// NumericUpDown.Value commits pending text, silently clamping it to the range.
// Read the edit text directly so preview and save always use what the user sees.
internal sealed class DateNumberBox : NumericUpDown
{
    public int? Number => int.TryParse(Text, System.Globalization.NumberStyles.None,
        System.Globalization.CultureInfo.InvariantCulture, out int n) && n >= Minimum && n <= Maximum ? n : null;

    public int Read() => Number ?? throw new ArgumentException(
        $"{AccessibleName} phải là số nguyên từ {Minimum} đến {Maximum}.");

    protected override void ValidateEditText()
    {
        if (Number.HasValue) base.ValidateEditText();
    }

    protected override void UpdateEditText()
    {
        // Losing focus also triggers formatting, independently of validation.
        if (!UserEdit || Number.HasValue) base.UpdateEditText();
    }
}
