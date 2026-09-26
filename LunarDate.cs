using System.Collections;

namespace LunarCalendar
{
    public class LunarDate
    {
        #region Fields
        private readonly int day;
        private readonly int month;
        private readonly bool isLeapMonth;
        private readonly int year;
        private readonly int timeZone;
        #endregion

        #region Properties
        public int Day
        {
            get { return day; }
        }
        public string DayName
        {
            get
            {
                long dayNumber = JulianDayNumber;
                string CelestialStem = (dayNumber % 10) switch
                {
                    0 => "Quý",
                    1 => "Giáp",
                    2 => "Ất",
                    3 => "Bính",
                    4 => "Đinh",
                    5 => "Mậu",
                    6 => "Kỷ",
                    7 => "Canh",
                    8 => "Tân",
                    _ => "Nhâm",
                };
                string EarthlyBranch = (dayNumber % 12) switch
                {
                    0 => "Sửu",
                    1 => "Dần",
                    2 => "Mão",
                    3 => "Thìn",
                    4 => "Tỵ",
                    5 => "Ngọ",
                    6 => "Mùi",
                    7 => "Thân",
                    8 => "Dậu",
                    9 => "Tuất",
                    10 => "Hợi",
                    _ => "Tý",
                };
                return CelestialStem + " " + EarthlyBranch;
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
                string CelestialStem = ((year * 12 + month + 3) % 10) switch
                {
                    0 => "Giáp",
                    1 => "Ất",
                    2 => "Bính",
                    3 => "Đinh",
                    4 => "Mậu",
                    5 => "Kỷ",
                    6 => "Canh",
                    7 => "Tân",
                    8 => "Nhâm",
                    _ => "Quý",
                };
                string EarthlyBranch = month switch
                {
                    1 => "Dần",
                    2 => "Mão",
                    3 => "Thìn",
                    4 => "Tỵ",
                    5 => "Ngọ",
                    6 => "Mùi",
                    7 => "Thân",
                    8 => "Dậu",
                    9 => "Tuất",
                    10 => "Hợi",
                    11 => "Tý",
                    _ => "Sửu",
                };
                return CelestialStem + " " + EarthlyBranch;
            }
        }
        public bool IsLeapMonth
        {
            get { return isLeapMonth; }
        }
        public int Year
        {
            get { return year; }
        }
        public string YearName
        {
            get
            {
                string CelestialStem = (year % 10) switch
                {
                    0 => "Canh",
                    1 => "Tân",
                    2 => "Nhâm",
                    3 => "Quý",
                    4 => "Giáp",
                    5 => "Ất",
                    6 => "Bính",
                    7 => "Đinh",
                    8 => "Mậu",
                    _ => "Kỷ",
                };
                string EarthlyBranch = (year % 12) switch
                {
                    0 => "Thân",
                    1 => "Dậu",
                    2 => "Tuất",
                    3 => "Hợi",
                    4 => "Tý",
                    5 => "Sửu",
                    6 => "Dần",
                    7 => "Mão",
                    8 => "Thìn",
                    9 => "Tỵ",
                    10 => "Ngọ",
                    _ => "Mùi",
                };
                return CelestialStem + " " + EarthlyBranch;
            }
        }
        public int TimeZone
        {
            get { return timeZone; }
        }
        public long JulianDayNumber
        {
            get { return CalendarConversion.JulianDayNumberFromLunarDate(this); }
        }
        #endregion

        #region Constructor
        public LunarDate(int day, int month, bool isLeapMonth, int year, int timeZone)
        {
            int daysInMonth = GetNumberOfDaysInMonth(month, isLeapMonth, year, timeZone);
            if (day < 1 || day > daysInMonth)
                throw new ArgumentOutOfRangeException(nameof(day), "Ngày không hợp lệ trong tháng âm lịch đã chọn.");

            this.day = day;
            this.month = month;
            this.year = year;
            this.isLeapMonth = isLeapMonth;
            this.timeZone = timeZone;
        }
        #endregion

        #region Methods
        public SolarDate ToSolarDate()
        {
            return CalendarConversion.ConvertLunarDateToSolarDate(this);
        }

        public static List<string> GetMonths(int year, int timeZone)
        {
            List<string> months = new();
            for (int month = 1; month <= 12; month++)
            {
                var info = CalendarConversion.GetLunarMonthInfo(month, year, timeZone);
                months.Add(month.ToString("00"));
                if (info.HasLeapMonth)
                    months.Add(month.ToString("00") + " nhuận");
            }
            return months;
        }

        public static int GetNumberOfDaysInMonth(int month, bool isLeapMonth, int year, int timeZone)
        {
            long k = CalendarConversion.GetLunarMonthIndex(month, isLeapMonth, year, timeZone);
            return (int)(CalendarConversion.GetNewMoonDay(k + 1, timeZone) -
                CalendarConversion.GetNewMoonDay(k, timeZone));
        }
        #endregion
    }
}
