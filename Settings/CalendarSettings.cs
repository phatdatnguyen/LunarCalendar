using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LunarCalendar;

internal enum LunarSystem { Vietnamese, Chinese }

internal enum CalendarPart
{
    SolarHeader, SolarDay, Weekday, LunarTitles, LunarNumbers, LunarNames, Leap,
    ColumnTitles, SolarCell, LunarCell, Saturday, Sunday, Adjacent, Today
}

internal sealed record TextStyle(string Family, float Size, FontStyle Style, int Argb)
{
    [JsonIgnore]
    public Color Color => Color.FromArgb(Argb);

    public Font CreateFont() => new(Family, Size, Style, GraphicsUnit.Point);
}

internal sealed record StyleOption(CalendarPart Part, string Title, TextStyle Default, int MaxSize)
{
    public bool HasFont => MaxSize > 0;

    private static StyleOption Option(CalendarPart part, string title, Color color, float size = 10,
        int max = 0, string family = "Cambria", bool bold = false) =>
        new(part, title, new TextStyle(family, size, bold ? FontStyle.Bold : FontStyle.Regular, color.ToArgb()), max);

    public static readonly StyleOption[] Day =
    [
        Option(CalendarPart.SolarHeader, "Tháng và năm dương lịch", Color.Blue, 15.75f, 26),
        Option(CalendarPart.SolarDay, "Ngày dương lịch", Color.Red, 72, 92),
        Option(CalendarPart.Weekday, "Thứ trong tuần", Color.Red, 21.75f, 34),
        Option(CalendarPart.LunarTitles, "Tiêu đề Ngày, Tháng, Năm", Color.Green, 15.75f, 21),
        Option(CalendarPart.LunarNumbers, "Ngày, tháng, năm âm lịch", Color.Green, 36, 46),
        Option(CalendarPart.LunarNames, "Tên can chi", Color.Green, 14.25f, 20),
        Option(CalendarPart.Leap, "Chữ “nhuận”", Color.Green, 14.25f, 20)
    ];

    public static readonly StyleOption[] Month =
    [
        Option(CalendarPart.ColumnTitles, "Tiêu đề các thứ", Color.Black, 14, 20, "Microsoft Sans Serif"),
        Option(CalendarPart.SolarCell, "Ngày dương lịch", Color.Black, 21.75f, 27, bold: true),
        Option(CalendarPart.LunarCell, "Ngày âm lịch", Color.Black, 15.75f, 19),
        Option(CalendarPart.Saturday, "Thứ bảy", Color.Blue),
        Option(CalendarPart.Sunday, "Chủ nhật", Color.Red),
        Option(CalendarPart.Adjacent, "Ngày ngoài tháng", Color.Gray),
        Option(CalendarPart.Today, "Nền ngày hôm nay", Color.Pink)
    ];

    public static readonly IReadOnlyDictionary<CalendarPart, StyleOption> All =
        Day.Concat(Month).ToDictionary(option => option.Part);
}

internal sealed record CalendarSettings
{
    public int Version { get; init; } = 1;
    public LunarSystem Calendar { get; init; }
    public Dictionary<CalendarPart, TextStyle> Styles { get; init; } = [];
    public byte[]? DayBackground { get; init; }
    public byte[]? MonthBackground { get; init; }

    [JsonIgnore]
    public int TimeZone => Calendar == LunarSystem.Chinese ? 8 : 7;

    public TextStyle this[CalendarPart part] => Styles.GetValueOrDefault(part, StyleOption.All[part].Default);

    public void Validate()
    {
        if (Version != 1 || !Enum.IsDefined(Calendar) || Styles == null)
            throw new InvalidDataException("Phiên bản hoặc loại lịch không được hỗ trợ.");
        foreach (var (part, value) in Styles)
        {
            if (!StyleOption.All.TryGetValue(part, out var option) || value == null ||
                string.IsNullOrWhiteSpace(value.Family) || value.Family.Length > 100 ||
                !float.IsFinite(value.Size) || value.Size < 7 || value.Size > Math.Max(10, option.MaxSize) ||
                ((int)value.Style & ~15) != 0 || value.Color.A != 255)
                throw new InvalidDataException("Phông chữ hoặc màu trong tệp cài đặt không hợp lệ.");
        }
        foreach (var bytes in new[] { DayBackground, MonthBackground })
        {
            if (bytes == null) continue;
            using var image = Backgrounds.Decode(bytes);
        }
    }
}

internal sealed class SettingsStore(string directory)
{
    internal const string FileName = "settings.json";
    private readonly string path = Path.Combine(directory, FileName);
    // Remember the file we read without retaining a second copy of both embedded images.
    private byte[]? fingerprint;
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public CalendarSettings Load()
    {
        fingerprint = null;
        try
        {
            using var input = File.OpenRead(path);
            var current = Fingerprint(input);
            input.Position = 0;
            var settings = JsonSerializer.Deserialize<CalendarSettings>(input, Options)
                ?? throw new InvalidDataException("Tệp cài đặt trống.");
            settings.Validate();
            fingerprint = current;
            return settings;
        }
        catch (FileNotFoundException) { return new(); }
        catch (DirectoryNotFoundException) { return new(); }
        catch (JsonException ex) { throw new InvalidDataException("Tệp cài đặt không hợp lệ.", ex); }
    }

    private static byte[] Fingerprint(FileStream input)
    {
        if (input.Length > 16 * 1024 * 1024)
            throw new InvalidDataException("Tệp cài đặt quá lớn.");
        return SHA256.HashData(input);
    }

    public void Save(CalendarSettings settings)
    {
        settings.Validate();
        Directory.CreateDirectory(directory);
        using var guard = new FileStream(path + ".lock", FileMode.CreateNew, FileAccess.Write,
            FileShare.None, 1, FileOptions.DeleteOnClose);
        if (File.Exists(path))
        {
            using var input = File.OpenRead(path);
            if (fingerprint == null || !Fingerprint(input).AsSpan().SequenceEqual(fingerprint))
                throw new IOException("Cài đặt đã thay đổi hoặc không đọc được. Hãy kiểm tra tệp settings.json và mở lại ứng dụng.");
        }
        else if (fingerprint != null)
            throw new IOException("Tệp cài đặt đã bị di chuyển hoặc xóa. Hãy mở lại ứng dụng.");

        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            byte[] updated;
            using (FileStream stream = new(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                JsonSerializer.Serialize(stream, settings, Options);
                stream.Flush(flushToDisk: true);
                stream.Position = 0;
                updated = Fingerprint(stream);
            }
            File.Move(temp, path, overwrite: fingerprint != null);
            fingerprint = updated;
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
