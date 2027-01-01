using System.Runtime.InteropServices;

namespace LunarCalendar;

internal sealed class CalendarSettingsForm : Form
{
    private CalendarSettings draft;
    private readonly LunarDayCalendar day;
    private readonly LunarMonthCalendar month;
    private readonly ComboBox system = new() { Name = "lunarSystem", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TabControl tabs = new() { Name = "viewTabs" };
    private readonly ListBox parts = new() { Name = "styleParts", IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
    private readonly Button font;
    private readonly Button color;
    private readonly Label sizeLabel;
    private readonly NumericUpDown size = new()
    {
        Name = "fontSize", Minimum = 7, Maximum = 92, DecimalPlaces = 2, Increment = 1
    };
    private readonly Button original;
    private readonly Label heading;
    private readonly PictureBox preview = new()
    {
        Name = "calendarPreview", SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(241, 244, 248)
    };
    private bool loading;
    private bool IsMonth => tabs.SelectedIndex == 1;
    private StyleOption Selected => (StyleOption)parts.SelectedItem!;
    private static readonly Color Ink = Color.FromArgb(30, 58, 90);

    public CalendarSettingsForm(CalendarSettings current, DateTime selectedDay, DateTime selectedMonth,
        bool showMonth, Func<CalendarSettings, bool> save, IReadOnlyList<Events.CalendarEvent>? events = null)
    {
        draft = current with { Styles = new(current.Styles) };
        day = new LunarDayCalendar { SelectedDate = selectedDay };
        month = new LunarMonthCalendar { Size = new Size(758, 517), SelectedMonth = selectedMonth };
        if (events != null) month.SetEvents(events);
        day.CreateControl();
        month.CreateControl();

        Text = "Cài đặt lịch";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = MinimizeBox = MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.White;
        ClientSize = new Size(970, 626);
        Caption("Loại lịch âm", 18, 20, 114);
        system.Items.AddRange(["Lịch Việt Nam (UTC+7)", "Lịch Trung Quốc (UTC+8)"]);
        system.SelectedIndex = (int)draft.Calendar;
        Place(system, 133, 16, 238, 30);
        Caption("Áp dụng cho cả hai lịch và các sự kiện lặp theo âm lịch.", 390, 20, 558);

        tabs.TabPages.Add("Lịch ngày");
        tabs.TabPages.Add("Lịch tháng");
        tabs.SizeMode = TabSizeMode.Fixed;
        tabs.ItemSize = new Size(142, 32);
        tabs.SelectedIndex = showMonth ? 1 : 0;
        Place(tabs, 17, 66, 300, 274);
        parts.Dock = DockStyle.Fill;
        parts.DisplayMember = nameof(StyleOption.Title);
        parts.ItemHeight = 26;
        parts.DrawMode = DrawMode.OwnerDrawFixed;
        parts.DrawItem += DrawOption;

        font = Action("chooseFont", "Phông chữ…", 18, 353, 295, ChooseFont);
        sizeLabel = Caption("Cỡ chữ (pt)", 18, 402, 140);
        Place(size, 173, 399, 140, 30);
        color = Action("chooseColor", "Màu chữ…", 18, 440, 295, ChooseColor);
        color.FlatStyle = FlatStyle.Flat;
        color.UseVisualStyleBackColor = false;
        Action("chooseBackground", "Chọn ảnh nền…", 18, 492, 147, ChooseBackground);
        original = Action("defaultBackground", "Ảnh mặc định", 171, 492, 142, () => SetBackground(null));
        Action("resetPart", "Đặt lại mục đang chọn", 18, 534, 295, () =>
        {
            draft.Styles.Remove(Selected.Part);
            ShowStyle();
            UpdatePreview();
        });

        heading = Caption("", 336, 72, 615);
        heading.Font = new Font(Font, FontStyle.Bold);
        Place(preview, 336, 105, 615, 463);
        Action("resetAll", "Khôi phục mặc định", 18, 580, 195, ResetAll);
        var accept = Action("saveSettings", "Lưu", 739, 580, 101, () =>
        {
            if (save(draft)) DialogResult = DialogResult.OK;
        });
        accept.BackColor = Ink;
        accept.ForeColor = Color.White;
        accept.FlatStyle = FlatStyle.Flat;
        var cancel = Action("cancelSettings", "Hủy", 850, 580, 101, () => DialogResult = DialogResult.Cancel);
        cancel.DialogResult = DialogResult.Cancel;
        AcceptButton = accept;
        CancelButton = cancel;

        tabs.SelectedIndexChanged += (_, _) => SwitchView();
        parts.SelectedIndexChanged += (_, _) =>
        {
            if (loading || parts.SelectedIndex < 0) return;
            ShowStyle();
            UpdatePreview();
        };
        size.ValueChanged += (_, _) =>
        {
            if (!loading) ChangeStyle(draft[Selected.Part] with { Size = (float)size.Value });
        };
        system.SelectedIndexChanged += (_, _) =>
        {
            if (loading) return;
            draft = draft with { Calendar = (LunarSystem)system.SelectedIndex };
            UpdatePreview();
        };
        SwitchView();
    }

    private void SwitchView()
    {
        loading = true;
        tabs.SelectedTab!.Controls.Add(parts);
        parts.Items.Clear();
        parts.Items.AddRange(IsMonth ? StyleOption.Month : StyleOption.Day);
        parts.SelectedIndex = 0;
        loading = false;
        ShowStyle();
        UpdatePreview();
    }

    private void ShowStyle()
    {
        loading = true;
        var option = Selected;
        var style = draft[option.Part];
        size.Visible = sizeLabel.Visible = font.Visible = option.HasFont;
        if (option.HasFont)
        {
            size.Maximum = option.MaxSize;
            size.Value = (decimal)style.Size;
            font.Text = $"{style.Family}   •   {style.Size:0.##} pt…";
        }
        color.Top = option.HasFont ? 440 : 354;
        color.Text = option.Part == CalendarPart.Today ? "Chọn màu nền…" : "Chọn màu chữ…";
        color.BackColor = style.Color;
        color.ForeColor = Contrast(style.Color);
        loading = false;
    }

    private void DrawOption(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= parts.Items.Count) return;
        var option = (StyleOption)parts.Items[e.Index];
        e.DrawBackground();
        var bounds = e.Bounds;
        using var brush = new SolidBrush(draft[option.Part].Color);
        e.Graphics.FillRectangle(brush, 9, bounds.Y + 6, 13, 13);
        e.Graphics.DrawRectangle(Pens.DarkGray, 9, bounds.Y + 6, 13, 13);
        TextRenderer.DrawText(e.Graphics, option.Title, e.Font,
            new Rectangle(31, bounds.Y, bounds.Width - 34, bounds.Height), e.ForeColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        e.DrawFocusRectangle();
    }

    private static Color Contrast(Color c) => c.R * 299 + c.G * 587 + c.B * 114 >= 140000 ? Color.Black : Color.White;

    internal void ChangeStyle(TextStyle style)
    {
        draft.Styles[Selected.Part] = style;
        ShowStyle();
        UpdatePreview();
    }

    private void ChooseFont()
    {
        var previous = draft[Selected.Part];
        using var initial = previous.CreateFont();
        using var dialog = new FontDialog
        {
            Font = initial, MinSize = 7, MaxSize = Selected.MaxSize,
            FontMustExist = true, ShowEffects = true, ShowColor = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var chosen = dialog.Font;
        ChangeStyle(previous with { Family = chosen.Name, Size = Math.Clamp(chosen.SizeInPoints, 7, Selected.MaxSize),
            Style = chosen.Style });
    }

    private void ChooseColor()
    {
        var previous = draft[Selected.Part];
        using var dialog = new ColorDialog { Color = previous.Color, FullOpen = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            ChangeStyle(previous with { Argb = dialog.Color.ToArgb() });
    }

    private void ChooseBackground()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn ảnh nền " + (IsMonth ? "lịch tháng" : "lịch ngày"),
            Filter = "Ảnh PNG, JPEG, BMP|*.png;*.jpg;*.jpeg;*.bmp"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { SetBackground(Backgrounds.Import(dialog.FileName)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ExternalException)
        {
            MessageBox.Show(this, ex.Message, "Không thể dùng ảnh này", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal void SetBackground(byte[]? bytes)
    {
        draft = IsMonth ? draft with { MonthBackground = bytes } : draft with { DayBackground = bytes };
        UpdatePreview();
    }

    private void ResetAll()
    {
        draft = new();
        loading = true;
        system.SelectedIndex = 0;
        loading = false;
        ShowStyle();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        parts.Invalidate();
        original.Enabled = (IsMonth ? draft.MonthBackground : draft.DayBackground) != null;
        heading.Text = "Xem trước " + (IsMonth ? "lịch tháng" : "lịch ngày") + "   ·   " + system.Text;
        if (IsMonth)
        {
            month.ApplySettings(draft);
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (Selected.Part == CalendarPart.Today && !month.Cells.Any(c => c.Date == today))
            {
                month.RefreshToday(month.SelectedMonth);
                heading.Text += "   ·   Màu nền mẫu";
            }
        }
        else
        {
            day.ApplySettings(draft);
            if (day.PreviewLeapLabel(Selected.Part == CalendarPart.Leap))
                heading.Text += "   ·   Chữ “nhuận” mẫu";
        }
        Control view = IsMonth ? month : day;
        view.PerformLayout();
        var bitmap = new Bitmap(view.Width, view.Height);
        view.DrawToBitmap(bitmap, view.ClientRectangle);
        var previous = preview.Image;
        preview.Image = bitmap;
        previous?.Dispose();
    }

    private void Place(Control control, int x, int y, int width, int height)
    {
        control.SetBounds(x, y, width, height);
        Controls.Add(control);
    }

    private Label Caption(string text, int x, int y, int width)
    {
        var label = new Label { Text = text, ForeColor = Ink, AutoEllipsis = true };
        Place(label, x, y, width, 28);
        return label;
    }

    private Button Action(string name, string text, int x, int y, int width, Action click)
    {
        var button = new Button { Name = name, Text = text, UseVisualStyleBackColor = true };
        button.Click += (_, _) => click();
        Place(button, x, y, width, 35);
        return button;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            preview.Image?.Dispose();
            preview.Image = null;
            day.Dispose();
            month.Dispose();
        }
        base.Dispose(disposing);
    }
}
