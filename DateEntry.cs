using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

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
        }
        #endregion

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
}
