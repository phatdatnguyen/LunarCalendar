using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using LunarCalendar.Events;

namespace LunarCalendar
{
    public partial class DateEntry : UserControl
    {
        #region Contructor
        public DateEntry()
        {
            InitializeComponent();

            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.DoubleBuffer, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.ResizeRedraw, true);
            lblSolarDate.TextAlign = lblLunarDate.TextAlign = ContentAlignment.MiddleCenter;
            Resize += (_, _) => PositionDates();
            PositionDates();
            lblSolarDate.DoubleClick += (_, e) => OnDoubleClick(e);
            lblLunarDate.DoubleClick += (_, e) => OnDoubleClick(e);
        }
        #endregion

        internal DateOnly? Date { get; private set; }
        private Color[] markers = [];

        // Keep the main number and the complete marker row on the same axis.
        private void PositionDates()
        {
            int available = Math.Max(0, Height - 12);
            int solarHeight = (int)Math.Round(available * 0.59);
            int lunarHeight = available - solarHeight;
            lblSolarDate.SetBounds(0, 0, Width, solarHeight);
            int lunarWidth = Width / 2;
            lblLunarDate.SetBounds(Width - lunarWidth, solarHeight, lunarWidth, lunarHeight);
        }

        internal void SetTextStyles(Font solar, Font lunar, Color solarColor, Color lunarColor)
        {
            lblSolarDate.Font = solar;
            lblLunarDate.Font = lunar;
            lblSolarDate.ForeColor = solarColor;
            lblLunarDate.ForeColor = lunarColor;
            PositionDates();
        }

        internal void ShowEvents(DateOnly? date, IReadOnlyList<CalendarEvent> entries)
        {
            Date = date;
            markers = entries.Take(4).Select(item => ColorTranslator.FromHtml(item.Color)).ToArray();
            if (entries.Count > 0)
                ToolTip += "\nSự kiện:\n" + string.Join("\n", entries.Select(item =>
                    $"    • {item.Title} ({EventText.CalendarName(item.Calendar)})"));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (markers.Length == 0) return;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int y = Height - 12;
            int left = (ClientSize.Width - (8 + (markers.Length - 1) * 11)) / 2;
            for (int i = 0; i < Math.Min(markers.Length, 3); i++)
            {
                using var brush = new SolidBrush(markers[i]);
                e.Graphics.FillEllipse(brush, left + i * 11, y, 8, 8);
                e.Graphics.DrawEllipse(Pens.DimGray, left + i * 11, y, 8, 8);
            }
            if (markers.Length > 3)
            {
                e.Graphics.DrawLine(Pens.DimGray, left + 33, y + 4, left + 41, y + 4);
                e.Graphics.DrawLine(Pens.DimGray, left + 37, y, left + 37, y + 8);
            }
        }

        #region Properties
        [Description("Ngày dương lịch"),
        Category("Behavior"),
        Browsable(true),
        DefaultValue(11)]
        public int SolarDate
        {
            get { return int.Parse(lblSolarDate.Text); }
            set { lblSolarDate.Text = value.ToString(); }
        }

        [Description("Ngày âm lịch"),
        Category("Behavior"),
        Browsable(true),
        DefaultValue(11)]
        public int LunarDate
        {
            get { return int.Parse(lblLunarDate.Text); }
            set { lblLunarDate.Text = value.ToString(); }
        }

        [Description("Tool tip"),
        Category("Behavior"),
        Browsable(true),
        DefaultValue("")]
        public string ToolTip
        {
            get { return toolTip1.GetToolTip(lblSolarDate) ?? string.Empty; }
            set
            {
                toolTip1.SetToolTip(this, value);
                toolTip1.SetToolTip(lblSolarDate, value);
                toolTip1.SetToolTip(lblLunarDate, value);
            }
        }
        #endregion
    }

    // Center single-line numbers even if a font's line spacing exceeds its digit height.
    internal sealed class DateNumberLabel : Label
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
