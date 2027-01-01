using System.ComponentModel;
using System.Reflection;
using LunarCalendar.Events;

namespace LunarCalendar
{
    public partial class LunarMonthCalendar : UserControl
    {
        #region Enum
        public enum LunarCalendarType { Vietnamese, Chinese }
        #endregion

        #region Fields
        private DateTime selectedMonth = DateTime.Today;
        private DateTime highlightedDate;
        private IReadOnlyList<CalendarEvent> events = [];
        private readonly ViewAppearance appearance;
        private CalendarSettings settings = new();
        private int timeZone = 7;
        private LunarCalendarType calendarType = LunarCalendarType.Vietnamese;
        #endregion

        #region Properties
        [Description("Calendar type"),
        Category("Behavior"),
        Browsable(true),
        DefaultValue(typeof(LunarCalendarType), "Vietnamese")]
        public LunarCalendarType CalendarType
        {
            get { return calendarType; }
            set
            {
                if (calendarType == value)
                    return;

                timeZone = value switch
                {
                    LunarCalendarType.Vietnamese => 7,
                    LunarCalendarType.Chinese => 8,
                    _ => throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(LunarCalendarType))
                };
                calendarType = value;

                UpdateCalendar();
            }
        }

        [Description("Selected month"),
        Category("Behavior"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Visible),
        Browsable(true)]
        public DateTime SelectedMonth
        {
            get { return selectedMonth; }
            set
            {
                if (selectedMonth == value)
                {
                    RefreshToday(DateTime.Today);
                    return;
                }

                selectedMonth = value;
                UpdateCalendar();

                OnSelectedMonthChanged(EventArgs.Empty);
            }
        }
        #endregion

        #region Event
        public delegate void SelectedMonthChangedEventHandler(object sender, EventArgs e);

        [Description("Occur when the selected month is changed"),
        Category("Behavior"),
        Browsable(true)]
        public event SelectedMonthChangedEventHandler? SelectedMonthChanged;

        protected virtual void OnSelectedMonthChanged(EventArgs e)
        {
            SelectedMonthChanged?.Invoke(this, e);
        }
        #endregion

        #region Constructor
        public LunarMonthCalendar()
        {
            InitializeComponent();
            appearance = new ViewAppearance(this);
            tableLayoutPanel.BackColor = Color.Transparent;

            // Enable double buffering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, tableLayoutPanel, new object[] { true });

            UpdateCalendar();

            // Keep the highlight current after midnight or sleep without moving the selection.
            var clock = new System.Windows.Forms.Timer(components ??= new Container()) { Interval = 30_000 };
            clock.Tick += (_, _) => RefreshToday(DateTime.Today);
            Load += UpdateClock;
            VisibleChanged += UpdateClock;

            void UpdateClock(object? sender, EventArgs e)
            {
                clock.Enabled = Visible && IsHandleCreated && !DesignMode && !Disposing && !IsDisposed;
                if (clock.Enabled)
                    RefreshToday(DateTime.Today);
            }
        }
        #endregion

        internal void RefreshToday(DateTime today)
        {
            if (today.Date != highlightedDate)
                UpdateCalendar(today.Date);
        }

        internal IEnumerable<DateEntry> Cells => tableLayoutPanel.Controls.OfType<DateEntry>();

        internal void ApplySettings(CalendarSettings value)
        {
            settings = value;
            appearance.SetBackground(settings.MonthBackground);
            foreach (var label in tableLayoutPanel.Controls.OfType<Label>())
            {
                label.Font = appearance.FontFor(settings, CalendarPart.ColumnTitles);
                label.ForeColor = tableLayoutPanel.GetColumn(label) switch
                {
                    0 => ColorFor(CalendarPart.Sunday, Color.Red),
                    6 => ColorFor(CalendarPart.Saturday, Color.Blue),
                    _ => ColorFor(CalendarPart.ColumnTitles, Color.Black)
                };
            }
            var type = settings.Calendar == LunarSystem.Chinese ? LunarCalendarType.Chinese : LunarCalendarType.Vietnamese;
            if (CalendarType == type) UpdateCalendar();
            else CalendarType = type;
        }

        private Color ColorFor(CalendarPart part, Color fallback) =>
            settings.Styles.TryGetValue(part, out var value) ? value.Color : fallback;

        internal void SetEvents(IReadOnlyList<CalendarEvent> entries)
        {
            events = entries;
            UpdateCalendar();
        }

        private void UpdateCalendar() => UpdateCalendar(DateTime.Today);

        private void UpdateCalendar(DateTime today)
        {
            DateTime firstDayOfMonth = new(selectedMonth.Year, selectedMonth.Month, 1);
            int startColumn = (int)firstDayOfMonth.DayOfWeek;

            int first = DateOnly.FromDateTime(firstDayOfMonth).DayNumber - startColumn;
            var occurrences = Recurrence.InRange(events, DateOnly.FromDayNumber(Math.Max(0, first)),
                DateOnly.FromDayNumber(Math.Min(DateOnly.MaxValue.DayNumber, first + 41)), timeZone);
            Font solarFont = appearance.FontFor(settings, CalendarPart.SolarCell);
            Font lunarFont = appearance.FontFor(settings, CalendarPart.LunarCell);
            foreach (DateEntry dateEntry in Cells)
            {
                int row = tableLayoutPanel.GetRow(dateEntry) - 1; // Row zero contains weekday headings.
                int column = tableLayoutPanel.GetColumn(dateEntry);
                int offset = row * 7 + column - startColumn;
                long ticks = firstDayOfMonth.Ticks + offset * TimeSpan.TicksPerDay;

                // The first and last calendar months have cells outside DateTime's range.
                if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
                {
                    dateEntry.SetTextStyles(solarFont, lunarFont, Color.Gray, Color.Gray);
                    dateEntry.ToolTip = "";
                    dateEntry.ShowEvents(null, []);
                    dateEntry.Visible = false;
                    continue;
                }

                DateTime date = new(ticks);
                SolarDate solarDate = new(date);
                LunarDate lunarDate = solarDate.ToLunarDate(timeZone);
                dateEntry.SolarDate = solarDate.Day;
                dateEntry.LunarDate = lunarDate.Day;
                dateEntry.ToolTip = "Dương lịch:\n\t" +
                    solarDate.DayOfWeek + "\n\t" +
                    "Ngày " + solarDate.Day + "\n\t" +
                    "Tháng " + solarDate.Month + "\n\t" +
                    "Năm " + solarDate.Year + "\n" +
                    "Âm lịch:\n\t" +
                    "Ngày " + lunarDate.Day + " - " + lunarDate.DayName + "\n\t" +
                    "Tháng " + lunarDate.Month + (lunarDate.IsLeapMonth ? " nhuận" : "") + " - " + lunarDate.MonthName + "\n\t" +
                    "Năm " + lunarDate.Year + " - " + lunarDate.YearName;
                DateOnly civil = DateOnly.FromDateTime(date);
                dateEntry.ShowEvents(civil, occurrences.GetValueOrDefault(civil) ?? []);
                dateEntry.BackColor = date == today ? ColorFor(CalendarPart.Today, Color.Pink) : Color.Transparent;
                Color? special = date.Month != selectedMonth.Month ? ColorFor(CalendarPart.Adjacent, Color.Gray) :
                    date.DayOfWeek == DayOfWeek.Saturday ? ColorFor(CalendarPart.Saturday, Color.Blue) :
                    date.DayOfWeek == DayOfWeek.Sunday ? ColorFor(CalendarPart.Sunday, Color.Red) : null;
                dateEntry.ForeColor = special ?? ColorFor(CalendarPart.SolarCell, Color.Black);
                dateEntry.SetTextStyles(solarFont, lunarFont, dateEntry.ForeColor,
                    special ?? ColorFor(CalendarPart.LunarCell, Color.Black));
                dateEntry.Visible = true;
            }

            highlightedDate = today;
            Invalidate();
        }
    }
}
