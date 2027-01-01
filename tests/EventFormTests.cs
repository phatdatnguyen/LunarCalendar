using LunarCalendar.Events;
using NUnit.Framework;
using static LunarCalendar.Tests.WinFormsTestSupport;

namespace LunarCalendar.Tests;

[TestFixture, Category("UI"), Apartment(ApartmentState.STA), NonParallelizable]
public class EventFormTests
{
    private static readonly DateOnly Tet = new(2024, 2, 10);
    private string folder = null!;
    private JsonEventRepository store = null!;

    [SetUp]
    public void Setup()
    {
        folder = Directory.CreateTempSubdirectory("LunarCalendar-").FullName;
        store = new(folder);
        store.Load();
    }

    [TearDown]
    public void Cleanup() => Directory.Delete(folder, true);

    // Give controls native handles and normal visibility without opening a desktop window.
    private static Panel Host(Form dialog)
    {
        var host = new Panel { Size = new Size(1100, 800) };
        dialog.TopLevel = false;
        host.Controls.Add(dialog);
        host.CreateControl();
        dialog.Visible = true;
        return host;
    }

    private bool Save(CalendarEvent item)
    {
        store.Save(item);
        return true;
    }

    [TestCase(true, 0, 0)]
    [TestCase(true, 1, 2)]
    [TestCase(true, 2, 3)]
    [TestCase(false, 0, 0)]
    [TestCase(false, 1, 1)]
    [TestCase(false, 2, 2)]
    [TestCase(false, 3, 3)]
    public void EditorSavesTheChosenFrequency(bool lunar, int index, int frequency)
    {
        var kind = lunar ? EventCalendar.Lunar : EventCalendar.Solar;
        using var editor = new EventEditorForm(kind, Tet, null, Save);
        using var host = Host(editor);
        var save = Find<Button>(editor, "saveEvent");
        Assert.That(save.Enabled, Is.False);
        Find<TextBox>(editor, "eventTitle").Text = "  Sự kiện mới  ";
        Find<TextBox>(editor, "eventNotes").Text = "Ghi chú";
        var repeat = Find<ComboBox>(editor, "repeat");
        repeat.SelectedIndex = index;
        Assert.That(repeat.Text, Is.Not.Empty);
        Assert.That(Find<Label>(editor, "eventPreview").Text, Does.Contain("(DL)").And.Contain("(ÂL)"));
        Assert.That(Find<ComboBox>(editor, "pattern").Visible, Is.EqualTo(frequency >= 2));
        Assert.That(Find<ComboBox>(editor, "leapPolicy").Visible, Is.EqualTo(lunar && frequency >= 2));
        Assert.That(save.Enabled, Is.True);
        save.PerformClick();
        store.Load();
        var item = store.Events.Single();
        Assert.That(item.Start, Is.EqualTo(Tet));
        Assert.That(item.Calendar, Is.EqualTo(kind));
        Assert.That(item.Repeat, Is.EqualTo((Frequency)frequency));
        Assert.That(item.Title, Is.EqualTo("Sự kiện mới"));
        Assert.That(item.Notes, Is.EqualTo("Ghi chú"));
        if (frequency >= 2)
        {
            Assert.That(item.Day, Is.EqualTo(lunar ? 1 : 10));
            Assert.That(item.LeapMonths, Is.EqualTo(lunar && frequency == 2 ? LeapPolicy.Both : LeapPolicy.RegularOnly));
        }
    }

    [TestCase(0, 0)]
    [TestCase(1, 1)]
    [TestCase(2, 3)]
    public void LunarPatternsRoundTripInTheEditor(int index, int pattern)
    {
        using var editor = new EventEditorForm(EventCalendar.Lunar, Tet, RecurrenceTests.Lunar, Save);
        using var host = Host(editor);
        Find<ComboBox>(editor, "pattern").SelectedIndex = index;
        Find<ComboBox>(editor, "leapPolicy").SelectedIndex = 3;
        var result = editor.ReadEvent();
        Assert.That((int)result.Pattern, Is.EqualTo(pattern));
        Assert.That(result.LeapMonths, Is.EqualTo(LeapPolicy.PreferLeap));
        Assert.That(Find<ComboBox>(editor, "leapPolicy").Visible, Is.EqualTo(index != 2));
        using var copy = new EventEditorForm(EventCalendar.Lunar, Tet, result, Save);
        Assert.That(copy.ReadEvent(), Is.EqualTo(result));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void SolarPatternsRemainValidAfterChangingFrequency(int index)
    {
        using var editor = new EventEditorForm(EventCalendar.Solar, Tet, RecurrenceTests.Solar, Save);
        using var host = Host(editor);
        Find<ComboBox>(editor, "pattern").SelectedIndex = index;
        Assert.That((int)editor.ReadEvent().Pattern, Is.EqualTo(index));
        Find<ComboBox>(editor, "repeat").SelectedIndex = 2;
        Assert.That(editor.ReadEvent().Pattern, Is.Not.EqualTo(MonthPattern.LastDayOfYear));
        Find<ComboBox>(editor, "repeat").SelectedIndex = 0;
        Assert.That(editor.ReadEvent().Pattern, Is.EqualTo(MonthPattern.Day));
    }

    [Test]
    public void ThanksgivingConfiguredThroughTheControls()
    {
        using var editor = new EventEditorForm(EventCalendar.Solar, Tet, null, Save);
        using var host = Host(editor);
        Find<TextBox>(editor, "eventTitle").Text = "Lễ Tạ ơn";
        Find<ComboBox>(editor, "repeat").SelectedIndex = 3;
        Find<ComboBox>(editor, "pattern").SelectedIndex = 2;
        Find<ComboBox>(editor, "weekday").SelectedIndex = 4;
        Find<ComboBox>(editor, "ordinal").SelectedIndex = 3;
        Find<NumericUpDown>(editor, "repeatMonth").Value = 11;
        Find<Button>(editor, "saveEvent").PerformClick();
        var item = store.Events.Single();
        Assert.That(Recurrence.Dates(item, new(2027, 1, 1), new(2027, 12, 31)).Single(),
            Is.EqualTo(new DateOnly(2027, 11, 25)));
    }

    [TestCase(true, 2023, 3, 22)]
    [TestCase(true, 1, 1, 1)]
    [TestCase(true, 9999, 12, 31)]
    [TestCase(false, 1, 1, 1)]
    [TestCase(false, 9999, 12, 31)]
    [TestCase(false, 2024, 2, 29)]
    public void SelectedDateIsPreservedInEditor(bool lunar, int year, int month, int day)
    {
        DateOnly date = new(year, month, day);
        using var editor = new EventEditorForm(lunar ? EventCalendar.Lunar : EventCalendar.Solar, date, null, Save);
        Find<TextBox>(editor, "eventTitle").Text = "Sự kiện";
        Assert.That(editor.ReadEvent().Start, Is.EqualTo(date));
        if (lunar && year == 2023)
        {
            Assert.That(Find<CheckBox>(editor, "startDateLeap").Checked, Is.True);
            Find<ComboBox>(editor, "repeat").SelectedIndex = 2;
            Assert.That(editor.ReadEvent().LeapMonths, Is.EqualTo(LeapPolicy.PreferLeap));
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void InvalidCalendarDateDisablesSaveAndClearsPreview(bool lunar)
    {
        using var editor = new EventEditorForm(lunar ? EventCalendar.Lunar : EventCalendar.Solar, Tet, null, Save);
        Find<TextBox>(editor, "eventTitle").Text = "Ngày thử";
        if (lunar) Find<CheckBox>(editor, "startDateLeap").Checked = true;
        else Find<NumericUpDown>(editor, "startDateDay").Value = 31;
        Assert.That(Find<Button>(editor, "saveEvent").Enabled, Is.False);
        Assert.That(Find<Label>(editor, "validationMessage").Text, Is.Not.Empty);
        Assert.That(Find<Label>(editor, "eventPreview").Text, Is.Empty);
    }

    [Test]
    public void EditingStartDoesNotResetTheChosenLunarPolicyOrDay()
    {
        using var form = new EventEditorForm(EventCalendar.Lunar, Tet, null, Save);
        Find<TextBox>(form, "eventTitle").Text = "Ngày giỗ";
        Find<ComboBox>(form, "repeat").SelectedIndex = 2;
        Find<ComboBox>(form, "leapPolicy").SelectedIndex = 1;
        Find<NumericUpDown>(form, "repeatDay").Value = 15;
        Find<NumericUpDown>(form, "startDateMonth").Value = 3;
        Find<NumericUpDown>(form, "startDateDay").Value = 4;
        var item = form.ReadEvent();
        Assert.That(item.LeapMonths, Is.EqualTo(LeapPolicy.Both));
        Assert.That(item.Day, Is.EqualTo(15));
        Assert.That(item.Month, Is.EqualTo(3));
    }

    [TestCase(2023, 2, 30, true)]
    [TestCase(0, 1, 1, false)]
    [TestCase(9999, 12, 30, false)]
    public void RejectsUnrepresentableLunarStart(int year, int month, int day, bool leap)
    {
        using var form = new EventEditorForm(EventCalendar.Lunar, Tet, null, Save);
        Find<TextBox>(form, "eventTitle").Text = "Ngày thử";
        Find<NumericUpDown>(form, "startDateYear").Value = year;
        Find<NumericUpDown>(form, "startDateMonth").Value = month;
        Find<NumericUpDown>(form, "startDateDay").Value = day;
        Find<CheckBox>(form, "startDateLeap").Checked = leap;
        Assert.That(Find<Button>(form, "saveEvent").Enabled, Is.False);
        Assert.Throws<ArgumentException>(() => form.ReadEvent());
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SwitchingFrequencyKeepsExplicitLeapPolicy(bool editExisting)
    {
        var existing = editExisting ? RecurrenceTests.Lunar with { LeapMonths = LeapPolicy.LeapOnly } : null;
        using var editor = new EventEditorForm(EventCalendar.Lunar, Tet, existing, Save);
        var repeat = Find<ComboBox>(editor, "repeat");
        var policy = Find<ComboBox>(editor, "leapPolicy");
        if (!editExisting)
        {
            Find<TextBox>(editor, "eventTitle").Text = "Tháng nhuận";
            repeat.SelectedIndex = 1;
            Assert.That(policy.SelectedIndex, Is.EqualTo((int)LeapPolicy.Both));
            repeat.SelectedIndex = 2;
            Assert.That(policy.SelectedIndex, Is.EqualTo((int)LeapPolicy.RegularOnly));
            policy.SelectedIndex = (int)LeapPolicy.LeapOnly;
        }
        repeat.SelectedIndex = 0;
        repeat.SelectedIndex = 2;
        Assert.That(editor.ReadEvent().LeapMonths, Is.EqualTo(LeapPolicy.LeapOnly));
    }

    [TestCase("startDateDay", "32", "29")]
    [TestCase("startDateMonth", "0", "12")]
    [TestCase("startDateYear", "10000", "2028")]
    [TestCase("repeatDay", "", "12")]
    [TestCase("repeatMonth", "13", "11")]
    [TestCase("endDateYear", "bad", "2028")]
    [TestCase("startDateDay", "1.5", "07")]
    public void InvalidTypedDateCannotBeSavedAsAnotherDate(string name, string input, string correction)
    {
        using var editor = new EventEditorForm(EventCalendar.Solar, Tet, null, Save);
        using var host = Host(editor);
        Find<TextBox>(editor, "eventTitle").Text = "Ngày thử";
        Find<ComboBox>(editor, "repeat").SelectedIndex = 3;
        Find<CheckBox>(editor, "hasEnd").Checked = true;
        Find<NumericUpDown>(editor, "endDateYear").Value = 2030;
        var save = Find<Button>(editor, "saveEvent");
        Assert.That(save.Enabled, Is.True);
        var field = Find<NumericUpDown>(editor, name);
        var edit = field.Controls.OfType<TextBox>().Single();
        edit.Text = input;
        Assert.That(save.Enabled, Is.False);
        Assert.That(Find<Label>(editor, "eventPreview").Text, Is.Empty);
        Invoke(field, "OnLostFocus", EventArgs.Empty);
        Invoke(field, "ValidateEditText");
        Assert.That(edit.Text, Is.EqualTo(input));
        Assert.Throws<ArgumentException>(() => editor.ReadEvent());
        edit.Text = correction;
        Assert.That(save.Enabled, Is.True);
        save.PerformClick();
        var saved = store.Events.Single();
        int value = int.Parse(correction);
        Assert.That(saved.Start.Day, Is.EqualTo(name == "startDateDay" ? value : Tet.Day));
        Assert.That(saved.Start.Month, Is.EqualTo(name == "startDateMonth" ? value : Tet.Month));
        Assert.That(saved.Start.Year, Is.EqualTo(name == "startDateYear" ? value : Tet.Year));
        Assert.That(saved.Day, Is.EqualTo(name == "repeatDay" ? value : saved.Start.Day));
        Assert.That(saved.Month, Is.EqualTo(name == "repeatMonth" ? value : saved.Start.Month));
        Assert.That(saved.End?.Year, Is.EqualTo(name == "endDateYear" ? value : 2030));
    }

    [TestCase(1)]
    [TestCase(3)]
    [TestCase(5)]
    public void DrawsDayListAndMonthMarkersWithoutLosingEvents(int count)
    {
        for (int i = 0; i < count; i++) store.Save(RecurrenceTests.Lunar with { Title = $"Ngày lễ {i}" });
        using Main main = new(store);
        using var host = Host(main);
        var month = Find<LunarMonthCalendar>(main, "lunarMonthCalendar");
        Find<LunarDayCalendar>(main, "lunarDayCalendar").SelectedDate = month.SelectedMonth = Tet.ToDateTime(TimeOnly.MinValue);
        var tabs = Find<TabControl>(main, "mainTabControl");
        using var bitmap = new Bitmap(tabs.Width, tabs.Height);
        tabs.DrawToBitmap(bitmap, tabs.ClientRectangle);
        Assert.That(Find<ListBox>(main, "dayEvents").Items.Count, Is.EqualTo(count));
        tabs.SelectedIndex = 1;
        tabs.DrawToBitmap(bitmap, tabs.ClientRectangle);
        var cell = month.Cells.Single(c => c.Date == Tet);
        Assert.That(cell.ToolTip, Does.Contain($"Ngày lễ {count - 1}"));
        Assert.That(Field<Color[]>(cell, "markers").Length, Is.EqualTo(Math.Min(4, count)));
    }

    [Test]
    public void EmptyIntervalDisablesSave()
    {
        using var editor = new EventEditorForm(EventCalendar.Solar, Tet, RecurrenceTests.Solar, Save);
        Find<CheckBox>(editor, "hasEnd").Checked = true;
        Assert.That(Find<Button>(editor, "saveEvent").Enabled, Is.False);
        Find<NumericUpDown>(editor, "endDateYear").Value = 2028;
        Assert.That(Find<Button>(editor, "saveEvent").Enabled, Is.True);
        Assert.That(editor.ReadEvent().End, Is.EqualTo(new DateOnly(2028, 1, 1)));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CopyAndEditHaveDifferentIdentityBehavior(bool copy)
    {
        var item = RecurrenceTests.Lunar;
        store.Save(item);
        using var editor = new EventEditorForm(item.Calendar, Tet, item, Save, copy);
        using var host = Host(editor);
        Find<TextBox>(editor, "eventTitle").Text = "Tên khác";
        Find<Button>(editor, "saveEvent").PerformClick();
        Assert.That(store.Events.Count, Is.EqualTo(copy ? 2 : 1));
        Assert.That(store.Events.Single(e => e.Title == "Tên khác").Id == item.Id, Is.EqualTo(!copy));
    }

    [Test]
    public void FailedCommitKeepsEditsInTheDialog()
    {
        using var editor = new EventEditorForm(EventCalendar.Solar, Tet, RecurrenceTests.Solar, _ => false);
        using var host = Host(editor);
        Find<Button>(editor, "saveEvent").PerformClick();
        Assert.That(editor.DialogResult, Is.EqualTo(DialogResult.None));
        Assert.That(editor.ReadEvent().Title, Is.EqualTo("Quốc khánh"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ManagerSearchFilterSortAndToggle(bool lunar)
    {
        var item = lunar ? RecurrenceTests.Lunar : RecurrenceTests.Solar;
        store.Save(item);
        store.Save(item with { Id = Guid.NewGuid(), Title = "Khác", Notes = "Việc gia đình", Enabled = false });
        store.Save(lunar ? RecurrenceTests.Solar : RecurrenceTests.Lunar);
        using var form = new EventManagerForm(store, item.Calendar, Tet);
        using var host = Host(form);
        var grid = Find<DataGridView>(form, "eventsGrid");
        Assert.That(grid.Rows.Count, Is.EqualTo(2));
        grid.Sort(grid.Columns["next"]!, System.ComponentModel.ListSortDirection.Descending);
        Assert.That(grid.Rows[0].Tag, Is.EqualTo(item));
        var search = Find<TextBox>(form, "eventSearch");
        search.Text = "GIA ĐÌNH";
        Assert.That(grid.Rows.Count, Is.EqualTo(1));
        Assert.That(grid.Rows[0].Cells["title"].Value, Is.EqualTo("Khác"));
        search.Clear();
        Find<ComboBox>(form, "eventFilter").SelectedIndex = 1;
        Assert.That(grid.Rows.Count, Is.EqualTo(1));
        Invoke(form, "Toggle");
        Assert.That(grid.Rows.Count, Is.Zero);
        store.Load();
        Assert.That(store.Events.Single(e => e.Id == item.Id).Enabled, Is.False);
    }

    [Test]
    public void SortedManagerTracksTheSelectedEventAndItsStateAfterToggle()
    {
        var disabled = RecurrenceTests.Solar with { Title = "B", Notes = "Ghi chú B", Enabled = false };
        store.Save(RecurrenceTests.Solar with { Title = "C" });
        store.Save(RecurrenceTests.Solar with { Title = "A" });
        store.Save(disabled);
        using var form = new EventManagerForm(store, EventCalendar.Solar, Tet);
        using var host = Host(form);
        var grid = Find<DataGridView>(form, "eventsGrid");
        grid.Sort(grid.Columns["title"]!, System.ComponentModel.ListSortDirection.Ascending);
        grid.CurrentCell = grid.Rows[1].Cells["title"];
        var toggle = Field<Button>(form, "toggle");
        Assert.That(toggle.Text, Is.EqualTo("Bật"));
        Assert.That(Field<Label>(form, "status").Text, Does.Contain(disabled.Notes));
        toggle.PerformClick();
        Assert.That(grid.CurrentRow?.Tag, Is.EqualTo(disabled with { Enabled = true }));
        Assert.That(grid.CurrentRow?.Index, Is.EqualTo(1));
        Assert.That(toggle.Text, Is.EqualTo("Tắt"));
    }

    [Test]
    public void DayManagerCombinesOnlyEventsOnTheSelectedDay()
    {
        store.Save(RecurrenceTests.Lunar);
        store.Save(RecurrenceTests.Solar with { Day = 10, Month = 2 });
        store.Save(RecurrenceTests.Lunar with { Enabled = false });
        store.Save(RecurrenceTests.Solar);
        using var form = new EventManagerForm(store, null, Tet);
        using var host = Host(form);
        Assert.That(Find<DataGridView>(form, "eventsGrid").Rows.Count, Is.EqualTo(2));
    }

    [Test]
    public void SavingAndDisablingUpdateBothCalendarsAndAdjacentMonthCells()
    {
        using Main main = new(store);
        using var host = Host(main);
        var date = new DateTime(2024, 2, 10);
        var month = Find<LunarMonthCalendar>(main, "lunarMonthCalendar");
        var day = Find<LunarDayCalendar>(main, "lunarDayCalendar");
        var list = Find<ListBox>(main, "dayEvents");
        Assert.That(main.MainMenuStrip!.Items[1].Name, Is.EqualTo("eventMenu"));
        day.SelectedDate = month.SelectedMonth = date;
        var entry = RecurrenceTests.Lunar;
        store.Save(entry);
        Assert.That(list.Items[0], Is.EqualTo(entry));
        var cell = month.Cells.Single(c => c.Date == Tet);
        Assert.That(cell.ToolTip, Does.Contain("Tết (Âm lịch)"));
        Assert.That(cell.ContextMenuStrip!.Items.Count, Is.EqualTo(6));
        Assert.That(cell.Controls[0].ContextMenuStrip, Is.SameAs(cell.ContextMenuStrip));
        var other = RecurrenceTests.Solar with { Day = 1, Month = 3 };
        store.Save(other);
        Assert.That(month.Cells.Single(c => c.Date == new DateOnly(2024, 3, 1)).ToolTip, Does.Contain(other.Title));
        store.Save(entry with { Enabled = false });
        Assert.That(cell.ToolTip, Does.Not.Contain("Tết"));
        Assert.That(list.Items.OfType<CalendarEvent>(), Is.Empty);
        day.SelectedDate = new(2024, 3, 1);
        Assert.That(list.Items[0], Is.EqualTo(other));
        store.Delete(other.Id);
        Assert.That(list.Items.OfType<CalendarEvent>(), Is.Empty);
    }
}
