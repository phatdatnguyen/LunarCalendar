using LunarCalendar.Events;
using NUnit.Framework;

namespace LunarCalendar.Tests;

[TestFixture, Category("Unit")]
public class RecurrenceTests
{
    internal static CalendarEvent Solar => new()
    {
        Id = Guid.NewGuid(), Calendar = EventCalendar.Solar, Title = "Quốc khánh",
        Repeat = Frequency.Yearly, Day = 2, Month = 9, Start = new(2020, 1, 1)
    };
    internal static CalendarEvent Lunar => Solar with
    {
        Calendar = EventCalendar.Lunar, Title = "Tết", Day = 1, Month = 1
    };

    private static DateOnly[] Year(CalendarEvent rule, int year) =>
        Recurrence.Dates(rule, new(year, 1, 1), new(year, 12, 31)).ToArray();

    [TestCase(2023, 1, 22)]
    [TestCase(2024, 2, 10)]
    [TestCase(2025, 1, 29)]
    [TestCase(2027, 2, 6)]
    [TestCase(2030, 2, 2)]
    [TestCase(2053, 2, 18)]
    public void TetUsesVietnameseNewYear(int year, int month, int day) =>
        Assert.That(Year(Lunar, year), Is.EqualTo(new[] { new DateOnly(year, month, day) }));

    [TestCase(2023, 23)]
    [TestCase(2024, 28)]
    [TestCase(2025, 27)]
    [TestCase(2026, 26)]
    [TestCase(2027, 25)]
    [TestCase(2028, 23)]
    public void ThanksgivingUsesFourthThursday(int year, int day)
    {
        var thanksgiving = Solar with { Pattern = MonthPattern.NthWeekday, Weekday = DayOfWeek.Thursday, Ordinal = 4, Month = 11 };
        Assert.That(Year(thanksgiving, year).Single(), Is.EqualTo(new DateOnly(year, 11, day)));
    }

    [TestCase(1, 1)]
    [TestCase(2, 8)]
    [TestCase(3, 15)]
    [TestCase(4, 22)]
    [TestCase(5, 29)]
    [TestCase(-1, 29)]
    public void MondaysInJanuary(int ordinal, int expected)
    {
        var rule = Solar with { Pattern = MonthPattern.NthWeekday, Month = 1, Ordinal = ordinal, Weekday = DayOfWeek.Monday };
        Assert.That(Year(rule, 2024).Single().Day, Is.EqualTo(expected));
    }

    [Test]
    public void MissingFifthWeekdayIsSkipped()
    {
        var rule = Solar with { Repeat = Frequency.Monthly, Pattern = MonthPattern.NthWeekday,
            Ordinal = 5, Weekday = DayOfWeek.Monday };
        Assert.That(Year(rule, 2024).Select(d => d.Month), Is.EqualTo(new[] { 1, 4, 7, 9, 12 }));
    }

    [TestCase(2023, 28)]
    [TestCase(2024, 29)]
    [TestCase(2100, 28)]
    [TestCase(2400, 29)]
    public void SolarLastDayDoesNotDrift(int year, int february)
    {
        var rule = Solar with { Repeat = Frequency.Monthly, Day = 31 };
        var days = Year(rule, year);
        Assert.That(days.Select(d => d.Day), Is.EqualTo(new[] { 31, february, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 }));
        Assert.That(Year(rule with { Pattern = MonthPattern.LastDay, Day = 1 }, year), Is.EqualTo(days));
        Assert.That(Year(rule with { Missing = MissingDay.Skip }, year).Length, Is.EqualTo(7));
    }

    [Test]
    public void LeapBirthdayCanSkipOrUseFebruary28()
    {
        var birthday = Solar with { Day = 29, Month = 2 };
        Assert.That(Year(birthday, 2023).Single(), Is.EqualTo(new DateOnly(2023, 2, 28)));
        Assert.That(Year(birthday with { Missing = MissingDay.Skip }, 2023), Is.Empty);
        Assert.That(Year(birthday with { Missing = MissingDay.Skip }, 2024).Single().Day, Is.EqualTo(29));
    }

    [TestCase(0, "2023-02-20")]
    [TestCase(1, "2023-02-20,2023-03-22")]
    [TestCase(2, "2023-03-22")]
    [TestCase(3, "2023-03-22")]
    public void LeapMonthPolicySelectsTheRightMonth(int policy, string expected)
    {
        var rule = Lunar with { Month = 2, LeapMonths = (LeapPolicy)policy };
        Assert.That(string.Join(",", Year(rule, 2023).Select(d => d.ToString("yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture))), Is.EqualTo(expected));
        Assert.That(Year(rule, 2024).Length, Is.EqualTo(policy == (int)LeapPolicy.LeapOnly ? 0 : 1));
    }

    [TestCase(7)]
    [TestCase(8)]
    public void MonthlyRulesMatchTheDailyCalendarAcrossLeapMonthsAndNewYear(int zone)
    {
        DateOnly start = new(2022, 12, 20), end = new(2034, 3, 15);
        var days = Enumerable.Range(0, end.DayNumber - start.DayNumber + 1)
            .Select(start.AddDays)
            .Select(date => (date, lunar: CalendarEvent.Lunar(date, zone)))
            .ToArray();
        var leapMonths = days.Where(d => d.lunar.IsLeapMonth)
            .Select(d => (d.lunar.Year, d.lunar.Month)).ToHashSet();
        foreach (var policy in Enum.GetValues<LeapPolicy>())
        {
            var rule = Lunar with { Repeat = Frequency.Monthly, Day = 30, Month = 0, LeapMonths = policy };
            var included = days.Where(d => policy switch
            {
                LeapPolicy.RegularOnly => !d.lunar.IsLeapMonth,
                LeapPolicy.LeapOnly => d.lunar.IsLeapMonth,
                LeapPolicy.PreferLeap => d.lunar.IsLeapMonth || !leapMonths.Contains((d.lunar.Year, d.lunar.Month)),
                _ => true
            }).ToArray();
            var lastDays = included.Where(d => CalendarEvent.Lunar(d.date.AddDays(1), zone).Day == 1);
            Assert.That(Recurrence.Dates(rule, start, end, zone), Is.EqualTo(lastDays.Select(d => d.date)), policy.ToString());
            var day30 = included.Where(d => d.lunar.Day == 30);
            Assert.That(Recurrence.Dates(rule with { Missing = MissingDay.Skip }, start, end, zone),
                Is.EqualTo(day30.Select(d => d.date)), policy.ToString());
        }
    }

    [Test]
    public void FullMoonIncludesRegularAndLeapMonths()
    {
        var rule = Lunar with { Day = 15, Repeat = Frequency.Monthly, LeapMonths = LeapPolicy.Both };
        var dates = Recurrence.Dates(rule, new(2023, 1, 22), new(2024, 2, 9)).ToList();
        Assert.That(dates.Count, Is.EqualTo(13));
        Assert.That(dates, Does.Contain(new DateOnly(2023, 3, 6)).And.Contain(new DateOnly(2023, 4, 5)));
        Assert.That(dates.Select(d => CalendarEvent.Lunar(d).Day), Is.All.EqualTo(15));
    }

    [Test]
    public void Day30OfShortLeapMonthAndLongRegularMonth()
    {
        var rule = Lunar with { Day = 30, Month = 2, LeapMonths = LeapPolicy.Both };
        Assert.That(Year(rule, 2023), Is.EqualTo(new[] { new DateOnly(2023, 3, 21), new DateOnly(2023, 4, 19) }));
        Assert.That(Year(rule with { Missing = MissingDay.Skip }, 2023).Single(), Is.EqualTo(new DateOnly(2023, 3, 21)));
        Assert.That(Year(rule with { Pattern = MonthPattern.LastDay, Day = 1 }, 2023), Is.EqualTo(Year(rule, 2023)));
    }

    [TestCase(2023, 1, 21)]
    [TestCase(2024, 2, 9)]
    [TestCase(2025, 1, 28)]
    [TestCase(2027, 2, 5)]
    public void LastDayOfYearUsesTheCorrectCalendar(int year, int month, int day)
    {
        Assert.That(Year(Lunar with { Pattern = MonthPattern.LastDayOfYear }, year).Single(),
            Is.EqualTo(new DateOnly(year, month, day)));
        Assert.That(Year(Solar with { Pattern = MonthPattern.LastDayOfYear }, year).Single(),
            Is.EqualTo(new DateOnly(year, 12, 31)));
    }

    [Test]
    public void WeeklyUsesTheInitialWeekdayAndInclusiveBounds()
    {
        var rule = Solar with { Start = new(2023, 12, 28), Repeat = Frequency.Weekly, End = new(2024, 1, 11) };
        Assert.That(Year(rule, 2024), Is.EqualTo(new[] { new DateOnly(2024, 1, 4), new DateOnly(2024, 1, 11) }));
        Assert.That(Year(rule, 2023).Single(), Is.EqualTo(rule.Start));
        Assert.That(Year(rule with { Enabled = false }, 2024), Is.Empty);
        Assert.That(Year(rule, 2025), Is.Empty);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void OnceHasExactlyOneOccurrence(bool lunar)
    {
        var rule = (lunar ? Lunar : Solar) with { Repeat = Frequency.Once, Start = new(2023, 3, 22) };
        Assert.That(Recurrence.Dates(rule, DateOnly.MinValue, DateOnly.MaxValue).Single(), Is.EqualTo(rule.Start));
        Assert.That(Recurrence.Dates(rule, rule.Start, rule.Start).Single(), Is.EqualTo(rule.Start));
        Assert.That(Recurrence.Dates(rule, rule.Start.AddDays(1), DateOnly.MaxValue), Is.Empty);
        Assert.That(Year(rule, 2022), Is.Empty);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void AllRulesHandleCalendarLimits(bool lunar)
    {
        foreach (var limit in new[] { DateOnly.MinValue, DateOnly.MaxValue })
        {
            var date = CalendarEvent.Lunar(limit);
            var rule = (lunar ? Lunar : Solar) with { Start = limit, Day = lunar ? date.Day : limit.Day,
                Month = lunar ? date.Month : limit.Month, LeapMonths = LeapPolicy.Both };
            foreach (Frequency repeat in Enum.GetValues<Frequency>())
            {
                if (lunar && repeat == Frequency.Weekly) continue;
                Assert.That(Recurrence.Dates(rule with { Repeat = repeat }, limit, limit).Single(), Is.EqualTo(limit));
            }
        }
    }

    [Test]
    public void MultipleEventsOnOneDayAreKeptAndDisabledOnesAreHidden()
    {
        var date = new DateOnly(2024, 2, 10);
        var list = Enumerable.Range(0, 500).Select(i => Solar with { Title = $"Event {i}", Month = 2, Day = 10 }).ToList();
        list.Add(Lunar);
        list.Add(Lunar with { Enabled = false });
        var found = Recurrence.InRange(list, date.AddDays(-20), date.AddDays(21));
        Assert.That(found.Keys.Single(), Is.EqualTo(date));
        Assert.That(found[date].Count, Is.EqualTo(501));
    }

    [TestCaseSource(nameof(InvalidRules))]
    public void RejectsInvalidData(object value) =>
        Assert.Throws<ArgumentException>(((CalendarEvent)value).Validate);

    private static IEnumerable<CalendarEvent> InvalidRules()
    {
        yield return Solar with { Id = Guid.Empty };
        yield return Solar with { Title = " \t" };
        yield return Solar with { Title = "a\nb" };
        yield return Solar with { Title = new string('x', 151) };
        yield return Solar with { Repeat = Frequency.Once, Ordinal = int.MaxValue };
        yield return Solar with { Repeat = Frequency.Once, Weekday = (DayOfWeek)10 };
        yield return Solar with { Repeat = Frequency.Weekly, Pattern = MonthPattern.LastDay };
        yield return Lunar with { Repeat = Frequency.Monthly, Month = int.MaxValue };
        yield return Solar with { Notes = new string('x', 4001) };
        yield return Solar with { Color = "#XXX777" };
        yield return Solar with { Calendar = (EventCalendar)9 };
        yield return Solar with { Repeat = (Frequency)20 };
        yield return Solar with { End = new(2019, 12, 31) };
        yield return Solar with { Repeat = Frequency.Once, End = new(2026, 12, 31) };
        yield return Solar with { Month = 13 };
        yield return Solar with { Day = 31, Month = 4 };
        yield return Solar with { Day = 30, Month = 2 };
        yield return Solar with { Day = 0 };
        yield return Solar with { Pattern = MonthPattern.NthWeekday, Ordinal = 0 };
        yield return Solar with { Pattern = MonthPattern.NthWeekday, Ordinal = 6 };
        yield return Lunar with { Day = 31 };
        yield return Lunar with { Pattern = MonthPattern.NthWeekday, Ordinal = 1 };
        yield return Lunar with { Repeat = Frequency.Weekly };
        yield return Lunar with { Repeat = Frequency.Monthly, Pattern = MonthPattern.LastDayOfYear };
    }
}
