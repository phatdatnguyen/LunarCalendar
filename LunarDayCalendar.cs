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

            // Enable double buffering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, panel, new object[] { true });

            UpdateCalendar();
        }
        #endregion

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
