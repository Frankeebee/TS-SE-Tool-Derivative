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
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool
{
    public partial class FormMain
    {
        //User Company tab

        // 列表统一使用 Segoe UI；中文由系统字体回退到微软雅黑，常规字重保持清晰。
        private static readonly Font CompanyUiFont = new Font("Segoe UI", 9f, FontStyle.Regular);
        private static readonly Font CompanyUiBoldFont = new Font("Segoe UI", 9f, FontStyle.Bold);

        private void CreateCompanyPanelControls()
        {
            buttonUserCompanyGaragesManage.Text = "";
            buttonUserCompanyGaragesManage.BackgroundImage = CustomizeImg;
            buttonUserCompanyGaragesManage.BackgroundImageLayout = ImageLayout.Center;
        }

        // 已访问城市的状态圆点统一用矢量绘制，避免 32px 位图放大后发虚。
        private enum CompanyListIconKind
        {
            OrangeCircle,
            GrayCircle,
            GreenCircle,
            PlayerStar
        }

        private static void ConfigureCompanyListGraphics(Graphics _graphics)
        {
            _graphics.SmoothingMode = SmoothingMode.AntiAlias;
            _graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            _graphics.CompositingQuality = CompositingQuality.HighQuality;
            _graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            _graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        private static void DrawCompanyListIcon(Graphics _graphics, RectangleF _bounds, CompanyListIconKind _kind)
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

                var charIndex = textBoxUserCompanyMoneyAccount.GetCharIndexFromPosition(e.Location);
                var charPosition = textBoxUserCompanyMoneyAccount.GetPositionFromCharIndex(charIndex);

                string charChar = textBoxUserCompanyMoneyAccount.Text[charIndex].ToString();

                Graphics g = Graphics.FromImage(new Bitmap(1, 1));
                var charSize = g.MeasureString(charChar, textBoxUserCompanyMoneyAccount.Font);

                if (e.Location.X > charPosition.X + charSize.Width) selbefore++;

                string newtext = "";

                if (CurrencyDictFormat[Globals.CurrencyName][0] != "")
                    newtext += CurrencyDictFormat[Globals.CurrencyName][0] + "-";

                newtext += CurrencyDictFormat[Globals.CurrencyName][1];

                textBoxUserCompanyMoneyAccount.SelectionStart = selbefore - newtext.Length;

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

            string newtext = "";

            if (!string.IsNullOrEmpty(textBoxAccountMoney.Text))
            {
                int selectionStart = textBoxAccountMoney.SelectionStart;

                string onlyDigits = textBoxAccountMoney.Text;

                if (!Int64.TryParse(onlyDigits, NumberStyles.AllowThousands | NumberStyles.AllowLeadingSign, CultureInfo.CurrentCulture, out long valueBefore))
                {
                    valueBefore = 0;
                }

                newtext = String.Format(CultureInfo.CurrentCulture, "{0:N0}", valueBefore);

                int cSpace1 = textBoxAccountMoney.Text.Substring(0, selectionStart).Count(Char.IsWhiteSpace);
                string txtBefore = textBoxAccountMoney.Text;

                textBoxUserCompanyMoneyAccount.TextChanged -= textBoxMoneyAccount_TextChanged;
                textBoxAccountMoney.Text = newtext;
                textBoxUserCompanyMoneyAccount.TextChanged += textBoxMoneyAccount_TextChanged;

                if (selectionStart > textBoxAccountMoney.Text.Length)
                    selectionStart = textBoxAccountMoney.Text.Length;

                int cSpace2 = textBoxAccountMoney.Text.Substring(0, selectionStart).Count(Char.IsWhiteSpace);
                string txtAfter = textBoxAccountMoney.Text;

                int cSpaceDiff = 0, txtDiff = txtBefore.Length - txtAfter.Length;

                if (txtDiff <= 0)
                {
                    if (cSpace1 >= cSpace2)
                        cSpaceDiff = cSpace1 - cSpace2;
                    else
                        cSpaceDiff = cSpace2 - cSpace1;
                }
                else
                {
                    if (cSpace1 <= cSpace2)
                        cSpaceDiff = cSpace1 - cSpace2;
                    else
                        cSpaceDiff = cSpace2 - cSpace1;
                }

                textBoxAccountMoney.SelectionStart = selectionStart + cSpaceDiff;
            }
            else
            {
                textBoxAccountMoney.Text = "0";
            }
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
            e.ItemHeight = (int)(VisitedCitiesPictureHeight + 2 * VisitedCitiesItemMargin);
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

        //Garages
        public void FillGaragesList(int _vindex)
        {
            // Car (ATS) profiles do not buy / sell garages either: the same flat list shows the
            // owned cars, with the city each of them sits in.
            if (IsCarMode)
            {
                FillCarGaragesList();
                return;
            }

            // Bus profiles have no buyable garages - the page is a flat bus list instead.
            if (IsBusSave())
            {
                FillBusGaragesList();
                return;
            }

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

        /// <summary>
        /// 重建公司页列表并立即重绘，供启动和语言切换调用。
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

                if (listBoxGarages != null)
                {
                    FillGaragesList(listBoxGarages.TopIndex);
                    listBoxGarages.Invalidate();
                }
            }
            catch
            { }
        }

        private int GarageItemMargin = 3;
        private const float GaragePictureHeight = 32;

        private void listBoxGarages_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            e.ItemHeight = (int)(GaragePictureHeight + 2 * GarageItemMargin);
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

            dest_rect = new RectangleF(e.Bounds.Left + GarageItemMargin, e.Bounds.Top + GarageItemMargin, picture_width, GaragePictureHeight);

            e.Graphics.DrawImage(grgicon, dest_rect, source_rect, GraphicsUnit.Pixel);


            // City

            txt = grg.GarageNameTranslated;

            itemSize = e.Graphics.MeasureString(txt, nameFont);

            x = e.Bounds.Left + picture_width + GarageItemMargin * 3;
            y = e.Bounds.Top + GarageItemMargin * 2;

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

        private void listBoxUserCompanyDrivers_MeasureItem(object sender, MeasureItemEventArgs e)
        {
            e.ItemHeight = (int)(GaragePictureHeight + 2 * GarageItemMargin);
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

            Image itemIcon = new Bitmap(1, 1);
            float scale, scale2, picture_width;

            float x, y;
            RectangleF layout_rect, source_rect, dest_rect;

            SizeF itemSize;

            e.DrawBackground();

            if ((e.State & DrawItemState.Selected) == DrawItemState.Selected)
                br = SystemBrushes.HighlightText;
            else
                br = new SolidBrush(e.ForeColor);

            // Icon

            switch(driver.state)
            {
                case Driver.driverState.Player:
                    {
                        itemIcon = CitiesImg[3];

                        driverName += "=> ";

                        break;
                    }

                case Driver.driverState.Driver:
                    {
                        itemIcon = CitiesImg[1];
                        break;
                    }

                case Driver.driverState.DismissedDriver:
                    {
                        itemIcon = CitiesImg[2];

                        driverName += "[X] ";

                        break;
                    }

                case Driver.driverState.FreeDriver:
                    {
                        itemIcon = CitiesImg[0];
                        break;
                    }
            }

            source_rect = new RectangleF(0, 0, itemIcon.Width, itemIcon.Height);

            scale = VisitedCitiesPictureHeight / itemIcon.Height;
            picture_width = scale * itemIcon.Width;

            dest_rect = new RectangleF(e.Bounds.Left + VisitedCitiesItemMargin, e.Bounds.Top + VisitedCitiesItemMargin, picture_width, VisitedCitiesPictureHeight);

            e.Graphics.DrawImage(itemIcon, dest_rect, source_rect, GraphicsUnit.Pixel);


            // Driver name

            txt = driverName + driver.driverNameTranslated;

            itemSize = e.Graphics.MeasureString(txt, RegularFont);

            x = e.Bounds.Left + picture_width + 3 * VisitedCitiesItemMargin;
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
                    y = e.Bounds.Top + GarageItemMargin;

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

        private void buttonUserCompanyDriversHire_Click(object sender, EventArgs e)
        {
            CompanyDriverHireEvent();
        }

        private void buttonUserCompanyDriversFire_Click(object sender, EventArgs e)
        {
            CompanyDriverFireEvent();
        }

        private void contextMenuStripCompanyDriversEdit_Click(object sender, EventArgs e)
        {
            Driver selectedItem = (Driver)listBoxUserCompanyDrivers.SelectedItem;

            if (selectedItem.state == Driver.driverState.Player)
                tabControlMain.SelectedIndex = 0;
            else
            {
                FormAIDriverEditor driverEditor = new FormAIDriverEditor(selectedItem);

                if (driverEditor.ShowDialog(this) == DialogResult.OK)
                {

                    Driver tmpDriver = driverEditor.driverData;
                    selectedItem = tmpDriver;

                    Save.Items.Driver_AI saveDriver = (Save.Items.Driver_AI)SiiNunitData.SiiNitems[driverEditor.driverData.driverNameless];

                    saveDriver.adr = tmpDriver.adr;
                    saveDriver.long_dist = tmpDriver.long_dist;
                    saveDriver.heavy = tmpDriver.heavy;
                    saveDriver.fragile = tmpDriver.fragile;
                    saveDriver.urgent = tmpDriver.urgent;
                    saveDriver.mechanical = tmpDriver.mechanical;

                    listBoxUserCompanyDrivers.Invalidate();
                }

                driverEditor.Dispose();
            }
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
