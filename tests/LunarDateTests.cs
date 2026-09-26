using System.Globalization;
using NUnit.Framework;

namespace LunarCalendar.Tests;

[TestFixture]
[Category("Unit")]
public class LunarDateTests
{
    [Test]
    public void Constructor_PreservesLeapMonthAndTimeZone()
    {
        var date = new LunarDate(15, 2, true, 2023, 8);
        Assert.That((date.Day, date.Month, date.IsLeapMonth, date.Year, date.TimeZone),
            Is.EqualTo((15, 2, true, 2023, 8)));
    }

    [TestCase(0, 1, 2024, "day")]
    [TestCase(31, 1, 2024, "day")]
    [TestCase(1, 0, 2024, "month")]
    [TestCase(1, 13, 2024, "month")]
    [TestCase(1, 1, -1, "year")]
    [TestCase(1, 1, 10000, "year")]
    public void Constructor_RejectsInvalidPartsImmediately(int day, int month, int year, string parameter)
    {
        Assert.That(() => new LunarDate(day, month, false, year, 7),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo(parameter));
    }

    [TestCase(1, false, 2024)]
    [TestCase(3, false, 2024)]
    [TestCase(2, true, 2023)]
    public void Constructor_RejectsDay30InKnown29DayMonths(int month, bool leap, int year)
    {
        Assert.That(LunarDate.GetNumberOfDaysInMonth(month, leap, year, 7), Is.EqualTo(29));
        Assert.That(() => new LunarDate(30, month, leap, year, 7),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("day"));
        Assert.That(new LunarDate(29, month, leap, year, 7).Day, Is.EqualTo(29));
    }

    [TestCase(1, 2024)]
    [TestCase(3, 2023)]
    public void LeapMonth_RejectsNonexistentLeapMonths(int month, int year)
    {
        Assert.That(() => new LunarDate(1, month, true, year, 7),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("isLeapMonth"));
        Assert.That(() => LunarDate.GetNumberOfDaysInMonth(month, true, year, 7),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("isLeapMonth"));
    }

    [TestCase(0, 2024, "month")]
    [TestCase(13, 2024, "month")]
    [TestCase(1, -1, "year")]
    [TestCase(1, 10000, "year")]
    public void MonthLength_RejectsInvalidMonthOrYear(int month, int year, string parameter)
    {
        Assert.That(() => LunarDate.GetNumberOfDaysInMonth(month, false, year, 7),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo(parameter));
    }

    [TestCase(-1)]
    [TestCase(10000)]
    public void MonthList_RejectsInvalidYear(int year)
    {
        Assert.That(() => LunarDate.GetMonths(year, 7),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("year"));
    }

    [TestCase(-13)]
    [TestCase(15)]
    [TestCase(int.MinValue)]
    [TestCase(int.MaxValue)]
    public void PublicDateAndMonthApis_RejectUnsupportedTimeZones(int timeZone)
    {
        Assert.That(() => new LunarDate(1, 1, false, 2024, timeZone),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("timeZone"));
        Assert.That(() => LunarDate.GetNumberOfDaysInMonth(1, false, 2024, timeZone),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("timeZone"));
        Assert.That(() => LunarDate.GetMonths(2024, timeZone),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("timeZone"));
    }

    [TestCase(1, false, 2024, 29)]
    [TestCase(2, false, 2024, 30)]
    [TestCase(2, false, 2023, 30)]
    [TestCase(2, true, 2023, 29)]
    public void MonthLength_DistinguishesRegularAndLeapMonths(int month, bool leap, int year, int expected)
    {
        Assert.That(LunarDate.GetNumberOfDaysInMonth(month, leap, year, 7), Is.EqualTo(expected));
        Assert.That(new LunarDate(expected, month, leap, year, 7).Day, Is.EqualTo(expected));
    }

    [TestCase(7)]
    [TestCase(8)]
    public void MonthList_Inserts2023LeapMonthImmediatelyAfterRegularMonthTwo(int timeZone)
    {
        Assert.That(LunarDate.GetMonths(2023, timeZone), Is.EqualTo(new[]
        {
            "01", "02", "02 nhuận", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12"
        }));
    }

    [Test]
    public void MonthList_ListsAllTwelveMonthsInNonLeapYear()
    {
        Assert.That(LunarDate.GetMonths(2024, 7), Is.EqualTo(new[]
        {
            "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11", "12"
        }));
    }

    [TestCase(2033, 11)]
    [TestCase(3358, 12)]
    public void MonthList_PlacesLateLeapMonthAfterItsRegularMonth(int year, int leapMonth)
    {
        // The leap-11 fixture is in HKO's 2033 calendar; the rare leap-12 year is
        // independently predicted at https://ytliu0.github.io/ChineseCalendar/leap_month_1_12.html.
        // This guards the month-12 wraparound that previously produced month zero.
        List<string> months = LunarDate.GetMonths(year, 8);
        string regularLabel = leapMonth.ToString("00", CultureInfo.InvariantCulture);
        Assert.That(months, Has.Count.EqualTo(13));
        Assert.That(months[leapMonth - 1], Is.EqualTo(regularLabel));
        Assert.That(months[leapMonth], Is.EqualTo(regularLabel + " nhuận"));
        Assert.That(months[^1], Is.EqualTo(leapMonth == 12 ? "12 nhuận" : "12"));
    }

    [Test]
    public void MonthList_CanBeModifiedWithoutAffectingLaterCalls()
    {
        var months = LunarDate.GetMonths(2024, 7);
        months.Clear();
        Assert.That(LunarDate.GetMonths(2024, 7), Has.Count.EqualTo(12));
    }

    [TestCase(1, "Giáp Thìn")]
    [TestCase(2, "Ất Tỵ")]
    [TestCase(3, "Bính Ngọ")]
    [TestCase(4, "Đinh Mùi")]
    [TestCase(5, "Mậu Thân")]
    [TestCase(6, "Kỷ Dậu")]
    [TestCase(7, "Canh Tuất")]
    [TestCase(8, "Tân Hợi")]
    [TestCase(9, "Nhâm Tý")]
    [TestCase(10, "Quý Sửu")]
    [TestCase(11, "Giáp Dần")]
    [TestCase(12, "Ất Mão")]
    public void DayName_UsesTheSexagenaryDayCycle(int day, string expected)
    {
        Assert.That(new LunarDate(day, 1, false, 2024, 7).DayName, Is.EqualTo(expected));
    }

    [TestCase(1, "Bính Dần")]
    [TestCase(2, "Đinh Mão")]
    [TestCase(3, "Mậu Thìn")]
    [TestCase(4, "Kỷ Tỵ")]
    [TestCase(5, "Canh Ngọ")]
    [TestCase(6, "Tân Mùi")]
    [TestCase(7, "Nhâm Thân")]
    [TestCase(8, "Quý Dậu")]
    [TestCase(9, "Giáp Tuất")]
    [TestCase(10, "Ất Hợi")]
    [TestCase(11, "Bính Tý")]
    [TestCase(12, "Đinh Sửu")]
    public void MonthName_UsesTheStemAndBranchForTheLunarYear(int month, string expected)
    {
        Assert.That(new LunarDate(1, month, false, 2024, 7).MonthName, Is.EqualTo(expected));
    }

    [TestCase(0, "Canh Thân")]
    [TestCase(2000, "Canh Thìn")]
    [TestCase(2001, "Tân Tỵ")]
    [TestCase(2002, "Nhâm Ngọ")]
    [TestCase(2003, "Quý Mùi")]
    [TestCase(2004, "Giáp Thân")]
    [TestCase(2005, "Ất Dậu")]
    [TestCase(2006, "Bính Tuất")]
    [TestCase(2007, "Đinh Hợi")]
    [TestCase(2008, "Mậu Tý")]
    [TestCase(2009, "Kỷ Sửu")]
    [TestCase(2010, "Canh Dần")]
    [TestCase(2011, "Tân Mão")]
    [TestCase(9999, "Kỷ Hợi")]
    public void YearName_UsesTheSexagenaryYearCycleIncludingMetadataBoundaryYears(int year, string expected)
    {
        Assert.That(new LunarDate(1, 1, false, year, 7).YearName, Is.EqualTo(expected));
    }

    [Test]
    public void LeapMonth_UsesTheSameMonthNameAsItsRegularMonth()
    {
        Assert.That(new LunarDate(1, 2, false, 2023, 7).MonthName, Is.EqualTo("Ất Mão"));
        Assert.That(new LunarDate(1, 2, true, 2023, 7).MonthName, Is.EqualTo("Ất Mão"));
    }

    [TestCase(0, 7)]
    [TestCase(0, 8)]
    [TestCase(9999, 7)]
    [TestCase(9999, 8)]
    public void MetadataOutsideSolarRange_PreservesDayNameButSolarConversionRejectsIt(int year, int timeZone)
    {
        int month = year == 0 ? 1 : 12;
        int day = year == 0 ? 1 : LunarDate.GetNumberOfDaysInMonth(month, false, year, timeZone);
        var lunar = new LunarDate(day, month, false, year, timeZone);
        long dayNumber = lunar.JulianDayNumber;
        long minimum = 1721426;
        long maximum = 5373484;
        Assert.That(dayNumber < minimum || dayNumber > maximum, Is.True);
        Assert.That(() => lunar.ToSolarDate(), Throws.TypeOf<ArgumentOutOfRangeException>());

        // A whole number of 60-day cycles gives a representable date with the same name.
        long equivalent = dayNumber < minimum
            ? dayNumber + ((minimum - dayNumber + 59) / 60) * 60
            : dayNumber - ((dayNumber - maximum + 59) / 60) * 60;
        Assert.That(lunar.DayName, Is.EqualTo(new SolarDate(equivalent).ToLunarDate(timeZone).DayName));
        Assert.That(lunar.MonthName, Is.EqualTo(year == 0 ? "Mậu Dần" : "Đinh Sửu"));
    }
}

[TestFixture]
[Category("Regression")]
public class LunarMonthRegressionTests
{
    [TestCase(0, 7)]
    [TestCase(0, 8)]
    [TestCase(1, 7)]
    [TestCase(1, 8)]
    [TestCase(2023, 7)]
    [TestCase(2023, 8)]
    [TestCase(2024, 7)]
    [TestCase(2024, 8)]
    [TestCase(2033, 8)]
    [TestCase(3358, 8)]
    [TestCase(9999, 7)]
    [TestCase(9999, 8)]
    public void ListedMonths_AreInOrderAndContiguousIncludingBoundaryYears(int year, int timeZone)
    {
        List<string> months = LunarDate.GetMonths(year, timeZone);
        Assert.That(months.Count, Is.InRange(12, 13));
        int regularMonth = 0;
        int leapMonths = 0;
        long? previousEnd = null;

        foreach (string label in months)
        {
            int month = int.Parse(label.AsSpan(0, 2), CultureInfo.InvariantCulture);
            bool leap = label.EndsWith(" nhuận", StringComparison.Ordinal);
            if (leap)
            {
                leapMonths++;
                Assert.That(month, Is.EqualTo(regularMonth), "A leap month follows its regular month.");
            }
            else
                Assert.That(month, Is.EqualTo(++regularMonth));

            int length = LunarDate.GetNumberOfDaysInMonth(month, leap, year, timeZone);
            Assert.That(length, Is.InRange(29, 30), $"{label}/{year}");
            long start = new LunarDate(1, month, leap, year, timeZone).JulianDayNumber;
            if (previousEnd.HasValue)
                Assert.That(start, Is.EqualTo(previousEnd.Value + 1), $"{label}/{year} must follow the preceding month.");
            previousEnd = new LunarDate(length, month, leap, year, timeZone).JulianDayNumber;
            Assert.That(previousEnd.Value, Is.EqualTo(start + length - 1));
        }

        Assert.That(regularMonth, Is.EqualTo(12));
        Assert.That(leapMonths, Is.EqualTo(months.Count - 12));
        if (year < 9999)
            Assert.That(new LunarDate(1, 1, false, year + 1, timeZone).JulianDayNumber,
                Is.EqualTo(previousEnd!.Value + 1), "The next lunar year follows month twelve without a gap.");
    }
}
