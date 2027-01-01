namespace LunarCalendar.Events;

internal sealed class EventEditorForm : Form
{
    private readonly EventCalendar kind;
    private readonly int timeZone;
    private readonly Guid id;
    private readonly TextBox title = new() { Name = "eventTitle", MaxLength = 150, PlaceholderText = "Nhập tên sự kiện" };
    private readonly TextBox notes = new() { Name = "eventNotes", MaxLength = 4000, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly CheckBox enabled = new() { Name = "eventEnabled", Text = "Kích hoạt", AutoSize = true };
    private readonly Button color = new() { Name = "eventColor", Text = "Chọn màu…", FlatStyle = FlatStyle.Flat };
    private readonly CalendarDateBox start;
    private readonly CalendarDateBox end;
    private readonly CheckBox hasEnd = new() { Name = "hasEnd", Text = "Đến hết ngày (DL)", AutoSize = true };
    private readonly ComboBox repeat;
    private readonly ComboBox pattern = Choices("pattern", "Theo ngày", "Ngày cuối tháng");
    private readonly ComboBox weekday = Choices("weekday", EventText.Weekdays);
    private readonly ComboBox ordinal = Choices("ordinal", "Lần 1", "Lần 2", "Lần 3", "Lần 4", "Lần 5", "Cuối cùng");
    private readonly DateNumberBox day = new() { Name = "repeatDay", AccessibleName = "Ngày lặp", Minimum = 1, Maximum = 31 };
    private readonly DateNumberBox month = new() { Name = "repeatMonth", AccessibleName = "Tháng lặp", Minimum = 1, Maximum = 12 };
    private readonly ComboBox leap = Choices("leapPolicy", "Chỉ tháng thường", "Cả tháng thường và tháng nhuận",
        "Chỉ tháng nhuận", "Ưu tiên tháng nhuận nếu có");
    private readonly ComboBox missing = Choices("missingDay", "Dùng ngày cuối tháng", "Bỏ qua lần này");
    private readonly Label preview = new() { Name = "eventPreview", UseMnemonic = false };
    private readonly Label description = new() { Name = "ruleDescription", UseMnemonic = false };
    private readonly Label message = new() { Name = "validationMessage", ForeColor = Color.Firebrick, UseMnemonic = false };
    private readonly Button save = new() { Name = "saveEvent", Text = "Lưu" };
    private readonly Label monthLabel;
    private readonly Label dayLabel;
    private readonly Label leapLabel;
    private readonly Label missingLabel;
    private readonly Label patternLabel;
    private readonly Label notesLabel;
    private bool customDay;
    private bool customMonth;
    private bool customLeap;
    private bool updating;
    private bool IsLunar => kind == EventCalendar.Lunar;
    private Frequency Repeat => IsLunar && repeat.SelectedIndex > 0
        ? (Frequency)(repeat.SelectedIndex + 1) : (Frequency)repeat.SelectedIndex;
    private MonthPattern Pattern => Repeat is Frequency.Once or Frequency.Weekly ? MonthPattern.Day :
        IsLunar && pattern.SelectedIndex == 2 ? MonthPattern.LastDayOfYear : (MonthPattern)pattern.SelectedIndex;

    public EventEditorForm(EventCalendar kind, DateOnly selected, CalendarEvent? existing,
        Func<CalendarEvent, bool> commit, bool duplicate = false, int timeZone = CalendarEvent.Vietnam)
    {
        this.kind = kind;
        this.timeZone = timeZone;
        id = duplicate || existing == null ? Guid.NewGuid() : existing.Id;
        string name = EventText.CalendarName(kind).ToLowerInvariant();
        Text = (duplicate ? "Nhân bản" : existing == null ? "Thêm" : "Sửa") + " sự kiện " + name;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(842, 524);
        BackColor = Color.White;
        var initial = existing?.Start ?? selected;
        start = new CalendarDateBox("startDate", kind, initial, timeZone);
        end = new CalendarDateBox("endDate", EventCalendar.Solar, existing?.End ?? initial, timeZone);
        repeat = IsLunar ? Choices("repeat", "Không lặp", "Hằng tháng", "Hằng năm")
            : Choices("repeat", "Không lặp", "Hằng tuần", "Hằng tháng", "Hằng năm");
        if (!IsLunar) pattern.Items.Add("Theo thứ trong tháng");
        day.Maximum = IsLunar ? 30 : 31;

        Caption("Tên sự kiện", 18, 19);
        Place(title, 150, 15, 316);
        Place(color, 150, 52, 126, 31);
        Place(enabled, 298, 55, 135);
        Caption(IsLunar ? "Bắt đầu (ÂL)" : "Bắt đầu (DL)", 18, 99);
        Place(start, 150, 94, 318, 34);
        Caption("Lặp lại", 18, 137);
        Place(repeat, 150, 133, 316);
        patternLabel = Caption("Quy tắc", 18, 175);
        Place(pattern, 150, 171, 316);
        dayLabel = Caption("Ngày", 18, 213);
        Place(day, 150, 209, 72);
        Place(weekday, 18, 209, 120);
        Place(ordinal, 150, 209, 110);
        monthLabel = Caption("Tháng", 288, 213, 76);
        Place(month, 370, 209, 96);
        leapLabel = Caption("Tháng nhuận", 18, 251);
        Place(leap, 150, 247, 316);
        missingLabel = Caption("Nếu thiếu ngày", 18, 289);
        Place(missing, 150, 285, 316);
        Place(hasEnd, 15, 327, 154);
        Place(end, 183, 323, 284, 34);
        notesLabel = Caption("Ghi chú", 18, 370);
        Place(notes, 150, 366, 316, 92);

        var side = new Panel { BackColor = Color.FromArgb(241, 246, 252) };
        Place(side, 486, 15, 338, 443);
        var heading = new Label { Text = "Xem trước", Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 70, 120), AutoSize = true, Location = new Point(15, 16) };
        side.Controls.Add(heading);
        description.SetBounds(15, 51, 308, 93);
        preview.SetBounds(15, 151, 308, 278);
        side.Controls.AddRange([description, preview]);
        Place(message, 16, 469, 588, 52);
        Place(save, 617, 475, 98, 34);
        var cancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel };
        Place(cancel, 725, 475, 98, 34);
        AcceptButton = save;
        CancelButton = cancel;

        title.Text = existing?.Title ?? "";
        notes.Text = existing?.Notes ?? "";
        enabled.Checked = existing?.Enabled ?? true;
        SetColor(ColorTranslator.FromHtml(existing?.Color ?? (IsLunar ? "#B63E56" : "#2266BB")));
        repeat.SelectedIndex = existing == null ? 0 : (int)existing.Repeat -
            (IsLunar && existing.Repeat != Frequency.Once ? 1 : 0);
        UpdatePatterns();
        pattern.SelectedIndex = existing?.Pattern == MonthPattern.LastDayOfYear ? pattern.Items.Count - 1 :
            (int)(existing?.Pattern ?? MonthPattern.Day);
        day.Value = existing?.Day > 0 ? existing.Day : start.Day!.Value;
        month.Value = existing?.Month > 0 ? existing.Month : start.Month!.Value;
        weekday.SelectedIndex = (int)(existing?.Pattern == MonthPattern.NthWeekday ? existing.Weekday : initial.DayOfWeek);
        ordinal.SelectedIndex = existing?.Ordinal switch { -1 => 5, > 0 => existing.Ordinal - 1, _ => 0 };
        leap.SelectedIndex = (int)(existing?.LeapMonths ?? DefaultLeapPolicy());
        missing.SelectedIndex = (int)(existing?.Missing ?? MissingDay.LastDay);
        hasEnd.Checked = existing?.End != null;
        customDay = existing?.Day > 0;
        customMonth = existing?.Month > 0;
        customLeap = existing?.Repeat is Frequency.Yearly or Frequency.Monthly;

        color.Click += (_, _) =>
        {
            using var dialog = new ColorDialog { Color = color.BackColor, FullOpen = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) SetColor(dialog.Color);
        };
        repeat.SelectedIndexChanged += (_, _) =>
        {
            updating = true;
            UpdatePatterns();
            if (IsLunar && !customLeap) leap.SelectedIndex = (int)DefaultLeapPolicy();
            updating = false;
            RefreshRule();
        };
        foreach (var box in new[] { pattern, weekday, ordinal, leap, missing })
            box.SelectedIndexChanged += (_, _) => RefreshRule();
        leap.SelectedIndexChanged += (_, _) => { if (!updating) customLeap = true; };
        day.TextChanged += (_, _) => { if (!updating) customDay = true; RefreshRule(); };
        month.TextChanged += (_, _) => { if (!updating) customMonth = true; RefreshRule(); };
        start.DateEdited += () =>
        {
            updating = true;
            if (!customDay && start.Day is int d) day.Value = d;
            if (!customMonth && start.Month is int m) month.Value = m;
            if (IsLunar && !customLeap) leap.SelectedIndex = (int)DefaultLeapPolicy();
            updating = false;
            RefreshRule();
        };
        hasEnd.CheckedChanged += (_, _) => RefreshRule();
        end.DateEdited += RefreshRule;
        enabled.CheckedChanged += (_, _) => RefreshRule();
        title.TextChanged += (_, _) => RefreshRule();
        save.Click += (_, _) =>
        {
            try
            {
                var entry = ReadEvent();
                if (commit(entry)) DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex) { message.Text = ex.Message; }
        };
        RefreshRule();
        ActiveControl = title;
    }

    private static ComboBox Choices(string name, params string[] options)
    {
        ComboBox box = new() { Name = name, DropDownStyle = ComboBoxStyle.DropDownList };
        box.Items.AddRange(options);
        box.SelectedIndex = 0;
        return box;
    }

    private void Place(Control control, int x, int y, int width, int height = 28)
    {
        control.SetBounds(x, y, width, height);
        Controls.Add(control);
    }

    private Label Caption(string text, int x, int y, int width = 130)
    {
        Label label = new() { Text = text };
        Place(label, x, y, width);
        return label;
    }

    private void SetColor(Color selected)
    {
        color.BackColor = selected;
        color.ForeColor = selected.R * 299 + selected.G * 587 + selected.B * 114 >= 140000 ? Color.Black : Color.White;
    }

    private LeapPolicy DefaultLeapPolicy() => Repeat == Frequency.Monthly ? LeapPolicy.Both :
        start.IsLeap ? LeapPolicy.PreferLeap : LeapPolicy.RegularOnly;

    private void UpdatePatterns()
    {
        int normalCount = IsLunar ? 2 : 3;
        if (Repeat == Frequency.Yearly && pattern.Items.Count == normalCount)
            pattern.Items.Add("Ngày cuối năm");
        else if (Repeat != Frequency.Yearly && pattern.Items.Count > normalCount)
        {
            if (pattern.SelectedIndex == normalCount) pattern.SelectedIndex = 0;
            pattern.Items.RemoveAt(normalCount);
        }
    }

    internal CalendarEvent ReadEvent(bool forPreview = false)
    {
        bool monthly = Repeat is Frequency.Monthly or Frequency.Yearly;
        CalendarEvent item = new()
        {
            Id = id, Calendar = kind, Title = forPreview ? "Xem trước" : title.Text.Trim(),
            Notes = notes.Text, Color = $"#{color.BackColor.R:X2}{color.BackColor.G:X2}{color.BackColor.B:X2}",
            Enabled = enabled.Checked, Start = start.ReadDate(),
            End = Repeat != Frequency.Once && hasEnd.Checked ? end.ReadDate() : null,
            Repeat = Repeat, Pattern = Pattern,
            Day = monthly && Pattern == MonthPattern.Day ? day.Read() : 0,
            Month = Repeat == Frequency.Yearly && Pattern != MonthPattern.LastDayOfYear ? month.Read() : 0,
            Weekday = Pattern == MonthPattern.NthWeekday ? (DayOfWeek)weekday.SelectedIndex : default,
            Ordinal = Pattern == MonthPattern.NthWeekday ? (ordinal.SelectedIndex == 5 ? -1 : ordinal.SelectedIndex + 1) : 0,
            LeapMonths = IsLunar && monthly ? (LeapPolicy)leap.SelectedIndex : default,
            Missing = (MissingDay)missing.SelectedIndex
        };
        item.Validate();
        return item;
    }

    private void RefreshRule()
    {
        if (updating) return;
        bool monthly = Repeat is Frequency.Monthly or Frequency.Yearly;
        patternLabel.Visible = pattern.Visible = monthly;
        dayLabel.Visible = day.Visible = monthly && Pattern == MonthPattern.Day;
        monthLabel.Visible = month.Visible = Repeat == Frequency.Yearly && Pattern != MonthPattern.LastDayOfYear;
        weekday.Visible = ordinal.Visible = Pattern == MonthPattern.NthWeekday;
        leapLabel.Visible = leap.Visible = monthly && IsLunar && Pattern != MonthPattern.LastDayOfYear;
        bool canBeMissing = monthly && Pattern == MonthPattern.Day && (IsLunar ? day.Number == 30 :
            Repeat == Frequency.Monthly ? day.Number >= 29 : day.Number == 29 && month.Number == 2);
        missingLabel.Visible = missing.Visible = canBeMissing;
        hasEnd.Visible = end.Visible = Repeat != Frequency.Once;
        end.Enabled = hasEnd.Checked;
        int nextRow = monthly ? (Pattern == MonthPattern.LastDayOfYear ? 209 : 247) : 171;
        if (monthly && IsLunar && Pattern != MonthPattern.LastDayOfYear) nextRow += 38;
        missingLabel.Top = nextRow + 4;
        missing.Top = nextRow;
        if (canBeMissing) nextRow += 38;
        hasEnd.Top = nextRow + 4;
        end.Top = nextRow;
        if (Repeat != Frequency.Once) nextRow += 43;
        notesLabel.Top = nextRow + 4;
        notes.SetBounds(150, nextRow, 316, 458 - nextRow);
        try
        {
            var item = ReadEvent(forPreview: true);
            var today = DateOnly.FromDateTime(DateTime.Today);
            var active = item with { Enabled = true };
            var dates = Recurrence.Dates(active, today, DateOnly.MaxValue, timeZone).Take(5).ToList();
            bool past = dates.Count == 0;
            if (past) dates = Recurrence.Dates(active, item.Start, DateOnly.MaxValue, timeZone).Take(5).ToList();
            description.Text = EventText.Rule(item, timeZone) + "\n" + (item.Enabled ? "" : "Đang tắt · ") +
                (past ? "Các lần từ ngày bắt đầu" : "Các lần sắp tới");
            if (item.Repeat != Frequency.Once && item.LeapMonths == LeapPolicy.PreferLeap &&
                item.Pattern != MonthPattern.LastDayOfYear)
                description.Text += "\nNếu không có tháng nhuận tương ứng, dùng tháng thường.";
            preview.Text = string.Join("\n\n", dates.Select(d => EventText.DatePair(d, timeZone)));
            message.Text = dates.Count == 0 ? "Không có ngày nào phù hợp. Hãy kiểm tra quy tắc và khoảng thời gian." : "";
            save.Enabled = dates.Count > 0 && !string.IsNullOrWhiteSpace(title.Text);
        }
        catch (ArgumentException ex)
        {
            preview.Text = description.Text = "";
            message.Text = ex.Message;
            save.Enabled = false;
        }
    }
}
