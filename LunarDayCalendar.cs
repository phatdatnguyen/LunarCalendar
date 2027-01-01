using System.ComponentModel;
using System.Reflection;

namespace LunarCalendar
{
    public partial class LunarDayCalendar : UserControl
    {
        #region Enum
        public enum LunarCalendarType { Vietnamese, Chinese }
        #endregion

        #region Fields
        private LunarCalendarType calendarType = LunarCalendarType.Vietnamese;
        private int timeZone = 7;
        private DateTime selectedDate = DateTime.Today;
        private readonly ViewAppearance appearance;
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

        [Description("Solar date"),
        Category("Behavior"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Visible),
        Browsable(true)]
        public DateTime SelectedDate
        {
            get { return selectedDate; }
            set
            {
                if (selectedDate == value)
                    return;

                selectedDate = value;
                UpdateCalendar();

                OnSelectedDateChanged(EventArgs.Empty);
            }
        }
        #endregion

        #region Event
        public delegate void SelectedDateChangedEventHandler(object sender, EventArgs e);

        [Description("Occur when the selected date is changed"),
        Category("Behavior"),
        Browsable(true)]
        public event SelectedDateChangedEventHandler? SelectedDateChanged;

        protected virtual void OnSelectedDateChanged(EventArgs e)
        {
            SelectedDateChanged?.Invoke(this, e);
        }
        #endregion

        #region Constructor
        public LunarDayCalendar()
        {
            InitializeComponent();
            appearance = new ViewAppearance(this);
            ArrangeLabels();

            // Enable double buffering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, panel, new object[] { true });

            UpdateCalendar();
        }
        #endregion

        private void ArrangeLabels()
        {
            foreach (var label in panel.Controls.OfType<Label>()) label.AutoSize = false;
            solarMonthNameLabel.TextAlign = ContentAlignment.MiddleLeft;
            solarMonthNameLabel.SetBounds(25, 10, 278, 52);
            solarYearLabel.TextAlign = ContentAlignment.MiddleRight;
            solarYearLabel.SetBounds(305, 10, 118, 52);
            solarDayLabel.SetBounds(75, 64, 310, 146);
            solarDayOfWeekLabel.SetBounds(30, 210, 393, 66);
            Label[] titles = [dayLabel, monthLabel, yearLabel];
            Label[] numbers = [lunarDayLabel, lunarMonthLabel, lunarYearLabel];
            Label[] names = [lunarDayNameLabel, lunarMonthNameLabel, lunarYearNameLabel];
            for (int i = 0; i < 3; i++)
            {
                int x = i * 151;
                titles[i].SetBounds(x, 289, 151, 40);
                numbers[i].SetBounds(x, 329, 151, 72);
                names[i].SetBounds(x, 438, 151, 51);
            }
            lunarLeapMonthLabel.SetBounds(151, 401, 151, 37);
        }

        internal void ApplySettings(CalendarSettings settings)
        {
            CalendarType = settings.Calendar == LunarSystem.Chinese ? LunarCalendarType.Chinese : LunarCalendarType.Vietnamese;
            appearance.SetBackground(settings.DayBackground);
            Style(CalendarPart.SolarHeader, "Tháng mười một", solarMonthNameLabel, solarYearLabel);
            Style(CalendarPart.SolarDay, "30", solarDayLabel);
            Style(CalendarPart.Weekday, "Chủ nhật", solarDayOfWeekLabel);
            Style(CalendarPart.LunarTitles, "Tháng", dayLabel, monthLabel, yearLabel);
            Style(CalendarPart.LunarNumbers, "8888", lunarDayLabel, lunarMonthLabel, lunarYearLabel);
            Style(CalendarPart.LunarNames, "Nhâm Thân", lunarDayNameLabel, lunarMonthNameLabel, lunarYearNameLabel);
            Style(CalendarPart.Leap, "nhuận", lunarLeapMonthLabel);

            void Style(CalendarPart part, string sample, params Label[] labels)
            {
                Font font = appearance.FontFor(settings, part, labels[0].Width, sample);
                foreach (var label in labels)
                {
                    label.Font = font;
                    label.ForeColor = settings[part].Color;
                }
            }
        }

        internal bool PreviewLeapLabel(bool showSample)
        {
            bool leap = new SolarDate(selectedDate).ToLunarDate(timeZone).IsLeapMonth;
            lunarLeapMonthLabel.Visible = showSample || leap;
            return showSample && !leap;
        }

        private void UpdateCalendar()
        {
            SolarDate solarDate = new(selectedDate);
            solarDayLabel.Text = solarDate.Day.ToString();
            solarMonthNameLabel.Text = solarDate.MonthName;
            solarYearLabel.Text = solarDate.Year.ToString();
            solarDayOfWeekLabel.Text = solarDate.DayOfWeek;

            LunarDate lunarDate = solarDate.ToLunarDate(timeZone);
            lunarDayLabel.Text = lunarDate.Day.ToString();
            lunarMonthLabel.Text = lunarDate.Month.ToString();
            lunarYearLabel.Text = lunarDate.Year.ToString();
            lunarDayNameLabel.Text = lunarDate.DayName;
            lunarMonthNameLabel.Text = lunarDate.MonthName;
            lunarYearNameLabel.Text = lunarDate.YearName;
            lunarLeapMonthLabel.Visible = lunarDate.IsLeapMonth;

            Invalidate();
        }
    }
}
