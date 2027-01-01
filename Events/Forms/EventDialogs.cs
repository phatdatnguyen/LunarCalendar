namespace LunarCalendar.Events;

internal static class EventDialogs
{
    private static bool IsDataError(Exception exception) => exception is IOException or UnauthorizedAccessException
        or InvalidDataException or InvalidOperationException or ArgumentException or NotSupportedException;

    public static bool Try(IWin32Window owner, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex) when (IsDataError(ex))
        {
            MessageBox.Show(owner, ex.Message, "Sự kiện", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    public static bool Load(IWin32Window owner, JsonEventRepository store)
    {
        try
        {
            store.Load();
            return true;
        }
        catch (Exception ex) when (IsDataError(ex))
        {
            if (ex is InvalidDataException && store.HasBackup)
            {
                var answer = MessageBox.Show(owner, ex.Message +
                    "\n\nKhôi phục bản sao lưu gần nhất? Tệp lỗi sẽ được giữ lại riêng.",
                    "Khôi phục sự kiện", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                return answer == DialogResult.Yes && Try(owner, store.Recover);
            }
            MessageBox.Show(owner, ex.Message + "\n\nHãy kiểm tra tệp và chọn Sự kiện → Tải lại dữ liệu.",
                "Không thể tải sự kiện", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    public static Guid? Edit(IWin32Window owner, JsonEventRepository store, EventCalendar kind,
        DateOnly date, int timeZone, CalendarEvent? current = null, bool duplicate = false)
    {
        Guid? saved = null;
        using EventEditorForm editor = new(kind, date, current, Save, duplicate, timeZone);
        editor.ShowDialog(owner);
        return saved;

        bool Save(CalendarEvent item)
        {
            if (!Try(Form.ActiveForm ?? owner, () => store.Save(item))) return false;
            saved = item.Id;
            return true;
        }
    }
}
