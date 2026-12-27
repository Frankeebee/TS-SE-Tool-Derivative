/*
   Copyright 2016-2022 LIPtoH <liptoh.codebase@gmail.com>

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool
{
    public partial class FormMain
    {
        // 列表统一使用 Segoe UI；中文由系统字体回退到微软雅黑，常规字重保持清晰。
        internal static readonly Font CompanyUiFont = new Font("Segoe UI", 9f, FontStyle.Regular);
        private static readonly Font CompanyUiBoldFont = new Font("Segoe UI", 9f, FontStyle.Bold);

        internal const int CompanyListRowHeight = 48;

        private TabPage tabPagePhotoPoints;
        private TableLayoutPanel tableLayoutPanelCompanyBottomDataPhotoPoints;
        private Panel panelPhotoPoints;
        private Label labelUserCompanyPhotoPoints;
        private Label labelUserCompanyPhotoPointsCurrent;
        private Label labelUserCompanyPhotoPointsDelimetry;
        private Label labelUserCompanyPhotoPointsTotal;
        private ListBox listBoxPhotoPoints;
        private TableLayoutPanel tableLayoutPanelPhotoPoints;
        private Button buttonUserCompanyPhotoPointsUnlock;
        private Button buttonUserCompanyPhotoPointsCancel;
        private Button buttonUserCompanyPhotoPointsSelectAll;
        private Button buttonUserCompanyPhotoPointsUnSelectAll;

        internal enum CompanyListIconKind
        {
            OrangeCircle,
            GrayCircle,
            GreenCircle,
            PlayerStar
        }

        internal static void ConfigureCompanyListGraphics(Graphics _graphics)
        {
            _graphics.SmoothingMode = SmoothingMode.AntiAlias;
            _graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            _graphics.CompositingQuality = CompositingQuality.HighQuality;
            _graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            _graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        internal static void DrawCompanyListIcon(Graphics _graphics, RectangleF _bounds, CompanyListIconKind _kind)
        {
            if (_bounds.Width <= 0f || _bounds.Height <= 0f)
                return;

            if (_kind == CompanyListIconKind.PlayerStar)
            {
                DrawCompanyPlayerStar(_graphics, _bounds);
                return;
            }

            Color top, bottom, border;

            switch (_kind)
            {
                case CompanyListIconKind.GrayCircle:
                    top = Color.FromArgb(214, 214, 214);
                    bottom = Color.FromArgb(145, 145, 145);
                    border = Color.FromArgb(150, 150, 150);
                    break;
                case CompanyListIconKind.GreenCircle:
                    top = Color.FromArgb(203, 243, 126);
                    bottom = Color.FromArgb(98, 174, 48);
                    border = Color.FromArgb(82, 148, 43);
                    break;
                default:
                    top = Color.FromArgb(255, 206, 110);
                    bottom = Color.FromArgb(255, 152, 20);
                    border = Color.FromArgb(210, 130, 15);
                    break;
            }

            // 描边收在图标边界内，且随图标尺寸同步加粗，16px 与 32px 都保持清晰。
            RectangleF circleBounds = new RectangleF(
                _bounds.X + 0.5f,
                _bounds.Y + 0.5f,
                Math.Max(0f, _bounds.Width - 1f),
                Math.Max(0f, _bounds.Height - 1f));

            using (LinearGradientBrush fill = new LinearGradientBrush(circleBounds, top, bottom, LinearGradientMode.Vertical))
                _graphics.FillEllipse(fill, circleBounds);

            float borderWidth = Math.Max(1f, Math.Min(_bounds.Width, _bounds.Height) / 24f);
            using (Pen pen = new Pen(border, borderWidth))
                _graphics.DrawEllipse(pen, circleBounds);
        }

        private static void DrawCompanyPlayerStar(Graphics _graphics, RectangleF _bounds)
        {
            float side = Math.Min(_bounds.Width, _bounds.Height);
            float centerX = _bounds.X + _bounds.Width / 2f;
            float centerY = _bounds.Y + _bounds.Height / 2f;
            float outerRadius = side * 0.46f;
            float innerRadius = outerRadius * 0.44f;

            PointF[] points = new PointF[10];
            for (int i = 0; i < points.Length; i++)
            {
                double angle = (-90d + i * 36d) * Math.PI / 180d;
                float radius = i % 2 == 0 ? outerRadius : innerRadius;
                points[i] = new PointF(
                    centerX + (float)(Math.Cos(angle) * radius),
                    centerY + (float)(Math.Sin(angle) * radius));
            }

            using (GraphicsPath starPath = new GraphicsPath(FillMode.Winding))
            {
                starPath.AddPolygon(points);

                RectangleF gradientBounds = new RectangleF(
                    _bounds.X,
                    _bounds.Y + side * 0.08f,
                    _bounds.Width,
                    side * 0.84f);

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    gradientBounds,
                    Color.FromArgb(255, 226, 134),
                    Color.FromArgb(236, 139, 18),
                    LinearGradientMode.Vertical))
                    _graphics.FillPath(fill, starPath);

                float borderWidth = Math.Max(1f, side / 26f);
                using (Pen pen = new Pen(Color.FromArgb(177, 104, 8), borderWidth))
                {
                    pen.LineJoin = LineJoin.Miter;
                    _graphics.DrawPath(pen, starPath);
                }
            }
        }

        private void CreateCompanyPanelControls()
        {
            // 齿轮按钮仅显示图标；标记 IconOnly 可防止语言切换回写“管理”文本。
            buttonUserCompanyGaragesManage.Tag = IconOnlyControlTag;
            buttonUserCompanyGaragesManage.Text = "";
            buttonUserCompanyGaragesManage.BackgroundImage = CustomizeImg;
            buttonUserCompanyGaragesManage.BackgroundImageLayout = ImageLayout.Center;

            // 固定行高，避免滚动时重复 MeasureItem，配合窗体合成绘制减少闪烁。
            listBoxDealerCities.DrawMode = DrawMode.OwnerDrawFixed;
            listBoxDealerCities.ItemHeight = DealerRowHeight;

            CreatePhotoPointsTab();
        }

        private void CreatePhotoPointsTab()
        {
            tabPagePhotoPoints = new TabPage();
            tableLayoutPanelCompanyBottomDataPhotoPoints = new TableLayoutPanel();
            listBoxPhotoPoints = new ListBox();
            tableLayoutPanelPhotoPoints = new TableLayoutPanel();
            buttonUserCompanyPhotoPointsUnlock = new Button();
            buttonUserCompanyPhotoPointsCancel = new Button();
            buttonUserCompanyPhotoPointsSelectAll = new Button();
            buttonUserCompanyPhotoPointsUnSelectAll = new Button();
            panelPhotoPoints = new Panel();
            labelUserCompanyPhotoPoints = new Label();
            labelUserCompanyPhotoPointsCurrent = new Label();
            labelUserCompanyPhotoPointsDelimetry = new Label();
            labelUserCompanyPhotoPointsTotal = new Label();

            tabPagePhotoPoints.SuspendLayout();
            tableLayoutPanelCompanyBottomDataPhotoPoints.SuspendLayout();
            tableLayoutPanelPhotoPoints.SuspendLayout();
            panelPhotoPoints.SuspendLayout();

            // tabPagePhotoPoints
            tabPagePhotoPoints.Controls.Add(tableLayoutPanelCompanyBottomDataPhotoPoints);
            tabPagePhotoPoints.Location = new Point(4, 22);
            tabPagePhotoPoints.Name = "tabPagePhotoPoints";
            tabPagePhotoPoints.Padding = new Padding(3);
            tabPagePhotoPoints.Size = new Size(550, 399);
            tabPagePhotoPoints.TabIndex = 3;
            tabPagePhotoPoints.Text = "Photo Trophies";
            tabPagePhotoPoints.UseVisualStyleBackColor = true;
            tabPagePhotoPoints.Enter += new EventHandler(this.tabPagePhotoPoints_Enter);
            tabControlCompanyBottomData.SelectedIndexChanged += new EventHandler(this.tabControlCompanyBottomData_SelectedIndexChanged);
            // 主标签页（Profile/Company/Truck…）切换残影：主 TabControl 同样开双缓冲。
            EnableDoubleBuffered(tabControlMain);
            EnableDoubleBuffered(tabControlCompanyBottomData);

            // tableLayoutPanelCompanyBottomDataPhotoPoints
            tableLayoutPanelCompanyBottomDataPhotoPoints.ColumnCount = 1;
            tableLayoutPanelCompanyBottomDataPhotoPoints.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableLayoutPanelCompanyBottomDataPhotoPoints.Controls.Add(listBoxPhotoPoints, 0, 1);
            tableLayoutPanelCompanyBottomDataPhotoPoints.Controls.Add(tableLayoutPanelPhotoPoints, 0, 2);
            tableLayoutPanelCompanyBottomDataPhotoPoints.Controls.Add(panelPhotoPoints, 0, 0);
            tableLayoutPanelCompanyBottomDataPhotoPoints.Dock = DockStyle.Fill;
            tableLayoutPanelCompanyBottomDataPhotoPoints.Location = new Point(3, 3);
            tableLayoutPanelCompanyBottomDataPhotoPoints.Margin = new Padding(0);
            tableLayoutPanelCompanyBottomDataPhotoPoints.Name = "tableLayoutPanelCompanyBottomDataPhotoPoints";
            tableLayoutPanelCompanyBottomDataPhotoPoints.RowCount = 3;
            tableLayoutPanelCompanyBottomDataPhotoPoints.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            tableLayoutPanelCompanyBottomDataPhotoPoints.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tableLayoutPanelCompanyBottomDataPhotoPoints.RowStyles.Add(new RowStyle(SizeType.Absolute, 72F));
            tableLayoutPanelCompanyBottomDataPhotoPoints.Size = new Size(544, 393);
            tableLayoutPanelCompanyBottomDataPhotoPoints.TabIndex = 31;

            // listBoxPhotoPoints
            listBoxPhotoPoints.Dock = DockStyle.Fill;
            listBoxPhotoPoints.DrawMode = DrawMode.OwnerDrawVariable;
            listBoxPhotoPoints.Font = new Font("Microsoft Sans Serif", 2F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(204)));
            listBoxPhotoPoints.FormattingEnabled = true;
            listBoxPhotoPoints.ItemHeight = 4;
            listBoxPhotoPoints.Location = new Point(3, 43);
            listBoxPhotoPoints.Name = "listBoxPhotoPoints";
            listBoxPhotoPoints.SelectionMode = SelectionMode.MultiSimple;
            listBoxPhotoPoints.Size = new Size(538, 275);
            listBoxPhotoPoints.TabIndex = 19;
            listBoxPhotoPoints.DrawItem += new DrawItemEventHandler(this.listBoxPhotoPoints_DrawItem);
            listBoxPhotoPoints.MeasureItem += new MeasureItemEventHandler(this.listBoxPhotoPoints_MeasureItem);

            // tableLayoutPanelPhotoPoints
            tableLayoutPanelPhotoPoints.ColumnCount = 3;
            tableLayoutPanelPhotoPoints.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tableLayoutPanelPhotoPoints.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tableLayoutPanelPhotoPoints.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90F));
            tableLayoutPanelPhotoPoints.Controls.Add(buttonUserCompanyPhotoPointsUnlock, 0, 0);
            tableLayoutPanelPhotoPoints.Controls.Add(buttonUserCompanyPhotoPointsCancel, 1, 0);
            tableLayoutPanelPhotoPoints.Controls.Add(buttonUserCompanyPhotoPointsSelectAll, 2, 0);
            tableLayoutPanelPhotoPoints.Controls.Add(buttonUserCompanyPhotoPointsUnSelectAll, 2, 1);
            tableLayoutPanelPhotoPoints.Dock = DockStyle.Fill;
            tableLayoutPanelPhotoPoints.Location = new Point(0, 321);
            tableLayoutPanelPhotoPoints.Margin = new Padding(0);
            tableLayoutPanelPhotoPoints.Name = "tableLayoutPanelPhotoPoints";
            tableLayoutPanelPhotoPoints.RowCount = 2;
            tableLayoutPanelPhotoPoints.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanelPhotoPoints.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableLayoutPanelPhotoPoints.Size = new Size(544, 72);
            tableLayoutPanelPhotoPoints.TabIndex = 21;

            // buttonUserCompanyPhotoPointsUnlock
            buttonUserCompanyPhotoPointsUnlock.Dock = DockStyle.Fill;
            buttonUserCompanyPhotoPointsUnlock.Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(204)));
            buttonUserCompanyPhotoPointsUnlock.Location = new Point(3, 3);
            buttonUserCompanyPhotoPointsUnlock.Name = "buttonUserCompanyPhotoPointsUnlock";
            tableLayoutPanelPhotoPoints.SetRowSpan(buttonUserCompanyPhotoPointsUnlock, 2);
            buttonUserCompanyPhotoPointsUnlock.Size = new Size(221, 66);
            buttonUserCompanyPhotoPointsUnlock.TabIndex = 26;
            buttonUserCompanyPhotoPointsUnlock.Text = "Unlock";
            buttonUserCompanyPhotoPointsUnlock.UseVisualStyleBackColor = true;
            buttonUserCompanyPhotoPointsUnlock.Click += new EventHandler(this.buttonPhotoPointsUnlock_Click);

            // buttonUserCompanyPhotoPointsCancel
            buttonUserCompanyPhotoPointsCancel.Dock = DockStyle.Fill;
            buttonUserCompanyPhotoPointsCancel.Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(204)));
            buttonUserCompanyPhotoPointsCancel.Location = new Point(230, 3);
            buttonUserCompanyPhotoPointsCancel.Name = "buttonUserCompanyPhotoPointsCancel";
            tableLayoutPanelPhotoPoints.SetRowSpan(buttonUserCompanyPhotoPointsCancel, 2);
            buttonUserCompanyPhotoPointsCancel.Size = new Size(221, 66);
            buttonUserCompanyPhotoPointsCancel.TabIndex = 27;
            buttonUserCompanyPhotoPointsCancel.Text = "Cancel unlock";
            buttonUserCompanyPhotoPointsCancel.UseVisualStyleBackColor = true;
            buttonUserCompanyPhotoPointsCancel.Click += new EventHandler(this.buttonPhotoPointsCancel_Click);

            // buttonUserCompanyPhotoPointsSelectAll
            buttonUserCompanyPhotoPointsSelectAll.Dock = DockStyle.Fill;
            buttonUserCompanyPhotoPointsSelectAll.Location = new Point(457, 3);
            buttonUserCompanyPhotoPointsSelectAll.Name = "buttonUserCompanyPhotoPointsSelectAll";
            buttonUserCompanyPhotoPointsSelectAll.Size = new Size(84, 30);
            buttonUserCompanyPhotoPointsSelectAll.TabIndex = 28;
            buttonUserCompanyPhotoPointsSelectAll.Text = "Select All";
            buttonUserCompanyPhotoPointsSelectAll.UseVisualStyleBackColor = true;
            buttonUserCompanyPhotoPointsSelectAll.Click += new EventHandler(this.buttonUserCompanyPhotoPointsSelectAll_Click);

            // buttonUserCompanyPhotoPointsUnSelectAll
            buttonUserCompanyPhotoPointsUnSelectAll.Dock = DockStyle.Fill;
            buttonUserCompanyPhotoPointsUnSelectAll.Location = new Point(457, 39);
            buttonUserCompanyPhotoPointsUnSelectAll.Name = "buttonUserCompanyPhotoPointsUnSelectAll";
            buttonUserCompanyPhotoPointsUnSelectAll.Size = new Size(84, 30);
            buttonUserCompanyPhotoPointsUnSelectAll.TabIndex = 29;
            buttonUserCompanyPhotoPointsUnSelectAll.Text = "Unselect All";
            buttonUserCompanyPhotoPointsUnSelectAll.UseVisualStyleBackColor = true;
            buttonUserCompanyPhotoPointsUnSelectAll.Click += new EventHandler(this.buttonUserCompanyPhotoPointsUnSelectAll_Click);

            // panelPhotoPoints
            panelPhotoPoints.Controls.Add(labelUserCompanyPhotoPointsTotal);
            panelPhotoPoints.Controls.Add(labelUserCompanyPhotoPointsDelimetry);
            panelPhotoPoints.Controls.Add(labelUserCompanyPhotoPointsCurrent);
            panelPhotoPoints.Controls.Add(labelUserCompanyPhotoPoints);
            panelPhotoPoints.Dock = DockStyle.Fill;
            panelPhotoPoints.Location = new Point(0, 0);
            panelPhotoPoints.Margin = new Padding(0);
            panelPhotoPoints.Name = "panelPhotoPoints";
            panelPhotoPoints.Size = new Size(544, 40);
            panelPhotoPoints.TabIndex = 24;

            // labelUserCompanyPhotoPointsTotal
            labelUserCompanyPhotoPointsTotal.Anchor = AnchorStyles.Right;
            labelUserCompanyPhotoPointsTotal.AutoSize = true;
            labelUserCompanyPhotoPointsTotal.Location = new Point(506, 14);
            labelUserCompanyPhotoPointsTotal.Name = "labelUserCompanyPhotoPointsTotal";
            labelUserCompanyPhotoPointsTotal.Size = new Size(25, 13);
            labelUserCompanyPhotoPointsTotal.TabIndex = 23;
            labelUserCompanyPhotoPointsTotal.Text = "000";
            labelUserCompanyPhotoPointsTotal.TextAlign = ContentAlignment.MiddleCenter;

            // labelUserCompanyPhotoPointsDelimetry
            labelUserCompanyPhotoPointsDelimetry.Anchor = AnchorStyles.Right;
            labelUserCompanyPhotoPointsDelimetry.AutoSize = true;
            labelUserCompanyPhotoPointsDelimetry.Location = new Point(491, 14);
            labelUserCompanyPhotoPointsDelimetry.Name = "labelUserCompanyPhotoPointsDelimetry";
            labelUserCompanyPhotoPointsDelimetry.Size = new Size(9, 13);
            labelUserCompanyPhotoPointsDelimetry.TabIndex = 22;
            labelUserCompanyPhotoPointsDelimetry.Text = "|";

            // labelUserCompanyPhotoPointsCurrent
            labelUserCompanyPhotoPointsCurrent.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            labelUserCompanyPhotoPointsCurrent.Location = new Point(460, 14);
            labelUserCompanyPhotoPointsCurrent.Name = "labelUserCompanyPhotoPointsCurrent";
            labelUserCompanyPhotoPointsCurrent.Size = new Size(25, 13);
            labelUserCompanyPhotoPointsCurrent.TabIndex = 21;
            labelUserCompanyPhotoPointsCurrent.Text = "000";
            labelUserCompanyPhotoPointsCurrent.TextAlign = ContentAlignment.MiddleRight;

            // labelUserCompanyPhotoPoints
            labelUserCompanyPhotoPoints.Anchor = AnchorStyles.Left;
            labelUserCompanyPhotoPoints.AutoSize = true;
            labelUserCompanyPhotoPoints.Location = new Point(3, 14);
            labelUserCompanyPhotoPoints.Name = "labelUserCompanyPhotoPoints";
            labelUserCompanyPhotoPoints.Size = new Size(65, 13);
            labelUserCompanyPhotoPoints.TabIndex = 20;
            labelUserCompanyPhotoPoints.Text = "Photo Trophies";

            // 注意：TabPageCollection.Insert 在当前 WinForms 实现里只把页面挂到 Controls，
            // 不会进入 TabPages（表现为标签页不显示）。这里用“摘掉尾页再按顺序加回”的方式插入。
            int viewpointsIndex = tabControlCompanyBottomData.TabPages.IndexOf(tabPageViewpoints);

            if (viewpointsIndex >= 0 && viewpointsIndex + 1 < tabControlCompanyBottomData.TabPages.Count)
            {
                TabPage selectedPage = tabControlCompanyBottomData.SelectedTab;
                List<TabPage> tailPages = new List<TabPage>();

                for (int i = tabControlCompanyBottomData.TabPages.Count - 1; i > viewpointsIndex; i--)
                {
                    TabPage tailPage = tabControlCompanyBottomData.TabPages[i];
                    tailPages.Insert(0, tailPage);
                    tabControlCompanyBottomData.TabPages.RemoveAt(i);
                }

                tabControlCompanyBottomData.TabPages.Add(tabPagePhotoPoints);

                foreach (TabPage tailPage in tailPages)
                    tabControlCompanyBottomData.TabPages.Add(tailPage);

                if (selectedPage != null && tabControlCompanyBottomData.TabPages.Contains(selectedPage))
                    tabControlCompanyBottomData.SelectedTab = selectedPage;
            }
            else
            {
                tabControlCompanyBottomData.TabPages.Add(tabPagePhotoPoints);
            }

            panelPhotoPoints.ResumeLayout(false);
            panelPhotoPoints.PerformLayout();
            tableLayoutPanelPhotoPoints.ResumeLayout(false);
            tableLayoutPanelCompanyBottomDataPhotoPoints.ResumeLayout(false);
            tabPagePhotoPoints.ResumeLayout(false);
        }

        private void tableLayoutPanel2_EnabledChanged(object sender, EventArgs e)
        {
            ToggleVisualUserCompanyControls(tableLayoutPanelCompanyMain.Enabled);
        }

        private void ToggleVisualUserCompanyControls(bool _state)
        {
            Control tmpControl;

            string[] buttons = { "buttonUserCompanyGaragesManage" };
            Image[] images = { CustomizeImg };

            for (int i = 0; i < buttons.Count(); i++)
            {
                try
                {
                    tmpControl = tabControlMain.TabPages["tabPageCompany"].Controls.Find(buttons[i], true)[0];
                }
                catch
                {
                    break;
                }

                if (_state && tmpControl.Enabled)
                    tmpControl.BackgroundImage = images[i];
                else
                    tmpControl.BackgroundImage = Utilities.Graphics_TSSET.ConvertBitmapToGrayscale(images[i]);
            }
        }

        private void FillFormCompanyControls()
        {
            pictureBoxCompanyLogo.Image = Utilities.Graphics_TSSET.ddsImgLoader(@"img\" + GameType + @"\player_logo\" + MainSaveFileProfileData.Logo + ".dds", 94, 94).images[0];

            textBoxUserCompanyCompanyName.Text = MainSaveFileProfileData.CompanyName.Value;

            if (string.IsNullOrEmpty(MainSaveFileProfileData.CompanyName.Value))
            {
                if (IsCompanyNameRequired())
                    MessageBox.Show("公司名称不能为空", "TS SE Tool", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    // 名称只可能在允许为空的新档里为空，此情形记 info，不写错误日志。
                    Utilities.IO_Utilities.InfoLogWriter("Company name is empty in a fresh save (not yet named in game) - allowed by game rules.");
            }

            FillAccountMoneyTB();

            FillHQcities();

            FillVisitedCities(0);
            FillDealerCities(0);
            FillViewpoints(0);
            FillPhotoPoints(0);
            FillGaragesList(0);
            PopulateDriversList();
        }

        public void FillAccountMoneyTB()
        {
            decimal accountRate = (decimal)CurrencyDictConversion[Globals.CurrencyName];
            Int64 valueBefore = ((SaveNumber)Math.Floor(SiiNunitData.Bank.money_account.ClampToDecimal() * accountRate)).ClampToInt64();

            textBoxUserCompanyMoneyAccount.Text = String.Format(CultureInfo.CurrentCulture, "{0:N0}", valueBefore);

            this.ActiveControl = textBoxUserCompanyMoneyAccount;
            this.ActiveControl = null;
        }

        private void FillHQcities()
        {
            DataTable combDT = new DataTable();
            DataColumn dc = new DataColumn("City", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("CityName", typeof(string));
            combDT.Columns.Add(dc);


            foreach (Garages garage in from x in GaragesList where x.GarageStatus != 0 && !x.IgnoreStatus select x)
            {
                combDT.Rows.Add(garage.GarageName, garage.GarageNameTranslated);
            }

            combDT.DefaultView.Sort = "CityName ASC";
            comboBoxUserCompanyHQcity.SelectedIndexChanged -= comboBoxUserCompanyHQcity_SelectedIndexChanged;
            comboBoxUserCompanyHQcity.ValueMember = "City";
            comboBoxUserCompanyHQcity.DisplayMember = "CityName";
            comboBoxUserCompanyHQcity.BeginUpdate();
            comboBoxUserCompanyHQcity.DataSource = combDT;
            comboBoxUserCompanyHQcity.SelectedValue = SiiNunitData.Player.hq_city;
            comboBoxUserCompanyHQcity.EndUpdate();
            comboBoxUserCompanyHQcity.SelectedIndexChanged += comboBoxUserCompanyHQcity_SelectedIndexChanged;
        }

        private void comboBoxUserCompanyHQcity_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxUserCompanyHQcity.SelectedValue != null)
            {
                string prevHQ = SiiNunitData.Player.hq_city, newHQ = comboBoxUserCompanyHQcity.SelectedValue.ToString();

                Garages prevGarage = GaragesList.Where(x => x.GarageName == prevHQ).First(),
                        newGarage = GaragesList.Where(x => x.GarageName == newHQ).First();

                string playerDriver = SiiNunitData.Player.drivers[0];
                int prevSlotIdx = prevGarage.Drivers.IndexOf(playerDriver);

                string tmpDrvr = newGarage.Drivers[0],
                       tmpVhcl = newGarage.Vehicles[0];

                newGarage.Drivers[0] = prevGarage.Drivers[prevSlotIdx];
                newGarage.Vehicles[0] = prevGarage.Vehicles[prevSlotIdx];

                //Check for spare slots
                int spareSlots = -1;

                for (int i = 0; i < newGarage.Drivers.Count; i++)
                {
                    if (newGarage.Drivers[i] == newGarage.Vehicles[i])
                    {
                        spareSlots = i;
                        break;
                    }
                }

                if (spareSlots > -1)
                {
                    newGarage.Drivers[spareSlots] = tmpDrvr;
                    newGarage.Vehicles[spareSlots] = tmpVhcl;

                    prevGarage.Drivers[prevSlotIdx] = null;
                    prevGarage.Vehicles[prevSlotIdx] = null;
                }
                else
                {
                    prevGarage.Drivers[prevSlotIdx] = tmpDrvr;
                    prevGarage.Vehicles[prevSlotIdx] = tmpVhcl;
                }

                SiiNunitData.Player.hq_city = newHQ;

                FillGaragesList(listBoxGarages.TopIndex);
            }
        }

        private void textBoxUserCompanyCompanyName_TextChanged(object sender, EventArgs e)
        {
            if (textBoxUserCompanyCompanyName.Text.Length > 20)
            {
                textBoxUserCompanyCompanyName.Text = textBoxUserCompanyCompanyName.Text.Remove(20);
                textBoxUserCompanyCompanyName.Select(20, 0);
            }

            int txtLength = textBoxUserCompanyCompanyName.Text.Length;

            switch (txtLength)
            {
                case 0:
                    {
                        labelUserCompanyCompanyName.ForeColor = Color.Red;

                        labelCompanyNameSize.ForeColor = Color.Red;
                        labelCompanyNameSize.Font = new Font(labelCompanyNameSize.Font, FontStyle.Bold);

                        break;
                    }

                case 20:
                    {
                        labelUserCompanyCompanyName.ForeColor = Color.FromKnownColor(KnownColor.ControlText);

                        labelCompanyNameSize.ForeColor = Color.DarkGreen;
                        labelCompanyNameSize.Font = new Font(labelCompanyNameSize.Font, FontStyle.Bold);

                        break;
                    }

                default:
                    {
                        labelUserCompanyCompanyName.ForeColor = Color.FromKnownColor(KnownColor.ControlText);

                        labelCompanyNameSize.ForeColor = Color.FromKnownColor(KnownColor.ControlText);
                        labelCompanyNameSize.Font = new Font(labelCompanyNameSize.Font, FontStyle.Regular);

                        break;
                    }
            }

            labelCompanyNameSize.Text = textBoxUserCompanyCompanyName.Text.Length.ToString() + " / 20";

            if (textBoxUserCompanyCompanyName.Text != MainSaveFileProfileData.CompanyName.Value)
            {
                MainSaveFileProfileData.isEdited = true;
                MainSaveFileProfileData.CompanyName = new Save.DataFormat.SCS_String(textBoxUserCompanyCompanyName.Text);
            }
        }

        /// <summary>
        /// 公司名为空是否会使存档无效；仅在无交付记录或仅一条且无进行中任务时允许。
        /// </summary>
        private bool IsCompanyNameRequired()
        {
            if (SiiNunitData == null || SiiNunitData.Player == null || SiiNunitData.Economy == null)
                return false;

            bool hasActiveJob = !string.IsNullOrEmpty(SiiNunitData.Player.current_job) &&
                                SiiNunitData.Player.current_job != "null";

            int deliveryCount = 0;
            string logKey = SiiNunitData.Economy.delivery_log;
            if (!string.IsNullOrEmpty(logKey) && SiiNunitData.SiiNitems.ContainsKey(logKey))
            {
                Delivery_log log = SiiNunitData.SiiNitems[logKey] as Delivery_log;
                if (log != null)
                    deliveryCount = log.entries.Count;
            }

            bool emptyAllowed = (deliveryCount == 0) || (deliveryCount == 1 && !hasActiveJob);
            return !emptyAllowed;
        }

        private void textBoxUserCompanyCompanyName_Validating(object sender, CancelEventArgs e)
        {
            TextBox txtbx = sender as TextBox;

            if (txtbx == null || txtbx.ReadOnly || txtbx.TextLength > 0)
                return;

            // 该存档必须填名称：提示后留住焦点，不写日志。
            if (IsCompanyNameRequired())
            {
                MessageBox.Show("公司名称不能为空", "TS SE Tool", MessageBoxButtons.OK, MessageBoxIcon.Information);
                e.Cancel = true;
            }
        }

        private void textBoxUserCompanyMoneyAccount_Enter(object sender, EventArgs e)
        {
            decimal accountRate = (decimal)CurrencyDictConversion[Globals.CurrencyName];
            Int64 valueBefore = ((SaveNumber)Math.Floor(SiiNunitData.Bank.money_account.ClampToDecimal() * accountRate)).ClampToInt64();

            textBoxUserCompanyMoneyAccount.Text = String.Format(CultureInfo.CurrentCulture, "{0:N0}", valueBefore);

            textBoxUserCompanyMoneyAccount.KeyPress += textBoxMoneyAccount_KeyPress;
            textBoxUserCompanyMoneyAccount.TextChanged += textBoxMoneyAccount_TextChanged;

            MoneyAccountEntered = true;
        }

        bool MoneyAccountEntered = false;

        private void textBoxUserCompanyMoneyAccount_MouseClick(object sender, MouseEventArgs e)
        {
            if (MoneyAccountEntered)
            {
                int selbefore = textBoxUserCompanyMoneyAccount.SelectionStart;

                // 空文本无字符可测，光标置 0。
                if (textBoxUserCompanyMoneyAccount.TextLength > 0)
                {
                    var charIndex = textBoxUserCompanyMoneyAccount.GetCharIndexFromPosition(e.Location);
                    var charPosition = textBoxUserCompanyMoneyAccount.GetPositionFromCharIndex(charIndex);

                    string charChar = textBoxUserCompanyMoneyAccount.Text[charIndex].ToString();

                    Graphics g = Graphics.FromImage(new Bitmap(1, 1));
                    var charSize = g.MeasureString(charChar, textBoxUserCompanyMoneyAccount.Font);

                    if (e.Location.X > charPosition.X + charSize.Width) selbefore++;
                }

                string newtext = "";

                if (CurrencyDictFormat[Globals.CurrencyName][0] != "")
                    newtext += CurrencyDictFormat[Globals.CurrencyName][0] + "-";

                newtext += CurrencyDictFormat[Globals.CurrencyName][1];

                // 光标位置不能为负；账户值可为负（透支）。
                textBoxUserCompanyMoneyAccount.SelectionStart = Math.Max(0, selbefore - newtext.Length);

                MoneyAccountEntered = false;
            }
        }

        private void textBoxUserCompanyMoneyAccount_Validating(object sender, CancelEventArgs e)
        {

        }

        private void textBoxUserCompanyMoneyAccount_Leave(object sender, EventArgs e)
        {
            textBoxUserCompanyMoneyAccount.KeyPress -= textBoxMoneyAccount_KeyPress;
            textBoxUserCompanyMoneyAccount.TextChanged -= textBoxMoneyAccount_TextChanged;

            if (!Int64.TryParse(textBoxUserCompanyMoneyAccount.Text, NumberStyles.AllowThousands | NumberStyles.AllowLeadingSign, CultureInfo.CurrentCulture, out long newValue))
                return;

            decimal accountRate = (decimal)CurrencyDictConversion[Globals.CurrencyName];
            if (accountRate == 0) return;
            SiiNunitData.Bank.money_account = Math.Round(newValue / accountRate, 0, MidpointRounding.AwayFromZero);

            //[sign1] - [sign2] 1.234,- [sign3]
            string newtext = "";
            if (CurrencyDictFormat[Globals.CurrencyName][0] != "")
                newtext += CurrencyDictFormat[Globals.CurrencyName][0] + "-";

            newtext += CurrencyDictFormat[Globals.CurrencyName][1] + String.Format(CultureInfo.CurrentCulture, "{0:N0}", newValue) + ",-" + CurrencyDictFormat[Globals.CurrencyName][2];

            textBoxUserCompanyMoneyAccount.Text = newtext;
        }

        private void textBoxMoneyAccount_KeyPress(object sender, KeyPressEventArgs e)
        {
            TextBox textBoxAccountMoney = sender as TextBox;

            if (!string.IsNullOrEmpty(textBoxAccountMoney.Text))
            {
                if (!Char.IsDigit(e.KeyChar))
                {
                    if (e.KeyChar == (char)Keys.Enter)
                    {
                        this.ActiveControl = null;
                        return;
                    }

                    if (e.KeyChar == (char)Keys.Back || e.KeyChar == (char)Keys.Delete || e.KeyChar == (char)'-')
                    {
                        return;
                    }

                    e.Handled = true;
                }
            }
        }

        private void textBoxMoneyAccount_TextChanged(object sender, EventArgs e)
        {
            TextBox textBoxAccountMoney = sender as TextBox;

            // 按光标前的数字位数重定位光标，千分位格式化后插入点不跑偏。
            if (string.IsNullOrEmpty(textBoxAccountMoney.Text))
                return;

            int selectionStart = textBoxAccountMoney.SelectionStart;
            int digitsBeforeCursor = textBoxAccountMoney.Text.Substring(0, selectionStart).Count(Char.IsDigit);

            string onlyDigits = textBoxAccountMoney.Text;
            if (!Int64.TryParse(onlyDigits, NumberStyles.AllowThousands | NumberStyles.AllowLeadingSign, CultureInfo.CurrentCulture, out long valueBefore))
            {
                if (!onlyDigits.Any(Char.IsDigit))
                    return;

                valueBefore = 0;
            }

            string newtext = String.Format(CultureInfo.CurrentCulture, "{0:N0}", valueBefore);

            textBoxUserCompanyMoneyAccount.TextChanged -= textBoxMoneyAccount_TextChanged;
            textBoxAccountMoney.Text = newtext;
            textBoxUserCompanyMoneyAccount.TextChanged += textBoxMoneyAccount_TextChanged;

            int newSelection = 0;
            while (newSelection < newtext.Length && digitsBeforeCursor > 0)
            {
                if (Char.IsDigit(newtext[newSelection]))
                    digitsBeforeCursor--;
                newSelection++;
            }

            textBoxAccountMoney.SelectionStart = newSelection;
        }

        //Visited cities
        public void FillVisitedCities(int _vindex)
        {
            listBoxVisitedCities.BeginUpdate();
            listBoxVisitedCities.Items.Clear();

            if (CitiesList.Count <= 0)
            {
                labelUserCompanyVisitedCitiesCurrent.Text = "0";
                labelUserCompanyVisitedCitiesTotal.Text = "0";
                listBoxVisitedCities.EndUpdate();
                return;
            }

            int vicited = 0;
            foreach (City vc in from x in CitiesList where !x.Disabled select x)
            {
                if (vc.Visited)
                    vicited++;

                listBoxVisitedCities.Items.Add(vc);
            }

            listBoxVisitedCities.TopIndex = _vindex;
            listBoxVisitedCities.EndUpdate();

            labelUserCompanyVisitedCitiesCurrent.Text = vicited.ToString();
            labelUserCompanyVisitedCitiesTotal.Text = listBoxVisitedCities.Items.Count.ToString();
        }

        private int VisitedCitiesItemMargin = 3;
        private const float VisitedCitiesPictureHeight = 32;

        private void listBoxVisitedCities_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            e.ItemHeight = CompanyListRowHeight;
        }

        private void listBoxVisitedCities_DrawItem(object sender, DrawItemEventArgs e)
        {
            ListBox lst = sender as ListBox;

            City vc = (City)lst.Items[e.Index];

            string txt = "",
                   countryName = CitiesList.Find(xc => xc.CityName == vc.CityName).Country;

            StringFormat format = new StringFormat();

            Brush br;
            Font RegularFont = CompanyUiFont;

            float x, y;
            RectangleF layout_rect;

            SizeF itemSize;

            e.DrawBackground();

            if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
                br = SystemBrushes.HighlightText;
            else
                br = new SolidBrush(e.ForeColor);

            // Icon

            ConfigureCompanyListGraphics(e.Graphics);

            RectangleF iconRect = new RectangleF(
                e.Bounds.Left + VisitedCitiesItemMargin,
                e.Bounds.Top + (e.Bounds.Height - VisitedCitiesPictureHeight) / 2f,
                VisitedCitiesPictureHeight,
                VisitedCitiesPictureHeight);

            DrawCompanyListIcon(
                e.Graphics,
                iconRect,
                vc.Visited ? CompanyListIconKind.OrangeCircle : CompanyListIconKind.GrayCircle);


            // City
            txt = vc.CityNameTranslated;

            itemSize = e.Graphics.MeasureString(txt, RegularFont);

            x = e.Bounds.Left + VisitedCitiesPictureHeight + 3 * VisitedCitiesItemMargin;
            y = e.Bounds.Top + (e.Bounds.Bottom - e.Bounds.Top - itemSize.Height) / 2;

            layout_rect = new RectangleF(x, y, itemSize.Width, itemSize.Height);

            e.Graphics.DrawString(txt, RegularFont, br, layout_rect);

            // Country

            if (!string.IsNullOrEmpty(countryName))
            {
                txt = "[ ";

                if (CountriesDataList.ContainsKey(countryName))
                    txt += CountriesDataList[countryName].ShortName;
                else
                    txt += countryName.First();

                txt += " ]";
            }
            else
            {
                txt = "[ - - ]";
            }

            itemSize = e.Graphics.MeasureString(txt, RegularFont);

            x = e.Bounds.Right - itemSize.Width - GarageItemMargin;
            y = e.Bounds.Top + (e.Bounds.Bottom - e.Bounds.Top - itemSize.Height) / 2 + 1;

            layout_rect = new RectangleF(x, y, itemSize.Width, itemSize.Height);

            format.Alignment = StringAlignment.Far;

            e.Graphics.DrawString(txt, RegularFont, br, layout_rect, format);


            e.DrawFocusRectangle();
        }
        private void buttonCitiesVisit_Click(object sender, EventArgs e)
        {
            if (listBoxVisitedCities.SelectedItems.Count == 0)
            {
                foreach (City city in listBoxVisitedCities.Items)
                {
                    if (!city.Visited)
                        city.Visited = true;
                }
            }
            else
                foreach (City city in listBoxVisitedCities.SelectedItems)
                {
                    if (!city.Visited)
                        city.Visited = true;
                }


            FillVisitedCities(listBoxVisitedCities.TopIndex);
        }

        private void buttonCitiesUnVisit_Click(object sender, EventArgs e)
        {
            if (listBoxVisitedCities.SelectedItems.Count == 0)
            {
                foreach (City city in listBoxVisitedCities.Items)
                {
                    if (city.Visited)
                        city.Visited = false;
                }
            }
            else
                foreach (City city in listBoxVisitedCities.SelectedItems)
                {
                    if (city.Visited)
                        city.Visited = false;
                }

            FillVisitedCities(listBoxVisitedCities.TopIndex);
        }

        //Dealer cities
        public void FillDealerCities(int _vindex)
        {
            if (listBoxDealerCities == null)
                return;

            listBoxDealerCities.BeginUpdate();
            listBoxDealerCities.Items.Clear();

            if (DealerCitiesList == null || DealerCitiesList.Count == 0)
            {
                labelUserCompanyDealersCurrent.Text = "0";
                labelUserCompanyDealersTotal.Text = "0";
                listBoxDealerCities.EndUpdate();
                return;
            }

            int unlocked = 0;
            foreach (DealerCity dealer in DealerCitiesList)
            {
                if (dealer.Unlocked)
                    unlocked++;

                listBoxDealerCities.Items.Add(dealer);
            }

            if (_vindex >= 0 && _vindex < listBoxDealerCities.Items.Count)
                listBoxDealerCities.TopIndex = _vindex;
            listBoxDealerCities.EndUpdate();

            labelUserCompanyDealersCurrent.Text = unlocked.ToString();
            labelUserCompanyDealersTotal.Text = listBoxDealerCities.Items.Count.ToString();
        }

        private const int DealerRowHeight = CompanyListRowHeight;
        private const int DealerLogoWidth = 88;
        private const int DealerLogoHeight = 36;
        private const int DealerStatusDotSize = (int)VisitedCitiesPictureHeight;
        private const int DealerStatusDotGap = 8;

        private void listBoxDealerCities_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= listBoxDealerCities.Items.Count)
                return;

            ListBox lst = sender as ListBox;
            DealerCity dealer = (DealerCity)lst.Items[e.Index];

            e.DrawBackground();

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color textColor = selected ? SystemColors.HighlightText : e.ForeColor;
            Color statusColor = selected
                ? SystemColors.HighlightText
                : (dealer.Unlocked ? Color.FromArgb(196, 126, 24) : Color.FromArgb(110, 110, 110));

            Graphics g = e.Graphics;
            ConfigureCompanyListGraphics(g);

            // 与“已访问城市/司机/观光点”使用同样的 32px 状态圆点；
            // 图标变大后，品牌牌匾和文字整体右移，保持间距不挤压。
            float dotLeft = e.Bounds.Left + VisitedCitiesItemMargin;
            float dotTop = e.Bounds.Top + (e.Bounds.Height - DealerStatusDotSize) / 2f;
            RectangleF dotRect = new RectangleF(dotLeft, dotTop, DealerStatusDotSize, DealerStatusDotSize);
            DrawCompanyListIcon(
                g,
                dotRect,
                dealer.Unlocked ? CompanyListIconKind.OrangeCircle : CompanyListIconKind.GrayCircle);

            int logoX = (int)Math.Round(dotRect.Right) + DealerStatusDotGap;
            int logoY = e.Bounds.Top + (e.Bounds.Height - DealerLogoHeight) / 2;
            Rectangle logoRect = new Rectangle(logoX, logoY, DealerLogoWidth, DealerLogoHeight);
            using (GraphicsPath tilePath = CreateDealerRoundedRect(logoRect, 4))
            {
                using (SolidBrush tileBrush = new SolidBrush(Color.FromArgb(42, 52, 61)))
                    g.FillPath(tileBrush, tilePath);

                Image logo = null;
                if (DealerBrandImg != null && !string.IsNullOrEmpty(dealer.Brand))
                    DealerBrandImg.TryGetValue(dealer.Brand, out logo);

                if (logo != null)
                {
                    int destX = logoX + (DealerLogoWidth - logo.Width) / 2;
                    int destY = logoY + (DealerLogoHeight - logo.Height) / 2;
                    g.DrawImageUnscaled(logo, destX, destY);
                }
                else
                {
                    string brandText = string.IsNullOrEmpty(dealer.BrandName) ? dealer.Brand : dealer.BrandName;
                    using (Font brandFont = new Font(CompanyUiBoldFont.FontFamily, brandText.Length > 10 ? 7.5f : 9f, FontStyle.Bold))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                    using (SolidBrush brandBrush = new SolidBrush(Color.FromArgb(240, 243, 246)))
                        g.DrawString(brandText, brandFont, brandBrush, new RectangleF(logoRect.Left + 2, logoRect.Top, logoRect.Width - 4, logoRect.Height), sf);
                }
            }

            string countryTxt = string.IsNullOrEmpty(dealer.CountryCode) ? "[ - ]" : "[ " + dealer.CountryCode + " ]";
            SizeF countrySize = g.MeasureString(countryTxt, CompanyUiFont);
            float rightPad = 8f;
            float countryX = e.Bounds.Right - countrySize.Width - rightPad;
            float firstLineY = e.Bounds.Top + 6f;

            using (SolidBrush textBrush = new SolidBrush(textColor))
            using (SolidBrush statusBrush = new SolidBrush(statusColor))
            {
                g.DrawString(countryTxt, CompanyUiFont, textBrush, countryX, firstLineY);

                string cityTxt = !string.IsNullOrEmpty(dealer.CityNameTranslated)
                    ? dealer.CityNameTranslated
                    : (!string.IsNullOrEmpty(dealer.CityName) ? dealer.CityName : dealer.Token);
                float textX = logoRect.Right + 10f;
                float maxCityWidth = Math.Max(10f, countryX - textX - 8f);
                using (StringFormat cityFormat = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(cityTxt, CompanyUiFont, textBrush, new RectangleF(textX, firstLineY, maxCityWidth, CompanyUiFont.GetHeight(g) + 2f), cityFormat);

                string statusTxt = dealer.Unlocked
                    ? (HelpTranslateString("DealerUnlocked") ?? "Unlocked")
                    : (HelpTranslateString("DealerLocked") ?? "Locked");
                g.DrawString(statusTxt, CompanyUiFont, statusBrush, textX, e.Bounds.Top + 25f);
            }

            e.DrawFocusRectangle();
        }

        private static GraphicsPath CreateDealerRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void buttonUserCompanyDealersUnlock_Click(object sender, EventArgs e)
        {
            if (listBoxDealerCities.SelectedItems.Count == 0)
            {
                foreach (DealerCity dealer in listBoxDealerCities.Items)
                    dealer.Unlocked = true;
            }
            else
            {
                foreach (DealerCity dealer in listBoxDealerCities.SelectedItems)
                    dealer.Unlocked = true;
            }

            FillDealerCities(listBoxDealerCities.TopIndex);
        }

        private void buttonUserCompanyDealersLock_Click(object sender, EventArgs e)
        {
            if (listBoxDealerCities.SelectedItems.Count == 0)
            {
                foreach (DealerCity dealer in listBoxDealerCities.Items)
                    dealer.Unlocked = false;
            }
            else
            {
                foreach (DealerCity dealer in listBoxDealerCities.SelectedItems)
                    dealer.Unlocked = false;
            }

            FillDealerCities(listBoxDealerCities.TopIndex);
        }

        private void buttonUserCompanyDealersSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxDealerCities, true);
        }

        private void buttonUserCompanyDealersUnSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxDealerCities, false);
        }

        //Viewpoints
        public void FillViewpoints(int _vindex)
        {
            listBoxViewpoints.BeginUpdate();
            listBoxViewpoints.Items.Clear();

            if (ViewpointsList == null)
            {
                listBoxViewpoints.EndUpdate();
                labelUserCompanyViewpointsCurrent.Text = "0";
                labelUserCompanyViewpointsTotal.Text = "0";
                return;
            }

            int unlocked = 0;
            foreach (Viewpoint viewpoint in ViewpointsList)
            {
                if (viewpoint.Visited)
                    unlocked++;

                listBoxViewpoints.Items.Add(viewpoint);
            }

            listBoxViewpoints.TopIndex = _vindex;
            listBoxViewpoints.EndUpdate();

            labelUserCompanyViewpointsCurrent.Text = unlocked.ToString();
            labelUserCompanyViewpointsTotal.Text = listBoxViewpoints.Items.Count.ToString();
        }

        private void listBoxViewpoints_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            e.ItemHeight = CompanyListRowHeight;
        }

        private void listBoxViewpoints_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            ListBox lst = sender as ListBox;
            Viewpoint viewpoint = (Viewpoint)lst.Items[e.Index];

            StringFormat format = new StringFormat();
            Brush br;
            Font regularFont = CompanyUiFont;

            e.DrawBackground();

            if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
                br = SystemBrushes.HighlightText;
            else
                br = new SolidBrush(e.ForeColor);

            ConfigureCompanyListGraphics(e.Graphics);

            RectangleF iconRect = new RectangleF(
                e.Bounds.Left + VisitedCitiesItemMargin,
                e.Bounds.Top + (e.Bounds.Height - VisitedCitiesPictureHeight) / 2f,
                VisitedCitiesPictureHeight,
                VisitedCitiesPictureHeight);

            DrawCompanyListIcon(
                e.Graphics,
                iconRect,
                viewpoint.Visited ? CompanyListIconKind.OrangeCircle : CompanyListIconKind.GrayCircle);

            // 按界面语言选名字，空值回退另一列。
            bool chinese = IsSimplifiedChineseUI();
            string name = chinese ? viewpoint.Name : viewpoint.NameEn;
            if (string.IsNullOrEmpty(name))
                name = chinese ? viewpoint.NameEn : viewpoint.Name;

            SizeF itemSize = e.Graphics.MeasureString(name, regularFont);
            float x = e.Bounds.Left + VisitedCitiesPictureHeight + 3 * VisitedCitiesItemMargin;
            float y = e.Bounds.Top + (e.Bounds.Height - itemSize.Height) / 2;
            e.Graphics.DrawString(name, regularFont, br, new RectangleF(x, y, itemSize.Width, itemSize.Height));

            // 右侧国家标签按语言选；目录没有国家列时回退到地区 / DLC。
            string country = chinese ? viewpoint.Country : viewpoint.CountryEn;
            if (string.IsNullOrEmpty(country))
                country = chinese ? viewpoint.CountryEn : viewpoint.Country;
            string region = chinese ? viewpoint.Region : viewpoint.RegionEn;
            if (string.IsNullOrEmpty(region))
                region = chinese ? viewpoint.RegionEn : viewpoint.Region;
            string tag = !string.IsNullOrEmpty(country) ? country :
                (string.IsNullOrEmpty(region) ? viewpoint.Dlc : region);
            if (!string.IsNullOrEmpty(tag))
            {
                string txt = "[ " + tag + " ]";
                itemSize = e.Graphics.MeasureString(txt, regularFont);
                x = e.Bounds.Right - itemSize.Width - GarageItemMargin;
                y = e.Bounds.Top + (e.Bounds.Height - itemSize.Height) / 2 + 1;
                format.Alignment = StringAlignment.Far;
                e.Graphics.DrawString(txt, regularFont, br, new RectangleF(x, y, itemSize.Width, itemSize.Height), format);
            }

            e.DrawFocusRectangle();
        }

        private void buttonViewpointsUnlock_Click(object sender, EventArgs e)
        {
            if (listBoxViewpoints.SelectedItems.Count == 0)
            {
                foreach (Viewpoint viewpoint in listBoxViewpoints.Items)
                    viewpoint.Visited = true;
            }
            else
            {
                foreach (Viewpoint viewpoint in listBoxViewpoints.SelectedItems)
                    viewpoint.Visited = true;
            }

            FillViewpoints(listBoxViewpoints.TopIndex);
        }

        private void buttonViewpointsCancel_Click(object sender, EventArgs e)
        {
            if (listBoxViewpoints.SelectedItems.Count == 0)
            {
                foreach (Viewpoint viewpoint in listBoxViewpoints.Items)
                    viewpoint.Visited = false;
            }
            else
            {
                foreach (Viewpoint viewpoint in listBoxViewpoints.SelectedItems)
                    viewpoint.Visited = false;
            }

            FillViewpoints(listBoxViewpoints.TopIndex);
        }

        private void buttonUserCompanyViewpointsSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxViewpoints, true);
        }

        private void buttonUserCompanyViewpointsUnSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxViewpoints, false);
        }

        //Photo points
        public void FillPhotoPoints(int _vindex)
        {
            if (listBoxPhotoPoints == null)
                return;

            listBoxPhotoPoints.BeginUpdate();
            listBoxPhotoPoints.Items.Clear();

            if (PhotoPointsList == null)
            {
                listBoxPhotoPoints.EndUpdate();
                labelUserCompanyPhotoPointsCurrent.Text = "0";
                labelUserCompanyPhotoPointsTotal.Text = "0";
                SetPhotoPointsEditingEnabled(false);
                return;
            }

            int taken = 0;
            foreach (PhotoPoint photoPoint in PhotoPointsList)
            {
                if (photoPoint.Taken)
                    taken++;

                listBoxPhotoPoints.Items.Add(photoPoint);
            }

            listBoxPhotoPoints.TopIndex = _vindex;
            listBoxPhotoPoints.EndUpdate();

            labelUserCompanyPhotoPointsCurrent.Text = taken.ToString();
            labelUserCompanyPhotoPointsTotal.Text = listBoxPhotoPoints.Items.Count.ToString();
            SetPhotoPointsEditingEnabled(PhotoPointsList.Count > 0 && PhotoAlbum != null && PhotoAlbum.Editable);
        }

        private void SetPhotoPointsEditingEnabled(bool _enabled)
        {
            if (listBoxPhotoPoints != null)
                listBoxPhotoPoints.Enabled = _enabled;

            if (buttonUserCompanyPhotoPointsUnlock != null)
                buttonUserCompanyPhotoPointsUnlock.Enabled = _enabled;

            if (buttonUserCompanyPhotoPointsCancel != null)
                buttonUserCompanyPhotoPointsCancel.Enabled = _enabled;

            if (buttonUserCompanyPhotoPointsSelectAll != null)
                buttonUserCompanyPhotoPointsSelectAll.Enabled = _enabled;

            if (buttonUserCompanyPhotoPointsUnSelectAll != null)
                buttonUserCompanyPhotoPointsUnSelectAll.Enabled = _enabled;
        }

        // 进入拍照点标签页时检查游戏进程；游戏未完全退出时相册数据在游戏内存里，
        // 修改 landmarks.sii 后游戏不会重载，统计与画廊不会生效。
        // 提示确定后自动返回上一个标签页，避免用户被留在一个只会报警的页面上。
        private TabPage _photoPointsPreviousTab;

        private void tabPagePhotoPoints_Enter(object sender, EventArgs e)
        {
            if (!IsTruckGameProcessRunning())
                return;

            string caption = HelpTranslateString("PhotoPointsGameRunningCaption") ?? "Game is running";
            string text = HelpTranslateString("PhotoPointsGameRunningText") ??
                "Photo Trophy changes may not take effect while the game is running. Please exit the game completely and try again.";

            DialogResult result = MessageBox.Show(this, text, caption,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            if (result != DialogResult.OK)
                return;

            if (_photoPointsPreviousTab != null &&
                tabControlCompanyBottomData.TabPages.Contains(_photoPointsPreviousTab) &&
                tabControlCompanyBottomData.SelectedTab == tabPagePhotoPoints)
            {
                tabControlCompanyBottomData.SelectedTab = _photoPointsPreviousTab;
            }
        }

        private void tabControlCompanyBottomData_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 记录进入“纪念照”页之前的标签页，供提示确定后自动返回。
            if (tabControlCompanyBottomData.SelectedTab != tabPagePhotoPoints)
                _photoPointsPreviousTab = tabControlCompanyBottomData.SelectedTab;

            // 回到司机页时重载介绍所：切游戏/清存档会清空列表，面板自身不会恢复。
            if (tabControlCompanyBottomData.SelectedTab == tabPageDrivers)
                RefreshDriverAgencyViewOnShow();
        }

        // TabControl 默认不走双缓冲，切换标签页时内容区会出现残影；
        // 通过反射打开内部 DoubleBuffered，与 ListBox 的 WS_EX_COMPOSITED 同理。
        private static void EnableDoubleBuffered(Control control)
        {
            if (control == null)
                return;

            try
            {
                PropertyInfo property = typeof(Control).GetProperty("DoubleBuffered",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                if (property != null && property.CanWrite)
                    property.SetValue(control, true, null);
            }
            catch
            {
                // 双缓冲设置失败时保持默认渲染，不阻断界面。
            }
        }

        private static bool IsTruckGameProcessRunning()
        {
            string[] gameProcessNames = { "eurotrucks2", "amtrucks" };

            foreach (string gameProcessName in gameProcessNames)
            {
                try
                {
                    if (Process.GetProcessesByName(gameProcessName).Length > 0)
                        return true;
                }
                catch
                {
                    // 进程查询失败时按未运行处理，不阻断界面。
                }
            }

            return false;
        }

        private void listBoxPhotoPoints_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            e.ItemHeight = CompanyListRowHeight;
        }

        private void listBoxPhotoPoints_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            ListBox lst = sender as ListBox;
            PhotoPoint photoPoint = (PhotoPoint)lst.Items[e.Index];

            StringFormat format = new StringFormat();
            Brush br;

            e.DrawBackground();

            if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
                br = SystemBrushes.HighlightText;
            else
                br = new SolidBrush(e.ForeColor);

            ConfigureCompanyListGraphics(e.Graphics);

            RectangleF iconRect = new RectangleF(
                e.Bounds.Left + VisitedCitiesItemMargin,
                e.Bounds.Top + (e.Bounds.Height - VisitedCitiesPictureHeight) / 2f,
                VisitedCitiesPictureHeight,
                VisitedCitiesPictureHeight);

            DrawCompanyListIcon(
                e.Graphics,
                iconRect,
                photoPoint.Taken ? CompanyListIconKind.OrangeCircle : CompanyListIconKind.GrayCircle);

            bool chinese = IsSimplifiedChineseUI();
            string name = chinese ? photoPoint.Name : photoPoint.NameEn;
            if (string.IsNullOrEmpty(name))
                name = chinese ? photoPoint.NameEn : photoPoint.Name;

            SizeF itemSize = e.Graphics.MeasureString(name, CompanyUiFont);
            float x = e.Bounds.Left + VisitedCitiesPictureHeight + 3 * VisitedCitiesItemMargin;
            float y = e.Bounds.Top + (e.Bounds.Height - itemSize.Height) / 2;
            e.Graphics.DrawString(name, CompanyUiFont, br, new RectangleF(x, y, itemSize.Width, itemSize.Height));

            string region = chinese ? photoPoint.Region : photoPoint.RegionEn;
            if (string.IsNullOrEmpty(region))
                region = chinese ? photoPoint.RegionEn : photoPoint.Region;

            string tag = string.IsNullOrEmpty(region) ? photoPoint.Dlc : region;
            if (photoPoint.Hidden)
                tag += chinese ? " · 隐藏" : " · hidden";

            if (!string.IsNullOrEmpty(tag))
            {
                string txt = "[ " + tag + " ]";
                itemSize = e.Graphics.MeasureString(txt, CompanyUiFont);
                x = e.Bounds.Right - itemSize.Width - GarageItemMargin;
                y = e.Bounds.Top + (e.Bounds.Height - itemSize.Height) / 2 + 1;
                format.Alignment = StringAlignment.Far;
                e.Graphics.DrawString(txt, CompanyUiFont, br, new RectangleF(x, y, itemSize.Width, itemSize.Height), format);
            }

            e.DrawFocusRectangle();
        }

        private List<PhotoPoint> GetPhotoPointTargets()
        {
            List<PhotoPoint> targets = new List<PhotoPoint>();

            if (listBoxPhotoPoints.SelectedItems.Count == 0)
            {
                foreach (PhotoPoint photoPoint in listBoxPhotoPoints.Items)
                    targets.Add(photoPoint);
            }
            else
            {
                foreach (PhotoPoint photoPoint in listBoxPhotoPoints.SelectedItems)
                    targets.Add(photoPoint);
            }

            return targets;
        }

        private void buttonPhotoPointsUnlock_Click(object sender, EventArgs e)
        {
            if (PhotoPointsList == null || PhotoAlbum == null || !PhotoAlbum.Editable)
                return;

            List<PhotoPoint> targets = GetPhotoPointTargets();

            if (targets.Count == 0)
                return;

            // 只对本次真正新增的已拍点做“无图”确认；已经存在的记录不会重复提示。
            List<PhotoPoint> withoutImages = new List<PhotoPoint>();

            foreach (PhotoPoint photoPoint in targets)
            {
                if (photoPoint.Taken)
                    continue;

                AlbumLandmarkEntry entry = PhotoAlbum.FindEntry(photoPoint.Id);
                string screenshotFile = entry != null ? entry.ScreenshotFile : photoPoint.ScreenshotFile;

                if (!PhotoAlbum.HasPhotoImage(Globals.SelectedProfilePath, photoPoint.Id, screenshotFile))
                    withoutImages.Add(photoPoint);
            }

            if (withoutImages.Count > 0 && !ConfirmPhotoPointsWithoutImages(withoutImages))
                return;

            foreach (PhotoPoint photoPoint in targets)
                photoPoint.Taken = true;

            FillPhotoPoints(listBoxPhotoPoints.TopIndex);
        }

        private bool ConfirmPhotoPointsWithoutImages(List<PhotoPoint> _missing)
        {
            bool chinese = IsSimplifiedChineseUI();
            string caption = HelpTranslateString("PhotoPointsNoImageCaption");
            if (string.IsNullOrEmpty(caption))
                caption = chinese ? "解锁拍照点" : "Unlock photo points";

            string template = HelpTranslateString("PhotoPointsNoImageText");
            if (string.IsNullOrEmpty(template))
                template = chinese
                    ? "以下 {0} 个所选的拍照点在当前档案中没有对应图片：{2}{2}{1}{2}{2}本工具不会生成图片。继续后仅把这些拍照点写入 album\\landmarks.sii 的已拍记录，使画廊纪念照显示为已拍、统计界面计数增加；游戏里这些条目可能显示占位图或黑图。{2}{2}你自己拍摄的图片不会被修改或删除。{2}{2}您随时可以在游戏中的拍照点进行拍照并替换成您自己的照片。步骤：在游戏中拍照后，打开画廊（Gallery）界面，接着在我的照片（My Images）中选中图片，点击角落的三个点，点击替换纪念照（Replace PhotoTrophy）。{2}{2}是否继续解锁？"
                    : "The following {0} selected photo point(s) have no image in this profile:{2}{2}{1}{2}{2}This tool will not generate images. It will only add/keep the landmark record in album\\landmarks.sii so the gallery shows the landmark as photographed and the statistics count increases. In game, these entries may show a placeholder/black image.{2}{2}Images you took yourself will not be modified or deleted.{2}{2}You can always take your own photo at a photo point in game and replace it later. Steps: take a screenshot in game, open the Gallery, select the image under My Images, click the three dots in the corner, then click Replace PhotoTrophy.{2}{2}Continue unlocking?";

            List<string> names = new List<string>();
            int shown = Math.Min(_missing.Count, 10);

            for (int i = 0; i < shown; i++)
            {
                PhotoPoint photoPoint = _missing[i];
                string name = chinese ? photoPoint.Name : photoPoint.NameEn;
                if (string.IsNullOrEmpty(name))
                    name = chinese ? photoPoint.NameEn : photoPoint.Name;
                names.Add("• " + name);
            }

            if (_missing.Count > shown)
                names.Add(chinese ? "• … 还有 " + (_missing.Count - shown).ToString() + " 个" : "• … and " + (_missing.Count - shown).ToString() + " more");

            string text = string.Format(template, _missing.Count, string.Join(Environment.NewLine, names), Environment.NewLine);

            return MessageBox.Show(this, text, caption, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private void buttonPhotoPointsCancel_Click(object sender, EventArgs e)
        {
            if (PhotoPointsList == null || PhotoAlbum == null || !PhotoAlbum.Editable)
                return;

            List<PhotoPoint> targets = GetPhotoPointTargets();

            foreach (PhotoPoint photoPoint in targets)
                photoPoint.Taken = false;

            FillPhotoPoints(listBoxPhotoPoints.TopIndex);
        }

        private void buttonUserCompanyPhotoPointsSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxPhotoPoints, true);
        }

        private void buttonUserCompanyPhotoPointsUnSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxPhotoPoints, false);
        }

        /// <summary>
        /// 重建观光点/拍照点/已访问城市/车库等自绘列表并立即重绘，供启动和语言切换调用。
        /// </summary>
        internal void RefreshCompanyListsLocalization()
        {
            try
            {
                if (listBoxVisitedCities != null)
                {
                    FillVisitedCities(listBoxVisitedCities.TopIndex);
                    listBoxVisitedCities.Invalidate();
                }

                if (listBoxDealerCities != null)
                {
                    FillDealerCities(listBoxDealerCities.TopIndex);
                    listBoxDealerCities.Invalidate();
                }

                if (listBoxGarages != null)
                {
                    FillGaragesList(listBoxGarages.TopIndex);
                    listBoxGarages.Invalidate();
                }

                if (listBoxViewpoints != null && ViewpointsList != null)
                {
                    FillViewpoints(listBoxViewpoints.TopIndex);
                    listBoxViewpoints.Invalidate();
                }

                if (listBoxPhotoPoints != null && PhotoPointsList != null)
                {
                    FillPhotoPoints(listBoxPhotoPoints.TopIndex);
                    listBoxPhotoPoints.Invalidate();
                }
            }
            catch
            { }
        }

        //Garages
        public void FillGaragesList(int _vindex)
        {
            listBoxGarages.BeginUpdate();
            listBoxGarages.Items.Clear();

            if (GaragesList.Count <= 0)
            {
                labelUserCompanyGaragesCurrent.Text = "0";
                labelUserCompanyGaragesTotal.Text = "0";
                listBoxGarages.EndUpdate();
                return;
            }

            int grgs = 0;
            foreach (Garages garage in from x in GaragesList where !x.IgnoreStatus select x)
            {
                listBoxGarages.Items.Add(garage);

                if (garage.GarageStatus != 0)
                    grgs++;
            }

            listBoxGarages.TopIndex = _vindex;
            listBoxGarages.EndUpdate();

            labelUserCompanyGaragesCurrent.Text = grgs.ToString();
            labelUserCompanyGaragesTotal.Text = listBoxGarages.Items.Count.ToString();
        }

        private int GarageItemMargin = 3;
        private const float GaragePictureHeight = 32;

        private void listBoxGarages_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            // Two text lines: the taller Segoe UI / YaHei line spacing needs 44 px.
            e.ItemHeight = 44;
        }

        private void listBoxGarages_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index == -1)
                return;

            ListBox lst = sender as ListBox;

            Garages grg = (Garages)lst.Items[e.Index];

            string txt = "",
                   countryName = CitiesList.Find(xc => xc.CityName == grg.GarageName).Country;

            CultureInfo ci = Thread.CurrentThread.CurrentUICulture;

            StringFormat format = new StringFormat();

            Brush brush;
            Font nameFont = CompanyUiFont,
                 detailFont = CompanyUiFont;

            Image grgicon;
            float scale, picture_width;

            SizeF itemSize;

            float x, y;
            RectangleF layout_rect, source_rect, dest_rect;

            if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
                brush = SystemBrushes.HighlightText;
            else
                brush = new SolidBrush(e.ForeColor);

            e.DrawBackground();

            // Icon status

            if (grg.GarageName != SiiNunitData.Player.hq_city)
                grgicon = GaragesImg[grg.GarageStatus.ClampToInt32()];
            else
                grgicon = GaragesHQImg[grg.GarageStatus.ClampToInt32()];

            source_rect = new RectangleF(0, 0, grgicon.Width, grgicon.Height);

            scale = GaragePictureHeight / grgicon.Height;
            picture_width = scale * grgicon.Width;

            dest_rect = new RectangleF(e.Bounds.Left + GarageItemMargin, e.Bounds.Top + (e.Bounds.Height - GaragePictureHeight) / 2, picture_width, GaragePictureHeight);

            e.Graphics.DrawImage(grgicon, dest_rect, source_rect, GraphicsUnit.Pixel);


            // City

            txt = grg.GarageNameTranslated;

            itemSize = e.Graphics.MeasureString(txt, nameFont);

            x = e.Bounds.Left + picture_width + GarageItemMargin * 3;
            y = e.Bounds.Top + GarageItemMargin;

            layout_rect = new RectangleF(x, y, itemSize.Width, itemSize.Height);

            e.Graphics.DrawString(txt, nameFont, brush, layout_rect);


            // Country

            if (!string.IsNullOrEmpty(countryName))
            {
                txt = "[ ";

                if (CountriesDataList.ContainsKey(countryName))
                    txt += CountriesDataList[countryName].ShortName;
                else
                    txt += countryName.First();

                txt += " ]";

            }
            else
            {
                txt = "[ - - ]";
            }

            itemSize = e.Graphics.MeasureString(txt, detailFont);

            x = e.Bounds.Right - itemSize.Width - GarageItemMargin;

            layout_rect = new RectangleF(x, y, itemSize.Width, itemSize.Height);

            format.Alignment = StringAlignment.Far;

            e.Graphics.DrawString(txt, detailFont, brush, layout_rect, format);


            // Garage status

            txt = grg.GetStatusString();

            itemSize = e.Graphics.MeasureString(txt, detailFont);

            x = e.Bounds.Left + picture_width + GarageItemMargin * 3;
            y = e.Bounds.Bottom - itemSize.Height - GarageItemMargin * 1;

            layout_rect = new RectangleF(x, y, itemSize.Width, itemSize.Height);

            e.Graphics.DrawString(txt, detailFont, brush, layout_rect);


            // Vehicles & Drivers

            if (grg.GarageStatus != 0)
            {
                int curVeh = 0, curDr = 0;

                foreach (string temp in grg.Vehicles)
                    if (temp != null)
                        curVeh++;

                foreach (string temp in grg.Drivers)
                    if (temp != null)
                        curDr++;

                string stringV = "", stringD = "", stringT = "";

                stringV = ResourceManagerMain.GetPlainString("VehicleShort", ci);
                stringD = ResourceManagerMain.GetPlainString("DriverShort", ci);
                stringT = ResourceManagerMain.GetPlainString("TrailerShort", ci);

                txt = String.Format("{0}: {1} / {2} {3}: {4} / {5} {6}: {7}", stringV, curVeh, grg.Vehicles.Count, stringD, curDr, grg.Drivers.Count, stringT, grg.Trailers.Count);

                itemSize = e.Graphics.MeasureString(txt, detailFont);

                x = e.Bounds.Right - itemSize.Width - GarageItemMargin * 1;

                layout_rect = new RectangleF(x, y, itemSize.Width, itemSize.Height);

                format.Alignment = StringAlignment.Far;

                e.Graphics.DrawString(txt, detailFont, brush, layout_rect, format);
            }


            e.DrawFocusRectangle();
        }

        private void buttonUserCompanyGaragesManage_Click(object sender, EventArgs e)
        {
            PrepareGarages();

            FormGaragesSoldContent testDialog = new FormGaragesSoldContent();
            DialogResult dr = testDialog.ShowDialog(this);

            if (dr == DialogResult.OK)
            {
                FillGaragesList(listBoxGarages.TopIndex);

                translateTruckComboBox();
                translateTrailerComboBox();
            }
        }

        private void buttonGaragesBuy_Click(object sender, EventArgs e)
        {
            List<Garages> tmp;

            if (listBoxGarages.SelectedItems.Count == 0)
                tmp = listBoxGarages.Items.Cast<Garages>().ToList();
            else
                tmp = listBoxGarages.SelectedItems.Cast<Garages>().ToList();

            foreach (Garages garage in tmp)
            {
                if (garage.GarageStatus == 0)
                    garage.GarageStatus = 2;
            }

            PrepareGarages();

            FillGaragesList(listBoxGarages.TopIndex);
            FillHQcities();
        }

        private void buttonGaragesUpgrade_Click(object sender, EventArgs e)
        {
            List<Garages> tmp;

            if (listBoxGarages.SelectedItems.Count == 0)
                tmp = listBoxGarages.Items.Cast<Garages>().ToList();
            else
                tmp = listBoxGarages.SelectedItems.Cast<Garages>().ToList();

            foreach (Garages garage in tmp)
            {
                if (garage.GarageStatus == 2)
                    garage.GarageStatus = 3;
                else if (garage.GarageStatus == 6)
                    garage.GarageStatus = 2;
            }

            PrepareGarages();

            FillGaragesList(listBoxGarages.TopIndex);
        }

        private void buttonGaragesDowngrade_Click(object sender, EventArgs e)
        {
            List<Garages> tmp;

            if (listBoxGarages.SelectedItems.Count == 0)
                tmp = listBoxGarages.Items.Cast<Garages>().ToList();
            else
                tmp = listBoxGarages.SelectedItems.Cast<Garages>().ToList();

            foreach (Garages garage in tmp)
            {
                if (garage.GarageStatus == 3)
                    garage.GarageStatus = 2;
                else if (garage.GarageName == comboBoxUserCompanyHQcity.SelectedValue.ToString())
                    garage.GarageStatus = 6;
            }

            PrepareGarages();

            FillGaragesList(listBoxGarages.TopIndex);

            if (extraVehicles.Count > 0)
                translateTruckComboBox();
        }

        private void buttonGaragesSell_Click(object sender, EventArgs e)
        {
            List<Garages> tmp;

            if (listBoxGarages.SelectedItems.Count == 0)
                tmp = listBoxGarages.Items.Cast<Garages>().ToList();
            else
                tmp = listBoxGarages.SelectedItems.Cast<Garages>().ToList();

            foreach (Garages garage in tmp)
            {
                if (garage.GarageName == SiiNunitData.Player.hq_city)
                    garage.GarageStatus = 6;
                else
                    garage.GarageStatus = 0;
            }

            PrepareGarages();

            FillGaragesList(listBoxGarages.TopIndex);
            FillHQcities();

            if (extraVehicles.Count > 0)
                translateTruckComboBox();
        }

        private void buttonUserCompanyGaragesSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxGarages, true);
        }

        private void buttonUserCompanyGaragesUnSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxGarages, false);
        }

        private void buttonUserCompanyCitiesSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxVisitedCities, true);
        }

        private void buttonUserCompanyCitiesUnSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxVisitedCities, false);
        }
        private void buttonUserCompanyDriversSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxUserCompanyDrivers, true);
        }

        private void buttonUserCompanyDriversUnSelectAll_Click(object sender, EventArgs e)
        {
            ChangeSelectionUserCompanyListboxes(listBoxUserCompanyDrivers, false);
        }

        private void ChangeSelectionUserCompanyListboxes(ListBox _target, bool _state)
        {
            int idx = _target.TopIndex;

            _target.BeginUpdate();

            for (int i = 0; i < _target.Items.Count; i++)
            {
                _target.SetSelected(i, _state);
            }

            _target.TopIndex = idx;

            _target.EndUpdate();
        }

        // Drivers
        // Populate
        private void PopulateDriversList()
        {
            // 司机模组防御：司机总数超过原版上限时整页停用，不构建列表。
            // 该情形下保存会按车库容量裁剪司机并退回司机池，且平行数组可能错位，
            // 因此这里既不给可编辑入口，也不让后续写回触碰司机数据。
            if (DriverModGuard.DriversTabLocked)
            {
                listBoxUserCompanyDrivers.BeginUpdate();
                listBoxUserCompanyDrivers.Items.Clear();
                listBoxUserCompanyDrivers.SelectedIndex = -1;
                listBoxUserCompanyDrivers.EndUpdate();

                labelUserCompanyDriversCurrent.Text = "0";
                labelUserCompanyDriversTotal.Text = "0";

                SetDriversTabEnabled(false);

                return;
            }

            SetDriversTabEnabled(true);

            List<Driver> driversList = new List<Driver>();

            // Staff
            foreach (string driver in SiiNunitData.Player.drivers)
            {
                Driver driverInList = new Driver();

                driverInList.driverNameless = driver;

                string drvrType = SiiNunitData.SiiNitems[driver].GetType().Name;

                switch(drvrType)
                {
                    case "Driver_Player":
                        {
                            driverInList.state = Driver.driverState.Player;

                            driverInList.adr = SiiNunitData.Economy.adr;
                            driverInList.long_dist = SiiNunitData.Economy.long_dist;
                            driverInList.heavy = SiiNunitData.Economy.heavy;
                            driverInList.fragile = SiiNunitData.Economy.fragile;
                            driverInList.urgent = SiiNunitData.Economy.urgent;
                            driverInList.mechanical = SiiNunitData.Economy.mechanical;

                            break;
                        }
                    case "Driver_AI":
                        {
                            driverInList.state = Driver.driverState.Driver;

                            Save.Items.Driver_AI dr = SiiNunitData.SiiNitems[driver];

                            driverInList.adr = dr.adr;
                            driverInList.long_dist = dr.long_dist;
                            driverInList.heavy = dr.heavy;
                            driverInList.fragile = dr.fragile;
                            driverInList.urgent = dr.urgent;
                            driverInList.mechanical = dr.mechanical;

                            break;
                        }
                }

                driversList.Add(driverInList);
            }

            foreach (string driver in SiiNunitData.Player.dismissed_drivers)
            {
                Driver driverInList = new Driver();

                driverInList.driverNameless = driver;
                driverInList.state = Driver.driverState.DismissedDriver;

                Save.Items.Driver_AI dr = SiiNunitData.SiiNitems[driver];

                driverInList.adr = dr.adr;
                driverInList.long_dist = dr.long_dist;
                driverInList.heavy = dr.heavy;
                driverInList.fragile = dr.fragile;
                driverInList.urgent = dr.urgent;
                driverInList.mechanical = dr.mechanical;

                driversList.Add(driverInList);
            }

            // Drivers pool
            List<string> driverPoolList = new List<string>(SiiNunitData.Economy.driver_pool);

            driverPoolList = driverPoolList.Select(s => new { fullStr = s, splitStr = s.Split('.') })
                .OrderBy(x => SaveNumber.Parse(x.splitStr[1]).ClampToInt32()).Select(x => x.fullStr).ToList();

            foreach (string driver in driverPoolList)
            {
                Driver driverInList = new Driver();

                driverInList.driverNameless = driver;
                driverInList.state = Driver.driverState.FreeDriver;

                Save.Items.Driver_AI dr = SiiNunitData.SiiNitems[driver];

                driverInList.adr = dr.adr;
                driverInList.long_dist = dr.long_dist;
                driverInList.heavy = dr.heavy;
                driverInList.fragile = dr.fragile;
                driverInList.urgent = dr.urgent;
                driverInList.mechanical = dr.mechanical;

                driversList.Add(driverInList);
            }

            listBoxUserCompanyDrivers.BeginUpdate();

            listBoxUserCompanyDrivers.Items.AddRange(driversList.ToArray());
            listBoxUserCompanyDrivers.SelectedIndex = -1;

            listBoxUserCompanyDrivers.EndUpdate();

            // Totals
            labelUserCompanyDriversCurrent.Text = SiiNunitData.Player.drivers.Count.ToString();

            labelUserCompanyDriversTotal.Text = (SiiNunitData.Player.drivers.Count + SiiNunitData.Economy.driver_pool.Count).ToString();
        }

        /// <summary>
        /// 司机模组防御：停用/恢复司机标签页。
        /// 停用时若正停在司机页，先切到其它可用页，否则 TabControl 会停在不可用页上。
        /// </summary>
        private void SetDriversTabEnabled(bool _state)
        {
            if (tabPageDrivers.Enabled == _state)
                return;

            if (!_state && tabControlCompanyBottomData.SelectedTab == tabPageDrivers)
            {
                foreach (TabPage tp in tabControlCompanyBottomData.TabPages)
                {
                    if (tp != tabPageDrivers && tp.Enabled)
                    {
                        tabControlCompanyBottomData.SelectedTab = tp;
                        break;
                    }
                }
            }

            tabPageDrivers.Enabled = _state;
        }

        private void listBoxUserCompanyDrivers_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            e.ItemHeight = CompanyListRowHeight;
        }

        private void listBoxUserCompanyDrivers_DrawItem(object sender, DrawItemEventArgs e)
        {
            ListBox lst = sender as ListBox;

            Driver driver = (Driver)lst.Items[e.Index];

            string txt = "", driverName = "";

            StringFormat format = new StringFormat();

            Brush br;
            Font RegularFont = CompanyUiFont,
                 BoldFont = CompanyUiBoldFont;

            Image itemIcon;
            float scale, scale2;

            float x, y;
            RectangleF layout_rect, source_rect, dest_rect;

            SizeF itemSize;

            e.DrawBackground();

            if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
                br = SystemBrushes.HighlightText;
            else
                br = new SolidBrush(e.ForeColor);

            // Icon

            CompanyListIconKind iconKind;

            switch(driver.state)
            {
                case Driver.driverState.Player:
                    {
                        iconKind = CompanyListIconKind.PlayerStar;

                        driverName += "=> ";

                        break;
                    }

                case Driver.driverState.Driver:
                    {
                        iconKind = CompanyListIconKind.OrangeCircle;
                        break;
                    }

                case Driver.driverState.DismissedDriver:
                    {
                        iconKind = CompanyListIconKind.GreenCircle;

                        driverName += "[X] ";

                        break;
                    }

                default:
                    {
                        iconKind = CompanyListIconKind.GrayCircle;
                        break;
                    }
            }

            ConfigureCompanyListGraphics(e.Graphics);

            dest_rect = new RectangleF(
                e.Bounds.Left + VisitedCitiesItemMargin,
                e.Bounds.Top + (e.Bounds.Height - VisitedCitiesPictureHeight) / 2f,
                VisitedCitiesPictureHeight,
                VisitedCitiesPictureHeight);

            DrawCompanyListIcon(e.Graphics, dest_rect, iconKind);


            // Driver name

            txt = driverName + driver.driverNameTranslated;

            itemSize = e.Graphics.MeasureString(txt, RegularFont);

            x = e.Bounds.Left + VisitedCitiesPictureHeight + 3 * VisitedCitiesItemMargin;
            y = e.Bounds.Top + (e.Bounds.Bottom - e.Bounds.Top - itemSize.Height) / 2;

            layout_rect = new RectangleF(x, y, itemSize.Width, itemSize.Height);

            e.Graphics.DrawString(txt, RegularFont, br, layout_rect);

            // Skill icons
            int idx = 5, iconPos = 1;
            scale2 = 0.5f;

            drawSkillIcons(driver.mechanical.ClampToByte());
            drawSkillIcons(driver.urgent.ClampToByte());
            drawSkillIcons(driver.fragile.ClampToByte());
            drawSkillIcons(driver.heavy.ClampToByte());
            drawSkillIcons(driver.long_dist.ClampToByte());
            drawSkillIcons((byte)numberOfSetBits(driver.adr.ClampToByte()));

            void drawSkillIcons(byte _lvl)
            {
                if (_lvl != 0)
                {
                    itemIcon = SkillImgS[idx];

                    source_rect = new RectangleF(0, 0, itemIcon.Width, itemIcon.Height);

                    scale = VisitedCitiesPictureHeight / (itemIcon.Height + 4);

                    x = e.Bounds.Right - (itemIcon.Width * scale2 + GarageItemMargin) * (iconPos);
                    y = e.Bounds.Top + (e.Bounds.Height - itemIcon.Height * scale2) / 2f;

                    dest_rect = new RectangleF(x + 2, y, itemIcon.Width * scale2, itemIcon.Height * scale2);

                    e.Graphics.DrawImage(itemIcon, dest_rect, source_rect, GraphicsUnit.Pixel);

                    itemIcon = SkillImgSBG[3];

                    source_rect = new RectangleF(0, 0, itemIcon.Width, itemIcon.Height);
                    scale = 0.4f;
                    dest_rect = new RectangleF(x - 3, y + 14, itemIcon.Width * scale, itemIcon.Height * scale);

                    e.Graphics.DrawImage(itemIcon, dest_rect, source_rect, GraphicsUnit.Pixel);

                    e.Graphics.DrawString(_lvl.ToString(), BoldFont, new SolidBrush(Color.FromArgb(0xff, 0x11, 0x11, 0x11)), x, y + 15);

                    iconPos++;
                }
                idx--;
            }

            int numberOfSetBits(byte v)
            {
                int i = 0;

                i = (v & 0x55555555) + ((v >> 1) & 0x55555555);
                i = (i & 0x33333333) + ((i >> 2) & 0x33333333);
                i = (i & 0x0F0F0F0F) + ((i >> 4) & 0x0F0F0F0F);
                i = (i & 0x00FF00FF) + ((i >> 8) & 0x00FF00FF);
                i = (i & 0x0000FFFF) + ((i >> 16) & 0x0000FFFF);

                return i;
            }

            e.DrawFocusRectangle();
        }

        private void listBoxUserCompanyDrivers_MouseDown(object sender, MouseEventArgs e)
        {

            if (e.Button == MouseButtons.Right)
            {
                if (listBoxUserCompanyDrivers.Items.Count != 0)
                {
                    Rectangle rect = listBoxUserCompanyDrivers.GetItemRectangle(listBoxUserCompanyDrivers.Items.Count - 1);

                    if (e.Y < rect.Bottom)
                    {
                        contextMenuStripMainStateChange("CompanyDriversList");

                        contextMenuStripMain.Show(listBoxUserCompanyDrivers, e.Location);

                        int index = listBoxUserCompanyDrivers.IndexFromPoint(e.Location);

                        Driver selectedItem = (Driver)listBoxUserCompanyDrivers.Items[index];

                        switch (selectedItem.state)
                        {
                            case Driver.driverState.Player:
                                {
                                    contextMenuStripCompanyDriversHire.Enabled = false;
                                    contextMenuStripCompanyDriversFire.Enabled = false;
                                    break;
                                }

                            case Driver.driverState.Driver:
                                {
                                    contextMenuStripCompanyDriversHire.Enabled = false;
                                    contextMenuStripCompanyDriversFire.Enabled = true;
                                    break;
                                }

                            case Driver.driverState.DismissedDriver:
                            case Driver.driverState.FreeDriver:
                                {
                                    contextMenuStripCompanyDriversHire.Enabled = true;
                                    contextMenuStripCompanyDriversFire.Enabled = false;
                                    break;
                                }
                        }

                        listBoxUserCompanyDrivers.SelectedIndices.Clear();
                        listBoxUserCompanyDrivers.SelectedIndex = index;
                    }
                }
            }

            if (e.Button == MouseButtons.Left)
            {
                if (listBoxUserCompanyDrivers.Items.Count != 0)
                {
                    Rectangle rect = listBoxUserCompanyDrivers.GetItemRectangle(listBoxUserCompanyDrivers.Items.Count - 1);

                    if (e.Y > rect.Bottom)
                    {

                    }
                }
            }
        }

        // Events

        // 雇佣/解雇走原有逻辑，与 bus/car 版本一致。
        private void CompanyDriverHireEvent()
        {
            List<Driver> tmpList;

            ListBox sourceLB = listBoxUserCompanyDrivers;

            if (sourceLB.SelectedItems.Count == 0)
                tmpList = sourceLB.Items.Cast<Driver>().ToList();
            else
                tmpList = sourceLB.SelectedItems.Cast<Driver>().ToList();

            foreach (Driver item in tmpList)
            {
                if (item.state == Driver.driverState.FreeDriver || item.state == Driver.driverState.DismissedDriver)
                {
                    if (!extraDrivers.Contains(item.driverNameless))
                    {
                        extraDrivers.Add(item.driverNameless);
                        extraVehicles.Add(null);
                    }

                    SiiNunitData.Player.drivers.Add(item.driverNameless);
                    SiiNunitData.Player.driver_quit_warned.Add(false);
                    SiiNunitData.Player.driver_readiness_timer.Add(0);

                    if (item.state == Driver.driverState.FreeDriver)
                        SiiNunitData.Economy.driver_pool.Remove(item.driverNameless);

                    if (item.state == Driver.driverState.DismissedDriver)
                        SiiNunitData.Player.dismissed_drivers.Remove(item.driverNameless);

                    item.state = Driver.driverState.Driver;

                }
            }

            UpdateDriverListTotals(sourceLB);
        }

        private void CompanyDriverFireEvent()
        {
            List<Driver> tmpList;

            ListBox sourceLB = listBoxUserCompanyDrivers;

            if (sourceLB.SelectedItems.Count == 0)
                tmpList = sourceLB.Items.Cast<Driver>().ToList();
            else
                tmpList = sourceLB.SelectedItems.Cast<Driver>().ToList();

            foreach (Driver item in tmpList)
            {
                if (item.state == Driver.driverState.Driver)
                {
                    if (extraDrivers.Contains(item.driverNameless))
                    {
                        int idx = extraDrivers.IndexOf(item.driverNameless);

                        extraDrivers.RemoveAt(idx);
                        extraVehicles.RemoveAt(idx);
                    }

                    Garages tmpGarage = GaragesList.Where(x => x.Drivers.Contains(item.driverNameless)).SingleOrDefault();

                    if (tmpGarage != null)
                    {
                        List<string> tmpDrvrs = tmpGarage.Drivers;

                        int tmpIdx = tmpDrvrs.IndexOf(item.driverNameless);

                        tmpGarage.Drivers[tmpIdx] = null;
                    }

                    // Get driver job
                    string driverJobNameless = ((Save.Items.Driver_AI)SiiNunitData.SiiNitems[item.driverNameless]).driver_job;
                    Save.Items.Job_Info driverJobInfo = (Save.Items.Job_Info)SiiNunitData.SiiNitems[driverJobNameless];

                    // Check if job is active

                    if (driverJobInfo.cargo == "null")
                    {
                        int drvrIdx = SiiNunitData.Player.drivers.IndexOf(item.driverNameless);

                        SiiNunitData.Player.drivers.RemoveAt(drvrIdx);
                        SiiNunitData.Player.driver_quit_warned.RemoveAt(drvrIdx);
                        SiiNunitData.Player.driver_readiness_timer.RemoveAt(drvrIdx);

                        SiiNunitData.Economy.driver_pool.Add(item.driverNameless);

                        item.state = Driver.driverState.FreeDriver;
                    }
                    else
                    {
                        SiiNunitData.Player.dismissed_drivers.Add(item.driverNameless);

                        item.state = Driver.driverState.DismissedDriver;
                    }
                }
            }

            UpdateDriverListTotals(sourceLB);
        }

        private void UpdateDriverListTotals(ListBox sourceLB)
        {
            List<Driver> tmpList = sourceLB.Items.Cast<Driver>().ToList();

            int currentStaff = tmpList.Count(x => x.state < Driver.driverState.FreeDriver);

            // Totals
            labelUserCompanyDriversCurrent.Text = currentStaff.ToString();

            sourceLB.SelectedIndex = -1;
            sourceLB.Invalidate();

            PrepareGarages();
            FillGaragesList(listBoxGarages.TopIndex);
        }

        private void buttonDriverAgency_Click(object sender, EventArgs e)
        {
            ShowDriverAgencyView();
        }

        internal void InitDriverAgencyPanel()
        {
            panelDriverAgency.UnlockRequested += (s, e) => ChangeDriverAgencyUnlock(true);
            panelDriverAgency.CancelUnlockRequested += (s, e) => ChangeDriverAgencyUnlock(false);
            panelDriverAgency.DriverListRequested += (s, e) => ShowDriverListView();
            panelDriverAgency.DriverEditorRequested += (s, e) => ShowDriverEditorComingSoon();

            // 从其他主标签页回到公司页时同样要重载介绍所列表。
            tabPageCompany.Enter += (s, e) => RefreshDriverAgencyViewOnShow();
        }

        private void ChangeDriverAgencyUnlock(bool _unlock)
        {
            if (SiiNunitData == null || SiiNunitData.Economy == null)
                return;

            List<DriverAgencyEntry> targets = panelDriverAgency.GetTargetEntries();
            if (targets.Count == 0)
                return;

            List<string> unlockedList = SiiNunitData.Economy.unlocked_recruitments;
            if (unlockedList == null)
            {
                unlockedList = new List<string>();
                SiiNunitData.Economy.unlocked_recruitments = unlockedList;
            }

            HashSet<string> targetTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DriverAgencyEntry entry in targets)
            {
                string token = DealerCatalog.NormalizeToken(entry.CityID);
                if (!string.IsNullOrEmpty(token))
                    targetTokens.Add(token);
            }

            // 与经销商解锁使用同一套引号风格，未知/模组条目保持原样。
            bool useQuotes = true;
            if (unlockedList.Count > 0)
                useQuotes = unlockedList[0].TrimStart().StartsWith("\"");

            if (_unlock)
            {
                HashSet<string> present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string raw in unlockedList)
                {
                    string token = DealerCatalog.NormalizeToken(raw);
                    if (!string.IsNullOrEmpty(token))
                        present.Add(token);
                }

                foreach (DriverAgencyEntry entry in targets)
                {
                    string token = DealerCatalog.NormalizeToken(entry.CityID);
                    if (string.IsNullOrEmpty(token))
                        continue;

                    if (!present.Contains(token))
                    {
                        unlockedList.Add(useQuotes ? "\"" + token + "\"" : token);
                        present.Add(token);
                    }

                    entry.Unlocked = true;
                }
            }
            else
            {
                for (int i = unlockedList.Count - 1; i >= 0; i--)
                {
                    string token = DealerCatalog.NormalizeToken(unlockedList[i]);
                    if (!string.IsNullOrEmpty(token) && targetTokens.Contains(token))
                        unlockedList.RemoveAt(i);
                }

                foreach (DriverAgencyEntry entry in targets)
                    entry.Unlocked = false;
            }

            if (MainSaveFileInfoData != null)
                MainSaveFileInfoData.SetUnlockedRecruitmentsCount(unlockedList.Count);

            panelDriverAgency.RefreshUnlockedState();

            Utilities.IO_Utilities.LogWriter("Driver agencies " + (_unlock ? "unlocked" : "locked") + ": "
                + targets.Count + " item(s), unlocked_recruitments=" + unlockedList.Count);
        }

        // 当前是否停在司机介绍所页。面板 Visible 受父标签页影响，不能用来判断。
        private bool driverAgencyViewActive;

        private void ShowDriverAgencyView()
        {
            driverAgencyViewActive = true;
            LoadDriverAgencyViewData();

            panel1.Visible = false;
            listBoxUserCompanyDrivers.Visible = false;
            tableLayoutPanelCompanyBottomDataDriversControls.Visible = false;
            panelDriverAgency.Visible = true;
            panelDriverAgency.Refresh();
            panelDriverAgency.FocusList();
        }

        // 介绍所页重新显示时重载数据：清存档/切游戏会清空列表，但面板不会自己恢复。
        // 不检查 Visible：标签页切换事件早于可见性更新，按可见性判断会漏刷。
        private void RefreshDriverAgencyViewOnShow()
        {
            if (!driverAgencyViewActive || panelDriverAgency == null)
                return;

            LoadDriverAgencyViewData();
            panelDriverAgency.Refresh();
            panelDriverAgency.FocusList();
        }

        private void LoadDriverAgencyViewData()
        {
            List<string> unlockedRecruitments = SiiNunitData != null && SiiNunitData.Economy != null
                ? SiiNunitData.Economy.unlocked_recruitments
                : new List<string>();

            panelDriverAgency.LoadAgencies(GameType, unlockedRecruitments, CitiesLngDict, CountriesLngDict);
            panelDriverAgency.RefreshTexts();
        }

        /// <summary>
        /// 存档加载完成后，如果当前停在司机介绍所页，重新载入该页数据。
        /// </summary>
        internal void RefreshDriverAgencyViewIfVisible()
        {
            if (panelDriverAgency != null && driverAgencyViewActive)
            {
                LoadDriverAgencyViewData();
                panelDriverAgency.FocusList();
            }
        }

        private void ShowDriverListView()
        {
            driverAgencyViewActive = false;
            panelDriverAgency.Visible = false;
            panel1.Visible = true;
            listBoxUserCompanyDrivers.Visible = true;
            tableLayoutPanelCompanyBottomDataDriversControls.Visible = true;

            if (IsHandleCreated)
            {
                BeginInvoke((Action)(() =>
                {
                    if (listBoxUserCompanyDrivers.CanFocus)
                        listBoxUserCompanyDrivers.Focus();
                }));
            }
        }

        private void buttonDriverEditor_Click(object sender, EventArgs e)
        {
            ShowDriverEditorComingSoon();
        }

        private void contextMenuStripCompanyDriversEdit_Click(object sender, EventArgs e)
        {
            // 司机页右键编辑入口同样只提示开发中。
            ShowDriverEditorComingSoon();
        }

        // 司机编辑器入口暂未开放时的统一提示。
        private void ShowDriverEditorComingSoon()
        {
            MessageBox.Show(this, DriverEditorComingSoonMessage, Text,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenDriverEditor()
        {
            if (DriverModGuard.DriversTabLocked || SiiNunitData == null
                || SiiNunitData.Economy == null || SiiNunitData.Player == null)
                return;

            DriverEditorDocument document = DriverEditorSaveAdapter.Create(
                SiiNunitData, GaragesList, DriverNames, TruckBrandsLngDict,
                CitiesLngDict, CompaniesLngDict, CargoLngDict);
            if (document.Drivers.Count == 0)
            {
                MessageBox.Show(this, GetLocalizedText("driverEditorNoDriver",
                    "No editable AI driver was found in this save."), Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (FormDriverEditorNew editor = new FormDriverEditorNew(this, document))
            {
                if (editor.ShowDialog(this) != DialogResult.OK)
                    return; // 取消或关闭窗口时不写回任何技能或分配修改。

                List<DriverEditorAssignmentTarget> assignments = editor.GetPendingAssignments().ToList();
                List<DriverEditorTruckAssignmentTarget> truckAssignments =
                    editor.GetPendingTruckAssignments().ToList();
                if (assignments.Count > 0 || truckAssignments.Count > 0)
                {
                    string assignmentError;
                    if (!DriverEditorSaveAdapter.TryApplyAssignments(
                        SiiNunitData, GaragesList, assignments, truckAssignments, out assignmentError))
                    {
                        MessageBox.Show(this, String.Format(GetLocalizedText("driverEditorApplyFailed",
                            "The assignment change could not be applied: {0}"), assignmentError),
                            Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                // 技能写回 driver_ai（含司机池/已解雇司机），雇佣关系不变。
                // 库位分配由上面的 TryApplyAssignments 写回内存；实际写盘靠主界面“保存”。
                foreach (DriverEditorDriver original in document.Drivers)
                {
                    if (!SiiNunitData.SiiNitems.ContainsKey(original.Id))
                        continue;
                    Save.Items.Driver_AI saveDriver = SiiNunitData.SiiNitems[original.Id] as Save.Items.Driver_AI;
                    DriverEditorDriver edited = editor.GetPendingDriver(original.Id);
                    if (saveDriver == null || edited == null || DriverEditorDocument.SameSkills(original, edited))
                        continue;

                    saveDriver.adr = edited.AdrMask;
                    saveDriver.long_dist = edited.Skills[0];
                    saveDriver.heavy = edited.Skills[1];
                    saveDriver.fragile = edited.Skills[2];
                    saveDriver.urgent = edited.Skills[3];
                    saveDriver.mechanical = edited.Skills[4];
                }
            }
            PopulateDriversList();
            listBoxUserCompanyDrivers.Invalidate();
        }

        private void contextMenuStripCompanyDriversHire_Click(object sender, EventArgs e)
        {
            CompanyDriverHireEvent();
        }

        private void contextMenuStripCompanyDriversFire_Click(object sender, EventArgs e)
        {
            CompanyDriverFireEvent();
        }

        //end User Company tab
    }
}
