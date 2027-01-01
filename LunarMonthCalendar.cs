using System.ComponentModel;
using System.Reflection;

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

        private void UpdateCalendar() => UpdateCalendar(DateTime.Today);

        private void UpdateCalendar(DateTime today)
        {
            DateTime firstDayOfMonth = new(selectedMonth.Year, selectedMonth.Month, 1);
            int startColumn = (int)firstDayOfMonth.DayOfWeek;

            foreach (DateEntry dateEntry in tableLayoutPanel.Controls.OfType<DateEntry>())
            {
                int row = tableLayoutPanel.GetRow(dateEntry) - 1; // Row zero contains weekday headings.
                int column = tableLayoutPanel.GetColumn(dateEntry);
                int offset = row * 7 + column - startColumn;
                long ticks = firstDayOfMonth.Ticks + offset * TimeSpan.TicksPerDay;

                // The first and last calendar months have cells outside DateTime's range.
                if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
                {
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
                dateEntry.BackColor = date == today ? Color.Pink : Color.Transparent;

                dateEntry.ForeColor = date.Month != selectedMonth.Month ? Color.Gray :
                    date.DayOfWeek == DayOfWeek.Saturday ? Color.Blue :
                    date.DayOfWeek == DayOfWeek.Sunday ? Color.Red : Color.Black;
                dateEntry.Visible = true;
            }

            highlightedDate = today;
            Invalidate();
        }
    }
}
