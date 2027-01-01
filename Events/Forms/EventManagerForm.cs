namespace LunarCalendar.Events;

internal sealed class EventManagerForm : Form
{
    private readonly JsonEventRepository store;
    private readonly EventCalendar? kind;
    private readonly DateOnly selected;
    private readonly int timeZone;
    private readonly DataGridView grid = new()
    {
        Name = "eventsGrid", ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, RowHeadersVisible = false, MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        GridColor = Color.FromArgb(226, 231, 236), ColumnHeadersHeight = 34, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        RowTemplate = { Height = 33 }, ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithoutHeaderText
    };
    private readonly TextBox search = new() { Name = "eventSearch", PlaceholderText = "Tìm theo tên hoặc ghi chú…" };
    private readonly ComboBox filter = new() { Name = "eventFilter", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button edit;
    private readonly Button delete;
    private readonly Button duplicate;
    private readonly Button toggle;
    private readonly Label status = new() { AutoEllipsis = true, UseMnemonic = false };
    private CalendarEvent? Current => grid.CurrentRow?.Tag as CalendarEvent;
    private readonly Dictionary<Guid, DateOnly?> next = [];

    public EventManagerForm(JsonEventRepository store, EventCalendar? kind, DateOnly selected, int timeZone = CalendarEvent.Vietnam)
    {
        this.store = store;
        this.kind = kind;
        this.selected = selected;
        this.timeZone = timeZone;
        Text = kind.HasValue ? "Sự kiện " + EventText.CalendarName(kind.Value).ToLowerInvariant()
            : "Sự kiện ngày " + EventText.DatePair(selected, timeZone);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = MinimizeBox = false;
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(890, 464);
        MinimumSize = Size;
        BackColor = Color.White;

        search.SetBounds(15, 14, 380, 30);
        filter.SetBounds(407, 14, 160, 30);
        filter.Items.AddRange(["Tất cả", "Đang bật", "Đang tắt"]);
        filter.SelectedIndex = 0;
        filter.Visible = kind.HasValue;
        grid.SetBounds(15, 57, 860, 305);
        grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(217, 234, 251);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "enabled", HeaderText = "Bật", FillWeight = 55, ReadOnly = true });
        AddColumn("color", "Màu", 52);
        AddColumn("title", "Tên sự kiện", 202);
        AddColumn("rule", "Quy tắc", 304);
        AddColumn("next", kind.HasValue ? "Lần tới (DL)" : "Loại lịch", 126);
        if (!kind.HasValue) grid.Columns["enabled"]!.Visible = false;
        status.SetBounds(15, 371, 860, 29);
        status.Anchor = AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
        Controls.AddRange([search, filter, grid, status]);

        if (kind.HasValue)
            ActionButton("Thêm", 15, 84, () => OpenEditor(kind.Value));
        else
        {
            ActionButton("+ Dương lịch", 15, 114, () => OpenEditor(EventCalendar.Solar));
            ActionButton("+ Âm lịch", 135, 100, () => OpenEditor(EventCalendar.Lunar));
        }
        int x = kind.HasValue ? 105 : 241;
        edit = ActionButton("Sửa", x, 75, Edit);
        duplicate = ActionButton("Nhân bản", x + 81, 98, () => EditCurrent(true));
        toggle = ActionButton("Tắt", x + 185, 75, Toggle);
        delete = ActionButton("Xóa", x + 266, 75, Delete);
        var reload = ActionButton("Tải lại", 681, 91, () =>
        {
            if (EventDialogs.Load(this, store)) RefreshEvents(Current?.Id);
        });
        var close = ActionButton("Đóng", 779, 96, Close);
        close.Anchor = reload.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        CancelButton = close;
        grid.CurrentCellChanged += (_, _) => UpdateSelection();
        grid.Sorted += (_, _) => UpdateSelection();
        grid.CellContentClick += (_, e) => { if (e.RowIndex >= 0 && e.ColumnIndex == 0) Toggle(); };
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && e.ColumnIndex > 0) Edit(); };
        grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Enter or Keys.Delete or Keys.Space)) return;
            e.SuppressKeyPress = true;
            if (e.KeyCode == Keys.Enter) Edit();
            else if (e.KeyCode == Keys.Delete) Delete();
            else Toggle();
        };
        grid.SortCompare += (_, e) =>
        {
            if (e.Column.Name != "next" || !kind.HasValue) return;
            var left = (CalendarEvent)grid.Rows[e.RowIndex1].Tag!;
            var right = (CalendarEvent)grid.Rows[e.RowIndex2].Tag!;
            e.SortResult = Nullable.Compare(next[left.Id], next[right.Id]);
            e.Handled = true;
        };
        search.TextChanged += (_, _) => RefreshEvents(Current?.Id);
        filter.SelectedIndexChanged += (_, _) => RefreshEvents(Current?.Id);
        RefreshEvents();
    }

    private void AddColumn(string name, string text, int weight) => grid.Columns.Add(
        new DataGridViewTextBoxColumn { Name = name, HeaderText = text, FillWeight = weight,
            SortMode = name == "color" ? DataGridViewColumnSortMode.NotSortable : DataGridViewColumnSortMode.Automatic });

    private Button ActionButton(string text, int x, int width, Action action)
    {
        var button = new Button { Text = text, Anchor = AnchorStyles.Left | AnchorStyles.Bottom, UseVisualStyleBackColor = true };
        button.SetBounds(x, 412, width, 36);
        button.Click += (_, _) => action();
        Controls.Add(button);
        return button;
    }

    private void RefreshEvents(Guid? select = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dateItems = kind.HasValue ? store.Events : store.Events
            .Where(item => Recurrence.Dates(item, selected, selected, timeZone).Any()).ToArray();
        grid.Rows.Clear();
        next.Clear();
        var query = search.Text.Trim();
        int target = 0;
        foreach (var item in dateItems)
        {
            if (kind.HasValue && kind != item.Calendar) continue;
            if (filter.SelectedIndex == 1 && !item.Enabled || filter.SelectedIndex == 2 && item.Enabled) continue;
            if (!item.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) &&
                !item.Notes.Contains(query, StringComparison.CurrentCultureIgnoreCase)) continue;

            DateOnly? upcoming = kind.HasValue
                ? Recurrence.Dates(item, today, DateOnly.MaxValue, timeZone).Cast<DateOnly?>().FirstOrDefault() : null;
            next[item.Id] = upcoming;
            int rowIndex = grid.Rows.Add(item.Enabled, "●", item.Title, EventText.Rule(item, timeZone),
                !kind.HasValue ? EventText.CalendarName(item.Calendar) :
                upcoming.HasValue ? EventText.Solar(upcoming.Value) : "—");
            var row = grid.Rows[rowIndex];
            row.Tag = item;
            var style = row.Cells["color"].Style;
            style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            style.ForeColor = style.SelectionForeColor = ColorTranslator.FromHtml(item.Color);
            row.Cells["title"].ToolTipText = item.Notes;
            row.Cells["rule"].ToolTipText = EventText.Rule(item, timeZone) + "\nTừ " + EventText.Solar(item.Start) +
                (item.End.HasValue ? " đến " + EventText.Solar(item.End.Value) : "");
            if (item.Id == select) target = rowIndex;
        }
        if (grid.Rows.Count > 0)
        {
            grid.CurrentCell = grid.Rows[target].Cells["title"];
            if (grid.SortedColumn != null)
                grid.Sort(grid.SortedColumn, grid.SortOrder == SortOrder.Descending ?
                    System.ComponentModel.ListSortDirection.Descending : System.ComponentModel.ListSortDirection.Ascending);
        }
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        var item = Current;
        edit.Enabled = duplicate.Enabled = toggle.Enabled = delete.Enabled = item != null;
        toggle.Text = item?.Enabled == false ? "Bật" : "Tắt";
        status.Text = item == null ? "Chưa có sự kiện phù hợp." :
            $"{grid.Rows.Count} sự kiện    ·    " + (string.IsNullOrWhiteSpace(item.Notes) ? EventText.Rule(item, timeZone) :
                item.Notes.ReplaceLineEndings(" "));
    }

    private void OpenEditor(EventCalendar calendar, CalendarEvent? current = null, bool copy = false)
    {
        var saved = EventDialogs.Edit(this, store, calendar, selected, timeZone, current, copy);
        if (saved.HasValue)
        {
            search.Clear();
            filter.SelectedIndex = 0;
            RefreshEvents(saved);
        }
    }

    private void Edit() => EditCurrent(false);

    private void EditCurrent(bool copy)
    {
        if (Current is CalendarEvent item) OpenEditor(item.Calendar, item, copy);
    }

    private void Toggle()
    {
        if (Current is CalendarEvent item && EventDialogs.Try(this, () => store.Save(item with { Enabled = !item.Enabled })))
            RefreshEvents(item.Id);
    }

    private void Delete()
    {
        if (Current is not CalendarEvent item) return;
        string warning = item.Repeat == Frequency.Once ? "" : "\nTất cả các lần lặp đều sẽ bị xóa.";
        if (MessageBox.Show(this, $"Xóa “{item.Title}”?" + warning, "Xóa sự kiện",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes &&
            EventDialogs.Try(this, () => store.Delete(item.Id)))
            RefreshEvents();
    }
}
