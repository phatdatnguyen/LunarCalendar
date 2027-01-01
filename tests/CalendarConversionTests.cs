using NUnit.Framework;

namespace LunarCalendar.Tests;

[TestFixture]
[Category("Unit")]
public class CalendarConversionTests
{
    // Fixed fixtures are intentionally independent of the conversion algorithm.
    // Hong Kong Observatory tables (UTC+8) verify new years and the 2023 leap month:
    // https://www.hko.gov.hk/en/gts/time/calendar/pdf/files/2023e.pdf
    // https://www.hko.gov.hk/en/gts/time/calendar/pdf/files/2024e.pdf
    // https://www.hko.gov.hk/en/gts/time/calendar/pdf/files/2025e.pdf
    // Late leap-month transitions:
    // https://www.hko.gov.hk/en/gts/time/calendar/pdf/files/2033e.pdf
    // https://www.hko.gov.hk/en/gts/time/calendar/pdf/files/2034e.pdf
    // The 2007 new moon was February 17 at 16:14 UTC (09:14 MST in NASA's table),
    // so its local date is February 17 at UTC+7 and February 18 at UTC+8:
    // https://eclipse.gsfc.nasa.gov/phase/phase2001mst.html
    public static IEnumerable<TestCaseData> KnownConversions()
    {
        // The 1984 winter solstice falls on different local dates. The calendars
        // agree again after Vietnam's leap month 2. New Year's Day also differs
        // by one day in 2007, 2030 and 2053.
        // https://xemamlich.uhm.vn/calrules_en.html
        yield return new TestCaseData(21, 1, 1985, 7, 1, 1, false, 1985);
        yield return new TestCaseData(21, 1, 1985, 8, 1, 12, false, 1984);
        yield return new TestCaseData(21, 3, 1985, 7, 1, 2, true, 1985);
        yield return new TestCaseData(21, 3, 1985, 8, 1, 2, false, 1985);
        yield return new TestCaseData(17, 2, 2007, 7, 1, 1, false, 2007);
        yield return new TestCaseData(17, 2, 2007, 8, 30, 12, false, 2006);
        yield return new TestCaseData(18, 2, 2007, 7, 2, 1, false, 2007);
        yield return new TestCaseData(18, 2, 2007, 8, 1, 1, false, 2007);
        yield return new TestCaseData(2, 2, 2030, 7, 1, 1, false, 2030);
        yield return new TestCaseData(3, 2, 2030, 8, 1, 1, false, 2030);
        yield return new TestCaseData(18, 2, 2053, 7, 1, 1, false, 2053);
        yield return new TestCaseData(19, 2, 2053, 8, 1, 1, false, 2053);

        // Leap month 3 starts a day earlier in Vietnam.
        // https://amlichvn.net/lich-van-nien/2031/
        // https://www.hko.gov.hk/en/gts/time/calendar/pdf/files/2031e.pdf
        yield return new TestCaseData(21, 4, 2031, 7, 1, 3, true, 2031);
        yield return new TestCaseData(21, 4, 2031, 8, 30, 3, false, 2031);

        yield return new TestCaseData(21, 12, 2033, 8, 30, 11, false, 2033);
        yield return new TestCaseData(22, 12, 2033, 8, 1, 11, true, 2033);
        yield return new TestCaseData(19, 1, 2034, 8, 29, 11, true, 2033);
        yield return new TestCaseData(20, 1, 2034, 8, 1, 12, false, 2033);
        yield return new TestCaseData(18, 2, 2034, 8, 30, 12, false, 2033);
        yield return new TestCaseData(19, 2, 2034, 8, 1, 1, false, 2034);
        foreach (int timeZone in new[] { 7, 8 })
        {
            yield return new TestCaseData(20, 2, 2023, timeZone, 1, 2, false, 2023);
            yield return new TestCaseData(21, 3, 2023, timeZone, 30, 2, false, 2023);
            yield return new TestCaseData(22, 3, 2023, timeZone, 1, 2, true, 2023);
            yield return new TestCaseData(19, 4, 2023, timeZone, 29, 2, true, 2023);
            yield return new TestCaseData(20, 4, 2023, timeZone, 1, 3, false, 2023);
            yield return new TestCaseData(9, 2, 2024, timeZone, 30, 12, false, 2023);
            yield return new TestCaseData(10, 2, 2024, timeZone, 1, 1, false, 2024);
            yield return new TestCaseData(29, 1, 2025, timeZone, 1, 1, false, 2025);
            // https://amlichvietnam.vn/kien-thuc/lich-am/lich-am-viet-nam-va-trung-quoc
            yield return new TestCaseData(6, 2, 2027, timeZone, 1, 1, false, 2027);
        }
    }

    [TestCaseSource(nameof(KnownConversions))]
    public void SolarToLunar_MatchesKnownCalendarDates(int solarDay, int solarMonth, int solarYear,
        int timeZone, int lunarDay, int lunarMonth, bool leap, int lunarYear)
    {
        var solar = new SolarDate(solarDay, solarMonth, solarYear);
        LunarDate result = CalendarConversion.ConvertSolarDateToLunarDate(solar, timeZone);
        Assert.That((result.Day, result.Month, result.IsLeapMonth, result.Year, result.TimeZone),
            Is.EqualTo((lunarDay, lunarMonth, leap, lunarYear, timeZone)));

        LunarDate throughDate = solar.ToLunarDate(timeZone);
        Assert.That((throughDate.Day, throughDate.Month, throughDate.IsLeapMonth, throughDate.Year, throughDate.TimeZone),
            Is.EqualTo((lunarDay, lunarMonth, leap, lunarYear, timeZone)));
    }

    [TestCaseSource(nameof(KnownConversions))]
    public void LunarToSolar_MatchesKnownCalendarDates(int solarDay, int solarMonth, int solarYear,
        int timeZone, int lunarDay, int lunarMonth, bool leap, int lunarYear)
    {
        var lunar = new LunarDate(lunarDay, lunarMonth, leap, lunarYear, timeZone);
        var expected = new DateTime(solarYear, solarMonth, solarDay);
        Assert.That(CalendarConversion.ConvertLunarDateToSolarDate(lunar).ToDateTime(), Is.EqualTo(expected));
        Assert.That(lunar.ToSolarDate().ToDateTime(), Is.EqualTo(expected));

        long expectedDayNumber = (expected - DateTime.MinValue).Days + 1721426L;
        Assert.That(CalendarConversion.JulianDayNumberFromLunarDate(lunar), Is.EqualTo(expectedDayNumber));
        Assert.That(lunar.JulianDayNumber, Is.EqualTo(expectedDayNumber));
    }

    [TestCase(-12, 2454149L)]
    [TestCase(0, 2454149L)]
    [TestCase(7, 2454149L)]
    [TestCase(8, 2454150L)]
    [TestCase(14, 2454150L)]
    public void NewMoonDay_UsesTheLocalCalendarDayIncludingTimeZoneLimits(int timeZone, long expected)
    {
        // Lunation 1325 is the February 2007 new moon described above.
        Assert.That(CalendarConversion.GetNewMoonDay(1325, timeZone), Is.EqualTo(expected));
    }

    [TestCase(long.MinValue)]
    [TestCase(long.MaxValue)]
    public void NewMoonDay_RejectsResultsOutsideTheJulianDayNumberRange(long k)
    {
        Assert.Throws<OverflowException>(() => CalendarConversion.GetNewMoonDay(k, 7));
    }

    [TestCase(-13)]
    [TestCase(15)]
    [TestCase(int.MinValue)]
    [TestCase(int.MaxValue)]
    public void SolarConversionAndNewMoon_RejectUnsupportedTimeZones(int timeZone)
    {
        var solar = new SolarDate(10, 2, 2024);
        Assert.That(() => CalendarConversion.GetNewMoonDay(0, timeZone),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("timeZone"));
        Assert.That(() => CalendarConversion.ConvertSolarDateToLunarDate(solar, timeZone),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("timeZone"));
        Assert.That(() => solar.ToLunarDate(timeZone),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("timeZone"));
    }

    [Test]
    public void SolarConversion_RejectsNullDate()
    {
        Assert.That(() => CalendarConversion.ConvertSolarDateToLunarDate(null!, 7),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("solarDate"));
    }

    [Test]
    public void LunarConversion_RejectsNullDate()
    {
        Assert.That(() => CalendarConversion.ConvertLunarDateToSolarDate(null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("LunarDate"));
    }

    [Test]
    public void LunarDayNumber_RejectsNullDate()
    {
        Assert.That(() => CalendarConversion.JulianDayNumberFromLunarDate(null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("LunarDate"));
    }

    [TestCase(-12)]
    [TestCase(0)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(14)]
    public void Conversion_SupportsBothSolarDateLimits(int timeZone)
    {
        foreach (DateTime date in new[] { DateTime.MinValue, DateTime.MaxValue.Date })
        {
            LunarDate lunar = new SolarDate(date).ToLunarDate(timeZone);
            Assert.That(lunar.Year, Is.InRange(0, 9999));
            Assert.That(lunar.TimeZone, Is.EqualTo(timeZone));
            Assert.That(lunar.ToSolarDate().ToDateTime(), Is.EqualTo(date));
        }
    }
}

[TestFixture]
[Category("Regression")]
public class CalendarConversionRegressionTests
{
    public static IEnumerable<TestCaseData> ModernDateRanges()
    {
        for (int startYear = 1900; startYear <= 2100; startYear += 10)
            foreach (int timeZone in new[] { 7, 8 })
                yield return new TestCaseData(startYear, Math.Min(startYear + 9, 2100), timeZone);
    }

    [TestCaseSource(nameof(ModernDateRanges))]
    public void EverySolarDateFrom1900Through2100_RoundTrips(int firstYear, int lastYear, int timeZone)
    {
        DateTime end = new(lastYear + 1, 1, 1);
        for (DateTime date = new(firstYear, 1, 1); date < end; date = date.AddDays(1))
            AssertRoundTrip(date, timeZone);
    }

    [TestCase(-12)]
    [TestCase(0)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(14)]
    public void FirstAndLast370SolarDates_RoundTrip(int timeZone)
    {
        for (int offset = 0; offset < 370; offset++)
        {
            AssertRoundTrip(DateTime.MinValue.AddDays(offset), timeZone);
            AssertRoundTrip(DateTime.MaxValue.Date.AddDays(-offset), timeZone);
        }
    }

    [TestCase(-12)]
    [TestCase(0)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(14)]
    public void GregorianReformMonth_RoundTripsWithoutSkippedDates(int timeZone)
    {
        for (int day = 1; day <= 31; day++)
            AssertRoundTrip(new DateTime(1582, 10, day), timeZone);
    }

    [TestCase(-12)]
    [TestCase(0)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(14)]
    public void DatesSampledAcrossAllSupportedCenturies_RoundTrip(int timeZone)
    {
        for (int year = 1; year <= 9999; year += 37)
        {
            AssertRoundTrip(new DateTime(year, 1, 1), timeZone);
            AssertRoundTrip(new DateTime(year, 7, 1), timeZone);
            AssertRoundTrip(new DateTime(year, 12, 31), timeZone);
        }
    }

    private static void AssertRoundTrip(DateTime date, int timeZone)
    {
        LunarDate lunar = new SolarDate(date).ToLunarDate(timeZone);
        string context = $"{date:yyyy-MM-dd}, UTC{timeZone:+#;-#;0}";
        Assert.That(lunar.ToSolarDate().ToDateTime(), Is.EqualTo(date), context);
        Assert.That(lunar.Day, Is.InRange(1, 30), context);
        Assert.That(lunar.Month, Is.InRange(1, 12), context);
    }
}
