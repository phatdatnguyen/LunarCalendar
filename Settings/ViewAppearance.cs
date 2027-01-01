namespace LunarCalendar;

// Each calendar owns its custom bitmap and shares fonts between labels using the same style.
internal sealed class ViewAppearance
{
    private readonly Control view;
    private readonly Image? defaultBackground;
    private readonly Dictionary<CalendarPart, (TextStyle Style, Font Font)> fonts = [];
    private byte[]? source;
    private Bitmap? background;

    public ViewAppearance(Control view)
    {
        this.view = view;
        defaultBackground = view.BackgroundImage;
        view.Disposed += (_, _) =>
        {
            background?.Dispose();
            foreach (var pair in fonts.Values) pair.Font.Dispose();
        };
    }

    public void SetBackground(byte[]? data)
    {
        if (ReferenceEquals(data, source)) return;
        var next = data == null ? null : Backgrounds.Decode(data);
        view.BackgroundImage = next ?? defaultBackground;
        background?.Dispose();
        background = next;
        source = data;
    }

    public Font FontFor(CalendarSettings settings, CalendarPart part, int width = 0, string sample = "")
    {
        var style = settings[part] with { Argb = 0 };
        if (fonts.TryGetValue(part, out var current) && current.Style == style)
            return current.Font;

        Font font = style.CreateFont();
        if (width > 0)
        {
            int measured = TextRenderer.MeasureText(sample, font).Width;
            if (measured > width)
            {
                var smaller = new Font(font.FontFamily, Math.Max(7, font.Size * (width - 2) / measured), font.Style);
                font.Dispose();
                font = smaller;
            }
        }
        if (font.Equals(current.Font))
        {
            font.Dispose();
            fonts[part] = (style, current.Font);
            return current.Font;
        }
        fonts[part] = (style, font);
        current.Font?.Dispose();
        return font;
    }
}
