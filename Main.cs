using System.ComponentModel;
using LunarCalendar.Events;

namespace LunarCalendar
{
    public partial class Main : Form
    {
        private int timeZone => settings.TimeZone;
        private LunarDate minimumLunarDate;
        private LunarDate maximumLunarDate;
        private SolarDate currentSolarDate;
        private LunarDate currentLunarDate;
        private int currentMonth;
        private int currentYear;
        private bool updatingDayControls = true;
        private bool updatingMonthControls = true;

        public Main() : this(JsonEventRepository.ForCurrentUser())
        {
            Shown += (_, _) =>
            {
                if (!TopLevel) return;
                LoadSettings();
                EventDialogs.Load(this, eventStore);
            };
        }

        internal Main(JsonEventRepository store, SettingsStore? preferences = null)
        {
            eventStore = store;
            settingsStore = preferences ?? new SettingsStore(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LunarCalendar"));
            InitializeComponent();

            DateTime today = DateTime.Today;
            minimumLunarDate = SolarDate.MinValue.ToLunarDate(timeZone);
            maximumLunarDate = SolarDate.MaxValue.ToLunarDate(timeZone);
            currentSolarDate = new SolarDate(today);
            currentLunarDate = currentSolarDate.ToLunarDate(timeZone);
            currentMonth = today.Month;
            currentYear = today.Year;
            lunarDayCalendar.SelectedDate = today;
            lunarMonthCalendar.SelectedMonth = today;

            updatingDayControls = false;
            updatingMonthControls = false;
            DayCalendar_UpdateValue();
            MonthCalendar_FillValues();
            InitializeEvents();
            InitializeCalendarMenu();
            if (preferences != null) LoadSettings();
        }

        private void KeyPressControl(object? sender, KeyPressEventArgs e)
        {
            if (!(e.KeyChar >= '0' && e.KeyChar <= '9') && !char.IsControl(e.KeyChar))
                e.Handled = true;
        }

        private void TextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (sender is not TextBox field)
                return;

            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Validate();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                int year = field == yearTextBox ? currentYear :
                    field == lunarYearTextBox ? currentLunarDate.Year : currentSolarDate.Year;
                field.Text = year.ToString("0000");
                field.SelectAll();
            }
        }

        private static void ValidateYear(TextBox textBox, int minimumYear, int maximumYear, CancelEventArgs e)
        {
            if (YearInput.TryParseYear(textBox.Text, minimumYear, maximumYear, out int year))
            {
                textBox.Text = year.ToString("0000");
                return;
            }

            e.Cancel = true;
            MessageBox.Show("Nhập lại giá trị năm", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            textBox.SelectAll();
        }

        private static string LunarMonthText(int month, bool isLeapMonth)
        {
            return month.ToString("00") + (isLeapMonth ? " nhuận" : "");
        }

        private List<string> GetAvailableLunarMonths(int year)
        {
            List<string> months = LunarDate.GetMonths(year, timeZone);
            int minimum = months.IndexOf(LunarMonthText(minimumLunarDate.Month, minimumLunarDate.IsLeapMonth));
            int maximum = months.IndexOf(LunarMonthText(maximumLunarDate.Month, maximumLunarDate.IsLeapMonth));
            return months.Where((month, index) =>
                (year != minimumLunarDate.Year || index >= minimum) &&
                (year != maximumLunarDate.Year || index <= maximum)).ToList();
        }

        private (int Minimum, int Maximum) GetLunarDayRange(int month, bool isLeapMonth, int year)
        {
            int minimum = 1;
            int maximum = LunarDate.GetNumberOfDaysInMonth(month, isLeapMonth, year, timeZone);
            if (year == minimumLunarDate.Year && month == minimumLunarDate.Month && isLeapMonth == minimumLunarDate.IsLeapMonth)
                minimum = minimumLunarDate.Day;
            if (year == maximumLunarDate.Year && month == maximumLunarDate.Month && isLeapMonth == maximumLunarDate.IsLeapMonth)
                maximum = maximumLunarDate.Day;
            return (minimum, maximum);
        }

        private void DayCalendar_UpdateValue()
        {
            updatingDayControls = true;
            try
            {
                solarYearTextBox.Text = currentSolarDate.Year.ToString("0000");
                solarMonthComboBox.Text = currentSolarDate.Month.ToString("00");
                solarDayComboBox.Items.Clear();
                int solarDays = SolarDate.GetNumberOfDaysInMonth(currentSolarDate.Month, currentSolarDate.Year);
                for (int day = 1; day <= solarDays; day++)
                    solarDayComboBox.Items.Add(day.ToString("00"));
                solarDayComboBox.Text = currentSolarDate.Day.ToString("00");

                lunarYearTextBox.Text = currentLunarDate.Year.ToString("0000");
                lunarMonthComboBox.Items.Clear();
                foreach (string month in GetAvailableLunarMonths(currentLunarDate.Year))
                    lunarMonthComboBox.Items.Add(month);
                lunarMonthComboBox.Text = LunarMonthText(currentLunarDate.Month, currentLunarDate.IsLeapMonth);

                lunarDayComboBox.Items.Clear();
                var range = GetLunarDayRange(currentLunarDate.Month, currentLunarDate.IsLeapMonth, currentLunarDate.Year);
                for (int day = range.Minimum; day <= range.Maximum; day++)
                    lunarDayComboBox.Items.Add(day.ToString("00"));
                lunarDayComboBox.Text = currentLunarDate.Day.ToString("00");

                errorLabel.Visible = false;
                previousDateButton.Enabled = lunarDayCalendar.SelectedDate.Date > DateTime.MinValue.Date;
                nextDateButton.Enabled = lunarDayCalendar.SelectedDate.Date < DateTime.MaxValue.Date;
            }
            finally
            {
                updatingDayControls = false;
            }
        }

        private void LunarDayCalendar_SelectedDateChanged(object? sender, EventArgs e)
        {
            if (updatingDayControls)
                return;

            currentSolarDate = new SolarDate(lunarDayCalendar.SelectedDate);
            currentLunarDate = currentSolarDate.ToLunarDate(timeZone);
            DayCalendar_UpdateValue();
        }

        private void SelectSolarDate(DateTime date)
        {
            if (lunarDayCalendar.SelectedDate == date)
                LunarDayCalendar_SelectedDateChanged(lunarDayCalendar, EventArgs.Empty);
            else
                lunarDayCalendar.SelectedDate = date;
        }

        private void SolarYearTextBox_Validating(object? sender, CancelEventArgs e)
        {
            ValidateYear(solarYearTextBox, 1, 9999, e);
        }

        private void SolarYearTextBox_Validated(object? sender, EventArgs e)
        {
            if (YearInput.TryParseYear(solarYearTextBox.Text, 1, 9999, out int year) && year != currentSolarDate.Year)
                DayCalendar_ModifySelectedDate_Solar(currentSolarDate.Month, year);
        }

        private void SolarMonthComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (updatingDayControls || solarMonthComboBox.SelectedIndex == -1)
                return;

            DayCalendar_ModifySelectedDate_Solar(int.Parse(solarMonthComboBox.Text), currentSolarDate.Year);
        }

        private void DayCalendar_ModifySelectedDate_Solar(int month, int year)
        {
            int day = Math.Min(currentSolarDate.Day, SolarDate.GetNumberOfDaysInMonth(month, year));
            SelectSolarDate(new DateTime(year, month, day));
        }

        private void SolarDayComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (updatingDayControls || solarDayComboBox.SelectedIndex == -1)
                return;

            SelectSolarDate(new DateTime(currentSolarDate.Year, currentSolarDate.Month, int.Parse(solarDayComboBox.Text)));
        }

        private void LunarYearTextBox_Validating(object? sender, CancelEventArgs e)
        {
            ValidateYear(lunarYearTextBox, minimumLunarDate.Year, maximumLunarDate.Year, e);
        }

        private void LunarYearTextBox_Validated(object? sender, EventArgs e)
        {
            if (YearInput.TryParseYear(lunarYearTextBox.Text, minimumLunarDate.Year, maximumLunarDate.Year, out int year)
                && year != currentLunarDate.Year)
                TrySelectLunarDate(() => DayCalendar_ModifySelectedDate_Lunar(
                    currentLunarDate.Month, currentLunarDate.IsLeapMonth, year));
        }

        private void LunarMonthComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (updatingDayControls || lunarMonthComboBox.SelectedIndex == -1)
                return;

            TrySelectLunarDate(() => DayCalendar_ModifySelectedDate_Lunar(
                int.Parse(lunarMonthComboBox.Text[..2]), lunarMonthComboBox.Text.Length > 2, currentLunarDate.Year));
        }

        private void TrySelectLunarDate(Action selectDate)
        {
            try
            {
                selectDate();
            }
            catch (ArgumentException exc)
            {
                // Restore the last valid selection if a conversion cannot be represented by DateTime.
                LunarDayCalendar_SelectedDateChanged(lunarDayCalendar, EventArgs.Empty);
                errorLabel.Text = "Lỗi: " + exc.Message;
                errorLabel.Visible = true;
            }
        }

        private void DayCalendar_ModifySelectedDate_Lunar(int month, bool isLeapMonth, int year)
        {
            List<string> months = LunarDate.GetMonths(year, timeZone);
            if (!months.Contains(LunarMonthText(month, isLeapMonth)))
            {
                // Keep the regular month when the destination year has no corresponding leap month.
                isLeapMonth = false;
            }

            int day = Math.Min(currentLunarDate.Day, LunarDate.GetNumberOfDaysInMonth(month, isLeapMonth, year, timeZone));
            LunarDate candidate = new LunarDate(day, month, isLeapMonth, year, timeZone);
            long julianDayNumber = Math.Clamp(candidate.JulianDayNumber,
                SolarDate.MinValue.JulianDayNumber, SolarDate.MaxValue.JulianDayNumber);
            SelectSolarDate(new SolarDate(julianDayNumber).ToDateTime());
        }

        private void LunarDayComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (updatingDayControls || lunarDayComboBox.SelectedIndex == -1)
                return;

            TrySelectLunarDate(() =>
            {
                LunarDate candidate = new LunarDate(int.Parse(lunarDayComboBox.Text), currentLunarDate.Month,
                    currentLunarDate.IsLeapMonth, currentLunarDate.Year, timeZone);
                SelectSolarDate(candidate.ToSolarDate().ToDateTime());
            });
        }

        private void PreviousDateButton_Click(object? sender, EventArgs e)
        {
            if (lunarDayCalendar.SelectedDate.Date > DateTime.MinValue.Date)
                SelectSolarDate(lunarDayCalendar.SelectedDate.AddDays(-1));
        }

        private void NextDateButton_Click(object? sender, EventArgs e)
        {
            if (lunarDayCalendar.SelectedDate.Date < DateTime.MaxValue.Date)
                SelectSolarDate(lunarDayCalendar.SelectedDate.AddDays(1));
        }

        private void TodayButton_Click(object? sender, EventArgs e)
        {
            SelectSolarDate(DateTime.Today);
        }

        private void DayCalendarRadioButton_CheckedChanged(object? sender, EventArgs e)
        {
            solarYearTextBox.Enabled = solarCalendarRadioButton.Checked;
            solarMonthComboBox.Enabled = solarCalendarRadioButton.Checked;
            solarDayComboBox.Enabled = solarCalendarRadioButton.Checked;
            lunarYearTextBox.Enabled = lunarCalendarRadioButton.Checked;
            lunarMonthComboBox.Enabled = lunarCalendarRadioButton.Checked;
            lunarDayComboBox.Enabled = lunarCalendarRadioButton.Checked;
        }

        private void MonthCalendar_FillValues()
        {
            updatingMonthControls = true;
            try
            {
                yearTextBox.Text = currentYear.ToString("0000");
                monthComboBox.Text = currentMonth.ToString("00");
                previousMonthButton.Enabled = currentYear != 1 || currentMonth != 1;
                nextMonthButton.Enabled = currentYear != 9999 || currentMonth != 12;
            }
            finally
            {
                updatingMonthControls = false;
            }
        }

        private void LunarMonthCalendar_SelectedMonthChanged(object? sender, EventArgs e)
        {
            if (updatingMonthControls)
                return;

            currentMonth = lunarMonthCalendar.SelectedMonth.Month;
            currentYear = lunarMonthCalendar.SelectedMonth.Year;
            MonthCalendar_FillValues();
        }

        private void YearTextBox_Validating(object? sender, CancelEventArgs e)
        {
            ValidateYear(yearTextBox, 1, 9999, e);
        }

        private void YearTextBox_Validated(object? sender, EventArgs e)
        {
            if (YearInput.TryParseYear(yearTextBox.Text, 1, 9999, out int year) && year != currentYear)
                lunarMonthCalendar.SelectedMonth = new DateTime(year, currentMonth, 1);
        }

        private void MonthComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (updatingMonthControls || monthComboBox.SelectedIndex == -1)
                return;

            lunarMonthCalendar.SelectedMonth = new DateTime(currentYear, int.Parse(monthComboBox.Text), 1);
        }

        private void PreviousMonthButton_Click(object? sender, EventArgs e)
        {
            DateTime month = new DateTime(currentYear, currentMonth, 1);
            if (month > DateTime.MinValue.Date)
                lunarMonthCalendar.SelectedMonth = month.AddMonths(-1);
        }

        private void NextMonthButton_Click(object? sender, EventArgs e)
        {
            DateTime month = new DateTime(currentYear, currentMonth, 1);
            if (month < new DateTime(9999, 12, 1))
                lunarMonthCalendar.SelectedMonth = month.AddMonths(1);
        }

        private void ThisMonthButton_Click(object? sender, EventArgs e)
        {
            DateTime today = DateTime.Today;
            if (lunarMonthCalendar.SelectedMonth == today)
                MonthCalendar_FillValues();
            lunarMonthCalendar.SelectedMonth = today;
        }
    }
}
