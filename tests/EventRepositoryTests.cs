using LunarCalendar.Events;
using NUnit.Framework;

namespace LunarCalendar.Tests;

[TestFixture, Category("Unit")]
public class EventRepositoryTests
{
    private string folder = null!;
    private string FileName => Path.Combine(folder, "events.json");
    private string Backup => Path.Combine(folder, "events.backup.json");
    private JsonEventRepository store = null!;
    private static CalendarEvent Entry => new()
    {
        Id = Guid.NewGuid(), Title = "Giỗ ông nội", Calendar = EventCalendar.Lunar,
        Start = new(2023, 2, 1), End = new(2040, 12, 31), Repeat = Frequency.Yearly,
        Day = 23, Month = 5, Notes = "Nhớ mua hoa\nvà trái cây", Color = "#129BFA",
        LeapMonths = LeapPolicy.PreferLeap, Missing = MissingDay.Skip
    };

    [SetUp]
    public void Open()
    {
        folder = Directory.CreateTempSubdirectory("LunarCalendar-").FullName;
        store = new(folder);
        store.Load();
    }

    [TearDown]
    public void Clean() => Directory.Delete(folder, true);

    [Test]
    public void BundledExamplesCanBeImportedOnceAndMatchKnownDates()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Examples", "SuKienMau.json");
        Assert.That(store.Import(path), Is.EqualTo(4));
        Assert.That(store.Import(path), Is.Zero);
        store.Load();
        var dates = Recurrence.InRange(store.Events, new(2027, 1, 1), new(2027, 12, 31));
        Assert.That(dates[new(2027, 2, 6)].Single().Title, Is.EqualTo("Tết Nguyên Đán"));
        Assert.That(dates[new(2027, 2, 20)].Single().Title, Is.EqualTo("Ăn chay ngày rằm"));
        Assert.That(dates[new(2027, 9, 2)].Select(e => e.Title), Does.Contain("Quốc khánh"));
        Assert.That(dates[new(2027, 11, 25)].Select(e => e.Title), Does.Contain("Lễ Tạ ơn"));
    }

    [Test]
    public void ReadingNewCalendarDoesNotCreateADataFile()
    {
        Assert.That(store.Events, Is.Empty);
        Assert.That(File.Exists(FileName), Is.False);
    }

    [Test]
    public void AddEditDisableAndDeleteSurviveRestart()
    {
        var item = Entry;
        int changes = 0;
        store.Changed += () => changes++;
        store.Save(item);
        Assert.That(File.ReadAllText(FileName), Does.Contain(item.Title));
        var updated = item with { Enabled = false, Title = "Ngày giỗ" };
        store.Save(updated);
        Assert.That(changes, Is.EqualTo(2));
        var reader = new JsonEventRepository(folder);
        reader.Load();
        Assert.That(reader.Events, Is.EqualTo(new[] { updated }));
        reader.Delete(item.Id);
        store.Load();
        Assert.That(store.Events, Is.Empty);
        Assert.That(File.ReadAllText(Backup), Does.Contain(updated.Title));
    }

    [TestCase("")]
    [TestCase("not json")]
    [TestCase("{}")]
    [TestCase("""{"schemaVersion":1,"events":null}""")]
    [TestCase("""{"schemaVersion":1,"events":[null]}""")]
    [TestCase("""{"schemaVersion":1,"events":[{}]}""")]
    [TestCase("""{"schemaVersion":1,"events":[],"events":[]}""")]
    [TestCase("null")]
    public void UnreadableDataIsNotOverwritten(string text)
    {
        File.WriteAllText(FileName, text);
        Assert.Throws<InvalidDataException>(store.Load);
        Assert.Throws<InvalidOperationException>(() => store.Save(Entry));
        Assert.That(File.ReadAllText(FileName), Is.EqualTo(text));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void RecoveryKeepsTheBackupAndPreservesDamagedFile(bool damaged)
    {
        var original = Entry;
        store.Save(original);
        store.Save(Entry);
        if (damaged) File.WriteAllText(FileName, "damaged");
        else File.Delete(FileName);
        Assert.Throws<InvalidDataException>(store.Load);
        Assert.That(store.HasBackup, Is.True);
        store.Recover();
        store.Load();
        Assert.That(store.Events.Single(), Is.EqualTo(original));
        Assert.That(File.ReadAllBytes(FileName), Is.EqualTo(File.ReadAllBytes(Backup)));
        if (damaged)
            Assert.That(File.ReadAllText(Directory.GetFiles(folder, "events.damaged-*.json").Single()),
                Is.EqualTo("damaged"));
    }

    [TestCase("""{"schemaVersion":2,"events":[]}""")]
    [TestCase("""{"schemaVersion":2,"events":[],"reminders":[]}""")]
    [TestCase("""{"events":{"solar":[],"lunar":[]},"schemaVersion":2}""")]
    public void UnsupportedVersionCannotBeReplacedByAnOlderBackup(string newer)
    {
        store.Save(Entry);
        store.Save(Entry);
        File.WriteAllText(FileName, newer);
        Assert.Throws<NotSupportedException>(store.Load);
        Assert.Throws<NotSupportedException>(store.Recover);
        Assert.That(File.ReadAllText(FileName), Is.EqualTo(newer));
    }

    [Test]
    public void CannotRecoverOverValidChanges()
    {
        store.Save(Entry);
        store.Save(Entry);
        Assert.Throws<IOException>(store.Recover);
        store.Load();
        Assert.That(store.Events.Count, Is.EqualTo(2));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ConcurrentWriterMustReloadBeforeSaving(bool initiallyEmpty)
    {
        if (!initiallyEmpty) store.Save(Entry);
        var second = new JsonEventRepository(folder);
        second.Load();
        store.Save(Entry);
        Assert.Throws<IOException>(() => second.Save(Entry));
        Assert.That(second.Events.Count, Is.EqualTo(initiallyEmpty ? 0 : 1));
        second.Load();
        Assert.That(second.Events, Is.EqualTo(store.Events));
    }

    [Test]
    public void FailedWriteDoesNotChangeMemoryOrDisk()
    {
        var item = Entry;
        store.Save(item);
        using var locked = File.Open(FileName + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.Throws<IOException>(() => store.Delete(item.Id));
        Assert.That(store.Events.Single(), Is.EqualTo(item));
        Assert.That(File.ReadAllText(FileName), Does.Contain(item.Title));
    }

    [Test]
    public void ExportsMergeWithoutDuplicatesOrSilentReplacement()
    {
        var item = Entry;
        store.Save(item);
        string copy = Path.Combine(folder, "copy.json");
        store.Export(copy);
        store.Delete(item.Id);
        store.Save(Entry);
        Assert.That(store.Import(copy), Is.EqualTo(1));
        Assert.That(store.Import(copy), Is.Zero);
        store.Save(item with { Title = "Tên mới" });
        Assert.Throws<InvalidDataException>(() => store.Import(copy));
        store.Load();
        Assert.That(store.Events.Count, Is.EqualTo(2));
        Assert.That(store.Events.Single(e => e.Id == item.Id).Title, Is.EqualTo("Tên mới"));
    }

    [TestCase("events.json")]
    [TestCase("events.backup.json")]
    [TestCase("events.json.lock")]
    [TestCase("settings.json")]
    [TestCase("settings.json.lock")]
    public void ExportProtectsLiveFiles(string name) =>
        Assert.Throws<ArgumentException>(() => store.Export(Path.Combine(folder, name)));

    [Test]
    public void CorruptBackupDoesNotReplaceThePrimary()
    {
        File.WriteAllText(FileName, "primary");
        File.WriteAllText(Backup, "invalid");
        Assert.Throws<InvalidDataException>(store.Load);
        Assert.Throws<InvalidDataException>(store.Recover);
        Assert.That(File.ReadAllText(FileName), Is.EqualTo("primary"));
    }

    [Test]
    public void RemovedFileIsNotRecreatedByAStaleWriter()
    {
        store.Save(Entry);
        File.Delete(FileName);
        Assert.Throws<IOException>(() => store.Save(Entry));
        Assert.That(File.Exists(FileName), Is.False);
    }

    [Test]
    public void UnknownIdDoesNotTriggerAnEmptySave()
    {
        Assert.Throws<ArgumentException>(() => store.Delete(Guid.NewGuid()));
        Assert.That(File.Exists(FileName), Is.False);
    }

    [Test]
    public void InvalidEditLeavesExistingFileUntouched()
    {
        var item = Entry;
        store.Save(item);
        var before = File.ReadAllBytes(FileName);
        Assert.Throws<ArgumentException>(() => store.Save(item with { Title = " " }));
        Assert.That(store.Events.Single(), Is.EqualTo(item));
        Assert.That(File.ReadAllBytes(FileName), Is.EqualTo(before));
    }
}
