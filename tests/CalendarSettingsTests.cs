using System.Drawing.Imaging;
using LunarCalendar.Events;
using NUnit.Framework;
using static LunarCalendar.Tests.WinFormsTestSupport;

namespace LunarCalendar.Tests;

[TestFixture, Apartment(ApartmentState.STA), NonParallelizable]
public class CalendarSettingsTests
{
    private static readonly DateTime Selected = new(2030, 2, 2);
    private string directory = null!;
    private SettingsStore preferences = null!;
    private JsonEventRepository events = null!;
    private string FileName => Path.Combine(directory, "settings.json");

    [SetUp]
    public void SetUp()
    {
        directory = Directory.CreateTempSubdirectory("CalendarSettings-").FullName;
        preferences = new(directory);
        events = new(directory);
        events.Load();
    }

    [TearDown]
    public void Clean() => Directory.Delete(directory, true);

    private static Panel Host(Form form)
    {
        var panel = new Panel { Size = new Size(1100, 800) };
        form.TopLevel = false;
        panel.Controls.Add(form);
        panel.CreateControl();
        form.Visible = true;
        return panel;
    }

    private byte[] Background(Color color)
    {
        string path = Path.Combine(directory, "ảnh nền.png");
        using (Bitmap bitmap = new(30, 30))
        {
            using var graphics = Graphics.FromImage(bitmap);
            graphics.Clear(color);
            bitmap.Save(path, ImageFormat.Png);
        }
        var bytes = Backgrounds.Import(path);
        File.Delete(path);
        return bytes;
    }

    [Test, Category("Unit")]
    public void FirstRunUsesVietnameseDefaultsWithoutCreatingFiles()
    {
        var settings = preferences.Load();
        Assert.That(settings.Calendar, Is.EqualTo(LunarSystem.Vietnamese));
        Assert.That(settings.TimeZone, Is.EqualTo(7));
        Assert.That(settings.Styles, Is.Empty);
        Assert.That(Directory.GetFiles(directory), Is.Empty);
    }

    [Test, Category("Unit")]
    public void ChangingSettingsDoesNotWriteToTheEventsFile()
    {
        events.Save(RecurrenceTests.Lunar);
        string path = Path.Combine(directory, "events.json");
        byte[] before = File.ReadAllBytes(path);
        preferences.Save(new() { Calendar = LunarSystem.Chinese });
        preferences.Save(new());
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));
        Assert.That(preferences.Load().Calendar, Is.EqualTo(LunarSystem.Vietnamese));
        Assert.That(Directory.GetFiles(directory, "*.tmp"), Is.Empty);
    }

    [TestCase("")]
    [TestCase("null")]
    [TestCase("not json")]
    [TestCase("""{"version":2}""")]
    [TestCase("""{"schemaVersion":1,"events":[]}""")]
    [TestCase("""{"calendar":"Other"}""")]
    [TestCase("""{"styles":null}""")]
    [TestCase("""{"styles":{"SolarDay":null}}""")]
    [TestCase("""{"dayBackground":"AAAA"}""")]
    [Category("Unit")]
    public void InvalidFileIsRejectedAndPreserved(string contents)
    {
        File.WriteAllText(FileName, contents);
        Assert.Throws<InvalidDataException>(() => preferences.Load());
        Assert.Throws<IOException>(() => preferences.Save(new()));
        Assert.That(File.ReadAllText(FileName), Is.EqualTo(contents));
    }

    [TestCase(true)]
    [TestCase(false)]
    [Category("Unit")]
    public void StaleSettingsCannotReplaceChangesFromAnotherWindow(bool firstRun)
    {
        if (!firstRun) preferences.Save(new());
        var other = new SettingsStore(directory);
        var stale = other.Load();
        preferences.Save(new() { Calendar = LunarSystem.Chinese, DayBackground = Background(Color.MistyRose) });
        var latest = File.ReadAllBytes(FileName);
        Assert.Throws<IOException>(() => other.Save(stale));
        Assert.That(File.ReadAllBytes(FileName), Is.EqualTo(latest));
        Assert.That(Directory.GetFiles(directory), Is.EqualTo(new[] { FileName }));
        var reloaded = other.Load();
        other.Save(reloaded with { Calendar = LunarSystem.Vietnamese });
        Assert.That(preferences.Load().DayBackground, Is.EqualTo(reloaded.DayBackground));
    }

    [TestCase(5)]
    [TestCase(1000)]
    [Category("Unit")]
    public void InvalidFontSizeCannotReplaceLastGoodSettings(int size)
    {
        preferences.Save(new() { Calendar = LunarSystem.Chinese });
        var invalid = new CalendarSettings();
        invalid.Styles[CalendarPart.SolarDay] = invalid[CalendarPart.SolarDay] with { Size = size };
        Assert.Throws<InvalidDataException>(() => preferences.Save(invalid));
        Assert.That(preferences.Load().TimeZone, Is.EqualTo(8));
    }

    [Test, Category("Unit")]
    public void RemovedSettingsAreNotRecreatedUntilReload()
    {
        preferences.Save(new());
        File.Delete(FileName);
        Assert.Throws<IOException>(() => preferences.Save(new()));
        Assert.That(Directory.GetFiles(directory), Is.Empty);
        preferences.Load();
        preferences.Save(new() { Calendar = LunarSystem.Chinese });
        Assert.That(preferences.Load().TimeZone, Is.EqualTo(8));
    }

    [Test, Category("Unit")]
    public void FailedSettingsWriteCanBeRetriedWithoutLosingTheOriginal()
    {
        preferences.Save(new() { Calendar = LunarSystem.Chinese });
        using (File.OpenRead(FileName))
            Assert.That(() => preferences.Save(new()), Throws.TypeOf<IOException>().Or.TypeOf<UnauthorizedAccessException>());
        Assert.That(Directory.GetFiles(directory), Is.EqualTo(new[] { FileName }));
        Assert.That(new SettingsStore(directory).Load().TimeZone, Is.EqualTo(8));
        preferences.Save(new());
        Assert.That(preferences.Load().TimeZone, Is.EqualTo(7));
    }

    [Test, Category("Unit")]
    public void BadImageCannotReplaceLastGoodSettings()
    {
        preferences.Save(new() { Calendar = LunarSystem.Chinese });
        Assert.Throws<InvalidDataException>(() => preferences.Save(new() { DayBackground = [1, 2, 3] }));
        Assert.That(preferences.Load().TimeZone, Is.EqualTo(8));
    }

    [Test, Category("UI")]
    public void CalendarMenuComesBeforeEventsWithExactlyTwoCommands()
    {
        using Main main = new(events, preferences);
        var bar = main.MainMenuStrip!;
        Assert.That(bar.Items[1].Name, Is.EqualTo("eventMenu"));
        var menu = (ToolStripMenuItem)bar.Items[0];
        Assert.That(menu.Text!.Replace("&", ""), Is.EqualTo("Lịch"));
        Assert.That(menu.DropDownItems.Cast<ToolStripItem>().Select(i => i.Text!.Replace("&", "")),
            Is.EqualTo(new[] { "Cài đặt...", "Thoát" }));
        menu.DropDownItems[1].PerformClick();
        Assert.That(main.IsDisposed, Is.True);
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(8)]
    [Category("UI")]
    public void DotsAndOverflowIndicatorCenterOnTheDayNumber(int count)
    {
        using DateEntry cell = new() { BackColor = Color.White, SolarDate = 28, LunarDate = 14 };
        cell.ShowEvents(new DateOnly(2030, 2, 2), Enumerable.Repeat(RecurrenceTests.Lunar, count).ToList());
        cell.CreateControl();
        foreach (int width in new[] { 99, 108, 127 })
        {
            cell.Size = new Size(width, 70);
            var solar = Find<Label>(cell, "lblSolarDate");
            var lunar = Find<Label>(cell, "lblLunarDate");
            Assert.That(solar.Bottom, Is.LessThanOrEqualTo(lunar.Top));
            Assert.That(lunar.Bottom, Is.LessThanOrEqualTo(cell.Height - 12));
            using Bitmap bitmap = new(width, cell.Height);
            cell.DrawToBitmap(bitmap, cell.ClientRectangle);
            var pixels = Enumerable.Range(0, width).Where(x =>
                bitmap.GetPixel(x, cell.Height - 8).ToArgb() != Color.White.ToArgb()).ToArray();
            Assert.That(pixels, Is.Not.Empty);
            Assert.That((pixels.First() + pixels.Last()) / 2.0, Is.EqualTo(solar.Left + solar.Width / 2.0).Within(1));
        }
    }

    [Test, Category("UI")]
    public void ChangingCalendarPreservesSelectionAndRefreshesBothViewsAndEvents()
    {
        var tet = RecurrenceTests.Lunar;
        var once = tet with { Id = Guid.NewGuid(), Repeat = Frequency.Once, Start = DateOnly.FromDateTime(Selected) };
        events.Save(tet);
        events.Save(once);
        using Main main = new(events);
        var day = Find<LunarDayCalendar>(main, "lunarDayCalendar");
        var month = Find<LunarMonthCalendar>(main, "lunarMonthCalendar");
        day.SelectedDate = month.SelectedMonth = Selected;
        var list = Find<ListBox>(main, "dayEvents");
        foreach (var system in new[] { LunarSystem.Vietnamese, LunarSystem.Chinese, LunarSystem.Vietnamese })
        {
            bool vn = system == LunarSystem.Vietnamese;
            main.ApplySettings(new() { Calendar = system });
            Assert.That(day.SelectedDate, Is.EqualTo(Selected));
            Assert.That(month.SelectedMonth, Is.EqualTo(Selected));
            Assert.That(Find<Label>(day, "lunarDayLabel").Text, Is.EqualTo(vn ? "1" : "30"));
            Assert.That(Find<ComboBox>(main, "lunarDayComboBox").Text, Is.EqualTo(vn ? "01" : "30"));
            Assert.That(Find<ComboBox>(main, "lunarMonthComboBox").Text, Is.EqualTo(vn ? "01" : "12"));
            Assert.That(Find<TextBox>(main, "lunarYearTextBox").Text, Is.EqualTo(vn ? "2030" : "2029"));
            var dayCell = month.Cells.Single(c => c.Date == once.Start);
            Assert.That(dayCell.LunarDate, Is.EqualTo(vn ? 1 : 30));
            Assert.That(list.Items.OfType<CalendarEvent>(), Does.Contain(once));
            Assert.That(list.Items.OfType<CalendarEvent>().Contains(tet), Is.EqualTo(vn));
            var next = month.Cells.Single(c => c.Date == once.Start.AddDays(1));
            Assert.That(next.ToolTip.Contains("Tết"), Is.EqualTo(!vn));
        }
    }

    [TestCase(1, 1, 1)]
    [TestCase(9999, 12, 31)]
    [TestCase(1985, 3, 21)]
    [Category("UI")]
    public void ChineseSelectorUsesCorrectMonthsAndDateBounds(int year, int month, int day)
    {
        using Main main = new(events);
        var selected = new DateTime(year, month, day);
        Find<LunarDayCalendar>(main, "lunarDayCalendar").SelectedDate = selected;
        main.ApplySettings(new() { Calendar = LunarSystem.Chinese });
        var lunar = new SolarDate(selected).ToLunarDate(8);
        Assert.That(Find<ComboBox>(main, "lunarMonthComboBox").Text,
            Is.EqualTo(lunar.Month.ToString("00") + (lunar.IsLeapMonth ? " nhuận" : "")));
        Assert.That(Find<ComboBox>(main, "lunarDayComboBox").Text, Is.EqualTo(lunar.Day.ToString("00")));
        Assert.That(Find<TextBox>(main, "lunarYearTextBox").Text, Is.EqualTo(lunar.Year.ToString("0000")));
    }

    [TestCase(7, 2)]
    [TestCase(8, 3)]
    [Category("UI")]
    public void EventDialogsUseTheSameTimeZoneAsTheCalendar(int zone, int first)
    {
        var tet = RecurrenceTests.Lunar with { Start = new DateOnly(2030, 1, 1), End = new DateOnly(2030, 12, 31) };
        events.Save(tet);
        using var form = new EventEditorForm(EventCalendar.Lunar, tet.Start, tet, _ => true, timeZone: zone);
        Assert.That(Find<Label>(form, "eventPreview").Text, Does.Contain($"0{first}/02/2030").And.Contain("01/01/2030"));
        var target = new DateOnly(2030, 2, first);
        using var manager = new EventManagerForm(events, null, target, zone);
        Assert.That(Find<DataGridView>(manager, "eventsGrid").Rows.Count, Is.EqualTo(1));
        using var editor = new EventEditorForm(EventCalendar.Lunar, target, null, _ => true, timeZone: zone);
        Find<TextBox>(editor, "eventTitle").Text = "Tết";
        Assert.That(Find<NumericUpDown>(editor, "startDateDay").Value, Is.EqualTo(1));
        Assert.That(editor.ReadEvent().Start, Is.EqualTo(target));
    }

    [Test, Category("UI")]
    public void SaveAndReopenRestoresFontsColorsAndIndependentEmbeddedImages()
    {
        using (var dialog = new CalendarSettingsForm(new(), Selected, Selected, false, value =>
        {
            preferences.Save(value);
            return true;
        }))
        using (Host(dialog))
        {
            Find<ComboBox>(dialog, "lunarSystem").SelectedIndex = 1;
            var parts = Find<ListBox>(dialog, "styleParts");
            parts.SelectedIndex = 1;
            dialog.ChangeStyle(new("Arial", 40, FontStyle.Bold, Color.Teal.ToArgb()));
            Find<NumericUpDown>(dialog, "fontSize").Value = 44;
            dialog.SetBackground(Background(Color.AliceBlue));
            Find<TabControl>(dialog, "viewTabs").SelectedIndex = 1;
            parts.SelectedIndex = 2;
            dialog.ChangeStyle(new("Arial", 11, FontStyle.Italic, Color.Purple.ToArgb()));
            dialog.SetBackground(Background(Color.Honeydew));
            Find<Button>(dialog, "saveSettings").PerformClick();
            Assert.That(dialog.DialogResult, Is.EqualTo(DialogResult.OK));
        }
        Assert.That(Directory.GetFiles(directory), Is.EqualTo(new[] { FileName }));
        using Main reopened = new(events, new SettingsStore(directory));
        var day = Find<LunarDayCalendar>(reopened, "lunarDayCalendar");
        var month = Find<LunarMonthCalendar>(reopened, "lunarMonthCalendar");
        Assert.That(day.CalendarType, Is.EqualTo(LunarDayCalendar.LunarCalendarType.Chinese));
        Assert.That(month.CalendarType, Is.EqualTo(LunarMonthCalendar.LunarCalendarType.Chinese));
        var label = Find<Label>(day, "solarDayLabel");
        Assert.That(label.Font.Name, Is.EqualTo("Arial"));
        Assert.That(label.Font.Size, Is.EqualTo(44));
        Assert.That(label.Font.Bold, Is.True);
        Assert.That(label.ForeColor.ToArgb(), Is.EqualTo(Color.Teal.ToArgb()));
        month.SelectedMonth = Selected;
        var cell = month.Cells.Single(c => c.Date == new DateOnly(2030, 2, 4));
        var number = Find<Label>(cell, "lblLunarDate");
        Assert.That(number.Font.Italic, Is.True);
        Assert.That(number.ForeColor.ToArgb(), Is.EqualTo(Color.Purple.ToArgb()));
        Assert.That(((Bitmap)day.BackgroundImage!).GetPixel(15, 15).ToArgb(), Is.EqualTo(Color.AliceBlue.ToArgb()));
        Assert.That(((Bitmap)month.BackgroundImage!).GetPixel(15, 15).ToArgb(), Is.EqualTo(Color.Honeydew.ToArgb()));
    }

    [TestCase(false)]
    [TestCase(true)]
    [Category("UI")]
    public void CancelNeverMutatesTheSavedConfiguration(bool startOnMonth)
    {
        var current = new CalendarSettings { Calendar = LunarSystem.Chinese };
        using var dialog = new CalendarSettingsForm(current, Selected, Selected, startOnMonth, _ => throw new AssertionException("Saved on cancel."));
        using var host = Host(dialog);
        Assert.That(Find<TabControl>(dialog, "viewTabs").SelectedIndex, Is.EqualTo(startOnMonth ? 1 : 0));
        Assert.That(Find<PictureBox>(dialog, "calendarPreview").Image, Is.Not.Null);
        Find<NumericUpDown>(dialog, "fontSize").Value = 12;
        Find<ComboBox>(dialog, "lunarSystem").SelectedIndex = 0;
        dialog.SetBackground(Background(Color.Orange));
        Find<Button>(dialog, "cancelSettings").PerformClick();
        Assert.That(dialog.DialogResult, Is.EqualTo(DialogResult.Cancel));
        Assert.That(current.Calendar, Is.EqualTo(LunarSystem.Chinese));
        Assert.That(current.Styles, Is.Empty);
        Assert.That(current.DayBackground, Is.Null);
        Assert.That(current.MonthBackground, Is.Null);
    }

    [Test, Category("UI")]
    public void MonthStylesSurviveNavigationAndRestoreTheirDefaults()
    {
        var settings = new CalendarSettings();
        foreach (var part in new[] { CalendarPart.Sunday, CalendarPart.Saturday, CalendarPart.Adjacent,
            CalendarPart.ColumnTitles, CalendarPart.SolarCell, CalendarPart.LunarCell, CalendarPart.Today })
            settings.Styles[part] = settings[part] with { Argb = Color.FromArgb(10, 22, 80 + (int)part).ToArgb() };

        using LunarMonthCalendar month = new();
        month.ApplySettings(settings);
        month.SelectedMonth = new DateTime(2024, 1, 1);
        month.RefreshToday(month.SelectedMonth);
        var monday = Find<DateEntry>(month, "de12");
        Assert.That(monday.BackColor, Is.EqualTo(settings[CalendarPart.Today].Color));
        Assert.That(Find<Label>(monday, "lblSolarDate").ForeColor, Is.EqualTo(settings[CalendarPart.SolarCell].Color));
        Assert.That(Find<Label>(monday, "lblLunarDate").ForeColor, Is.EqualTo(settings[CalendarPart.LunarCell].Color));
        Assert.That(Find<Label>(month, "mondayLabel").ForeColor, Is.EqualTo(settings[CalendarPart.ColumnTitles].Color));
        Assert.That(Find<DateEntry>(month, "de11").ForeColor, Is.EqualTo(settings[CalendarPart.Adjacent].Color));
        Assert.That(Find<DateEntry>(month, "de17").ForeColor, Is.EqualTo(settings[CalendarPart.Saturday].Color));
        Assert.That(Find<DateEntry>(month, "de21").ForeColor, Is.EqualTo(settings[CalendarPart.Sunday].Color));
        month.ApplySettings(new());
        Assert.That(Find<DateEntry>(month, "de21").ForeColor, Is.EqualTo(Color.Red));
        Assert.That(Find<Label>(monday, "lblLunarDate").ForeColor, Is.EqualTo(Color.Black));
    }

    [Test, Category("UI")]
    public void PreviewShowsOtherwiseHiddenStylesAndRestoresRealDates()
    {
        var selected = new DateTime(2024, 3, 9);
        using var dialog = new CalendarSettingsForm(new(), selected, selected, false, _ => false);
        using var host = Host(dialog);
        var parts = Find<ListBox>(dialog, "styleParts");
        parts.SelectedIndex = 6;
        var leap = Find<Label>(Field<LunarDayCalendar>(dialog, "day"), "lunarLeapMonthLabel");
        Assert.That(leap.Visible, Is.True);
        parts.SelectedIndex = 0;
        Assert.That(leap.Visible, Is.False);
        Find<TabControl>(dialog, "viewTabs").SelectedIndex = 1;
        parts.SelectedIndex = 6;
        var month = Field<LunarMonthCalendar>(dialog, "month");
        Assert.That(month.Cells.Count(c => c.BackColor == Color.Pink), Is.EqualTo(1));
        parts.SelectedIndex = 0;
        var actual = month.Cells.SingleOrDefault(c => c.BackColor == Color.Pink);
        if (actual != null) Assert.That(actual.Date, Is.EqualTo(DateOnly.FromDateTime(DateTime.Today)));
    }

    [Test, Category("UI")]
    public void ResetPartPreservesOtherChanges()
    {
        CalendarSettings? saved = null;
        using var dialog = new CalendarSettingsForm(new(), Selected, Selected, false, value => { saved = value; return true; });
        using var host = Host(dialog);
        var parts = Find<ListBox>(dialog, "styleParts");
        Find<NumericUpDown>(dialog, "fontSize").Value = 17;
        parts.SelectedIndex = 1;
        Find<NumericUpDown>(dialog, "fontSize").Value = 64;
        Find<Button>(dialog, "resetPart").PerformClick();
        Find<Button>(dialog, "saveSettings").PerformClick();
        Assert.That(saved![CalendarPart.SolarDay].Size, Is.EqualTo(72));
        Assert.That(saved[CalendarPart.SolarHeader].Size, Is.EqualTo(17));
    }

    [Test, Category("UI")]
    public void ResetRemovesBothCustomImagesAndOverridesOnlyAfterSave()
    {
        var current = new CalendarSettings { Calendar = LunarSystem.Chinese,
            DayBackground = Background(Color.LightPink), MonthBackground = Background(Color.Beige) };
        current.Styles[CalendarPart.Sunday] = new("Arial", 10, FontStyle.Regular, Color.Brown.ToArgb());
        CalendarSettings? result = null;
        using var dialog = new CalendarSettingsForm(current, Selected, Selected, true, value => { result = value; return true; });
        using var host = Host(dialog);
        Find<Button>(dialog, "defaultBackground").PerformClick();
        Find<Button>(dialog, "resetAll").PerformClick();
        Assert.That(result, Is.Null);
        Find<Button>(dialog, "saveSettings").PerformClick();
        Assert.That(result!.MonthBackground, Is.Null);
        Assert.That(result.DayBackground, Is.Null);
        Assert.That(result.Styles, Is.Empty);
        Assert.That(result.Calendar, Is.EqualTo(LunarSystem.Vietnamese));
    }
}
