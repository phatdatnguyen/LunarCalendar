namespace LunarCalendar;

public partial class Main
{
    private readonly SettingsStore settingsStore;
    private CalendarSettings settings = new();

    private void InitializeCalendarMenu()
    {
        var menu = new ToolStripMenuItem("&Lịch") { Name = "calendarMenu" };
        menu.DropDownItems.Add("&Cài đặt...", null, (_, _) =>
        {
            using var dialog = new CalendarSettingsForm(settings, lunarDayCalendar.SelectedDate,
                lunarMonthCalendar.SelectedMonth, mainTabControl.SelectedTab == monthCalendarTabPage, SaveSettings, eventStore.Events);
            dialog.ShowDialog(this);
        }).Name = "settingsMenu";
        menu.DropDownItems.Add("&Thoát", null, (_, _) => Close()).Name = "exitMenu";
        MainMenuStrip!.Items.Insert(0, menu);
    }

    private void LoadSettings()
    {
        try
        {
            ApplySettings(settingsStore.Load());
        }
        catch (Exception ex) when (IsSettingsError(ex))
        {
            ApplySettings(new());
            MessageBox.Show(this, $"Không thể đọc cài đặt. Ứng dụng sẽ dùng mặc định.\n\n{ex.Message}",
                "Cài đặt lịch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static bool IsSettingsError(Exception ex) => ex is IOException or InvalidDataException or
        UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Runtime.InteropServices.ExternalException;

    private bool SaveSettings(CalendarSettings value)
    {
        try
        {
            settingsStore.Save(value);
            ApplySettings(value);
            return true;
        }
        catch (Exception ex) when (IsSettingsError(ex))
        {
            MessageBox.Show(ActiveForm ?? this, $"Không thể lưu hoặc áp dụng cài đặt.\n\n{ex.Message}",
                "Cài đặt lịch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    internal void ApplySettings(CalendarSettings value)
    {
        settings = value;
        Text = settings.Calendar == LunarSystem.Chinese ? "Âm dương lịch — Lịch Trung Quốc (UTC+8)" : "Âm dương lịch";
        minimumLunarDate = SolarDate.MinValue.ToLunarDate(timeZone);
        maximumLunarDate = SolarDate.MaxValue.ToLunarDate(timeZone);
        currentLunarDate = currentSolarDate.ToLunarDate(timeZone);
        lunarDayCalendar.ApplySettings(value);
        lunarMonthCalendar.ApplySettings(value);
        DayCalendar_UpdateValue();
        RefreshDayEvents();
    }
}
