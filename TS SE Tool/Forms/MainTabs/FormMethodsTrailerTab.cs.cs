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
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Globalization;
using System.Text.RegularExpressions;

using TS_SE_Tool.Global;
using TS_SE_Tool.Utilities;
using System.Threading;
using TS_SE_Tool.Save;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool
{
    public partial class FormMain
    {
        //User Trailer tab
        private void CreateTrailerPanelControls()
        {
            CreateTrailerPanelMainButtons();
            CreateTrailerPanelPartsControls();
        }

        private void CreateTrailerPanelMainButtons()
        {
            int pHeight = RepairImg.Height, pOffset = 5, tOffset = comboBoxUserTrailerCompanyTrailers.Location.Y;
            int topbutoffset = comboBoxUserTrailerCompanyTrailers.Location.X + comboBoxUserTrailerCompanyTrailers.Width + pOffset;

            Button buttonR = new Button();
            tableLayoutPanelUserTrailerControls.Controls.Add(buttonR, 1, 0);
            buttonR.FlatStyle = FlatStyle.Flat;
            buttonR.Size = new Size(RepairImg.Height, RepairImg.Height);
            buttonR.Name = "buttonTrailerRepair";
            buttonR.BackgroundImage = RepairImg;
            buttonR.BackgroundImageLayout = ImageLayout.Zoom;
            buttonR.Text = "";
            buttonR.FlatAppearance.BorderSize = 0;
            buttonR.Dock = DockStyle.Fill;
            buttonR.Click += new EventHandler(buttonTrailerRepair_Click);
            buttonR.EnabledChanged += new EventHandler(buttonTrailerElRepair_EnabledChanged);

            Button buttonInfo = new Button();
            tableLayoutPanelUserTrailerControls.Controls.Add(buttonInfo, 3, 0);
            buttonInfo.FlatStyle = FlatStyle.Flat;
            buttonInfo.Size = new Size(CustomizeImg.Width, CustomizeImg.Height);
            buttonInfo.Name = "buttonTrailerInfo";
            buttonInfo.BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(CustomizeImg);
            buttonInfo.BackgroundImageLayout = ImageLayout.Zoom;
            buttonInfo.Text = "";
            buttonInfo.FlatAppearance.BorderSize = 0;
            buttonInfo.Enabled = false;
            buttonInfo.Dock = DockStyle.Fill;
        }

        private void CreateTrailerPanelPartsControls()
        {
            int pSkillsNameHeight = 32, pSkillsNameWidth = 32;

            string[] toolskillimgtooltip = new string[] { "Cargo", "Body", "Chassis", "Wheels" };
            Label partLabel, partnameLabel;
            Panel pbPanel;

            for (int i = 0; i < 4; i++)
            {
                //Create table layout
                TableLayoutPanel tbllPanel = new TableLayoutPanel();
                tableLayoutPanelTrailerDetails.Controls.Add(tbllPanel, 0, i);
                tbllPanel.Dock = DockStyle.Fill;
                tbllPanel.Margin = new Padding(0);
                //
                tbllPanel.Name = "tableLayoutPanelTrailerDetails" + toolskillimgtooltip[i];

                tbllPanel.ColumnCount = 3;
                tbllPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
                tbllPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                tbllPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
                tbllPanel.RowCount = 2;
                tbllPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
                tbllPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                //

                //FlowLayoutPanel
                FlowLayoutPanel flowPanel = new FlowLayoutPanel();
                flowPanel.FlowDirection = FlowDirection.LeftToRight;
                flowPanel.Margin = new Padding(0);
                flowPanel.Dock = DockStyle.Fill;
                flowPanel.WrapContents = false;

                tbllPanel.Controls.Add(flowPanel, 0, 0);
                tbllPanel.SetColumnSpan(flowPanel, 2);
                //
                //Part type
                partLabel = new Label();
                partLabel.Name = "labelTrailerPartName" + toolskillimgtooltip[i];
                partLabel.Text = toolskillimgtooltip[i];
                partLabel.AutoSize = true;
                partLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;
                partLabel.MinimumSize = new Size(36, partLabel.Height);

                flowPanel.Controls.Add(partLabel);

                //Part name
                partnameLabel = new Label();
                partnameLabel.Name = "labelTrailerPartDataName" + i;
                partnameLabel.Text = "";
                partnameLabel.AutoSize = true;
                partnameLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;

                flowPanel.Controls.Add(partnameLabel);

                //Part type image
                Panel imgpanel = new Panel();
                imgpanel.BorderStyle = BorderStyle.None;
                imgpanel.Size = new Size(pSkillsNameWidth, pSkillsNameHeight);
                imgpanel.Margin = new Padding(1);
                imgpanel.Name = "TrailerPartImg" + i.ToString();

                Bitmap bgimg = new Bitmap(TrailerPartsImg[i], pSkillsNameHeight, pSkillsNameWidth);
                imgpanel.BackgroundImage = bgimg;
                tbllPanel.Controls.Add(imgpanel, 0, 1);

                //Progress bar panel 
                pbPanel = new Panel();
                pbPanel.BorderStyle = BorderStyle.FixedSingle;
                pbPanel.Name = "progressbarTrailerPart" + i.ToString();
                pbPanel.Dock = DockStyle.Fill;
                tbllPanel.Controls.Add(pbPanel, 1, 1);

                //Repair button
                Button button = new Button();
                button.FlatStyle = FlatStyle.Flat;
                button.Dock = DockStyle.Fill;
                button.Margin = new Padding(1);

                button.Name = "buttonTrailerElRepair" + i.ToString();
                button.BackgroundImage = RepairImg;
                button.BackgroundImageLayout = ImageLayout.Zoom;
                button.Text = "";
                button.FlatAppearance.BorderSize = 0;
                button.Click += new EventHandler(buttonTrailerElRepair_Click);
                button.EnabledChanged += new EventHandler(buttonTrailerElRepair_EnabledChanged);

                tbllPanel.Controls.Add(button, 2, 1);
            }

            //License plate
            //label
            Label labelPlate = new Label();
            labelPlate.Name = "labelUserTrailerLicensePlate";
            labelPlate.Text = "License plate";
            labelPlate.Margin = new Padding(0);
            labelPlate.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            labelPlate.TextAlign = ContentAlignment.MiddleCenter;

            tableLayoutPanelTrailerLP.Controls.Add(labelPlate, 0, 0);

            //text
            Label lcPlate = new Label();
            lcPlate.Name = "labelLicensePlateTrailer";
            lcPlate.Text = "A 000 AA";
            lcPlate.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;
            lcPlate.Dock = DockStyle.Fill;
            lcPlate.TextAlign = ContentAlignment.MiddleLeft;

            tableLayoutPanelTrailerLP.Controls.Add(lcPlate, 1, 0);

            //button Edit
            Button buttonLPEdit = new Button();
            buttonLPEdit.Size = new Size(CustomizeImg.Width, CustomizeImg.Height);
            buttonLPEdit.Name = "buttonTrailerLicensePlateEdit";
            buttonLPEdit.BackgroundImage = CustomizeImg;
            buttonLPEdit.BackgroundImageLayout = ImageLayout.Zoom;
            buttonLPEdit.Text = "";
            buttonLPEdit.Margin = new Padding(3, 0, 3, 0);
            buttonLPEdit.Enabled = true;
            buttonLPEdit.Dock = DockStyle.Fill;
            buttonLPEdit.Click += new EventHandler(buttonTrailerLicensePlateEdit_Click);

            tableLayoutPanelTrailerLP.Controls.Add(buttonLPEdit, 2, 0);

            //image
            Panel LPpanel = new Panel();
            LPpanel.Dock = DockStyle.Fill;
            LPpanel.Margin = new Padding(0);
            LPpanel.Name = "TrailerLicensePlateIMG";
            LPpanel.BackgroundImageLayout = ImageLayout.Center;
            LPpanel.BorderStyle = BorderStyle.None;

            tableLayoutPanelTrailerLP.Controls.Add(LPpanel, 3, 0);
        }
        
        public void buttonTrailerLicensePlateEdit_Click(object sender, EventArgs e)
        {
            UserTrailerDictionary.TryGetValue(comboBoxUserTrailerCompanyTrailers.SelectedValue.ToString(), out UserCompanyTrailerData SelectedUserCompanyTrailer);
            string LicensePlateText = SelectedUserCompanyTrailer.TrailerMainData.license_plate.Value;

            FormLicensePlateEdit frm = new FormLicensePlateEdit(LicensePlateText);
            frm.StartPosition = FormStartPosition.CenterParent;

            if (frm.ShowDialog() == DialogResult.OK)
            {
                //Find label control
                Label lpText = groupBoxUserTrailerTrailerDetails.Controls.Find("labelLicensePlateTrailer", true).FirstOrDefault() as Label;

                SelectedUserCompanyTrailer.TrailerMainData.license_plate = new Save.DataFormat.SCS_String(frm.licenseplatetext);

                UpdateTrailerPanelLicensePlate();
            }
        }

        private void FillUserCompanyTrailerList()
        {
            if (UserTrailerDictionary is null)
                return;

            DataTable combDT = new DataTable();
            DataColumn dc = new DataColumn("UserTrailerNameless", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("TrailerType", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("TrailerName", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("GarageName", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("DriverName", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("TrailerState", typeof(string));
            combDT.Columns.Add(dc);

            CultureInfo ci = Thread.CurrentThread.CurrentUICulture;

            string stringIU = ResourceManagerMain.GetPlainString("InUse", ci),
                   stringIM = ResourceManagerMain.GetPlainString("ItemMissing", ci),
                   stringBT = ResourceManagerMain.GetPlainString("BodyType", ci),
                   stringAC = ResourceManagerMain.GetPlainString("AxlesCount", ci),
                   stringCT = ResourceManagerMain.GetPlainString("ChainType", ci);

            // The trailer origin (quick job / freight market / bought) is stored per row by
            // GetTrailerJobTypeLabel.
            DataColumn dcDisplay = new DataColumn("DisplayMember");
            dcDisplay.Expression = string.Format(
                "IIF(UserTrailerNameless <> 'null', " +
                "'[' + IIF(TrailerState <> '3', {0}, 'S') +'] ' + " +
                "IIF(GarageName <> '', {1} +' || ','') + " +
                "{2} + IIF(DriverName <> 'null', ' || " + stringIU + " - ' + {3},''), '" + stringIM + "')",
                "TrailerType", "GarageName", "TrailerName", "DriverName", "TrailerState");
            combDT.Columns.Add(dcDisplay);
            //

            // Trailer the player is using right now, used to mark and select it in the list.
            string currentTrailerRef = GetCurrentTrailerRef();

            combDT.Rows.Add("null"); // -- NONE --
            //

            foreach (KeyValuePair<string, UserCompanyTrailerData> UserTrailer in UserTrailerDictionary)
            {
                if (String.IsNullOrEmpty(UserTrailer.Key))
                    continue;

                if (UserTrailer.Value is null)
                    continue;

                if (UserTrailer.Value.TrailerMainData == null)
                    continue;

                if (UserTrailer.Value.Main)
                {
                    string trailerNameless = UserTrailer.Key; //link
                    string tmpTrailerName = "", tmpGarageName = "", tmpDriverName = "";
                    string tmpTrailerType = GetTrailerJobTypeLabel(UserTrailer.Value);
                    byte tmpTruckState = 1;

                    //Bought by the player
                    if (UserTrailer.Value.Users)
                    {
                        tmpTruckState = 2;

                        Garages tmpGrg = GaragesList.Find(x => x.Trailers.Contains(trailerNameless));

                        if (tmpGrg is null)
                            continue;

                        tmpGarageName = tmpGrg.GarageNameTranslated;
                    }

                    //Trailer type
                    Save.Items.Trailer tmpTrailerData = UserTrailer.Value.TrailerMainData;

                    string trailerdef = tmpTrailerData.trailer_definition;

                    if (UserTrailerDefDictionary.Count > 0)
                    {
                        if (UserTrailerDefDictionary.ContainsKey(trailerdef))
                        {
                            string[] trailerDefExtra = { stringBT, stringAC, stringCT };
                            string trailername = "";
                            int lCounter = 0;

                            Save.Items.Trailer_Def CurTrailerDef = UserTrailerDefDictionary[trailerdef];

                            addToString(CurTrailerDef.body_type.ToString());
                            addToString(CurTrailerDef.axles.ToString());
                            addToString(CurTrailerDef.chain_type.ToString());

                            void addToString(string _input)
                            {
                                if (!string.IsNullOrEmpty(_input))
                                {
                                    if (!string.IsNullOrEmpty(trailername))
                                        trailername += " | ";

                                    trailername += String.Format(trailerDefExtra[lCounter], CultureInfo.CurrentCulture.TextInfo.ToTitleCase(_input));
                                }

                                lCounter++;
                            }

                            tmpTrailerName = trailername;
                        }
                        else
                        {
                            tmpTrailerName = String.Join(" ", trailerdef.Split(new char[] { '.' }, StringSplitOptions.RemoveEmptyEntries).Where(x => x != "trailer_def"));
                        }
                    }
                    else
                    {
                        tmpTrailerName = trailerdef;
                    }

                    //Driver
                    tmpDriverName = UserDriverDictionary.Where(x => x.Value.AssignedTrailer == trailerNameless)?.SingleOrDefault().Key ?? "null";

                    if (!String.IsNullOrEmpty(tmpDriverName) && tmpDriverName != "null")
                    {
                        if (SiiNunitData.Player.drivers[0] == tmpDriverName)
                        {
                            tmpDriverName = "> " + Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile);
                        }
                        else
                        {
                            if (DriverNames.TryGetValue(tmpDriverName, out string _resultvalue))
                            {
                                if (!string.IsNullOrEmpty(_resultvalue))
                                {
                                    tmpDriverName = _resultvalue.TrimStart(new char[] { '+' });
                                }
                            }  
                        }
                    }

                    // Mark the trailer that is in use, so a trailer parked in a garage is not
                    // mistaken for a free one.
                    if (IsRealRef(currentTrailerRef) && trailerNameless == currentTrailerRef)
                        tmpDriverName = "> " + Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile);

                    //
                    combDT.Rows.Add(trailerNameless, tmpTrailerType, tmpTrailerName, tmpGarageName, tmpDriverName, tmpTruckState);
                }
            }

            combDT.DefaultView.Sort = "TrailerState, GarageName, TrailerName";

            comboBoxUserTrailerCompanyTrailers.ValueMember = "UserTrailerNameless";
            comboBoxUserTrailerCompanyTrailers.DisplayMember = "DisplayMember";
            comboBoxUserTrailerCompanyTrailers.DataSource = combDT;

            if (combDT.Rows.Count > 1)
            {
                comboBoxUserTrailerCompanyTrailers.Enabled = true;

                // Open the page on the trailer that is in use.
                if (IsRealRef(currentTrailerRef))
                    comboBoxUserTrailerCompanyTrailers.SelectedValue = currentTrailerRef;

                // The used trailer can be missing from the list (a trailer whose save block has no
                // accessories is skipped above). The combobox then keeps its default selection,
                // which is the "--- none ---" row: the details panel and both current-trailer
                // buttons would stay disabled for a trailer that is in use. Do not touch the
                // selection when nothing is attached - "--- none ---" is the right state then.
                if (IsRealRef(currentTrailerRef) && !IsTrailerInList(currentTrailerRef))
                    comboBoxUserTrailerCompanyTrailers.SelectedIndex = GetFirstTrailerRowIndex();
            }
            else
            {
                comboBoxUserTrailerCompanyTrailers.Enabled = false;

                comboBoxUserTrailerCompanyTrailers.SelectedValue = "null";
            }
        }

        /// <summary>
        /// Index of the first list entry that names a trailer. The list starts with the
        /// "--- none ---" row, and 0 is returned when that is the only one, so a selection
        /// always exists.
        /// </summary>
        private int GetFirstTrailerRowIndex()
        {
            for (int i = 0; i < comboBoxUserTrailerCompanyTrailers.Items.Count; i++)
            {
                DataRowView row = comboBoxUserTrailerCompanyTrailers.Items[i] as DataRowView;

                if (row != null && IsRealRef(row.Row[0].ToString()))
                    return i;
            }

            return 0;
        }

        /// <summary>
        /// True when the given trailer link has a row in the trailer dropdown.
        /// </summary>
        private bool IsTrailerInList(string _trailerRef)
        {
            DataTable combDT = comboBoxUserTrailerCompanyTrailers.DataSource as DataTable;

            if (combDT == null)
                return false;

            foreach (DataRow row in combDT.Rows)
                if (row[0].ToString() == _trailerRef)
                    return true;

            return false;
        }

        /// <summary>
        /// Label shown in the trailer dropdown. A bought trailer stays a bought trailer even when
        /// it is used for a cargo market job. A company trailer comes from player_job: a company
        /// truck means a quick job, a company trailer without a company truck means the freight
        /// market. Simplified Chinese shows these names; other languages keep the original short
        /// label (Q for a company trailer, U for a bought one).
        /// </summary>
        private string GetTrailerJobTypeLabel(UserCompanyTrailerData _trailerData)
        {
            bool chineseLabels = IsSimplifiedChineseUI();

            if (_trailerData.Users)
                return chineseLabels ? "玩家购入" : "U";

            Save.Items.Player_Job job = SiiNunitData == null ? null : SiiNunitData.Player_Job;

            if (job == null)
                return chineseLabels ? "玩家购入" : "U"; // No job block: fall back to the bought-trailer label.

            if (IsRealRef(job.company_truck))
                return chineseLabels ? "快速任务" : "Q";

            return chineseLabels ? "货运市场" : "Q";
        }

        /// <summary>
        /// A trailer that belongs to the player (player.trailers). The trailer lent by a running
        /// quick job is listed in the dropdown as well ([快速任务]).
        /// </summary>
        internal bool IsOwnedTrailer(string _trailerRef)
        {
            if (SiiNunitData == null || SiiNunitData.Player == null || !IsRealRef(_trailerRef))
                return false;

            try
            {
                return SiiNunitData.Player.trailers != null && SiiNunitData.Player.trailers.Contains(_trailerRef);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// The trailer the player is currently using.
        ///
        /// 1.62 does not use player.assigned_trailer any more - it reads "null" even while a
        /// trailer is attached (verified on the ETS2 1.62 save samples). The attached trailer is
        /// the one stored in the player_vehicles slot named by player.assigned_vehicles, i.e. the
        /// slot of the vehicle that is being driven. The legacy fields and the trailer lent by the
        /// running job are kept as fallbacks so pre-1.62 savefiles keep working.
        /// </summary>
        internal string GetCurrentTrailerRef()
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
                return "null";

            // 1) the trailer of the driven vehicle's slot (1.62)
            string assignedSlotKey = GetAssignedSlotKey();

            if (IsRealRef(assignedSlotKey))
                foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in GetVehicleSlots())
                    if (slot.Key == assignedSlotKey && IsRealRef(slot.Value.trailer))
                        return slot.Value.trailer;

            // 2) legacy saves keep the trailer on the player unit
            if (IsRealRef(SiiNunitData.Player.assigned_trailer))
                return SiiNunitData.Player.assigned_trailer;

            if (IsRealRef(SiiNunitData.Player.my_trailer))
                return SiiNunitData.Player.my_trailer;

            // 3) the trailer lent by the running job (quick job / freight market)
            if (SiiNunitData.Player_Job != null && IsRealRef(SiiNunitData.Player_Job.company_trailer))
                return SiiNunitData.Player_Job.company_trailer;

            return "null";
        }
        //
        private void UpdateTrailerPanelDetails()
        {
            for (byte i = 0; i < 4; i++)
                UpdateTrailerPanelProgressBar(i);

            CheckTrailerRepair();

            UpdateTrailerPanelLicensePlate();
        }

        private void UpdateTrailerPanelProgressBar(byte _number)
        {
            string trailerNameless = comboBoxUserTrailerCompanyTrailers.SelectedValue.ToString();

            UserTrailerDictionary.TryGetValue(trailerNameless, out UserCompanyTrailerData SelectedUserCompanyTrailer);

            if (SelectedUserCompanyTrailer == null)
                return;

            //Progres bar
            Panel progressBarPanel = groupBoxUserTrailerTrailerDetails.Controls.Find("progressbarTrailerPart" + _number, true).FirstOrDefault() as Panel;

            //Part name
            Label partLabel = groupBoxUserTrailerTrailerDetails.Controls.Find("labelTrailerPartDataName" + _number, true).FirstOrDefault() as Label;

            //Repair button
            Button repairButton = groupBoxUserTrailerTrailerDetails.Controls.Find("buttonTrailerElRepair" + _number, true).FirstOrDefault() as Button;

            if (progressBarPanel != null)
            {
                float _wear = 0,
                      _unfixableWear = 0,
                      _permanentWear = 0;
                string partType = "";
                bool cargoEmpty = false;

                // Get part type
                try
                {
                    switch (_number)
                    {
                        case 0:
                            partType = "cargo";
                            _wear = SelectedUserCompanyTrailer.TrailerMainData.cargo_damage;
                            break;  
                            
                        case 1:
                            partType = "body";
                            _wear = SelectedUserCompanyTrailer.TrailerMainData.trailer_body_wear;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                _unfixableWear = SelectedUserCompanyTrailer.TrailerMainData.trailer_body_wear_unfixable;
                            }

                            break;

                        case 2:
                            partType = "chassis";
                            _wear = SelectedUserCompanyTrailer.TrailerMainData.chassis_wear;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                _unfixableWear = SelectedUserCompanyTrailer.TrailerMainData.chassis_wear_unfixable;
                            }

                            break;

                        case 3:
                            partType = "tire";
                            if (SelectedUserCompanyTrailer.TrailerMainData.wheels_wear.Count > 0)
                                _wear = SelectedUserCompanyTrailer.TrailerMainData.wheels_wear.Sum() / SelectedUserCompanyTrailer.TrailerMainData.wheels_wear.Count;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                if (SelectedUserCompanyTrailer.TrailerMainData.wheels_wear_unfixable.Count > 0)
                                    _unfixableWear = SelectedUserCompanyTrailer.TrailerMainData.wheels_wear_unfixable.Sum() / 
                                                     SelectedUserCompanyTrailer.TrailerMainData.wheels_wear_unfixable.Count;
                            }

                            break;
                    }
                }
                catch
                {
                    repairButton.Enabled = false;
                    return;
                }

                // 1.49 

                _permanentWear = (float)SelectedUserCompanyTrailer.TrailerMainData.integrity_odometer / 5000000;

                //

                // Part name

                if (partLabel != null)
                {
                    string pnlText = null;

                    try
                    {
                        pnlText = SetTrailerPartLabelText(trailerNameless, SelectedUserCompanyTrailer.TrailerMainData, partType);
                    }
                    catch
                    {
                        // 无法解析的配件保留可读行，避免异常中断整个详情刷新。
                        pnlText = "none";
                    }

                    if (pnlText == null)
                    {
                        repairButton.Enabled = false;
                        progressBarPanel.BackgroundImage = null;
                        partLabel.Text = "";

                        return;
                    }
                    else
                    {
                        partLabel.Text = pnlText;
                        toolTipMain.SetToolTip(partLabel, pnlText);

                        cargoEmpty = partType == "cargo" && pnlText == "none";
                    }
                }
                //===

                //=== Repair button

                if (_wear == 0 && _unfixableWear == 0 && _permanentWear == 0)
                    repairButton.Enabled = false;
                else
                    repairButton.Enabled = true;

                //===

                // No cargo loaded: leave the row empty instead of showing zero wear as a full green bar.
                if (cargoEmpty)
                {
                    progressBarPanel.BackgroundImage = null;

                    return;
                }

                float totalWear = _wear + _unfixableWear + _permanentWear;

                //=== Progress bar

                SolidBrush ppen = new SolidBrush(Graphics_TSSET.GetProgressbarColor(totalWear));

                int x = 0, y = 0, 
                    pnlWidth = (int)(progressBarPanel.Width * (1 - (totalWear)));

                Bitmap progress = new Bitmap(progressBarPanel.Width, progressBarPanel.Height);

                using (Graphics g = Graphics.FromImage(progress))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                    g.FillRectangle(ppen, x, y, pnlWidth, progressBarPanel.Height);

                    int pnlWidthFixable = (int)(progressBarPanel.Width * _wear);

                    using (TextureBrush brush = new TextureBrush(VehicleIntegrityPBImg[0], WrapMode.Tile))
                    {
                        SolidBrush wearPen = new SolidBrush(Color.Yellow);
                        g.FillRectangle(wearPen, pnlWidth, 0, pnlWidthFixable, progressBarPanel.Height);

                        brush.TranslateTransform(pnlWidth, -4);
                        g.FillRectangle(brush, pnlWidth, 0, pnlWidthFixable, progressBarPanel.Height);
                    }

                    if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                    {
                        //1.49

                        int pnlWidthUnfixable = (int)(progressBarPanel.Width * _unfixableWear);

                        using (TextureBrush brush = new TextureBrush(VehicleIntegrityPBImg[1], WrapMode.Tile))
                        {
                            SolidBrush wearPen = new SolidBrush(Color.Orange);
                            g.FillRectangle(wearPen, pnlWidth + pnlWidthFixable, 0, pnlWidthUnfixable, progressBarPanel.Height);

                            brush.TranslateTransform(pnlWidth + pnlWidthFixable, 0);
                            g.FillRectangle(brush, pnlWidth + pnlWidthFixable, 0, pnlWidthUnfixable, progressBarPanel.Height);
                        }


                        int pnlWidthPermanent = (int)(progressBarPanel.Width * _permanentWear);

                        using (TextureBrush brush = new TextureBrush(VehicleIntegrityPBImg[2], WrapMode.Tile))
                        {
                            SolidBrush wearPen = new SolidBrush(Color.Red);
                            g.FillRectangle(wearPen, pnlWidth + pnlWidthFixable + pnlWidthUnfixable, 0, pnlWidthPermanent, progressBarPanel.Height);

                            brush.TranslateTransform(progressBarPanel.Width - (pnlWidthPermanent), 0);
                            g.FillRectangle(brush, progressBarPanel.Width - (pnlWidthPermanent), 0, pnlWidthPermanent, progressBarPanel.Height);
                        }

                        //1.49
                    }

                    int fontSize = 14;

                    string textPercent = ((int)((1 - totalWear) * 100)).ToString() + " %";
                    Font percentFont = new Font(FontFamily.GenericSansSerif, fontSize, FontStyle.Bold);

                    var textSize = g.MeasureString(textPercent, percentFont);

                    // Percent background

                    SolidBrush pbPen = new SolidBrush(Color.FromArgb(200, Color.White));
                    g.FillRectangle(pbPen, (progressBarPanel.ClientRectangle.Width - textSize.Width) / 2,
                                           (progressBarPanel.ClientRectangle.Height - textSize.Height) / 2, textSize.Width, textSize.Height);

                    //

                    StringFormat sf = new StringFormat();
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Alignment = StringAlignment.Center;

                    GraphicsPath p = new GraphicsPath();

                    p.AddString(
                        textPercent,                    // text to draw
                        percentFont.FontFamily,         // or any other font family
                        (int)percentFont.Style,         // font style (bold, italic, etc.)
                        fontSize,                       // em size
                        new Rectangle(0, 0, progressBarPanel.Width, progressBarPanel.Height),     // location where to draw text
                        sf);                            // set options here (e.g. center alignment)

                    g.FillPath(Brushes.Black, p);
                    g.DrawPath(Pens.Black, p);
                }

                progressBarPanel.BackgroundImage = progress;
                //===
            }
        }

        private string SetTrailerPartLabelText(string _trailerNameless, Save.Items.Trailer _trailerMainData, string _partType)
        {
            string pnlText = "";

            if (_partType == "cargo")
            {
                // The trailer in use takes its cargo from player_job, any other trailer from the
                // AI driver assigned to it.
                if (GetCurrentTrailerRef() == _trailerNameless)
                {
                    if (SiiNunitData.Player_Job != null)
                        pnlText = GetCargoDisplayName(SiiNunitData.Player_Job.cargo);
                }
                else
                {
                    var tmp = UserDriverDictionary.Select(tx => tx.Value).Where(tX => tX.AssignedTrailer == _trailerNameless).ToList();

                    if (tmp != null && tmp.Count > 0)
                        pnlText = GetCargoDisplayName(tmp[0].DriverJob.Cargo);
                }

                // The trailer itself knows which cargo it carries (its cargo accessory). That is
                // the only source for an owned trailer used by a cargo market job: the job keeps
                // player_job.company_trailer at "null" for those, and this build never fills the
                // AI driver job cargo in.
                if (pnlText == "")
                    pnlText = GetTrailerCargoDisplayName(_trailerMainData);

                // A Special Transport job (player_job.special points at an oversize_offer) carries
                // oversize cargo; tag the name so the trailer tab shows the job type right away.
                if (!string.IsNullOrEmpty(pnlText) && pnlText != "none" && IsSpecialTransportJob())
                    pnlText += IsSimplifiedChineseUI() ? "（⚠特种运输）" : "（⚠Special Transport）";
            }
            else
            {
                foreach (string accLink in _trailerMainData.accessories)
                {
                    if (!SiiNunitData.SiiNitems.ContainsKey(accLink))
                        continue;

                    dynamic accessoryDyn = SiiNunitData.SiiNitems[accLink];
                    Type accType = accessoryDyn.GetType();

                    if (accType.Name == "Vehicle_Accessory" && _partType != "tire")
                    {
                        Save.Items.Vehicle_Accessory accessoryThis = (Save.Items.Vehicle_Accessory)accessoryDyn;

                        if (accessoryThis.accType == _partType)
                        {
                            Save.DataFormat.SCS_String tmp = accessoryThis.data_path;
                            pnlText = tmp.Value.Split(new char[] { '/' }).Last().Split(new char[] { '.' }).First();

                            continue;
                        }

                        if (pnlText == "" && accessoryThis.accType == "basepart")
                        {
                            Save.DataFormat.SCS_String tmp = accessoryThis.data_path;
                            var datapathArray = tmp.Value.Split(new char[] { '/' });

                            if (datapathArray.Last() == "data.sii")
                                pnlText = datapathArray[datapathArray.Count() - 2];
                            else
                                pnlText = datapathArray.Last();

                            continue;
                        }
                    }

                    if (accType.Name == "Vehicle_Wheel_Accessory" && _partType == "tire")
                    {
                        Save.Items.Vehicle_Wheel_Accessory accessoryThis = (Save.Items.Vehicle_Wheel_Accessory)accessoryDyn;

                        if (accessoryThis.accType == "tire")
                        {
                            if (pnlText.Length != 0)
                                pnlText += " | ";

                            Save.DataFormat.SCS_String tmpString = accessoryThis.data_path;

                            pnlText += tmpString.Value.Split(new char[] { '/' }).Last().Split(new char[] { '.' }).First();
                            continue;
                        }
                    }
                }
            }

            if (pnlText == "")
                pnlText = "none";

            return pnlText;
        }

        /// <summary>
        /// 当前进行的任务是否为特种运输（Special Transport）。
        /// 这类存档会把 player_job.special 指向一个 oversize_offer，普通任务则为 "null"。
        /// </summary>
        private bool IsSpecialTransportJob()
        {
            if (SiiNunitData == null || SiiNunitData.Player_Job == null)
                return false;

            string special = SiiNunitData.Player_Job.special;

            return !string.IsNullOrEmpty(special) && special != "null";
        }

        /// <summary>
        /// Display name of a "cargo.xxx" link, translated when the language file knows it.
        /// </summary>
        private string GetCargoDisplayName(string _cargoLink)
        {
            if (string.IsNullOrEmpty(_cargoLink))
                return "";

            string cargoName = _cargoLink.Split(new char[] { '.' }).Last();

            if (string.IsNullOrEmpty(cargoName))
                return "";

            if (CargoLngDict.TryGetValue(cargoName, out string value) && !string.IsNullOrEmpty(value))
                return value;

            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(cargoName);
        }

        /// <summary>
        /// Cargo the given trailer currently carries, read from the cargo accessory the game adds
        /// to a trailer while cargo is loaded on it.
        /// </summary>
        private string GetTrailerCargoDisplayName(Save.Items.Trailer _trailerMainData)
        {
            if (_trailerMainData == null || _trailerMainData.accessories == null || SiiNunitData == null)
                return "";

            foreach (string accLink in _trailerMainData.accessories)
            {
                if (string.IsNullOrEmpty(accLink) || !SiiNunitData.SiiNitems.ContainsKey(accLink))
                    continue;

                dynamic accessoryDyn = SiiNunitData.SiiNitems[accLink];

                if (accessoryDyn.GetType().Name != "Vehicle_Cargo_Accessory")
                    continue;

                Save.Items.Vehicle_Cargo_Accessory cargoAccessory = (Save.Items.Vehicle_Cargo_Accessory)accessoryDyn;

                string cargoName = GetCargoDisplayName(cargoAccessory.cargo_data);

                if (cargoName != "")
                    return cargoName;
            }

            return "";
        }

        private void CheckTrailerRepair()
        {
            bool repairEnabled = false;
            Button repairTrailer = tableLayoutPanelUserTrailerControls.Controls.Find("buttonTrailerRepair", true).FirstOrDefault() as Button;

            for (byte i = 0; i < 4; i++)
            {
                try
                {
                    Button tmp = groupBoxUserTrailerTrailerDetails.Controls.Find("buttonTrailerElRepair" + i, true).FirstOrDefault() as Button;
                    if (tmp.Enabled)
                    {
                        repairEnabled = true;
                        break;
                    }
                }
                catch
                {
                    continue;
                }
            }

            repairTrailer.Enabled = repairEnabled;
        }

        private void UpdateTrailerPanelLicensePlate()
        {
            UserTrailerDictionary.TryGetValue(comboBoxUserTrailerCompanyTrailers.SelectedValue.ToString(), out UserCompanyTrailerData SelectedUserCompanyTrailer);

            string LicensePlate = SelectedUserCompanyTrailer.TrailerMainData.license_plate.Value;

            SCS.SCSLicensePlate thisLP = new SCS.SCSLicensePlate(LicensePlate, SCS.SCSLicensePlate.LPtype.Truck);

            //Find label control
            Label lpText = groupBoxUserTrailerTrailerDetails.Controls.Find("labelLicensePlateTrailer", true).FirstOrDefault() as Label;

            if (lpText != null)
            {
                lpText.Text = thisLP.LicensePlateTXT + " | ";

                CountriesLngDict.TryGetValue(thisLP.SourceLPCountry, out string value);

                if (!string.IsNullOrEmpty(value))
                    lpText.Text += value;
                else
                    lpText.Text += CultureInfo.InvariantCulture.TextInfo.ToTitleCase(thisLP.SourceLPCountry);
            }

            // ETS - 128x32 or ATS - 128x64 | 64x32
            Panel lpPanel = groupBoxUserTrailerTrailerDetails.Controls.Find("TrailerLicensePlateIMG", true).FirstOrDefault() as Panel;

            if (lpPanel != null)
                lpPanel.BackgroundImage = Graphics_TSSET.ResizeImage(thisLP.LicensePlateIMG, LicensePlateWidth[GameType], 32);
        }

        //Events
        private void comboBoxCompanyTrailers_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox cmbbx = sender as ComboBox;

            if (cmbbx.SelectedIndex != -1 && cmbbx.SelectedValue.ToString() != "null")
            {
                ToggleTrailerPartsCondition(true);

                groupBoxUserTrailerTrailerDetails.Enabled = true;
                groupBoxUserTrailerShareTrailerSettings.Enabled = true;

                buttonUserTrailerSelectCurrent.Enabled = true;
                tableLayoutPanelUserTrailerControls.Enabled = true;

                UpdateTrailerPanelDetails();
            }
            else
            {
                ToggleTrailerPartsCondition(false);

                groupBoxUserTrailerTrailerDetails.Enabled = false;
                groupBoxUserTrailerShareTrailerSettings.Enabled = false;

                if (!comboBoxUserTrailerCompanyTrailers.Enabled)
                    buttonUserTrailerSelectCurrent.Enabled = false;

                tableLayoutPanelUserTrailerControls.Enabled = false;
            }
        }
        
        private void groupBoxUserTrailerTrailerDetails_EnabledChanged(object sender, EventArgs e)
        {
            ToggleVisualTrailerDetails(groupBoxUserTrailerTrailerDetails.Enabled);
        }

        private void tableLayoutPanelUserTrailerControls_EnabledChanged(object sender, EventArgs e)
        {
            ToggleVisualTrailerControls(tableLayoutPanelUserTrailerControls.Enabled);
        }

        private void ToggleVisualTrailerDetails(bool _state)
        {
            for (int i = 0; i < 4; i++)
            {
                Control tmpButtonRepair = tabControlMain.TabPages["tabPageTrailer"].Controls.Find("buttonTrailerElRepair" + i.ToString(), true).FirstOrDefault();

                if (tmpButtonRepair == null)
                    continue;

                tmpButtonRepair.Enabled = _state;

                if (_state)
                    tmpButtonRepair.BackgroundImage = RepairImg;
                else
                    tmpButtonRepair.BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(RepairImg);
            }
        }

        private void ToggleVisualTrailerControls(bool _state)
        {
            Control tmpControl;

            string[] buttons = { "buttonTrailerRepair", "buttonTrailerInfo", "buttonTrailerLicensePlateEdit" };
            Image[] images = { RepairImg, CustomizeImg, CustomizeImg };

            for (int i = 0; i < buttons.Count(); i++)
            {
                try
                {
                    tmpControl = tabControlMain.TabPages["tabPageTrailer"].Controls.Find(buttons[i], true)[0];
                }
                catch
                {
                    continue;
                }

                if (_state && tmpControl.Enabled)
                    tmpControl.BackgroundImage = images[i];
                else
                    tmpControl.BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(images[i]);
            }
        }
        
        private void ToggleTrailerPartsCondition(bool _state)
        {
            if (!_state)
            {
                for (int i = 0; i < 4; i++)
                {
                    Label pnLabel = groupBoxUserTrailerTrailerDetails.Controls.Find("labelTrailerPartDataName" + i.ToString(), true).FirstOrDefault() as Label;

                    if (pnLabel != null)
                        pnLabel.Text = "";

                    Panel pbPanel = groupBoxUserTrailerTrailerDetails.Controls.Find("progressbarTrailerPart" + i.ToString(), true).FirstOrDefault() as Panel;

                    if (pbPanel != null)
                        pbPanel.BackgroundImage = null;

                }

                string lblLCname = "labelLicensePlateTrailer";
                Label lblLC = groupBoxUserTrailerTrailerDetails.Controls.Find(lblLCname, true).FirstOrDefault() as Label;

                if (lblLC != null)
                    lblLC.Text = "A 000 AA";

                string pnlname = "TrailerLicensePlateIMG";
                Panel LPPanel = groupBoxUserTrailerTrailerDetails.Controls.Find(pnlname, true).FirstOrDefault() as Panel;

                if (LPPanel != null)
                    LPPanel.BackgroundImage = null;
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    Button repairButton = groupBoxUserTrailerTrailerDetails.Controls.Find("buttonTrailerElRepair" + i, true).FirstOrDefault() as Button;

                    if (repairButton != null && repairButton.Enabled)
                        repairButton.BackgroundImage = RepairImg;
                }
            }
        }
        
        // Buttons
        
        // Main
        public void buttonTrailerRepair_Click(object sender, EventArgs e)
        {
            string trailerNameless = "", slaveTrailerNameless = "";
            Save.Items.Trailer selectedTrailerData;

            trailerNameless = comboBoxUserTrailerCompanyTrailers.SelectedValue.ToString();
            slaveTrailerNameless = trailerNameless;

            do
            {
                selectedTrailerData = SiiNunitData.SiiNitems[slaveTrailerNameless];

                selectedTrailerData.cargo_damage = 0;
                selectedTrailerData.trailer_body_wear = 0;
                selectedTrailerData.chassis_wear = 0;
                selectedTrailerData.wheels_wear = new List<Save.DataFormat.SCS_Float>();

                selectedTrailerData.trailer_body_wear_unfixable = 0;
                selectedTrailerData.chassis_wear_unfixable = 0;
                selectedTrailerData.wheels_wear_unfixable = new List<Save.DataFormat.SCS_Float>();

                selectedTrailerData.integrity_odometer = 0;
                selectedTrailerData.integrity_odometer_float_part = 0;

                slaveTrailerNameless = selectedTrailerData.slave_trailer;

                if (slaveTrailerNameless == "null")
                    break;

            } while (true);

            for (byte i = 0; i < 5; i++)
                UpdateTrailerPanelProgressBar(i);

            CheckTrailerRepair();
        }

        //
        //"Player's current trailer" - jumps the dropdown to the trailer that is being used
        private void buttonUserTrailerSelectCurrent_Click(object sender, EventArgs e)
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                UpdateStatusBarMessage.ShowMessageBox(this, "尚未加载存档。", "玩家当前挂车", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string currentTrailerRef = GetCurrentTrailerRef();

            if (!IsRealRef(currentTrailerRef) || !IsTrailerInList(currentTrailerRef))
            {
                // Nothing is attached right now (or the attached trailer is not listed because the
                // save has no accessories for it) - say so instead of leaving the click without any
                // visible reaction.
                UpdateStatusBarMessage.ShowMessageBox(this,
                    "没能找到玩家当前使用的挂车。\r\n"
                    + "如果游戏里正挂着挂车，请重新载入该存档后再试。",
                    "玩家当前挂车", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            comboBoxUserTrailerCompanyTrailers.SelectedValue = currentTrailerRef;

            if (comboBoxUserTrailerCompanyTrailers.SelectedIndex >= 0)
                comboBoxUserTrailerCompanyTrailers.Focus();
        }

        //"Set as the player's current trailer" - writes the selected trailer as the used one
        private void buttonUserTrailerSwitchCurrent_Click(object sender, EventArgs e)
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                UpdateStatusBarMessage.ShowMessageBox(this, "尚未加载存档，无法设置当前挂车。", "设为当前挂车", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DataRowView selectedRow = comboBoxUserTrailerCompanyTrailers.SelectedItem as DataRowView;

            if (selectedRow == null)
            {
                UpdateStatusBarMessage.ShowMessageBox(this, "请先在列表里选择一辆挂车。", "设为当前挂车", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // column 0 = the trailer link (player.trailers / the trailer lent by the running job)
            string trailerRef = selectedRow.Row[0].ToString();

            if (!IsRealRef(trailerRef))
                return;

            // A trailer lent by the running quick job cannot be the player's current trailer.
            if (!IsOwnedTrailer(trailerRef))
            {
                UpdateStatusBarMessage.ShowMessageBox(this,
                    "这是当前任务提供的挂车（[快速任务]），不属于玩家，无法设为当前挂车。\r\n"
                    + "请先在游戏里买下该挂车。",
                    "设为当前挂车", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string error = "";

            if (!SetCurrentTrailer(trailerRef, out error))
            {
                UpdateStatusBarMessage.ShowMessageBox(this, error, "设为当前挂车", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Re-read the list so the "in use" mark and the selection follow the new trailer.
            FillUserCompanyTrailerList();

            UpdateStatusBarMessage.ShowMessageBox(this,
                "已把选中的挂车设为玩家当前挂车。\r\n"
                + "请点击“保存存档”写回文件，再在游戏中读取该存档。",
                "设为当前挂车", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Stores the given trailer as the one the player uses. Writes the legacy
        /// player.assigned_trailer and the player_vehicles slot of the driven vehicle.
        /// </summary>
        internal bool SetCurrentTrailer(string _trailerRef, out string _error)
        {
            _error = "";

            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                _error = "尚未加载存档，无法设置当前挂车。";
                return false;
            }

            if (!IsRealRef(_trailerRef))
            {
                _error = "没有选中有效的挂车。";
                return false;
            }

            // legacy field: written by the game before 1.62, harmless in newer saves
            SiiNunitData.Player.assigned_trailer = _trailerRef;

            string assignedSlotKey = GetAssignedSlotKey();

            if (!IsRealRef(assignedSlotKey))
                return true;

            List<KeyValuePair<string, Save.Items.Player_Vehicles>> slots = GetVehicleSlots();

            foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                if (slot.Key == assignedSlotKey)
                {
                    slot.Value.trailer = _trailerRef;
                    slot.Value.stored_trailer_attached = true;

                    return true;
                }

            // The assignment slot is not part of the save (it was never read as a player_vehicles
            // block), so only the legacy field could be written.
            return true;
        }
        //Details
        public void buttonTrailerElRepair_Click(object sender, EventArgs e)
        {
            Button curbtn = sender as Button;

            //Get button index
            Regex reDigits = new Regex(@"\d+");
            Match reMatch = reDigits.Match(curbtn.Name);

            byte buttonIndex = SaveNumber.Parse(reMatch.Value).ClampToByte();

            //
            string trailerNameless = "", slaveTrailerNameless = "";
            Save.Items.Trailer selectedTrailerData;

            trailerNameless = comboBoxUserTrailerCompanyTrailers.SelectedValue.ToString();
            slaveTrailerNameless = trailerNameless;

            do
            {
                selectedTrailerData = SiiNunitData.SiiNitems[slaveTrailerNameless];

                switch (buttonIndex)
                {
                    case 0:
                        selectedTrailerData.cargo_damage = 0;
                        break;

                    case 1:
                        selectedTrailerData.trailer_body_wear = 0;
                        selectedTrailerData.trailer_body_wear_unfixable = 0;

                        break;

                    case 2:
                        selectedTrailerData.chassis_wear = 0;
                        selectedTrailerData.chassis_wear_unfixable = 0;
                        break;

                    case 3:
                        selectedTrailerData.wheels_wear = new List<Save.DataFormat.SCS_Float>();
                        selectedTrailerData.wheels_wear_unfixable = new List<Save.DataFormat.SCS_Float>();
                        break;
                }

                slaveTrailerNameless = selectedTrailerData.slave_trailer;

                if (slaveTrailerNameless == "null")
                    break;

            } while (true);

            UpdateTrailerPanelProgressBar(buttonIndex);

            CheckTrailerRepair();
        }

        public void buttonTrailerElRepair_EnabledChanged(object sender, EventArgs e)
        {
            Button tmpButton = sender as Button;

            if (tmpButton.Enabled)
                tmpButton.BackgroundImage = RepairImg;
            else
                tmpButton.BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(RepairImg);
        }

        //end User Trailer tab
    }
}