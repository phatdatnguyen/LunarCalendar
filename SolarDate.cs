namespace LunarCalendar
{
    public class SolarDate
    {
        #region Fields
        private readonly int day;
        private readonly int month;
        private readonly int year;
        private readonly long julianDayNumber;
        #endregion

        #region Properties
        public int Day
        {
            get { return day; }
        }
        public string DayOfWeek
        {
            get
            {
                DateTime date = new(year, month, day);
                return date.DayOfWeek switch
                {
                    System.DayOfWeek.Monday => "Thứ hai",
                    System.DayOfWeek.Tuesday => "Thứ ba",
                    System.DayOfWeek.Wednesday => "Thứ tư",
                    System.DayOfWeek.Thursday => "Thứ năm",
                    System.DayOfWeek.Friday => "Thứ sáu",
                    System.DayOfWeek.Saturday => "Thứ bảy",
                    _ => "Chủ nhật",
                };
            }
        }
        public int Month
        {
            get { return month; }
        }
        public string MonthName
        {
            get
            {
                return month switch
                {
                    1 => "Tháng một",
                    2 => "Tháng hai",
                    3 => "Tháng ba",
                    4 => "Tháng tư",
                    5 => "Tháng năm",
                    6 => "Tháng sáu",
                    7 => "Tháng bảy",
                    8 => "Tháng tám",
                    9 => "Tháng chín",
                    10 => "Tháng mười",
                    11 => "Tháng mười một",
                    _ => "Tháng mười hai",
                };
            }
        }
        public int Year
        {
            get { return year; }
        }
        public long JulianDayNumber
        {
            get { return julianDayNumber; }
        }
        public static SolarDate MinValue
        {
            get { return new SolarDate(1, 1, 1); }
        }
        public static SolarDate MaxValue
        {
            get { return new SolarDate(31, 12, 9999); }
        }
        #endregion

        #region Operators
        public static bool operator ==(SolarDate? solarDate1, SolarDate? solarDate2)
        {
            return ReferenceEquals(solarDate1, solarDate2) ||
                (solarDate1 is not null && solarDate2 is not null &&
                 solarDate1.julianDayNumber == solarDate2.julianDayNumber);
        }

        public static bool operator !=(SolarDate? solarDate1, SolarDate? solarDate2)
        {
            return !(solarDate1 == solarDate2);
        }

        public override bool Equals(object? obj)
        {
            return obj is SolarDate solarDate && this == solarDate;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(year, month, day);
        }
        #endregion

        #region Constructors
        public SolarDate(int Day, int Month, int Year) : this(new DateTime(Year, Month, Day))
        {
        }

        public SolarDate(DateTime Date)
        {
            day = Date.Day;
            month = Date.Month;
            year = Date.Year;

            // Use the Gregorian calendar throughout, just like DateTime and the UI.
            julianDayNumber = Date.Ticks / TimeSpan.TicksPerDay + 1721426;
        }

        public SolarDate(long JulianDayNumber)
        {
            if (JulianDayNumber < 1721426 || JulianDayNumber > 5373484)
                throw new ArgumentOutOfRangeException(nameof(JulianDayNumber), "Ngày nằm ngoài phạm vi từ năm 1 đến năm 9999.");

            julianDayNumber = JulianDayNumber;
            DateTime date = new((JulianDayNumber - 1721426) * TimeSpan.TicksPerDay);
            day = date.Day;
            month = date.Month;
            year = date.Year;
        }
        #endregion

        #region Methods
        public LunarDate ToLunarDate(int TimeZone)
        {
            return CalendarConversion.ConvertSolarDateToLunarDate(this, TimeZone);
        }

        public DateTime ToDateTime()
        {
            return new DateTime(year, month, day);
        }

        public static int GetNumberOfDaysInMonth(int month, int year)
        {
            return DateTime.DaysInMonth(year, month);
        }
        #endregion
    }
}
