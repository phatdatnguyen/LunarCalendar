using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace LunarCalendar.Events;

internal sealed class JsonEventRepository(string directory)
{
    private sealed record Document(int SchemaVersion, CalendarEvent[] Events);

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly string file = Path.Combine(directory, "events.json");
    private readonly string backup = Path.Combine(directory, "events.backup.json");
    private byte[]? snapshot;
    private bool loaded;
    public IReadOnlyList<CalendarEvent> Events { get; private set; } = Array.Empty<CalendarEvent>();
    public event Action? Changed;

    public static JsonEventRepository ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LunarCalendar"));

    private static void Check(IEnumerable<CalendarEvent> entries)
    {
        HashSet<Guid> ids = [];
        foreach (var entry in entries)
        {
            if (entry == null || !ids.Add(entry.Id))
                throw new ArgumentException("Danh sách có sự kiện trống hoặc trùng mã.");
            entry.Validate();
        }
    }

    private static CalendarEvent[] Decode(byte[] data)
    {
        try
        {
            using var input = new MemoryStream(data);
            // A newer format may change the shape of the events themselves. Check its
            // version before binding to this format so recovery never treats it as damage.
            using var json = JsonDocument.Parse(input, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schemaVersion", out var version)
                || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int number))
                throw new InvalidDataException("Tệp không có phiên bản dữ liệu sự kiện hợp lệ.");
            if (number != 1)
                throw new NotSupportedException("Phiên bản dữ liệu sự kiện không được hỗ trợ.");
            var doc = root.Deserialize<Document>(Options)!;
            Check(doc.Events);
            return doc.Events;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            throw new InvalidDataException("Dữ liệu sự kiện không hợp lệ. " + ex.Message, ex);
        }
    }

    private static byte[]? ReadIfPresent(string path)
    {
        try { return File.ReadAllBytes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public void Load()
    {
        loaded = false;
        var bytes = ReadIfPresent(file);
        if (bytes == null && File.Exists(backup))
            throw new InvalidDataException("Không tìm thấy tệp chính. Vẫn còn bản sao lưu.");
        Accept(bytes, bytes == null ? [] : Decode(bytes));
    }

    private void Accept(byte[]? data, CalendarEvent[] items)
    {
        snapshot = data;
        Events = Array.AsReadOnly(items);
        loaded = true;
        Changed?.Invoke();
    }

    public void Save(CalendarEvent entry)
    {
        var updated = Events.ToList();
        int index = updated.FindIndex(e => e.Id == entry.Id);
        if (index >= 0) updated[index] = entry;
        else updated.Add(entry);
        Commit(updated.ToArray());
    }

    public void Delete(Guid id)
    {
        if (!Events.Any(e => e.Id == id))
            throw new ArgumentException("Sự kiện không tồn tại.");
        Commit(Events.Where(e => e.Id != id).ToArray());
    }

    private FileStream Lock()
    {
        Directory.CreateDirectory(directory);
        return new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private static byte[] Encode(CalendarEvent[] events) =>
        JsonSerializer.SerializeToUtf8Bytes(new Document(1, events), Options);

    private void Commit(CalendarEvent[] items)
    {
        if (!loaded)
            throw new InvalidOperationException("Cần tải lại dữ liệu trước khi lưu.");
        Check(items);
        var data = Encode(items);
        using (Lock())
        {
            var current = ReadIfPresent(file);
            if (snapshot == null ? current != null || File.Exists(backup) :
                current == null || !current.AsSpan().SequenceEqual(snapshot))
                throw new IOException("Dữ liệu đã thay đổi ở nơi khác. Hãy tải lại trước khi sửa tiếp.");
            Write(file, data, backup);
        }
        Accept(data, items);
    }

    private static void Write(string path, byte[] data, string? previous)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (FileStream stream = new(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(data);
                stream.Flush(flushToDisk: true);
            }
            if (File.Exists(path)) File.Replace(temp, path, previous);
            else File.Move(temp, path);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    public bool HasBackup => File.Exists(backup);

    // Only recover a missing or unreadable document. Never replace a valid concurrent edit.
    public void Recover()
    {
        byte[] bytes;
        CalendarEvent[] entries;
        using (Lock())
        {
            bytes = File.ReadAllBytes(backup);
            entries = Decode(bytes);
            var primary = ReadIfPresent(file);
            if (primary != null)
            {
                try
                {
                    Decode(primary);
                    throw new IOException("Tệp chính đã hợp lệ. Hãy tải lại dữ liệu.");
                }
                catch (InvalidDataException) { }
            }
            Write(file, bytes, Path.Combine(directory, $"events.damaged-{Guid.NewGuid():N}.json"));
        }
        Accept(bytes, entries);
    }

    public void Export(string path)
    {
        if (!loaded) throw new InvalidOperationException("Cần tải lại dữ liệu trước khi xuất.");
        string target = Path.GetFullPath(path);
        string settings = Path.Combine(directory, SettingsStore.FileName);
        if (new[] { file, backup, file + ".lock", settings, settings + ".lock" }.Any(p =>
            string.Equals(target, Path.GetFullPath(p), StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Hãy chọn tệp khác với tệp dữ liệu đang dùng.");
        Write(target, Encode(Events.ToArray()), null);
    }

    public int Import(string path)
    {
        var incoming = Decode(File.ReadAllBytes(path));
        var merged = Events.ToDictionary(e => e.Id);
        foreach (var entry in incoming)
            if (!merged.TryAdd(entry.Id, entry) && merged[entry.Id] != entry)
                throw new InvalidDataException($"Sự kiện “{entry.Title}” trùng mã nhưng khác nội dung. Chưa nhập dữ liệu.");
        int count = merged.Count - Events.Count;
        if (count > 0) Commit(merged.Values.ToArray());
        return count;
    }
}
