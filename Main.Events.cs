using LunarCalendar.Events;

namespace LunarCalendar;

public partial class Main
{
    private readonly JsonEventRepository eventStore;
    private readonly ListBox dayEvents = new()
    {
        Name = "dayEvents", AccessibleName = "Sự kiện trong ngày", DrawMode = DrawMode.OwnerDrawFixed,
        IntegralHeight = false, ItemHeight = 24, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill,
        DisplayMember = nameof(CalendarEvent.Title)
    };
    private DateOnly SelectedDay => DateOnly.FromDateTime(lunarDayCalendar.SelectedDate);

    private void InitializeEvents()
    {
        MenuStrip bar = new() { Name = "mainMenu" };
        var menu = new ToolStripMenuItem("&Sự kiện") { Name = "eventMenu" };
        menu.DropDownItems.Add("Sự kiện &dương lịch…", null, (_, _) => Manage(EventCalendar.Solar));
        menu.DropDownItems.Add("Sự kiện &âm lịch…", null, (_, _) => Manage(EventCalendar.Lunar));
        menu.DropDownItems.Add(new ToolStripSeparator());
        menu.DropDownItems.Add("&Nhập sự kiện…", null, (_, _) => ImportEvents());
        menu.DropDownItems.Add("&Xuất sự kiện…", null, (_, _) => ExportEvents());
        menu.DropDownItems.Add("&Tải lại dữ liệu", null, (_, _) => EventDialogs.Load(this, eventStore));
        bar.Items.Add(menu);
        MainMenuStrip = bar;
        Controls.Add(bar);

        Panel strip = new()
        {
            Dock = DockStyle.Bottom, Height = 97, Padding = new Padding(9, 10, 9, 10),
            BackColor = Color.White, Font = new Font("Segoe UI", 10)
        };
        var actions = new Panel { Dock = DockStyle.Left, Width = 203 };
        var label = new Label { Text = "Sự kiện trong ngày", AutoSize = true, Location = new Point(5, 4) };
        var add = new Button { Name = "addDayEvent", Text = "+ Thêm sự kiện", Location = new Point(5, 33),
            Size = new Size(171, 33), UseVisualStyleBackColor = true };
        ContextMenuStrip addMenu = new(components!);
        addMenu.Items.Add("Dương lịch…", null, (_, _) => AddEvent(EventCalendar.Solar, SelectedDay));
        addMenu.Items.Add("Âm lịch…", null, (_, _) => AddEvent(EventCalendar.Lunar, SelectedDay));
        add.Click += (_, _) => addMenu.Show(add, new Point(0, add.Height));
        actions.Controls.AddRange([label, add]);
        strip.Controls.AddRange([dayEvents, actions]);
        dayCalendarTabPage.Controls.Add(strip);
        ClientSize = new Size(ClientSize.Width, ClientSize.Height + strip.Height + bar.Height);

        dayEvents.DrawItem += DrawDayEvent;
        dayEvents.MouseDoubleClick += (_, e) =>
        {
            if (dayEvents.IndexFromPoint(e.Location) >= 0) EditDayEvent();
        };
        dayEvents.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            EditDayEvent();
        };
        InitializeCellMenu();
        lunarDayCalendar.SelectedDateChanged += (_, _) => RefreshDayEvents();
        eventStore.Changed += RefreshEvents;
        Disposed += (_, _) => eventStore.Changed -= RefreshEvents;
        RefreshEvents();
    }

    private void InitializeCellMenu()
    {
        ContextMenuStrip menu = new(components!) { Name = "dayMenu" };
        DateOnly target = default;
        menu.Opening += (_, e) =>
        {
            Control? source = menu.SourceControl;
            while (source != null && source is not DateEntry) source = source.Parent;
            if (source is DateEntry { Date: DateOnly date }) target = date;
            else e.Cancel = true;
        };
        menu.Items.Add("Xem sự kiện trong ngày…", null, (_, _) => Manage(null, target));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Thêm sự kiện dương lịch…", null, (_, _) => AddEvent(EventCalendar.Solar, target));
        menu.Items.Add("Thêm sự kiện âm lịch…", null, (_, _) => AddEvent(EventCalendar.Lunar, target));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Chuyển đến lịch ngày", null, (_, _) =>
        {
            SelectSolarDate(target.ToDateTime(TimeOnly.MinValue));
            mainTabControl.SelectedTab = dayCalendarTabPage;
        });
        foreach (var cell in lunarMonthCalendar.Cells)
        {
            cell.ContextMenuStrip = menu;
            foreach (Control label in cell.Controls) label.ContextMenuStrip = menu;
            cell.DoubleClick += (_, _) =>
            {
                if (cell.Date.HasValue) Manage(null, cell.Date.Value);
            };
        }
    }

    private void Manage(EventCalendar? kind, DateOnly? date = null)
    {
        var selected = date ?? (mainTabControl.SelectedTab == dayCalendarTabPage ? SelectedDay :
            DateOnly.FromDateTime(lunarMonthCalendar.SelectedMonth));
        using var form = new EventManagerForm(eventStore, kind, selected, timeZone);
        form.ShowDialog(this);
    }

    private void AddEvent(EventCalendar kind, DateOnly date) => EventDialogs.Edit(this, eventStore, kind, date, timeZone);

    private void EditDayEvent()
    {
        if (dayEvents.SelectedItem is CalendarEvent item)
            EventDialogs.Edit(this, eventStore, item.Calendar, SelectedDay, timeZone, item);
    }

    private void RefreshEvents()
    {
        lunarMonthCalendar.SetEvents(eventStore.Events);
        RefreshDayEvents();
    }

    private void RefreshDayEvents()
    {
        DateOnly day = SelectedDay;
        dayEvents.BeginUpdate();
        try
        {
            dayEvents.Items.Clear();
            foreach (var item in eventStore.Events)
                if (Recurrence.Dates(item, day, day, timeZone).Any()) dayEvents.Items.Add(item);
            if (dayEvents.Items.Count == 0) dayEvents.Items.Add("Chưa có sự kiện trong ngày này.");
        }
        finally { dayEvents.EndUpdate(); }
    }

    private void DrawDayEvent(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= dayEvents.Items.Count) return;
        e.DrawBackground();
        var bounds = e.Bounds;
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        if (dayEvents.Items[e.Index] is CalendarEvent item)
        {
            using var brush = new SolidBrush(ColorTranslator.FromHtml(item.Color));
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillEllipse(brush, 5, bounds.Top + 6, 11, 11);
            e.Graphics.DrawEllipse(Pens.DimGray, 5, bounds.Top + 6, 11, 11);
            var name = new Rectangle(24, bounds.Top, Math.Max(0, bounds.Width - 132), bounds.Height);
            var type = new Rectangle(bounds.Right - 105, bounds.Top, 98, bounds.Height);
            TextRenderer.DrawText(e.Graphics, item.Title, e.Font, name, e.ForeColor, flags);
            TextRenderer.DrawText(e.Graphics, EventText.CalendarName(item.Calendar), e.Font, type,
                e.ForeColor, flags | TextFormatFlags.Right);
        }
        else
            TextRenderer.DrawText(e.Graphics, dayEvents.Items[e.Index].ToString(), e.Font, bounds, e.ForeColor, flags);
        e.DrawFocusRectangle();
    }

    private void ImportEvents()
    {
        using OpenFileDialog dialog = new() { Title = "Nhập sự kiện", Filter = "Dữ liệu JSON|*.json" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        int count = 0;
        if (EventDialogs.Try(this, () => count = eventStore.Import(dialog.FileName)))
            MessageBox.Show(this, $"Đã thêm {count} sự kiện mới. Các sự kiện đã có được giữ nguyên.", "Nhập sự kiện");
    }

    private void ExportEvents()
    {
        using SaveFileDialog dialog = new() { Title = "Xuất tất cả sự kiện", Filter = "Dữ liệu JSON|*.json",
            FileName = $"Lich-{DateTime.Today:yyyy-MM-dd}.json", DefaultExt = "json" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            EventDialogs.Try(this, () => eventStore.Export(dialog.FileName));
    }
}
