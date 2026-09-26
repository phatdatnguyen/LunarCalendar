using NUnit.Framework;

namespace LunarCalendar.Tests;

[TestFixture]
[Category("Unit")]
public class YearInputTests
{
    [TestCase("1", 1)]
    [TestCase("0001", 1)]
    [TestCase("2024", 2024)]
    [TestCase("9999", 9999)]
    [TestCase(" 2024 ", 2024)]
    [TestCase("+2024", 2024)]
    public void SolarYearAcceptsSupportedIntegerInput(string text, int expectedYear)
    {
        Assert.That(YearInput.TryParseYear(text, 1, 9999, out int year), Is.True);
        Assert.That(year, Is.EqualTo(expectedYear));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" \t\r\n")]
    [TestCase("2024abc")]
    [TestCase("20 24")]
    [TestCase("2024.5")]
    [TestCase("2,024")]
    [TestCase("2e3")]
    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("10000")]
    [TestCase("2147483648")]
    [TestCase("-2147483649")]
    [TestCase("999999999999999999999999")]
    public void SolarYearRejectsBlankPastedAndOutOfRangeInput(string? text)
    {
        Assert.That(YearInput.TryParseYear(text, 1, 9999, out _), Is.False);
    }

    [TestCase("0", true)]
    [TestCase("0000", true)]
    [TestCase("9999", true)]
    [TestCase("-1", false)]
    [TestCase("10000", false)]
    public void LunarYearAllowsYearZeroAtTheSolarBoundary(string text, bool expected)
    {
        Assert.That(YearInput.TryParseYear(text, 0, 9999, out _), Is.EqualTo(expected));
    }

    [TestCase("1899", false)]
    [TestCase("1900", true)]
    [TestCase("2100", true)]
    [TestCase("2101", false)]
    public void UsesTheBoundsSuppliedByTheField(string text, bool expected)
    {
        Assert.That(YearInput.TryParseYear(text, 1900, 2100, out _), Is.EqualTo(expected));
    }
}
