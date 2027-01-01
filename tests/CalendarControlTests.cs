using InvalidEnumArgumentException = System.ComponentModel.InvalidEnumArgumentException;
using System.Drawing;
using System.Threading;
using NUnit.Framework;
using static LunarCalendar.Tests.WinFormsTestSupport;

namespace LunarCalendar.Tests;

[TestFixture]
[Apartment(ApartmentState.STA)]
[NonParallelizable]
[Category("UI")]
public class CalendarControlTests
{
    [Test]
    public void DayCalendarInitiallyDisplaysToday()
    {
        DateTime before = DateTime.Today;
        using LunarDayCalendar calendar = new();

        Assert.That(calendar.SelectedDate.Date, Is.InRange(before, DateTime.Today));
        Assert.That(calendar.CalendarType, Is.EqualTo(LunarDayCalendar.LunarCalendarType.Vietnamese));
        AssertDayLabels(calendar, calendar.SelectedDate, 7);
    }

    [Test]
    public void LongLunarNamesFitOnOneLineInAllThreeColumns()
    {
        using LunarDayCalendar calendar = new();
        // Each of the day, month and year names can be Nhâm Thân.
        foreach (var (date, name) in new[]
        {
            (new DateTime(2024, 3, 9), "lunarDayNameLabel"),
            (new DateTime(2024, 8, 23), "lunarMonthNameLabel"),
            (new DateTime(1992, 7, 1), "lunarYearNameLabel")
        })
        {
            calendar.SelectedDate = date;
            var label = Find<Label>(calendar, name);
            Assert.That(label.Text, Is.EqualTo("Nhâm Thân"));
            Assert.That(label.Width, Is.GreaterThanOrEqualTo(label.GetPreferredSize(Size.Empty).Width), name);
        }
    }

    [Test]
    public void DaySelectionRefreshesLabelsBeforeRaisingOneEvent()
    {
        using LunarDayCalendar calendar = new() { SelectedDate = new DateTime(2024, 2, 9) };
        DateTime selected = new(2024, 2, 10);
        int changes = 0;
        calendar.SelectedDateChanged += (sender, _) =>
        {
            changes++;
            Assert.That(sender, Is.SameAs(calendar));
            Assert.That(calendar.SelectedDate, Is.EqualTo(selected));
            AssertDayLabels(calendar, selected, 7);
        };

        calendar.SelectedDate = selected;
        calendar.SelectedDate = selected;

        Assert.That(changes, Is.EqualTo(1));
    }

    [Test]
    public void DayCalendarTypeRefreshesLunarLabelsWithoutChangingSelection()
    {
        // The December 2020 new moon falls on different local dates in UTC+7 and UTC+8.
        DateTime selected = new(2020, 12, 14);
        using LunarDayCalendar calendar = new() { SelectedDate = selected };
        int changes = 0;
        calendar.SelectedDateChanged += (_, _) => changes++;
        Assert.That(Find<Label>(calendar, "lunarDayLabel").Text, Is.EqualTo("1"));

        calendar.CalendarType = LunarDayCalendar.LunarCalendarType.Chinese;
        AssertDayLabels(calendar, selected, 8);
        Assert.That(Find<Label>(calendar, "lunarDayLabel").Text, Is.EqualTo("30"));

        calendar.CalendarType = LunarDayCalendar.LunarCalendarType.Vietnamese;
        AssertDayLabels(calendar, selected, 7);
        Assert.That(calendar.SelectedDate, Is.EqualTo(selected));
        Assert.That(changes, Is.Zero);
    }

    [Test]
    public void DayCalendarRejectsUnknownTypeWithoutChangingItsDisplay()
    {
        using LunarDayCalendar calendar = new() { SelectedDate = new DateTime(2023, 3, 22) };

        Assert.Throws<InvalidEnumArgumentException>(() =>
            calendar.CalendarType = (LunarDayCalendar.LunarCalendarType)42);

        Assert.That(calendar.CalendarType, Is.EqualTo(LunarDayCalendar.LunarCalendarType.Vietnamese));
        AssertDayLabels(calendar, calendar.SelectedDate, 7);
    }

    [TestCase(1, 1, 1)]
    [TestCase(9999, 12, 31)]
    [TestCase(1582, 10, 1)]
    [TestCase(2023, 3, 22)]
    public void DayCalendarDisplaysBoundaryHistoricalAndLeapMonthDates(int year, int month, int day)
    {
        DateTime selected = new(year, month, day);
        using LunarDayCalendar calendar = new() { SelectedDate = selected };

        AssertDayLabels(calendar, selected, 7);
    }

    [Test]
    public void MonthCalendarInitiallyDisplaysCurrentMonth()
    {
        DateTime before = DateTime.Today;
        using LunarMonthCalendar calendar = new();

        Assert.That(calendar.SelectedMonth.Date, Is.InRange(before, DateTime.Today));
        Assert.That(calendar.CalendarType, Is.EqualTo(LunarMonthCalendar.LunarCalendarType.Vietnamese));
        AssertMonthCells(calendar, calendar.SelectedMonth, 7);
    }

    [Test]
    public void MonthSelectionRefreshesCellsBeforeRaisingOneEvent()
    {
        using LunarMonthCalendar calendar = new() { SelectedMonth = new DateTime(2024, 1, 1) };
        DateTime selected = new(2024, 2, 1);
        int changes = 0;
        calendar.SelectedMonthChanged += (sender, _) =>
        {
            changes++;
            Assert.That(sender, Is.SameAs(calendar));
            Assert.That(calendar.SelectedMonth, Is.EqualTo(selected));
            AssertMonthCells(calendar, selected, 7);
        };

        calendar.SelectedMonth = selected;
        calendar.SelectedMonth = selected;

        Assert.That(changes, Is.EqualTo(1));
    }

    [Test]
    public void MonthCalendarTypeRefreshesCellsWithoutChangingSelection()
    {
        DateTime selected = new(2020, 12, 14);
        using LunarMonthCalendar calendar = new() { SelectedMonth = selected };
        DateEntry newMoonCell = Find<DateEntry>(calendar, "de32");
        int changes = 0;
        calendar.SelectedMonthChanged += (_, _) => changes++;
        Assert.That(newMoonCell.LunarDate, Is.EqualTo(1));

        calendar.CalendarType = LunarMonthCalendar.LunarCalendarType.Chinese;
        AssertMonthCells(calendar, selected, 8);
        Assert.That(newMoonCell.LunarDate, Is.EqualTo(30));

        calendar.CalendarType = LunarMonthCalendar.LunarCalendarType.Vietnamese;
        AssertMonthCells(calendar, selected, 7);
        Assert.That(calendar.SelectedMonth, Is.EqualTo(selected));
        Assert.That(changes, Is.Zero);
    }

    [Test]
    public void MonthCalendarRejectsUnknownTypeWithoutChangingItsDisplay()
    {
        using LunarMonthCalendar calendar = new() { SelectedMonth = new DateTime(2024, 2, 1) };

        Assert.Throws<InvalidEnumArgumentException>(() =>
            calendar.CalendarType = (LunarMonthCalendar.LunarCalendarType)42);

        Assert.That(calendar.CalendarType, Is.EqualTo(LunarMonthCalendar.LunarCalendarType.Vietnamese));
        AssertMonthCells(calendar, calendar.SelectedMonth, 7);
    }

    [TestCase(1, 1)]
    [TestCase(9999, 12)]
    [TestCase(1582, 10)]
    [TestCase(2024, 2)]
    public void MonthGridUsesGregorianDatesAndHidesOnlyUnrepresentableCells(int year, int month)
    {
        DateTime selected = new(year, month, 1);
        using LunarMonthCalendar calendar = new() { SelectedMonth = selected };

        AssertMonthCells(calendar, selected, 7);
    }

    [Test]
    public void HiddenBoundaryCellsAreRestoredWhenSelectingAnOrdinaryMonth()
    {
        using LunarMonthCalendar calendar = new();
        foreach (DateTime selected in new[] { DateTime.MinValue, DateTime.MaxValue.Date, new DateTime(2024, 2, 1) })
        {
            calendar.SelectedMonth = selected;
            AssertMonthCells(calendar, selected, 7);
        }
    }

    [TestCase("de11", KnownColor.Gray)] // December 31 is outside the displayed January.
    [TestCase("de12", KnownColor.Black)] // Monday January 1.
    [TestCase("de17", KnownColor.Blue)] // Saturday January 6.
    [TestCase("de21", KnownColor.Red)] // Sunday January 7.
    [TestCase("de55", KnownColor.Gray)] // February 1 is outside the displayed January.
    public void MonthGridStylesWeekendsAndAdjacentMonths(string cellName, KnownColor expectedColor)
    {
        using LunarMonthCalendar calendar = new() { SelectedMonth = new DateTime(2024, 1, 1) };

        Assert.That(Find<DateEntry>(calendar, cellName).ForeColor, Is.EqualTo(Color.FromKnownColor(expectedColor)));
    }

    [Test]
    public void MonthGridHighlightsTodayAndClearsOtherCellBackgrounds()
    {
        DateTime today = DateTime.Today;
        using LunarMonthCalendar calendar = new() { SelectedMonth = today };
        int todayIndex = (int)new DateTime(today.Year, today.Month, 1).DayOfWeek + today.Day - 1;

        for (int index = 0; index < 42; index++)
        {
            DateEntry cell = Find<DateEntry>(calendar, $"de{index / 7 + 1}{index % 7 + 1}");
            Assert.That(cell.BackColor, Is.EqualTo(index == todayIndex ? Color.Pink : Color.Transparent), $"Cell {index}");
        }
    }

    [Test]
    public void ShowingTheMonthViewRefreshesAStaleHighlightImmediately()
    {
        using LunarMonthCalendar calendar = new();
        calendar.CreateControl();
        calendar.Visible = false;
        calendar.RefreshToday(calendar.SelectedMonth.AddMonths(-2));
        var cells = Find<TableLayoutPanel>(calendar, "tableLayoutPanel").Controls.OfType<DateEntry>();
        Assert.That(cells.Count(cell => cell.BackColor == Color.Pink), Is.Zero);

        calendar.Visible = true;

        Assert.That(cells.Count(cell => cell.BackColor == Color.Pink), Is.EqualTo(1));
    }

    [Test]
    public void MidnightMovesTheHighlightAcrossMonthsWithoutChangingTheSelectedMonth()
    {
        DateTime january = new(2024, 1, 1);
        using LunarMonthCalendar calendar = new() { SelectedMonth = january };
        int changes = 0;
        calendar.SelectedMonthChanged += (_, _) => changes++;
        var lastDay = Find<DateEntry>(calendar, "de54");
        var nextDay = Find<DateEntry>(calendar, "de55");

        calendar.RefreshToday(new DateTime(2024, 1, 31, 23, 59, 59));
        Assert.That(lastDay.BackColor, Is.EqualTo(Color.Pink));
        calendar.RefreshToday(new DateTime(2024, 2, 1));
        Assert.That(lastDay.BackColor, Is.EqualTo(Color.Transparent));
        Assert.That(nextDay.BackColor, Is.EqualTo(Color.Pink));

        calendar.RefreshToday(new DateTime(2024, 3, 1));
        Assert.That(nextDay.BackColor, Is.EqualTo(Color.Transparent));
        Assert.That(calendar.SelectedMonth, Is.EqualTo(january));
        Assert.That(changes, Is.Zero);
    }

    [Test]
    public void DateEntryUpdatesLabelsAndSharesToolTipAcrossBothLabels()
    {
        using DateEntry entry = new() { SolarDate = 10, LunarDate = 1, ToolTip = "Calendar date" };
        ToolTip tooltip = Field<ToolTip>(entry, "toolTip1");

        Assert.Multiple(() =>
        {
            Assert.That(Find<Label>(entry, "lblSolarDate").Text, Is.EqualTo("10"));
            Assert.That(Find<Label>(entry, "lblLunarDate").Text, Is.EqualTo("1"));
            Assert.That(entry.ToolTip, Is.EqualTo("Calendar date"));
            Assert.That(tooltip.GetToolTip(entry), Is.EqualTo("Calendar date"));
            Assert.That(tooltip.GetToolTip(Find<Label>(entry, "lblSolarDate")), Is.EqualTo("Calendar date"));
            Assert.That(tooltip.GetToolTip(Find<Label>(entry, "lblLunarDate")), Is.EqualTo("Calendar date"));
        });
    }

    private static void AssertDayLabels(LunarDayCalendar calendar, DateTime selected, int timeZone)
    {
        SolarDate solar = new(selected);
        LunarDate lunar = solar.ToLunarDate(timeZone);
        Assert.Multiple(() =>
        {
            Assert.That(Find<Label>(calendar, "solarDayLabel").Text, Is.EqualTo(solar.Day.ToString()));
            Assert.That(Find<Label>(calendar, "solarMonthNameLabel").Text, Is.EqualTo(solar.MonthName));
            Assert.That(Find<Label>(calendar, "solarYearLabel").Text, Is.EqualTo(solar.Year.ToString()));
            Assert.That(Find<Label>(calendar, "solarDayOfWeekLabel").Text, Is.EqualTo(solar.DayOfWeek));
            Assert.That(Find<Label>(calendar, "lunarDayLabel").Text, Is.EqualTo(lunar.Day.ToString()));
            Assert.That(Find<Label>(calendar, "lunarMonthLabel").Text, Is.EqualTo(lunar.Month.ToString()));
            Assert.That(Find<Label>(calendar, "lunarYearLabel").Text, Is.EqualTo(lunar.Year.ToString()));
            Assert.That(Find<Label>(calendar, "lunarDayNameLabel").Text, Is.EqualTo(lunar.DayName));
            Assert.That(Find<Label>(calendar, "lunarMonthNameLabel").Text, Is.EqualTo(lunar.MonthName));
            Assert.That(Find<Label>(calendar, "lunarYearNameLabel").Text, Is.EqualTo(lunar.YearName));
            Assert.That(Find<Label>(calendar, "lunarLeapMonthLabel").Visible, Is.EqualTo(lunar.IsLeapMonth));
        });
    }

    private static void AssertMonthCells(LunarMonthCalendar calendar, DateTime selected, int timeZone)
    {
        DateTime first = new(selected.Year, selected.Month, 1);
        long firstOrdinal = first.Ticks / TimeSpan.TicksPerDay;
        long lastOrdinal = DateTime.MaxValue.Ticks / TimeSpan.TicksPerDay;
        for (int index = 0; index < 42; index++)
        {
            DateEntry cell = Find<DateEntry>(calendar, $"de{index / 7 + 1}{index % 7 + 1}");
            long ordinal = firstOrdinal - (int)first.DayOfWeek + index;
            bool valid = ordinal >= 0 && ordinal <= lastOrdinal;
            Assert.That(cell.Visible, Is.EqualTo(valid), $"Cell {index} visibility for {selected:yyyy-MM}");
            if (!valid)
                continue;

            DateTime date = new(ordinal * TimeSpan.TicksPerDay);
            LunarDate lunar = new SolarDate(date).ToLunarDate(timeZone);
            Assert.Multiple(() =>
            {
                Assert.That(cell.SolarDate, Is.EqualTo(date.Day), $"Cell {index} solar date");
                Assert.That(cell.LunarDate, Is.EqualTo(lunar.Day), $"Cell {index} lunar date");
                Assert.That(cell.ToolTip, Does.Contain($"Ngày {date.Day}\n").And.Contain($"Tháng {date.Month}\n")
                    .And.Contain($"Năm {date.Year}\n"), $"Cell {index} solar tooltip");
                Assert.That(cell.ToolTip, Does.Contain($"Ngày {lunar.Day} - {lunar.DayName}")
                    .And.Contain($"Tháng {lunar.Month}{(lunar.IsLeapMonth ? " nhuận" : "")} - {lunar.MonthName}")
                    .And.Contain($"Năm {lunar.Year} - {lunar.YearName}"), $"Cell {index} lunar tooltip");
            });
        }
    }
}
