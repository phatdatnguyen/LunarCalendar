using NUnit.Framework;

namespace LunarCalendar.Tests;

[TestFixture]
[Category("Unit")]
public class SolarDateTests
{
    [TestCase(1, 1, 1, 1721426L)]
    [TestCase(1, 1, 1970, 2440588L)]
    [TestCase(1, 1, 2000, 2451545L)]
    [TestCase(10, 2, 2024, 2460351L)]
    [TestCase(31, 12, 9999, 5373484L)]
    public void Constructors_MapKnownGregorianDatesToJulianDayNumbers(int day, int month, int year, long dayNumber)
    {
        var date = new SolarDate(day, month, year);
        Assert.That(date.JulianDayNumber, Is.EqualTo(dayNumber));

        var fromDayNumber = new SolarDate(dayNumber);
        Assert.That((fromDayNumber.Day, fromDayNumber.Month, fromDayNumber.Year), Is.EqualTo((day, month, year)));
        Assert.That(fromDayNumber.ToDateTime(), Is.EqualTo(new DateTime(year, month, day)));
    }

    [TestCase(DateTimeKind.Unspecified)]
    [TestCase(DateTimeKind.Local)]
    [TestCase(DateTimeKind.Utc)]
    public void DateTimeConstructor_PreservesCalendarDateAndDiscardsTime(DateTimeKind kind)
    {
        var input = new DateTime(2024, 2, 10, 23, 59, 59, kind).AddTicks(9999999);
        var date = new SolarDate(input);

        Assert.That(date.ToDateTime(), Is.EqualTo(new DateTime(2024, 2, 10)));
        Assert.That(date.JulianDayNumber, Is.EqualTo(2460351L));
        Assert.That(date.ToDateTime().Kind, Is.EqualTo(DateTimeKind.Unspecified));
    }

    [Test]
    public void Limits_MatchTheDateTimeCalendarRange()
    {
        Assert.That(SolarDate.MinValue.ToDateTime(), Is.EqualTo(DateTime.MinValue));
        Assert.That(SolarDate.MaxValue.ToDateTime(), Is.EqualTo(DateTime.MaxValue.Date));
        Assert.That(new SolarDate(DateTime.MaxValue).JulianDayNumber, Is.EqualTo(5373484L));
    }

    [TestCase(0, 1, 2024)]
    [TestCase(32, 1, 2024)]
    [TestCase(31, 4, 2024)]
    [TestCase(29, 2, 1900)]
    [TestCase(29, 2, 2023)]
    [TestCase(1, 0, 2024)]
    [TestCase(1, 13, 2024)]
    [TestCase(1, 1, 0)]
    [TestCase(1, 1, 10000)]
    public void Constructor_RejectsInvalidCalendarDates(int day, int month, int year)
    {
        Assert.That(() => new SolarDate(day, month, year), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [TestCase(long.MinValue)]
    [TestCase(1721425L)]
    [TestCase(5373485L)]
    [TestCase(long.MaxValue)]
    public void Constructor_RejectsDayNumbersOutsideSupportedRange(long dayNumber)
    {
        Assert.That(() => new SolarDate(dayNumber),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("JulianDayNumber"));
    }

    [TestCase(1, 2024, 31)]
    [TestCase(2, 1900, 28)]
    [TestCase(2, 2000, 29)]
    [TestCase(2, 2023, 28)]
    [TestCase(2, 2024, 29)]
    [TestCase(4, 2024, 30)]
    [TestCase(10, 1582, 31)]
    [TestCase(12, 9999, 31)]
    public void MonthLength_UsesGregorianLeapYearRules(int month, int year, int expected)
    {
        Assert.That(SolarDate.GetNumberOfDaysInMonth(month, year), Is.EqualTo(expected));
    }

    [TestCase(0, 2024)]
    [TestCase(13, 2024)]
    [TestCase(1, 0)]
    [TestCase(1, 10000)]
    public void MonthLength_RejectsInvalidMonthOrYear(int month, int year)
    {
        Assert.That(() => SolarDate.GetNumberOfDaysInMonth(month, year), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [TestCase(5, "Thứ hai")]
    [TestCase(6, "Thứ ba")]
    [TestCase(7, "Thứ tư")]
    [TestCase(8, "Thứ năm")]
    [TestCase(9, "Thứ sáu")]
    [TestCase(10, "Thứ bảy")]
    [TestCase(11, "Chủ nhật")]
    public void DayOfWeek_UsesVietnameseNames(int day, string expected)
    {
        Assert.That(new SolarDate(day, 2, 2024).DayOfWeek, Is.EqualTo(expected));
    }

    [TestCase(1, "Tháng một")]
    [TestCase(2, "Tháng hai")]
    [TestCase(3, "Tháng ba")]
    [TestCase(4, "Tháng tư")]
    [TestCase(5, "Tháng năm")]
    [TestCase(6, "Tháng sáu")]
    [TestCase(7, "Tháng bảy")]
    [TestCase(8, "Tháng tám")]
    [TestCase(9, "Tháng chín")]
    [TestCase(10, "Tháng mười")]
    [TestCase(11, "Tháng mười một")]
    [TestCase(12, "Tháng mười hai")]
    public void MonthName_UsesVietnameseNames(int month, string expected)
    {
        Assert.That(new SolarDate(1, month, 2024).MonthName, Is.EqualTo(expected));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Equality_IsSymmetricAndHashesMatchForTheSameDateIncludingSubclasses(bool useSubclass)
    {
        var first = new SolarDate(10, 2, 2024);
        SolarDate second = useSubclass ? new DerivedSolarDate(10, 2, 2024) : new SolarDate(2460351L);

        Assert.That(first == second, Is.True);
        Assert.That(second == first, Is.True);
        Assert.That(first != second, Is.False);
        Assert.That(first.Equals(second), Is.True);
        Assert.That(second.Equals(first), Is.True);
        Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        Assert.That(new HashSet<SolarDate> { first, second }, Has.Count.EqualTo(1));
    }

    [Test]
    public void Equality_AcceptsTheSameReference()
    {
        var date = new SolarDate(10, 2, 2024);
        SolarDate sameReference = date;
        Assert.That(date == sameReference, Is.True);
        Assert.That(date.Equals(sameReference), Is.True);
    }

    [TestCase(11, 2, 2024)]
    [TestCase(10, 3, 2024)]
    [TestCase(10, 2, 2025)]
    public void Equality_DistinguishesDifferentDates(int day, int month, int year)
    {
        var first = new SolarDate(10, 2, 2024);
        var second = new SolarDate(day, month, year);
        Assert.That(first == second, Is.False);
        Assert.That(first != second, Is.True);
        Assert.That(first.Equals(second), Is.False);
    }

    [TestCase(false, false, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    public void Equality_HandlesNullOperands(bool hasLeft, bool hasRight, bool expectedEqual)
    {
        SolarDate? left = hasLeft ? new SolarDate(10, 2, 2024) : null;
        SolarDate? right = hasRight ? new SolarDate(10, 2, 2024) : null;
        Assert.That(left == right, Is.EqualTo(expectedEqual));
        Assert.That(left != right, Is.EqualTo(!expectedEqual));
    }

    [Test]
    public void ObjectEquality_RejectsNullAndOtherTypes()
    {
        var date = new SolarDate(10, 2, 2024);
        Assert.That(date.Equals(new DateTime(2024, 2, 10)), Is.False);
        Assert.That(date.Equals(null), Is.False);
    }

    private sealed class DerivedSolarDate(int day, int month, int year) : SolarDate(day, month, year);
}

[TestFixture]
[Category("Regression")]
public class SolarDateRegressionTests
{
    [TestCase(1)]
    [TestCase(4)]
    [TestCase(100)]
    [TestCase(400)]
    [TestCase(1500)]
    [TestCase(1582)]
    [TestCase(1600)]
    [TestCase(1900)]
    [TestCase(2000)]
    [TestCase(2024)]
    [TestCase(9999)]
    public void EveryDayInRepresentativeYear_AgreesWithTheProlepticGregorianCalendar(int year)
    {
        for (int month = 1; month <= 12; month++)
        {
            int days = DateTime.DaysInMonth(year, month);
            Assert.That(SolarDate.GetNumberOfDaysInMonth(month, year), Is.EqualTo(days), $"{year}-{month:00}");
            for (int day = 1; day <= days; day++)
            {
                var expected = new DateTime(year, month, day);
                var actual = new SolarDate(day, month, year);
                // DateTime is an independent Gregorian oracle, including October 1582.
                long expectedDayNumber = (expected - DateTime.MinValue).Days + 1721426L;
                Assert.That(actual.JulianDayNumber, Is.EqualTo(expectedDayNumber), $"{expected:yyyy-MM-dd}");
                Assert.That(new SolarDate(expectedDayNumber).ToDateTime(), Is.EqualTo(expected));
            }
        }
    }
}
