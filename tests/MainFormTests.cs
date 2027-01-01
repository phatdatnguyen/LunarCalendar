using CancelEventArgs = System.ComponentModel.CancelEventArgs;
using System.Threading;
using NUnit.Framework;
using static LunarCalendar.Tests.WinFormsTestSupport;

namespace LunarCalendar.Tests;

[TestFixture]
[Apartment(ApartmentState.STA)]
[NonParallelizable]
[Category("UI")]
public class MainFormTests
{
    [Test]
    public void FormInitializesBothCalendarsAndSelectorsToToday()
    {
        DateTime before = DateTime.Today;
        using Main form = new();
        DateTime selected = Find<LunarDayCalendar>(form, "lunarDayCalendar").SelectedDate;

        Assert.That(selected.Date, Is.InRange(before, DateTime.Today));
        Assert.That(Find<LunarMonthCalendar>(form, "lunarMonthCalendar").SelectedMonth, Is.EqualTo(selected));
        Assert.That(Find<TextBox>(form, "yearTextBox").Text, Is.EqualTo(selected.Year.ToString("0000")));
        Assert.That(Find<ComboBox>(form, "monthComboBox").Text, Is.EqualTo(selected.Month.ToString("00")));
        AssertDaySelectors(form, selected);
    }

    [TestCase(2023, 1, 31, "02", 28)]
    [TestCase(2024, 1, 31, "02", 29)]
    [TestCase(2024, 3, 31, "04", 30)]
    public void SolarMonthSelectionClampsDayAndRaisesOnlyOneDateChange(
        int year, int month, int day, string targetMonth, int expectedDay)
    {
        using Main form = new();
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = new DateTime(year, month, day);
        int changes = 0;
        calendar.SelectedDateChanged += (_, _) => changes++;

        Find<ComboBox>(form, "solarMonthComboBox").SelectedItem = targetMonth;

        DateTime expected = new(year, int.Parse(targetMonth), expectedDay);
        Assert.That(calendar.SelectedDate, Is.EqualTo(expected));
        Assert.That(changes, Is.EqualTo(1), "Rebuilding day dropdowns must not recursively change the selection.");
        AssertDaySelectors(form, expected);
    }

    [Test]
    public void SolarYearChangeClampsLeapDayToFebruary28()
    {
        using Main form = new();
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = new DateTime(2024, 2, 29);

        EditYear(form, "solarYearTextBox", "2023", "SolarYearTextBox");

        Assert.That(calendar.SelectedDate, Is.EqualTo(new DateTime(2023, 2, 28)));
        AssertDaySelectors(form, calendar.SelectedDate);
    }

    [Test]
    public void LeavingLeapLunarYearSelectsTheCorrespondingRegularMonth()
    {
        using Main form = new();
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = new DateTime(2023, 3, 22);
        Assert.That(Find<ComboBox>(form, "lunarMonthComboBox").Text, Is.EqualTo("02 nhuận"));

        EditYear(form, "lunarYearTextBox", "2024", "LunarYearTextBox");

        DateTime expected = new LunarDate(1, 2, false, 2024, 7).ToSolarDate().ToDateTime();
        Assert.That(calendar.SelectedDate, Is.EqualTo(expected));
        Assert.That(Find<ComboBox>(form, "lunarMonthComboBox").Text, Is.EqualTo("02"));
        AssertDaySelectors(form, expected);
    }

    [Test]
    public void LunarMonthSelectionClampsDay30ToShortMonthsLastDay()
    {
        using Main form = new();
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = new LunarDate(30, 2, false, 2024, 7).ToSolarDate().ToDateTime();
        int changes = 0;
        calendar.SelectedDateChanged += (_, _) => changes++;

        Find<ComboBox>(form, "lunarMonthComboBox").SelectedItem = "01";

        DateTime expected = new LunarDate(29, 1, false, 2024, 7).ToSolarDate().ToDateTime();
        Assert.That(calendar.SelectedDate, Is.EqualTo(expected));
        Assert.That(changes, Is.EqualTo(1));
        Assert.That(Find<ComboBox>(form, "lunarDayComboBox").Items.Count, Is.EqualTo(29));
        AssertDaySelectors(form, expected);
    }

    [TestCase("solarDayComboBox", "11", 2024, 2, 11)]
    [TestCase("lunarDayComboBox", "02", 2024, 2, 11)]
    public void DayDropdownUpdatesBothCalendarSelectors(string controlName, string targetDay, int year, int month, int day)
    {
        using Main form = new();
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = new DateTime(2024, 2, 10);

        Find<ComboBox>(form, controlName).SelectedItem = targetDay;

        DateTime expected = new(year, month, day);
        Assert.That(calendar.SelectedDate, Is.EqualTo(expected));
        AssertDaySelectors(form, expected);
    }

    [TestCase("solarYearTextBox", "SolarYearTextBox")]
    [TestCase("lunarYearTextBox", "LunarYearTextBox")]
    [TestCase("yearTextBox", "YearTextBox")]
    public void ValidYearInputIsFormattedByAllThreeFields(string controlName, string handlerPrefix)
    {
        using Main form = new();

        EditYear(form, controlName, "7", handlerPrefix);

        Assert.That(Find<TextBox>(form, controlName).Text, Is.EqualTo("0007"));
    }

    [TestCase("solarYearTextBox")]
    [TestCase("lunarYearTextBox")]
    [TestCase("yearTextBox")]
    public void YearFieldsAllowEditingButDoNotTruncateOutOfRangePastes(string fieldName)
    {
        using Main form = new();
        var field = Find<TextBox>(form, fieldName);
        // The native edit control truncates clipboard input to MaxLength before validation.
        Assert.That(field.MaxLength, Is.GreaterThanOrEqualTo("10000".Length));
        foreach (char key in new[] { '0', '9', '\b', '\x16', 'a', '-', '.' })
        {
            var input = new KeyPressEventArgs(key);
            Invoke(field, "OnKeyPress", input);
            Assert.That(input.Handled, Is.EqualTo(key is 'a' or '-' or '.'), $"Key {(int)key}");
        }
    }

    [Test]
    public void ValidatingAnUnchangedYearPreservesTheSelectedDayInMonthView()
    {
        using Main form = new();
        var month = Find<LunarMonthCalendar>(form, "lunarMonthCalendar");
        month.SelectedMonth = new DateTime(2024, 1, 31);
        int changes = 0;
        month.SelectedMonthChanged += (_, _) => changes++;

        EditYear(form, "yearTextBox", "2024", "YearTextBox");

        Assert.That(month.SelectedMonth, Is.EqualTo(new DateTime(2024, 1, 31)));
        Assert.That(changes, Is.Zero);
    }

    [TestCase("solarYearTextBox")]
    [TestCase("lunarYearTextBox")]
    [TestCase("yearTextBox")]
    public void EnterAppliesYearAndEscapeCancelsAnInvalidEdit(string fieldName)
    {
        using Main form = new();
        var day = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        var month = Find<LunarMonthCalendar>(form, "lunarMonthCalendar");
        day.SelectedDate = new DateTime(2024, 2, 29);
        month.SelectedMonth = new DateTime(2024, 1, 31);
        if (fieldName == "yearTextBox")
            Find<TabControl>(form, "mainTabControl").SelectedIndex = 1;
        if (fieldName == "lunarYearTextBox")
            Find<RadioButton>(form, "lunarCalendarRadioButton").Checked = true;
        var field = Find<TextBox>(form, fieldName);
        form.ActiveControl = field;
        field.Text = "2023";
        var enter = new KeyEventArgs(Keys.Enter);
        Invoke(field, "OnKeyDown", enter);

        Assert.That(enter.SuppressKeyPress, Is.True);
        Assert.That(form.ActiveControl, Is.SameAs(field));
        DateTime expectedDay = fieldName switch
        {
            "solarYearTextBox" => new DateTime(2023, 2, 28),
            "lunarYearTextBox" => new DateTime(2023, 2, 10), // Day 20 of month 1.
            _ => new DateTime(2024, 2, 29)
        };
        var expectedMonth = fieldName == "yearTextBox" ? new DateTime(2023, 1, 1) : new DateTime(2024, 1, 31);
        Assert.That(day.SelectedDate, Is.EqualTo(expectedDay));
        Assert.That(month.SelectedMonth, Is.EqualTo(expectedMonth));

        field.Text = "";
        var escape = new KeyEventArgs(Keys.Escape);
        Invoke(field, "OnKeyDown", escape);
        Assert.That(escape.SuppressKeyPress, Is.True);
        Assert.That(field.SelectedText, Is.EqualTo("2023"));
        Assert.That(day.SelectedDate, Is.EqualTo(expectedDay));
        Assert.That(month.SelectedMonth, Is.EqualTo(expectedMonth));
    }

    [Test]
    public void TodayButtonsCanDiscardInvalidYearsEvenWhenAlreadyAtToday()
    {
        // An offscreen parent lets PerformClick exercise the actual button wiring.
        using Panel host = new();
        using Main form = new() { TopLevel = false };
        host.Controls.Add(form);
        host.CreateControl();
        form.Visible = true;
        var today = Find<Button>(form, "todayButton");
        var thisMonth = Find<Button>(form, "thisMonthButton");
        Assert.That(today.CausesValidation, Is.False);
        Assert.That(thisMonth.CausesValidation, Is.False);

        var solarYear = Find<TextBox>(form, "solarYearTextBox");
        form.ActiveControl = solarYear;
        solarYear.Text = "";
        today.PerformClick();
        AssertDaySelectors(form, Find<LunarDayCalendar>(form, "lunarDayCalendar").SelectedDate);

        Find<TabControl>(form, "mainTabControl").SelectedIndex = 1;
        var monthYear = Find<TextBox>(form, "yearTextBox");
        form.ActiveControl = monthYear;
        monthYear.Text = "10000";
        thisMonth.PerformClick();
        var selected = Find<LunarMonthCalendar>(form, "lunarMonthCalendar").SelectedMonth;
        Assert.That(monthYear.Text, Is.EqualTo(selected.Year.ToString("0000")));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CalendarModeEnablesOnlyTheSelectedSetOfInputs(bool lunarMode)
    {
        using Main form = new();
        Find<RadioButton>(form, lunarMode ? "lunarCalendarRadioButton" : "solarCalendarRadioButton").Checked = true;

        foreach (string suffix in new[] { "YearTextBox", "MonthComboBox", "DayComboBox" })
        {
            Assert.That(Find<Control>(form, "solar" + suffix).Enabled, Is.EqualTo(!lunarMode));
            Assert.That(Find<Control>(form, "lunar" + suffix).Enabled, Is.EqualTo(lunarMode));
        }
    }

    [TestCase(1, 1, 1, "Previous", "previous", "Next")]
    [TestCase(9999, 12, 31, "Next", "next", "Previous")]
    public void DateBoundariesRestrictLunarChoicesAndPreventNavigationOverflow(
        int year, int month, int day, string direction, string buttonPrefix, string inwardDirection)
    {
        using Main form = new();
        DateTime boundary = new(year, month, day);
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = boundary;
        LunarDate lunar = new SolarDate(boundary).ToLunarDate(7);
        bool minimum = year == 1;
        ComboBox days = Find<ComboBox>(form, "lunarDayComboBox");
        ComboBox months = Find<ComboBox>(form, "lunarMonthComboBox");

        Assert.That(days.Items[minimum ? 0 : days.Items.Count - 1], Is.EqualTo(lunar.Day.ToString("00")));
        Assert.That(months.Items[minimum ? 0 : months.Items.Count - 1],
            Is.EqualTo(lunar.Month.ToString("00") + (lunar.IsLeapMonth ? " nhuận" : "")));
        Assert.That(Find<Button>(form, buttonPrefix + "DateButton").Enabled, Is.False);
        Invoke(form, direction + "DateButton_Click", null, EventArgs.Empty);
        Assert.That(calendar.SelectedDate, Is.EqualTo(boundary));

        Invoke(form, inwardDirection + "DateButton_Click", null, EventArgs.Empty);
        Assert.That(calendar.SelectedDate, Is.EqualTo(boundary.AddDays(minimum ? 1 : -1)));
        Assert.That(Find<Button>(form, buttonPrefix + "DateButton").Enabled, Is.True);
        AssertDaySelectors(form, calendar.SelectedDate);
    }

    [TestCase(1, 1, "Previous", "previous", "Next")]
    [TestCase(9999, 12, "Next", "next", "Previous")]
    public void MonthBoundariesPreventNavigationOverflowAndRecoverWhenMovingInward(
        int year, int month, string direction, string buttonPrefix, string inwardDirection)
    {
        using Main form = new();
        DateTime boundary = new(year, month, 1);
        LunarMonthCalendar calendar = Find<LunarMonthCalendar>(form, "lunarMonthCalendar");
        calendar.SelectedMonth = boundary;

        Assert.That(Find<Button>(form, buttonPrefix + "MonthButton").Enabled, Is.False);
        Invoke(form, direction + "MonthButton_Click", null, EventArgs.Empty);
        Assert.That(calendar.SelectedMonth, Is.EqualTo(boundary));

        Invoke(form, inwardDirection + "MonthButton_Click", null, EventArgs.Empty);
        Assert.That(calendar.SelectedMonth, Is.EqualTo(boundary.AddMonths(year == 1 ? 1 : -1)));
        Assert.That(Find<Button>(form, buttonPrefix + "MonthButton").Enabled, Is.True);
    }

    [TestCase(1, 0, 1, 1, 1)]
    [TestCase(12, 9999, 9999, 12, 31)]
    public void LunarYearChangesClampToTheRepresentableSolarRange(
        int lunarMonth, int lunarYear, int expectedYear, int expectedMonth, int expectedDay)
    {
        using Main form = new();
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = new LunarDate(30, 2, false, 2024, 7).ToSolarDate().ToDateTime();

        Invoke(form, "DayCalendar_ModifySelectedDate_Lunar", lunarMonth, false, lunarYear);

        Assert.That(calendar.SelectedDate, Is.EqualTo(new DateTime(expectedYear, expectedMonth, expectedDay)));
        AssertDaySelectors(form, calendar.SelectedDate);
    }

    [TestCase("PreviousDateButton_Click", 2023, 12, 31)]
    [TestCase("NextDateButton_Click", 2024, 1, 2)]
    public void DayNavigationUpdatesDateAndSelectors(string handler, int year, int month, int day)
    {
        using Main form = new();
        LunarDayCalendar calendar = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        calendar.SelectedDate = new DateTime(2024, 1, 1);

        Invoke(form, handler, null, EventArgs.Empty);

        Assert.That(calendar.SelectedDate, Is.EqualTo(new DateTime(year, month, day)));
        AssertDaySelectors(form, calendar.SelectedDate);
    }

    [TestCase("PreviousMonthButton_Click", 2023, 12)]
    [TestCase("NextMonthButton_Click", 2024, 2)]
    public void MonthNavigationUpdatesMonthAndSelectors(string handler, int year, int month)
    {
        using Main form = new();
        LunarMonthCalendar calendar = Find<LunarMonthCalendar>(form, "lunarMonthCalendar");
        calendar.SelectedMonth = new DateTime(2024, 1, 31);

        Invoke(form, handler, null, EventArgs.Empty);

        Assert.That(calendar.SelectedMonth, Is.EqualTo(new DateTime(year, month, 1)));
        Assert.That(Find<TextBox>(form, "yearTextBox").Text, Is.EqualTo(year.ToString("0000")));
        Assert.That(Find<ComboBox>(form, "monthComboBox").Text, Is.EqualTo(month.ToString("00")));
    }

    [Test]
    public void MonthViewDropdownAndYearFieldUpdateTheDisplayedMonth()
    {
        using Main form = new();
        LunarMonthCalendar calendar = Find<LunarMonthCalendar>(form, "lunarMonthCalendar");
        calendar.SelectedMonth = new DateTime(2024, 1, 31);

        Find<ComboBox>(form, "monthComboBox").SelectedItem = "02";
        Assert.That(calendar.SelectedMonth, Is.EqualTo(new DateTime(2024, 2, 1)));

        EditYear(form, "yearTextBox", "2023", "YearTextBox");
        Assert.That(calendar.SelectedMonth, Is.EqualTo(new DateTime(2023, 2, 1)));
    }

    [Test]
    public void TodayAndThisMonthButtonsRestoreCurrentDate()
    {
        using Main form = new();
        LunarDayCalendar day = Find<LunarDayCalendar>(form, "lunarDayCalendar");
        LunarMonthCalendar month = Find<LunarMonthCalendar>(form, "lunarMonthCalendar");
        day.SelectedDate = new DateTime(2000, 1, 1);
        month.SelectedMonth = new DateTime(2000, 1, 1);
        DateTime before = DateTime.Today;

        Invoke(form, "TodayButton_Click", null, EventArgs.Empty);
        Invoke(form, "ThisMonthButton_Click", null, EventArgs.Empty);

        Assert.That(day.SelectedDate.Date, Is.InRange(before, DateTime.Today));
        Assert.That(month.SelectedMonth.Date, Is.InRange(before, DateTime.Today));
        AssertDaySelectors(form, day.SelectedDate);
    }

    private static void EditYear(Main form, string controlName, string text, string handlerPrefix)
    {
        TextBox field = Find<TextBox>(form, controlName);
        field.Text = text;
        CancelEventArgs validating = new();
        // Only valid input enters the WinForms handler; rejected input is covered by
        // YearInputTests so the suite never opens the error MessageBox.
        Invoke(form, handlerPrefix + "_Validating", field, validating);
        Assert.That(validating.Cancel, Is.False);
        Invoke(form, handlerPrefix + "_Validated", field, EventArgs.Empty);
    }

    private static void AssertDaySelectors(Main form, DateTime selected)
    {
        LunarDate lunar = new SolarDate(selected).ToLunarDate(7);
        Assert.Multiple(() =>
        {
            Assert.That(Find<TextBox>(form, "solarYearTextBox").Text, Is.EqualTo(selected.Year.ToString("0000")));
            Assert.That(Find<ComboBox>(form, "solarMonthComboBox").Text, Is.EqualTo(selected.Month.ToString("00")));
            Assert.That(Find<ComboBox>(form, "solarDayComboBox").Text, Is.EqualTo(selected.Day.ToString("00")));
            Assert.That(Find<ComboBox>(form, "solarDayComboBox").Items.Count, Is.EqualTo(DateTime.DaysInMonth(selected.Year, selected.Month)));
            Assert.That(Find<TextBox>(form, "lunarYearTextBox").Text, Is.EqualTo(lunar.Year.ToString("0000")));
            Assert.That(Find<ComboBox>(form, "lunarMonthComboBox").Text, Is.EqualTo(lunar.Month.ToString("00") + (lunar.IsLeapMonth ? " nhuận" : "")));
            Assert.That(Find<ComboBox>(form, "lunarDayComboBox").Text, Is.EqualTo(lunar.Day.ToString("00")));
        });
    }
}
