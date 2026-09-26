namespace LunarCalendar;

internal static class YearInput
{
    // Shared by the solar, lunar, and month-view year fields before their Validated events.
    internal static bool TryParseYear(string? text, int minimumYear, int maximumYear, out int year) =>
        int.TryParse(text, out year) && year >= minimumYear && year <= maximumYear;
}
