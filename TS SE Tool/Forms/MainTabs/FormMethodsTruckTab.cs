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

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Global;
using System.Threading;
using S16.Drawing;
using TS_SE_Tool.Save;

namespace TS_SE_Tool
{
    public partial class FormMain
    {
        //User Trucks tab
        private void CreateTruckPanelControls()
        {
            CreateTruckPanelMainButtons();
            CreateTruckPanelPartsControls();
        }

        private void CreateTruckPanelMainButtons()
        {
            int pHeight = RepairImg.Height, pOffset = 5, tOffset = comboBoxUserTruckCompanyTrucks.Location.Y;
            int topbutoffset = comboBoxUserTruckCompanyTrucks.Location.X + comboBoxUserTruckCompanyTrucks.Width + pOffset;

            Button buttonInfo = new Button();
            tableLayoutPanelUserTruckControls.Controls.Add(buttonInfo, 3, 0);
            buttonInfo.FlatStyle = FlatStyle.Flat;
            buttonInfo.Size = new Size(CustomizeImg.Width, CustomizeImg.Height);
            buttonInfo.Name = "buttonTruckVehicleEditor";
            buttonInfo.BackgroundImage = CustomizeImg;
            buttonInfo.BackgroundImageLayout = ImageLayout.Zoom;
            buttonInfo.Text = "";
            buttonInfo.FlatAppearance.BorderSize = 0;
            buttonInfo.Dock = DockStyle.Fill;
            buttonInfo.Click += new EventHandler(buttonUserTruckVehicleEditor_Click);

            Button buttonR = new Button();
            tableLayoutPanelUserTruckControls.Controls.Add(buttonR, 1, 0);
            buttonR.FlatStyle = FlatStyle.Flat;
            buttonR.Size = new Size(RepairImg.Height, RepairImg.Height);
            buttonR.Name = "buttonTruckRepair";
            buttonR.BackgroundImage = RepairImg;
            buttonR.BackgroundImageLayout = ImageLayout.Zoom;
            buttonR.Text = "";
            buttonR.FlatAppearance.BorderSize = 0;
            buttonR.Click += new EventHandler(buttonTruckRepair_Click);
            buttonR.EnabledChanged += new EventHandler(buttonElRepair_EnabledChanged);
            buttonR.Dock = DockStyle.Fill;

            Button buttonF = new Button();
            tableLayoutPanelUserTruckControls.Controls.Add(buttonF, 2, 0);
            buttonF.FlatStyle = FlatStyle.Flat;
            buttonF.Size = new Size(RepairImg.Height, RepairImg.Height);
            buttonF.Name = "buttonTruckReFuel";
            buttonF.BackgroundImage = RefuelImg;
            buttonF.BackgroundImageLayout = ImageLayout.Zoom;
            buttonF.Text = "";
            buttonF.FlatAppearance.BorderSize = 0;
            buttonF.Click += new EventHandler(buttonTruckReFuel_Click);
            buttonF.EnabledChanged += new EventHandler(buttonRefuel_EnabledChanged);
            buttonF.Dock = DockStyle.Fill;
        }

        private void CreateTruckPanelPartsControls()
        {
            int pSkillsNameHeight = 32, pSkillsNameWidth = 32;

            string[] toolskillimgtooltip = new string[] { "Engine", "Transmission", "Chassis", "Cabin", "Wheels" };
            Label partLabel, partnameLabel;
            Panel pbPanel;

            for (int i = 0; i < 5; i++)
            {
                //Create table layout
                TableLayoutPanel tbllPanel = new TableLayoutPanel();
                tableLayoutPanelTruckDetails.Controls.Add(tbllPanel, 0, i);
                tbllPanel.Dock = DockStyle.Fill;
                tbllPanel.Margin = new Padding(0);
                tbllPanel.Name = "tableLayoutPanelTruckDetails" + toolskillimgtooltip[i];

                tbllPanel.ColumnCount = 3;
                tbllPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
                tbllPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                tbllPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
                tbllPanel.RowCount = 2;
                tbllPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
                tbllPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

                FlowLayoutPanel flowPanel = new FlowLayoutPanel();
                flowPanel.FlowDirection = FlowDirection.LeftToRight;
                flowPanel.Margin = new Padding(0);
                flowPanel.Dock = DockStyle.Fill;
                flowPanel.WrapContents = false;

                tbllPanel.Controls.Add(flowPanel, 0, 0);
                tbllPanel.SetColumnSpan(flowPanel, 2);

                //Part type
                partLabel = new Label();
                partLabel.Name = "labelTruckPartName" + toolskillimgtooltip[i];
                partLabel.Text = toolskillimgtooltip[i];
                partLabel.AutoSize = true;
                partLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;
                partLabel.MinimumSize = new Size(36, partLabel.Height);

                flowPanel.Controls.Add(partLabel);

                //Part name
                partnameLabel = new Label();
                partnameLabel.Name = "labelTruckPartDataName" + i;
                partnameLabel.Text = "";
                partnameLabel.AutoSize = true;
                partnameLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;

                flowPanel.Controls.Add(partnameLabel);

                //Part type image
                Panel imgpanel = new Panel();
                imgpanel.BorderStyle = BorderStyle.None;
                imgpanel.Size = new Size(pSkillsNameWidth, pSkillsNameHeight);
                imgpanel.Margin = new Padding(1);
                imgpanel.Name = "TruckPartImg" + i.ToString();

                Bitmap bgimg = new Bitmap(TruckPartsImg[i], pSkillsNameHeight, pSkillsNameWidth);
                imgpanel.BackgroundImage = bgimg;
                tbllPanel.Controls.Add(imgpanel, 0, 1);

                //Progress bar panel 
                pbPanel = new Panel();
                pbPanel.BorderStyle = BorderStyle.FixedSingle;
                pbPanel.Name = "progressbarTruckPart" + i.ToString();
                pbPanel.Dock = DockStyle.Fill;
                tbllPanel.Controls.Add(pbPanel, 1, 1);

                //Repair button
                Button button = new Button();
                button.FlatStyle = FlatStyle.Flat;
                button.Dock = DockStyle.Fill;
                button.Margin = new Padding(1);

                button.Name = "buttonTruckElRepair" + i.ToString();
                button.BackgroundImage = RepairImg;
                button.BackgroundImageLayout = ImageLayout.Zoom;
                button.Text = "";
                button.FlatAppearance.BorderSize = 0;
                button.Click += new EventHandler(buttonElRepair_Click);
                button.EnabledChanged += new EventHandler(buttonElRepair_EnabledChanged);

                tbllPanel.Controls.Add(button, 2, 1);
            }

            //label - Fuel
            Label labelF = new Label();
            labelF.Name = "labelTruckDetailsFuel";
            labelF.Text = "Fuel";
            labelF.AutoSize = true;
            labelF.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            labelF.TextAlign = ContentAlignment.MiddleCenter;

            tableLayoutPanelTruckFuel.Controls.Add(labelF, 0, 0);

            //Fuel panel
            Panel Ppanelf = new Panel();
            Ppanelf.BorderStyle = BorderStyle.FixedSingle;
            Ppanelf.Dock = DockStyle.Fill;
            Ppanelf.Name = "progressbarTruckFuel";

            tableLayoutPanelTruckFuel.Controls.Add(Ppanelf, 0, 1);

            //License plate
            //label
            Label labelPlate = new Label();
            labelPlate.Name = "labelUserTruckLicensePlate";
            labelPlate.Text = "License plate";
            labelPlate.Margin = new Padding(0);
            labelPlate.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            labelPlate.TextAlign = ContentAlignment.MiddleCenter;

            tableLayoutPanelTruckLP.Controls.Add(labelPlate, 0, 0);

            //text
            Label lcPlate = new Label();
            lcPlate.Name = "labelLicensePlate";
            lcPlate.Text = "A 000 AA";
            lcPlate.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;
            lcPlate.Dock = DockStyle.Fill;
            lcPlate.TextAlign = ContentAlignment.MiddleLeft;

            tableLayoutPanelTruckLP.Controls.Add(lcPlate, 1, 0);

            //button Edit
            Button buttonLPEdit = new Button();
            buttonLPEdit.Size = new Size(CustomizeImg.Width, CustomizeImg.Height);
            buttonLPEdit.Name = "buttonTruckLicensePlateEdit";
            buttonLPEdit.BackgroundImage = CustomizeImg;
            buttonLPEdit.BackgroundImageLayout = ImageLayout.Zoom;
            buttonLPEdit.Text = "";
            buttonLPEdit.Margin = new Padding(3, 0, 3, 0);
            buttonLPEdit.Enabled = true;
            buttonLPEdit.Dock = DockStyle.Fill;
            buttonLPEdit.Click += new EventHandler(buttonTruckLicensePlateEdit_Click);            

            tableLayoutPanelTruckLP.Controls.Add(buttonLPEdit, 2, 0);

            //image
            Panel LPpanel = new Panel();
            LPpanel.Dock = DockStyle.Fill;
            LPpanel.Margin = new Padding(0);
            LPpanel.Name = "TruckLicensePlateIMG";
            LPpanel.BackgroundImageLayout = ImageLayout.Center;
            LPpanel.BorderStyle = BorderStyle.None;

            tableLayoutPanelTruckLP.Controls.Add(LPpanel, 3, 0);
        }

        public void buttonTruckLicensePlateEdit_Click(object sender, EventArgs e)
        {
            UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);
            string LicensePlateText = SelectedUserCompanyTruck.TruckMainData.license_plate.Value;

            FormLicensePlateEdit frm = new FormLicensePlateEdit(LicensePlateText);
            frm.StartPosition = FormStartPosition.CenterParent;

            if (frm.ShowDialog() == DialogResult.OK)
            {
                //Find label control
                Label lpText = groupBoxUserTruckTruckDetails.Controls.Find("labelLicensePlate", true).FirstOrDefault() as Label;

                SelectedUserCompanyTruck.TruckMainData.license_plate = new Save.DataFormat.SCS_String(frm.licenseplatetext);

                UpdateTruckPanelLicensePlate();
            }
        }

        private void FillUserCompanyTrucksList()
        {
            if (UserTruckDictionary == null)
                return;

            // Creating Data table

            DataTable combDT = new DataTable();
            DataColumn dc = new DataColumn("UserTruckNameless", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("TruckType", typeof(byte));
            combDT.Columns.Add(dc);

            dc = new DataColumn("TruckName", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("GarageName", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("DriverName", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("TruckState", typeof(byte));
            combDT.Columns.Add(dc);

            // Display label. TruckType stays a byte because the truck-list refill in FormMethods.cs
            // casts it.
            dc = new DataColumn("TruckTypeLabel", typeof(string));
            combDT.Columns.Add(dc);

            CultureInfo ci = Thread.CurrentThread.CurrentUICulture;

            // Job type label: full names in Simplified Chinese, the game's short Q/U labels elsewhere.
            bool chineseJobTypeLabels = IsSimplifiedChineseUI();

            string stringIU = ResourceManagerMain.GetPlainString("InUse", ci),
                   stringIM = ResourceManagerMain.GetPlainString("ItemMissing", ci);

            DataColumn dcDisplay = new DataColumn("DisplayMember");
            dcDisplay.Expression = string.Format(
                "IIF(UserTruckNameless <> 'null', " +
                "'[' + IIF(TruckState <> '3', {0}, 'S') +'] ' + " +
                "IIF(GarageName <> '', {1} +' || ','') + " +
                "{2} + IIF(DriverName <> 'null', ' || " + stringIU + " - ' + {3},''), '" + stringIM + "')",
                "TruckTypeLabel", "GarageName", "TruckName", "DriverName", "TruckState");
            combDT.Columns.Add(dcDisplay);


            // Truck the player is driving right now (see GetCurrentTruckRef).
            string currentTruckRef = GetCurrentTruckRef();

            //Iterate through User trucks
            foreach (KeyValuePair<string, UserCompanyTruckData> UserTruck in UserTruckDictionary)
            {
                if (String.IsNullOrEmpty(UserTruck.Key))
                    continue;

                if (UserTruck.Value == null)
                    continue;

                if (UserTruck.Value.TruckMainData == null)
                    continue;

                if (UserTruck.Value.TruckMainData.accessories.Count == 0)
                    continue;

                //Setup values
                string truckName = "undetected", 
                       truckNameless = UserTruck.Key; //link
                string tmpTruckName = "", tmpGarageName = "", tmpDriverName = "";
                byte tmpTruckType = 0, tmpTruckState = 1;
                string tmpTruckTypeLabel = UserTruck.Value.Users
                    ? (chineseJobTypeLabels ? "玩家购入" : "U")
                    : (chineseJobTypeLabels ? "快速任务" : "Q");

                //Bought by the player
                if (UserTruck.Value.Users)
                {
                    tmpTruckType = 1;

                    tmpTruckState = 2;

                    //Garage
                    tmpGarageName = GaragesList.Find(x => x.Vehicles.Contains(truckNameless)).GarageNameTranslated;
                }

                //Brand
                foreach (string accLink in UserTruck.Value.TruckMainData.accessories)
                {
                    if (!String.IsNullOrEmpty(accLink))
                        if (SiiNunitData.SiiNitems[accLink].GetType().Name == "Vehicle_Accessory")
                        {
                            var tmpAcc = (Save.Items.Vehicle_Accessory) SiiNunitData.SiiNitems[accLink];

                            if (tmpAcc.accType == "basepart")
                            {
                                if (!String.IsNullOrEmpty(tmpAcc.data_path))
                                {
                                    try
                                    {
                                        var tmpParts = tmpAcc.data_path.Split(new char[] { '"' }, StringSplitOptions.RemoveEmptyEntries)[0]
                                        .Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

                                        truckName = tmpParts[tmpParts.Length - 2];
                                    }
                                    catch
                                    {
                                        // data_path comes from the savefile (and from mods), so it can be
                                        // shaped unexpectedly. Losing the display name is cosmetic - fall
                                        // through and let the rest of the list load instead of aborting.
                                    }
                                }

                                break;
                            }
                        }
                }

                if (TruckBrandsLngDict.TryGetValue(truckName, out string truckNameValue))
                {
                    if (!String.IsNullOrEmpty(truckNameValue))
                    {
                        tmpTruckName = truckNameValue;
                    }
                    else
                    {
                        tmpTruckName = truckName;
                    }
                }
                else
                {
                    var tmpParts = truckName.Split(new char[] { '.' }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (string word in tmpParts)
                    {
                        tmpTruckName += Utilities.TextUtilities.CapitalizeWord(word) + " ";
                    }

                    tmpTruckName = tmpTruckName.TrimEnd(new char[] { ' ' });
                }

                //Driver
                Garages tmpGrg = GaragesList.Where(tX => tX.Vehicles.Contains(truckNameless))?.SingleOrDefault() ?? null;

                if (tmpGrg != null)
                {
                    tmpDriverName = tmpGrg.Drivers[tmpGrg.Vehicles.IndexOf(truckNameless)];
                }
                else
                {
                    tmpDriverName = UserDriverDictionary.Where(tX => tX.Value.AssignedTruck == truckNameless)?.SingleOrDefault().Key ?? "null";
                }

                if (!String.IsNullOrEmpty(tmpDriverName) && tmpDriverName != "null")
                {
                    if (SiiNunitData.Player.drivers[0] == tmpDriverName || tmpTruckType == 0)
                    {
                        tmpDriverName = "> " + Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile);
                    }
                    else
                    {
                        if (DriverNames.TryGetValue(tmpDriverName, out string _resultvalue))
                        {
                            if (!String.IsNullOrEmpty(_resultvalue))
                            {
                                tmpDriverName = _resultvalue.TrimStart(new char[] { '+' });
                            }
                        }
                    }
                }

                // The truck that is being driven right now. player.assigned_truck is "null" in
                // 1.62 savefiles, so the garage data alone leaves a driven truck without its
                // "in use" name - mark it explicitly.
                if (IsRealRef(currentTruckRef) && truckNameless == currentTruckRef)
                    tmpDriverName = "> " + Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile);

                // Add row
                combDT.Rows.Add(truckNameless, tmpTruckType, tmpTruckName, tmpGarageName, tmpDriverName, tmpTruckState, tmpTruckTypeLabel);
            }

            bool noTrucks = false;

            if (combDT.Rows.Count == 0)
            {
                combDT.Rows.Add("null"); // -- NONE --
                noTrucks = true;
            }

            combDT.DefaultView.Sort = "TruckState, GarageName, TruckName";

            comboBoxUserTruckCompanyTrucks.ValueMember = "UserTruckNameless";
            comboBoxUserTruckCompanyTrucks.DisplayMember = "DisplayMember";
            comboBoxUserTruckCompanyTrucks.DataSource = combDT;

            comboBoxUserTruckCompanyTrucks.Enabled = !noTrucks;

            if (noTrucks)
            {
                comboBoxUserTruckCompanyTrucks.SelectedValue = "null";
            }
            else
            {
                // The driven truck is named by player.assigned_vehicles; player.assigned_truck is
                // "null" in 1.62 savefiles. Selecting by that field would leave the combobox
                // empty, which disables the truck details box and both current-truck buttons.
                if (IsRealRef(currentTruckRef))
                    comboBoxUserTruckCompanyTrucks.SelectedValue = currentTruckRef;

                // The current truck can be missing from the list (a truck without accessories is
                // skipped above), and an empty selection would lock the whole panel: fall back to
                // the first entry so the page always stays usable.
                if (comboBoxUserTruckCompanyTrucks.SelectedIndex < 0)
                    comboBoxUserTruckCompanyTrucks.SelectedIndex = 0;
            }
        }

        private void UpdateTruckPanelDetails()
        {
            for (byte i = 0; i < 5; i++)
                UpdateTruckPanelProgressBar(i);

            CheckTruckRepair();

            UpdateTruckPanelFuel();
            UpdateTruckPanelLicensePlate();
        }

        private void UpdateTruckPanelProgressBar(byte _number)
        {
            UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);

            if (SelectedUserCompanyTruck == null)
                return;

            string pnlname = "progressbarTruckPart" + _number.ToString(), labelPartName = "labelTruckPartDataName" + _number.ToString();

            //Progres bar
            Panel pbPanel = groupBoxUserTruckTruckDetails.Controls.Find(pnlname, true).FirstOrDefault() as Panel;

            //Part name
            Label pnLabel = groupBoxUserTruckTruckDetails.Controls.Find(labelPartName, true).FirstOrDefault() as Label;

            //Repair button
            Button repairButton = groupBoxUserTruckTruckDetails.Controls.Find("buttonTruckElRepair" + _number, true).FirstOrDefault() as Button;

            if (pbPanel != null)
            {
                float _wear = 0,
                      _unfixableWear = 0,
                      _permanentWear = 0;
                string partType = "";

                // Part wear

                try
                {
                    switch (_number)
                    {
                        case 0:
                            partType = "engine";
                            _wear = SelectedUserCompanyTruck.TruckMainData.engine_wear;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                _unfixableWear = SelectedUserCompanyTruck.TruckMainData.engine_wear_unfixable;
                            }

                            break;

                        case 1:
                            partType = "transmission";
                            _wear = SelectedUserCompanyTruck.TruckMainData.transmission_wear;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                _unfixableWear = SelectedUserCompanyTruck.TruckMainData.transmission_wear_unfixable;
                            }

                            break;

                        case 2:
                            partType = "chassis";
                            _wear = SelectedUserCompanyTruck.TruckMainData.chassis_wear;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                _unfixableWear = SelectedUserCompanyTruck.TruckMainData.chassis_wear_unfixable;
                            }

                            break;

                        case 3:
                            partType = "cabin";
                            _wear = SelectedUserCompanyTruck.TruckMainData.cabin_wear;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                _unfixableWear = SelectedUserCompanyTruck.TruckMainData.cabin_wear_unfixable;
                            }

                            break;

                        case 4:
                            partType = "tire";
                            if (SelectedUserCompanyTruck.TruckMainData.wheels_wear.Count > 0)
                                _wear = SelectedUserCompanyTruck.TruckMainData.wheels_wear.Sum() / SelectedUserCompanyTruck.TruckMainData.wheels_wear.Count;

                            if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                            {
                                if (SelectedUserCompanyTruck.TruckMainData.wheels_wear_unfixable.Count > 0)
                                    _unfixableWear = SelectedUserCompanyTruck.TruckMainData.wheels_wear_unfixable.Sum() / SelectedUserCompanyTruck.TruckMainData.wheels_wear_unfixable.Count;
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

                _permanentWear = (float)SelectedUserCompanyTruck.TruckMainData.integrity_odometer / 5000000;


                // Part name

                if (pnLabel != null)
                {
                    pnLabel.Text = "";
                    string pnlText = "";

                    foreach (string accLink in SelectedUserCompanyTruck.TruckMainData.accessories)
                    {
                        dynamic accessoryDyn = SiiNunitData.SiiNitems[accLink];

                        Type accType = accessoryDyn.GetType();

                        if (accType.Name == "Vehicle_Accessory" && partType != "tire")
                        {
                            Save.Items.Vehicle_Accessory tmp = (Save.Items.Vehicle_Accessory)SiiNunitData.SiiNitems[accLink];

                            if (tmp.accType == partType)
                            {
                                pnlText = tmp.data_path.Split(new char[] { '"' })[1].Split(new char[] { '/' }).Last().Split(new char[] { '.' })[0];
                                break;
                            }
                        }
                        else if (accType.Name == "Vehicle_Wheel_Accessory" && partType == "tire")
                        {
                            Save.Items.Vehicle_Wheel_Accessory tmp = (Save.Items.Vehicle_Wheel_Accessory)accessoryDyn;

                            if (tmp.accType == "tire")
                            {
                                if (pnlText.Length != 0)
                                    pnlText += " | ";

                                pnlText += tmp.data_path.Split(new char[] { '"' })[1].Split(new char[] { '/' }).Last().Split(new char[] { '.' })[0];
                                continue;
                            }
                        }
                    }

                    pnLabel.Text = pnlText;
                    toolTipMain.SetToolTip(pnLabel, pnlText);
                }


                if (_wear == 0 && _unfixableWear == 0 && _permanentWear == 0)
                    repairButton.Enabled = false;
                else
                    repairButton.Enabled = true;


                float totalWear = _wear + _unfixableWear + _permanentWear;

                int x = 0, y = 0, 
                    pnlWidth = (int)(pbPanel.Width * (1 - (totalWear)));

                Bitmap progressBar = new Bitmap(pbPanel.Width, pbPanel.Height);

                using (Graphics g = Graphics.FromImage(progressBar))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                    SolidBrush pPen = new SolidBrush(Graphics_TSSET.GetProgressbarColor(totalWear));
                    g.FillRectangle(pPen, x, y, pnlWidth, pbPanel.Height);

                    int pnlWidthFixable = (int)(pbPanel.Width * _wear);

                    using (TextureBrush brush = new TextureBrush(VehicleIntegrityPBImg[0], WrapMode.Tile))
                    {
                        SolidBrush wearPen = new SolidBrush(Color.Yellow);
                        g.FillRectangle(wearPen, pnlWidth, 0, pnlWidthFixable, pbPanel.Height);

                        brush.TranslateTransform(pnlWidth, -4);
                        g.FillRectangle(brush, pnlWidth, 0, pnlWidthFixable, pbPanel.Height);
                    }

                    if (MainSaveFileInfoData.Version > (byte)saveVTV.v148)
                    {
                        //1.49

                        int pnlWidthUnfixable = (int)(pbPanel.Width * _unfixableWear);

                        using (TextureBrush brush = new TextureBrush(VehicleIntegrityPBImg[1], WrapMode.Tile))
                        {
                            SolidBrush wearPen = new SolidBrush(Color.Orange);
                            g.FillRectangle(wearPen, pnlWidth + pnlWidthFixable, 0, pnlWidthUnfixable, pbPanel.Height);

                            brush.TranslateTransform(pnlWidth + pnlWidthFixable, 0);
                            g.FillRectangle(brush, pnlWidth + pnlWidthFixable, 0, pnlWidthUnfixable, pbPanel.Height);
                        }


                        int pnlWidthPermanent = (int)(pbPanel.Width * _permanentWear);

                        using (TextureBrush brush = new TextureBrush(VehicleIntegrityPBImg[2], WrapMode.Tile))
                        {
                            SolidBrush wearPen = new SolidBrush(Color.Red);
                            g.FillRectangle(wearPen, pnlWidth + pnlWidthFixable + pnlWidthUnfixable, 0, pnlWidthPermanent, pbPanel.Height);

                            brush.TranslateTransform(pbPanel.Width - (pnlWidthPermanent), 0);
                            g.FillRectangle(brush, pbPanel.Width - (pnlWidthPermanent), 0, pnlWidthPermanent, pbPanel.Height);
                        }

                        //1.49
                    }

                    int fontSize = 14;

                    string textPercent = ((int)((1 - totalWear) * 100)).ToString() + " %";
                    Font percentFont = new Font(FontFamily.GenericSansSerif, fontSize, FontStyle.Bold);

                    var textSize = g.MeasureString(textPercent, percentFont);

                    // Percent background

                    SolidBrush pbPen = new SolidBrush(Color.FromArgb(200, Color.White));
                    g.FillRectangle(pbPen, (pbPanel.ClientRectangle.Width - textSize.Width) / 2, 
                                           (pbPanel.ClientRectangle.Height - textSize.Height) / 2, textSize.Width, textSize.Height);


                    StringFormat sf = new StringFormat();
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Alignment = StringAlignment.Center;

                    GraphicsPath p = new GraphicsPath();

                    p.AddString(
                        textPercent,                    // text to draw
                        percentFont.FontFamily,         // or any other font family
                        (int)percentFont.Style,         // font style (bold, italic, etc.)
                        fontSize,                       // em size
                        new Rectangle(0, 0, pbPanel.Width, pbPanel.Height),     // location where to draw text
                        sf);                            // set options here (e.g. center alignment)

                    g.FillPath(Brushes.Black, p);
                    g.DrawPath(Pens.Black, p);
                }


                pbPanel.BackgroundImage = progressBar;
            }
        }

        private void CheckTruckRepair()
        {
            bool repairEnabled = false;
            Button repairTruck = tableLayoutPanelUserTruckControls.Controls.Find("buttonTruckRepair", true).FirstOrDefault() as Button;

            for (byte i = 0; i < 5; i++)
            {
                try
                {
                    Button tmp = groupBoxUserTruckTruckDetails.Controls.Find("buttonTruckElRepair" + i, true).FirstOrDefault() as Button;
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

            repairTruck.Enabled = repairEnabled;
        }

        private void UpdateTruckPanelFuel()
        {
            UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);

            string pnlnamefuel = "progressbarTruckFuel";
            Panel pnlfuel = groupBoxUserTruckTruckDetails.Controls.Find(pnlnamefuel, true).FirstOrDefault() as Panel;

            Button refuelTruck = tableLayoutPanelUserTruckControls.Controls.Find("buttonTruckReFuel", true).FirstOrDefault() as Button;

            if (pnlfuel != null)
            {
                float _fuel = SelectedUserCompanyTruck.TruckMainData.fuel_relative;

                if (_fuel == 1)
                    refuelTruck.Enabled = false;
                else
                    refuelTruck.Enabled = true;

                SolidBrush ppen = new SolidBrush(Graphics_TSSET.GetProgressbarColor(1 - _fuel));
                int pnlheight = (int)(pnlfuel.Height * _fuel), 
                    x = 0, y = pnlfuel.Height - pnlheight;

                Bitmap progress = new Bitmap(pnlfuel.Width, pnlfuel.Height);

                using (Graphics g = Graphics.FromImage(progress))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.FillRectangle(ppen, x, y, pnlfuel.Width, pnlheight);

                    int fontSize = 14;

                    string textPercent = ((int)(_fuel * 100)).ToString() + " %";
                    Font percentFont = new Font(FontFamily.GenericSansSerif, fontSize, FontStyle.Bold);

                    var textSize = g.MeasureString(textPercent, percentFont);

                    // Percent background

                    SolidBrush pbPen = new SolidBrush(Color.FromArgb(200, Color.White));
                    g.FillRectangle(pbPen, (pnlfuel.ClientRectangle.Width - textSize.Width) / 2, (pnlfuel.ClientRectangle.Height - textSize.Height) / 2, textSize.Width, textSize.Height);


                    StringFormat sf = new StringFormat();
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Alignment = StringAlignment.Center;

                    GraphicsPath p = new GraphicsPath();

                    p.AddString(
                        textPercent,                    // text to draw
                        percentFont.FontFamily,         // or any other font family
                        (int)percentFont.Style,         // font style (bold, italic, etc.)
                        fontSize,                       // em size
                        new Rectangle(0, 0, pnlfuel.Width, pnlfuel.Height), // location where to draw text
                        sf);                            // set options here (e.g. center alignment)

                    g.FillPath(Brushes.Black, p);
                    g.DrawPath(Pens.Black, p);
                }

                pnlfuel.BackgroundImage = progress;
            }
        }
        
        private void UpdateTruckPanelLicensePlate()
        {
            UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);

            string LicensePlate = SelectedUserCompanyTruck.TruckMainData.license_plate.Value;

            SCS.SCSLicensePlate thisLP = new SCS.SCSLicensePlate(LicensePlate, SCS.SCSLicensePlate.LPtype.Truck);

            //Find label control
            Label lpText = groupBoxUserTruckTruckDetails.Controls.Find("labelLicensePlate", true).FirstOrDefault() as Label;

            if (lpText != null)
            {
                lpText.Text = thisLP.LicensePlateTXT + " | ";

                string value = null;
                CountriesLngDict.TryGetValue(thisLP.SourceLPCountry, out value);

                if (value != null && value != "")                
                    lpText.Text += value;
                else                
                    lpText.Text += CultureInfo.InvariantCulture.TextInfo.ToTitleCase(thisLP.SourceLPCountry);
            }

            Panel lpPanel = groupBoxUserTruckTruckDetails.Controls.Find("TruckLicensePlateIMG", true).FirstOrDefault() as Panel;
            if (lpPanel != null)
            {
                lpPanel.BackgroundImage = Graphics_TSSET.ResizeImage(thisLP.LicensePlateIMG, LicensePlateWidth[GameType], 32); //ETS - 128x32 or ATS - 128x64 | 64x32
            }
        }

        //Events
        private void comboBoxCompanyTrucks_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox cmbbx = sender as ComboBox;

            if (cmbbx.SelectedValue != null && cmbbx.SelectedValue.ToString() != "null") //cmbbx.SelectedIndex != -1 && 
            {
                ToggleTruckPartsCondition(true);

                groupBoxUserTruckTruckDetails.Enabled = true;
                groupBoxUserTruckShareTruckSettings.Enabled = true;

                buttonUserTruckSelectCurrent.Enabled = true;
                tableLayoutPanelUserTruckControls.Enabled = true;

                UpdateTruckPanelDetails();
            }
            else
            {
                ToggleTruckPartsCondition(false);

                groupBoxUserTruckTruckDetails.Enabled = false;
                groupBoxUserTruckShareTruckSettings.Enabled = false;

                buttonUserTruckSelectCurrent.Enabled = false;
                tableLayoutPanelUserTruckControls.Enabled = false;
            }
        }

        private void groupBoxUserTruckTruckDetails_EnabledChanged(object sender, EventArgs e)
        {
            ToggleVisualTruckDetails(groupBoxUserTruckTruckDetails.Enabled);
        }

        private void tableLayoutPanelUserTruckControls_EnabledChanged(object sender, EventArgs e)
        {
            ToggleVisualTruckControls(tableLayoutPanelUserTruckControls.Enabled);
        }

        private void ToggleVisualTruckDetails(bool _state)
        {
            for (int i = 0; i < 5; i++)
            {
                Control tmpButtonRepair = tabControlMain.TabPages["tabPageTruck"].Controls.Find("buttonTruckElRepair" + i.ToString(), true).FirstOrDefault();

                if (tmpButtonRepair == null)
                    continue;

                tmpButtonRepair.Enabled = _state;
                
                if (_state)
                    tmpButtonRepair.BackgroundImage = RepairImg;
                else
                    tmpButtonRepair.BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(RepairImg);                
            }
        }

        private void ToggleVisualTruckControls(bool _state)
        {
            Control tmpControl;

            string[] buttons = { "buttonTruckReFuel", "buttonTruckRepair", "buttonTruckVehicleEditor", "buttonTruckLicensePlateEdit" };
            Image[] images = { RefuelImg, RepairImg, CustomizeImg, CustomizeImg };

            for (int i = 0; i < buttons.Count(); i++)
            {
                try
                {
                    tmpControl = tabControlMain.TabPages["tabPageTruck"].Controls.Find(buttons[i], true)[0];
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

        private void ToggleTruckPartsCondition(bool _state)
        {
            if (!_state)
            {
                string lblname, pnlname;

                for (int i = 0; i < 5; i++)
                {
                    lblname = "labelTruckPartDataName" + i.ToString();
                    Label pnLabel = groupBoxUserTruckTruckDetails.Controls.Find(lblname, true).FirstOrDefault() as Label;

                    if (pnLabel != null)
                        pnLabel.Text = "";

                    pnlname = "progressbarTruckPart" + i.ToString();
                    Panel pbPanel = groupBoxUserTruckTruckDetails.Controls.Find(pnlname, true).FirstOrDefault() as Panel;

                    if (pbPanel != null)                    
                        pbPanel.BackgroundImage = null;                    
                }

                string pnlFname =  "progressbarTruckFuel";
                Panel pnlF = groupBoxUserTruckTruckDetails.Controls.Find(pnlFname, true).FirstOrDefault() as Panel;

                if (pnlF != null)                
                    pnlF.BackgroundImage = null;

                string lblLCname = "labelLicensePlate";
                Label lblLC = groupBoxUserTruckTruckDetails.Controls.Find(lblLCname, true).FirstOrDefault() as Label;

                if (lblLC != null)
                    lblLC.Text = "A 000 AA";

                pnlname = "TruckLicensePlateIMG";
                Panel LPPanel = groupBoxUserTruckTruckDetails.Controls.Find(pnlname, true).FirstOrDefault() as Panel;

                if (LPPanel != null)
                    LPPanel.BackgroundImage = null;
            }
        }
        //Current truck (1.62 player vehicle slots)
        /// <summary>
        /// Simple "points at something" test, shared by the vehicle helpers below.
        /// </summary>
        private static bool IsRealRef(string _ref)
        {
            return !string.IsNullOrEmpty(_ref) && _ref != "null";
        }

        /// <summary>
        /// Every player_vehicles block of the loaded save. 1.62 keeps one slot per parked
        /// vehicle plus the assigned slot of the vehicle that is being driven (the driven one
        /// therefore normally owns two slots: the parked twin with a city and the assigned one).
        /// </summary>
        private List<KeyValuePair<string, Save.Items.Player_Vehicles>> GetVehicleSlots()
        {
            List<KeyValuePair<string, Save.Items.Player_Vehicles>> slots = new List<KeyValuePair<string, Save.Items.Player_Vehicles>>();

            if (SiiNunitData == null)
                return slots;

            foreach (KeyValuePair<string, dynamic> item in SiiNunitData.SiiNitems)
            {
                Save.Items.Player_Vehicles slot = null;

                try
                {
                    slot = item.Value as Save.Items.Player_Vehicles;
                }
                catch
                {
                    // A slot of the wrong type is simply not a vehicle slot; skip it and keep going.
                    slot = null;
                }

                if (slot != null)
                    slots.Add(new KeyValuePair<string, Save.Items.Player_Vehicles>(item.Key, slot));
            }

            return slots;
        }

        /// <summary>
        /// A truck that belongs to the player (player.trucks). The truck lent by a running
        /// quick job is listed in the dropdown as well ([快速任务]).
        /// </summary>
        internal bool IsOwnedTruck(string _truckRef)
        {
            if (SiiNunitData == null || SiiNunitData.Player == null || !IsRealRef(_truckRef))
                return false;

            try
            {
                return SiiNunitData.Player.trucks != null && SiiNunitData.Player.trucks.Contains(_truckRef);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// player.assigned_vehicles_mode reads "truck" while a truck is being driven and
        /// "car" / "bus" while another vehicle type is. Saves written before 1.62 do not carry
        /// the field at all, so a missing value counts as "truck".
        /// </summary>
        private bool IsTruckVehicleMode()
        {
            string mode = null;

            try
            {
                mode = SiiNunitData.Player.assigned_vehicles_mode;
            }
            catch
            {
                return true;
            }

            if (!IsRealRef(mode))
                return true;

            mode = mode.Trim('"', ' ').ToLowerInvariant();

            return mode != "car" && mode != "bus";
        }

        /// <summary>
        /// Link of the truck the player is currently driving. Lookup order:
        ///   1) the vehicle of the slot named by player.assigned_vehicles (only while
        ///      assigned_vehicles_mode says a truck is driven),
        ///   2) the parked slot that carries a city,
        ///   3) player.assigned_truck (pre-1.62 savefiles),
        ///   4) player_job.company_truck (truck lent by the running job).
        /// player.assigned_truck is "null" in 1.62 savefiles even while a truck is driven.
        /// </summary>
        internal string GetCurrentTruckRef()
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
                return "null";

            // Another vehicle type is in use, so there is no current truck.
            if (!IsTruckVehicleMode())
                return "null";

            string assigned = null;

            try
            {
                assigned = SiiNunitData.Player.assigned_vehicles;
            }
            catch
            {
                // assigned_vehicles does not exist on pre-1.62 saves. Leave it empty so the lookup
                // below falls through to the legacy (assigned_truck / job) branches.
                assigned = null;
            }

            List<KeyValuePair<string, Save.Items.Player_Vehicles>> slots = GetVehicleSlots();

            // 1) the slot named by player.assigned_vehicles (the game writes the driven truck here)
            foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                if (slot.Key == assigned && IsOwnedTruck(slot.Value.vehicle))
                    return slot.Value.vehicle;

            // 2) the parked twin of the driven truck (the slot that carries the parking city).
            //    Only used when the assignment above is empty, so a merely parked truck is never
            //    reported as the driven one.
            if (!IsRealRef(assigned))
                foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                    if (IsOwnedTruck(slot.Value.vehicle) && IsRealRef(slot.Value.stored_vehicle_city))
                        return slot.Value.vehicle;

            // 3) legacy saves (pre-1.62, no player_vehicles slots)
            if (IsRealRef(SiiNunitData.Player.assigned_truck))
                return SiiNunitData.Player.assigned_truck;

            // 4) the truck lent by the running job
            if (SiiNunitData.Player_Job != null && IsRealRef(SiiNunitData.Player_Job.company_truck))
                return SiiNunitData.Player_Job.company_truck;

            return "null";
        }

        /// <summary>
        /// Slots owned through player.my_vehicles. The game claims every unit of this list while
        /// loading, so an assignment slot must never be listed here as well - the load aborts
        /// with "The unit ... referenced in the attribute 'assigned_vehicles' ... is already
        /// owned by something else". Game-written savefiles always keep the assignment slot out
        /// of my_vehicles.
        /// </summary>
        private List<string> GetParkedVehicleSlots()
        {
            List<string> result = new List<string>();

            if (SiiNunitData == null || SiiNunitData.Player == null)
                return result;

            try
            {
                if (SiiNunitData.Player.my_vehicles != null)
                    foreach (string item in SiiNunitData.Player.my_vehicles)
                        if (IsRealRef(item) && !result.Contains(item))
                            result.Add(item);
            }
            catch
            {
                // player.my_vehicles can be missing or half-loaded; the caller only needs the
                // slots that could be read, so return what we have instead of failing.
            }

            return result;
        }

// Filled once per session (see EnsureDriverNamesLoaded).
        private bool driverNamesFileChecked = false;

        private string GetAssignedSlotKey()
        {
            try
            {
                return SiiNunitData.Player.assigned_vehicles;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// True when the given vehicle also has a normal parking slot (a slot from
        /// my_vehicles), i.e. an assignment slot pointing at it can be reused.
        /// </summary>
        private bool IsParkedInSlot(List<KeyValuePair<string, Save.Items.Player_Vehicles>> _slots, List<string> _parkedSlots, string _vehicleRef)
        {
            if (!IsRealRef(_vehicleRef))
                return false;

            foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in _slots)
                if (_parkedSlots.Contains(slot.Key) && slot.Value.vehicle == _vehicleRef)
                    return true;

            return false;
        }

        /// <summary>
        /// Adds a fresh player_vehicles block (the game does the same when a vehicle without a
        /// parking slot is taken out) and returns its nameless link.
        /// </summary>
        private string CreateVehicleSlot()
        {
            if (SiiNunitData == null)
                return null;

            string nameless = null;

            try
            {
                // GetSpareNameless() starts from the last nameless of the save; outside of a
                // normal load (probes, headless callers) that cache is still null.
                if (namelessLast == null)
                    namelessLast = "";

                nameless = GetSpareNameless();
            }
            catch
            {
                // No spare nameless could be produced (empty registry, no loaded save); returning
                // null makes the caller keep the truck without a parking slot instead of crashing.
                nameless = null;
            }

            if (!IsRealRef(nameless) || SiiNunitData.SiiNitems.ContainsKey(nameless))
                return null;

            SiiNunitData.SiiNitems.Add(nameless, new Save.Items.Player_Vehicles());

            if (!SiiNunitData.NamelessControlList.Contains(nameless))
                SiiNunitData.NamelessControlList.Add(nameless);

            return nameless;
        }

        /// <summary>
        /// Moves the "player is driving this" mark of the garage data to the new truck.
        /// A garage block stores the driver at the same index as the vehicle, and the player
        /// driver there is what the game and the truck list show as "in use". The mark has to
        /// exist on exactly one truck.
        /// </summary>
        private void MovePlayerDriverMark(string _oldTruckRef, string _newTruckRef)
        {
            if (!IsRealRef(_newTruckRef) || SiiNunitData == null || SiiNunitData.Player == null)
                return;

            string playerDriver = null;

            try
            {
                if (SiiNunitData.Player.drivers != null && SiiNunitData.Player.drivers.Count > 0)
                    playerDriver = SiiNunitData.Player.drivers[0];
            }
            catch
            {
                playerDriver = null;
            }

            if (!IsRealRef(playerDriver))
                return;

            // The converted garage lists are what the save writes back.
            if (GaragesList != null)
                foreach (Garages garage in GaragesList)
                {
                    if (garage == null)
                        continue;

                    MovePlayerDriverMarkInLists(garage.Vehicles, garage.Drivers, playerDriver, _oldTruckRef, _newTruckRef);
                }

            // ... and the savefile blocks themselves, so the mark is right even without them.
            try
            {
                if (SiiNunitData.Economy != null && SiiNunitData.Economy.garages != null)
                    foreach (string garageKey in SiiNunitData.Economy.garages)
                    {
                        if (!IsRealRef(garageKey))
                            continue;

                        Save.Items.Garage garage = SiiNunitData.SiiNitems[garageKey] as Save.Items.Garage;

                        if (garage != null)
                            MovePlayerDriverMarkInLists(garage.vehicles, garage.drivers, playerDriver, _oldTruckRef, _newTruckRef);
                    }
            }
            catch
            {
                // The garage-list pass above already moved the mark; the savefile-block pass is a
                // safety net, so a block that cannot be read is skipped (mark stays as it was).
            }
        }

        private void MovePlayerDriverMarkInLists(List<string> _vehicles, List<string> _drivers, string _playerDriver, string _oldTruckRef, string _newTruckRef)
        {
            if (_vehicles == null || _drivers == null)
                return;

            int count = Math.Min(_vehicles.Count, _drivers.Count);

            // Drop the mark from every other truck of the player, the name has to appear once.
            for (int i = 0; i < count; i++)
            {
                string vehicle = _vehicles[i];

                if (_drivers[i] != _playerDriver || vehicle == _newTruckRef || !IsRealRef(vehicle))
                    continue;

                if (vehicle == _oldTruckRef || IsOwnedTruck(vehicle))
                    _drivers[i] = null;
            }

            for (int i = 0; i < count; i++)
                if (_vehicles[i] == _newTruckRef)
                {
                    _drivers[i] = _playerDriver;
                    return;
                }
        }

        /// <summary>
        /// Link of the player's own driver entry (always the first one of player.drivers).
        /// </summary>
        private string GetPlayerDriverRef()
        {
            try
            {
                if (SiiNunitData != null && SiiNunitData.Player != null && SiiNunitData.Player.drivers.Count > 0)
                    return SiiNunitData.Player.drivers[0];
            }
            catch
            {
                // No player block (or an empty driver list): callers treat null as "the player
                // driver is unknown" and simply keep the existing mark.
            }

            return null;
        }

        /// <summary>
        /// The AI driver that is driving the given truck. The garage block pairs its entries by
        /// index (garage.vehicles[i] belongs to garage.drivers[i]); "null" means no driver or the
        /// player himself.
        /// </summary>
        private string GetTruckDriverRef(string _truckRef)
        {
            if (!IsRealRef(_truckRef))
                return null;

            string playerDriver = GetPlayerDriverRef();

            if (GaragesList != null)
                foreach (Garages garage in GaragesList)
                {
                    if (garage == null)
                        continue;

                    string driver = GetGarageDriverForVehicle(garage.Vehicles, garage.Drivers, _truckRef, playerDriver);

                    if (driver != null)
                        return driver;
                }

            try
            {
                if (SiiNunitData != null && SiiNunitData.Economy != null && SiiNunitData.Economy.garages != null)
                    foreach (string garageKey in SiiNunitData.Economy.garages)
                    {
                        if (!IsRealRef(garageKey))
                            continue;

                        Save.Items.Garage garage = SiiNunitData.SiiNitems[garageKey] as Save.Items.Garage;

                        if (garage == null)
                            continue;

                        string driver = GetGarageDriverForVehicle(garage.vehicles, garage.drivers, _truckRef, playerDriver);

                        if (driver != null)
                            return driver;
                    }
            }
            catch
            {
                // The garage list pass above is the primary lookup; an unreadable savefile block
                // just means "no driver found" and the caller falls back to the player driver.
            }

            return null;
        }

        private static string GetGarageDriverForVehicle(List<string> _vehicles, List<string> _drivers, string _vehicleRef, string _playerDriver)
        {
            if (_vehicles == null || _drivers == null)
                return null;

            int index = _vehicles.IndexOf(_vehicleRef);

            if (index < 0 || index >= _drivers.Count)
                return null;

            string driver = _drivers[index];

            if (!IsRealRef(driver) || driver == _playerDriver)
                return null;

            return driver;
        }

/// <summary>
        /// Driver display name, same text as the truck list; falls back to the raw ref.
        /// </summary>
        private string GetDriverDisplayName(string _driverRef)
        {
            if (!IsRealRef(_driverRef))
                return "";

            string key = _driverRef.Trim().Trim('"');

            string name = LookupDriverName(key) ?? LookupDriverName(_driverRef);

            if (string.IsNullOrEmpty(name))
            {
                EnsureDriverNamesLoaded();

                name = LookupDriverName(key) ?? LookupDriverName(_driverRef);
            }

            if (string.IsNullOrEmpty(name))
                return _driverRef;

            return name.TrimStart(new char[] { '+' });
        }

        private string LookupDriverName(string _driverRef)
        {
            try
            {
                string name;

                if (DriverNames != null && !string.IsNullOrEmpty(_driverRef)
                    && DriverNames.TryGetValue(_driverRef, out name) && !string.IsNullOrEmpty(name))
                    return name;
            }
            catch
            {
// Null means "not found"; the caller shows the raw ref.
            }

            return null;
        }

/// <summary>
        /// Fills the driver name table for entries that are still missing.
        /// </summary>
        private void EnsureDriverNamesLoaded()
        {
            if (driverNamesFileChecked)
                return;

            driverNamesFileChecked = true;

            try
            {
                if (DriverNames == null)
                    DriverNames = new Dictionary<string, string>();

                // 只补未装载的条目，不覆盖已加载的值
                foreach (KeyValuePair<string, string> driverName in DriverNameTable.Build(GameType))
                {
                    if (!DriverNames.ContainsKey(driverName.Key))
                        DriverNames.Add(driverName.Key, driverName.Value);
                }
            }
            catch
            {
// Best effort: on failure the table stays as is and LookupDriverName returns the raw ref.
            }
        }

        /// <summary>
        /// 把 AI 司机条目写到指定卡车所在的车位。
        /// 交换卡车不用这个方法（改用「车位互换」：双方 garage.vehicles 互换，drivers 不动），
        /// 当前没有调用点。
        /// </summary>
        private void MoveDriverToTruck(string _driverRef, string _truckRef)
        {
            if (!IsRealRef(_driverRef) || !IsRealRef(_truckRef))
                return;

            if (GaragesList != null)
                foreach (Garages garage in GaragesList)
                {
                    if (garage == null)
                        continue;

                    MoveDriverToTruckInLists(garage.Vehicles, garage.Drivers, _driverRef, _truckRef);
                }

            try
            {
                if (SiiNunitData != null && SiiNunitData.Economy != null && SiiNunitData.Economy.garages != null)
                    foreach (string garageKey in SiiNunitData.Economy.garages)
                    {
                        if (!IsRealRef(garageKey))
                            continue;

                        Save.Items.Garage garage = SiiNunitData.SiiNitems[garageKey] as Save.Items.Garage;

                        if (garage != null)
                            MoveDriverToTruckInLists(garage.vehicles, garage.drivers, _driverRef, _truckRef);
                    }
            }
            catch
            {
                // The garage-list pass above already swapped the driver; an unreadable savefile
                // block is skipped so the swap still holds for everything that could be read.
            }
        }

        private static void MoveDriverToTruckInLists(List<string> _vehicles, List<string> _drivers, string _driverRef, string _truckRef)
        {
            if (_vehicles == null || _drivers == null)
                return;

            int count = Math.Min(_vehicles.Count, _drivers.Count);

            for (int i = 0; i < count; i++)
                if (_drivers[i] == _driverRef && _vehicles[i] != _truckRef)
                    _drivers[i] = null;

            for (int i = 0; i < count; i++)
                if (_vehicles[i] == _truckRef)
                {
                    _drivers[i] = _driverRef;
                    return;
                }
        }

        //=== 与司机交换卡车 =============================================================
        //
        // 1) 车位 = 索引：garage.vehicles[i] 与 garage.drivers[i] 是同一个车位。
        //    司机与卡车的对应只按索引确定，不读 driver_ai.assigned_truck。
        //
        // 2) 车换库：玩家车位放目标车，目标车所在的车位（司机车位）放玩家旧车，drivers 数组不变。
        //    车牌按新车库所属国家重发：取同车库另一辆车的车牌作模板，只改写号码字符。
        //
        // 3) 两条车辆记录一致：player.my_vehicles 的停车记录与 player.assigned_vehicles 的驾驶记录
        //    指向同一辆卡车；停车记录的 stored_vehicle_city 写玩家车位所在车库的城市。
        //=================================================================================

        /// <summary>
        /// 与司机交换卡车：玩家车位与司机车位互换车辆引用（两个车位可以在不同车库），drivers 数组不变；
        /// 然后把 player_vehicles 的停车记录指向目标车，驾驶记录由 SetCurrentTruck 写入。
        /// 任一侧车位不存在时返回 false，不写任何记录。
        /// </summary>
        private bool SwapTruckWithDriver(string _newTruckRef, string _oldTruckRef, string _driverRef, out string _error)
        {
            _error = "";

            if (!IsRealRef(_newTruckRef) || !IsRealRef(_oldTruckRef) || _newTruckRef == _oldTruckRef)
            {
                _error = "交换卡车需要一辆目标卡车和一辆玩家原来的卡车。";
                return false;
            }

            string playerDriver = GetPlayerDriverRef();
            string playerGarageCity = null;
            bool swapped = false;
            string playerGarageName = null, driverGarageName = null;
            int playerSlot = -1, driverSlot = -1;

            // 1) 界面车库列表：保存时 PrepareGaragesWrite 用它覆盖写回 sii 块，两块都要改
            if (GaragesList != null && GaragesList.Count > 0)
            {
                List<string> garageNames = new List<string>();
                List<List<string>> garageVehicles = new List<List<string>>();
                List<List<string>> garageDrivers = new List<List<string>>();

                foreach (Garages garage in GaragesList)
                {
                    if (garage == null || garage.Vehicles == null || garage.Drivers == null)
                        continue;

                    garageNames.Add(garage.GarageName);
                    garageVehicles.Add(garage.Vehicles);
                    garageDrivers.Add(garage.Drivers);
                }


                if (SwapTrucksInGarages(garageNames, garageVehicles, garageDrivers, playerDriver,
                        _newTruckRef, _oldTruckRef, out playerGarageName, out playerSlot, out driverGarageName, out driverSlot))
                {
                    swapped = true;
                    playerGarageCity = playerGarageName;

                    MirrorTruckSwapToSaveGarages(playerGarageName, playerSlot, driverGarageName, driverSlot, _newTruckRef, _oldTruckRef);
                }
            }

            // 2) 存档里的车库块本身（GaragesList 为空时）
            if (!swapped)
            {
                try
                {
                    List<string> garageNames = new List<string>();
                    List<List<string>> garageVehicles = new List<List<string>>();
                    List<List<string>> garageDrivers = new List<List<string>>();

                    if (SiiNunitData != null && SiiNunitData.Economy != null && SiiNunitData.Economy.garages != null)
                        foreach (string garageKey in SiiNunitData.Economy.garages)
                        {
                            if (!IsRealRef(garageKey))
                                continue;

                            Save.Items.Garage garage = SiiNunitData.SiiNitems[garageKey] as Save.Items.Garage;

                            if (garage == null || garage.vehicles == null || garage.drivers == null)
                                continue;

                            string[] parts = garageKey.Split(new char[] { '.' });

                            garageNames.Add(parts.Length > 1 ? parts[1] : garageKey);
                            garageVehicles.Add(garage.vehicles);
                            garageDrivers.Add(garage.drivers);
                        }


                    if (SwapTrucksInGarages(garageNames, garageVehicles, garageDrivers, playerDriver,
                            _newTruckRef, _oldTruckRef, out playerGarageName, out playerSlot, out driverGarageName, out driverSlot))
                    {
                        swapped = true;
                        playerGarageCity = playerGarageName;
                    }
                }
                catch
                {
                    // 车库块读取失败时按未交换处理
                }
            }

            if (!swapped)
            {
                _error = "找不到目标卡车的车位，或者找不到玩家原来那辆卡车的车位，无法完成车换库交换。\r\n"
                    + "请确认目标卡车停在车库里（司机 " + GetDriverDisplayName(_driverRef) + " 的车位），"
                    + "并且玩家当前驾驶的是自己的卡车。";
                return false;
            }

            // 3) 车牌按新车库所属国家重发：目标车进玩家车库、玩家旧车进司机车库
            ReRegisterVehiclePlate(_newTruckRef, playerGarageName);
            ReRegisterVehiclePlate(_oldTruckRef, driverGarageName);

            // 4) 两条车辆记录一致：停车记录指向目标车，驾驶记录由 SetCurrentTruck 写
            SyncPlayerParkedVehicleRecord(_newTruckRef, _oldTruckRef, playerGarageCity);

            return true;
        }

        /// <summary>
        /// 在多个车库里定位两个车位并交换车辆引用：玩家车位放目标车，司机车位放玩家旧车，drivers 不变。
        /// 司机车位 = 目标车所在的槽；玩家车位 = 装玩家旧车的槽，没有时取玩家司机条目所在的槽。
        /// 两个车位可以在同一个车库，也可以在不同车库。任一车位找不到时返回 false。
        /// </summary>
        private static bool SwapTrucksInGarages(List<string> _garageNames, List<List<string>> _vehicles, List<List<string>> _drivers,
            string _playerDriver, string _newTruckRef, string _oldTruckRef,
            out string _playerGarageName, out int _playerSlot, out string _driverGarageName, out int _driverSlot)
        {
            _playerGarageName = null;
            _playerSlot = -1;
            _driverGarageName = null;
            _driverSlot = -1;

            if (_garageNames == null || _vehicles == null || _drivers == null)
                return false;

            int garages = Math.Min(Math.Min(_garageNames.Count, _vehicles.Count), _drivers.Count);
            int driverGarage = -1;
            int playerGarage = -1;

            // 司机车位：目标车所在的槽
            for (int g = 0; g < garages; g++)
            {
                int slot = _vehicles[g].IndexOf(_newTruckRef);

                if (slot >= 0)
                {
                    driverGarage = g;
                    _driverSlot = slot;
                    break;
                }
            }

            if (driverGarage < 0)
                return false;

            // 玩家车位：装玩家旧车的槽
            for (int g = 0; g < garages; g++)
            {
                int slot = _vehicles[g].IndexOf(_oldTruckRef);

                if (slot >= 0)
                {
                    playerGarage = g;
                    _playerSlot = slot;
                    break;
                }
            }

            // 旧车没有车位记录时，取玩家司机条目所在的槽
            if (playerGarage < 0 && IsRealRef(_playerDriver))
                for (int g = 0; g < garages; g++)
                {
                    int count = Math.Min(_vehicles[g].Count, _drivers[g].Count);

                    for (int i = 0; i < count; i++)
                        if (_drivers[g][i] == _playerDriver)
                        {
                            playerGarage = g;
                            _playerSlot = i;
                            break;
                        }

                    if (playerGarage >= 0)
                        break;
                }

            if (playerGarage < 0)
                return false;

            // 同一个车位说明两辆车重合，不做交换
            if (playerGarage == driverGarage && _playerSlot == _driverSlot)
                return false;

            _vehicles[playerGarage][_playerSlot] = _newTruckRef;
            _vehicles[driverGarage][_driverSlot] = _oldTruckRef;

            _playerGarageName = _garageNames[playerGarage];
            _driverGarageName = _garageNames[driverGarage];

            return true;
        }

        /// <summary>
        /// 把列表里完成的交换镜像到存档的车库块：玩家车库的玩家车位放目标车，司机车库的司机车位放玩家旧车。
        /// 两个车位可能在同一个车库，两个位置都要写。
        /// </summary>
        private void MirrorTruckSwapToSaveGarages(string _playerGarageName, int _playerSlot, string _driverGarageName, int _driverSlot,
            string _newTruckRef, string _oldTruckRef)
        {
            try
            {
                if (SiiNunitData == null || SiiNunitData.Economy == null || SiiNunitData.Economy.garages == null)
                    return;

                foreach (string garageKey in SiiNunitData.Economy.garages)
                {
                    if (!IsRealRef(garageKey))
                        continue;

                    string[] parts = garageKey.Split(new char[] { '.' });
                    string name = parts.Length > 1 ? parts[1] : garageKey;

                    bool isPlayerGarage = name == _playerGarageName;
                    bool isDriverGarage = name == _driverGarageName;

                    if (!isPlayerGarage && !isDriverGarage)
                        continue;

                    Save.Items.Garage garage = SiiNunitData.SiiNitems[garageKey] as Save.Items.Garage;

                    if (garage == null || garage.vehicles == null)
                        continue;

                    if (isPlayerGarage && _playerSlot >= 0 && _playerSlot < garage.vehicles.Count)
                        garage.vehicles[_playerSlot] = _newTruckRef;

                    if (isDriverGarage && _driverSlot >= 0 && _driverSlot < garage.vehicles.Count)
                        garage.vehicles[_driverSlot] = _oldTruckRef;
                }
            }
            catch
            {
                // 块侧镜像失败不影响列表交换（保存时列表会覆盖写回）
            }
        }

// 车牌重发用的随机源（同一进程内复用，避免同种子）
        private static readonly Random plateRandom = new Random();

        /// <summary>
        /// 车辆换库后按新车库所属国家重发车牌：从同车库另一辆车取车牌模板，
        /// 保留模板里的标签与图元，只改写号码字符（数字换数字、字母换字母），分隔符不变。
        /// 车库内没有可参照的车牌，或车牌已经属于该国时，不改写。
        /// </summary>
        private bool ReRegisterVehiclePlate(string _truckRef, string _garageName)
        {
            Save.Items.Vehicle vehicle = GetVehicleUnit(_truckRef);

            if (vehicle == null)
                return false;

            string template = FindPlateTemplate(_garageName, _truckRef);

            if (string.IsNullOrEmpty(template))
                return false;

            // 车牌已经属于该车库的国家，不需要重发
            if (GetPlateCountry(template) == GetPlateCountry(vehicle.license_plate.ToString()))
                return false;

            string newPlate = BuildPlateFromTemplate(template);

            if (string.IsNullOrEmpty(newPlate))
                return false;

            vehicle.license_plate = newPlate;

            return true;
        }

        /// <summary>
        /// 取单位对应的车辆块，不是车辆时返回 null。
        /// </summary>
        private Save.Items.Vehicle GetVehicleUnit(string _truckRef)
        {
            if (SiiNunitData == null || !IsRealRef(_truckRef))
                return null;

            try
            {
                return SiiNunitData.SiiNitems[_truckRef] as Save.Items.Vehicle;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 在指定车库里找一辆其它车的车牌作为模板：同一车库的车都按该车库所在国家的格式登记。
        /// 找不到返回 null。
        /// </summary>
        private string FindPlateTemplate(string _garageName, string _excludeTruckRef)
        {
            if (SiiNunitData == null || SiiNunitData.Economy == null || SiiNunitData.Economy.garages == null || !IsRealRef(_garageName))
                return null;

            foreach (string garageKey in SiiNunitData.Economy.garages)
            {
                if (!IsRealRef(garageKey))
                    continue;

                string[] parts = garageKey.Split(new char[] { '.' });

                if ((parts.Length > 1 ? parts[1] : garageKey) != _garageName)
                    continue;

                Save.Items.Garage garage = SiiNunitData.SiiNitems[garageKey] as Save.Items.Garage;

                if (garage == null || garage.vehicles == null)
                    return null;

                foreach (string truckRef in garage.vehicles)
                {
                    if (!IsRealRef(truckRef) || truckRef == _excludeTruckRef)
                        continue;

                    Save.Items.Vehicle other = GetVehicleUnit(truckRef);

                    if (other == null)
                        continue;

                    string plate = other.license_plate.ToString();

                    if (IsRealRef(GetPlateCountry(plate)))
                        return plate;
                }

                return null;
            }

            return null;
        }

        /// <summary>
        /// 车牌的国家码：最后一个 '|' 之后、结尾引号之前的部分。
        /// </summary>
        private static string GetPlateCountry(string _plate)
        {
            if (string.IsNullOrEmpty(_plate))
                return "";

            int bar = _plate.LastIndexOf('|');

            if (bar < 0)
                return "";

            return _plate.Substring(bar + 1).TrimEnd('"');
        }

        /// <summary>
        /// 按模板生成新号码的车牌：标签（&lt;...&gt;）与国家码原样保留，
        /// 标签外的字母与数字逐个随机替换，分隔符（-、空格等）保持原样。
        /// 与存档里已有的车牌重号时重试，50 次仍冲突则返回 null。
        /// </summary>
        private string BuildPlateFromTemplate(string _template)
        {
            if (string.IsNullOrEmpty(_template))
                return null;

            int bar = _template.LastIndexOf('|');

            if (bar < 0)
                return null;

            string head = _template.Substring(0, bar);
            string tail = _template.Substring(bar);
            List<string> existing = GetExistingPlates();

            for (int attempt = 0; attempt < 50; attempt++)
            {
                string candidate = RandomizePlateText(head) + tail;

                if (!existing.Contains(candidate))
                    return candidate;
            }

            return null;
        }

        /// <summary>
        /// 只改写标签外文本里的字母与数字：数字换数字、字母换字母，其余字符照抄。
        /// </summary>
        private static string RandomizePlateText(string _head)
        {
            System.Text.StringBuilder result = new System.Text.StringBuilder(_head.Length);
            bool insideTag = false;

            foreach (char c in _head)
            {
                if (c == '<')
                    insideTag = true;

                if (insideTag)
                {
                    result.Append(c);

                    if (c == '>')
                        insideTag = false;

                    continue;
                }

                if (c >= '0' && c <= '9')
                    result.Append((char)('0' + plateRandom.Next(10)));
                else if (c >= 'A' && c <= 'Z')
                    result.Append((char)('A' + plateRandom.Next(26)));
                else if (c >= 'a' && c <= 'z')
                    result.Append((char)('a' + plateRandom.Next(26)));
                else
                    result.Append(c);
            }

            return result.ToString();
        }

        /// <summary>
        /// 存档里所有车辆的车牌，用于避免重号。
        /// </summary>
        private List<string> GetExistingPlates()
        {
            List<string> plates = new List<string>();

            if (SiiNunitData == null)
                return plates;

            foreach (KeyValuePair<string, dynamic> item in SiiNunitData.SiiNitems)
            {
                Save.Items.Vehicle vehicle = item.Value as Save.Items.Vehicle;

                if (vehicle == null)
                    continue;

                plates.Add(vehicle.license_plate.ToString());
            }

            return plates;
        }

        /// <summary>
        /// 把 player.my_vehicles 指认的停车记录的车辆改成目标车，
        /// stored_vehicle_city 写成玩家车位所在车库的城市。
        /// stored_vehicle_placement 保持原值，assigned_vehicles 槽由 SetCurrentTruck 写。
        /// </summary>
        private void SyncPlayerParkedVehicleRecord(string _newTruckRef, string _oldTruckRef, string _garageCity)
        {
            List<string> parkedSlots = GetParkedVehicleSlots();
            List<KeyValuePair<string, Save.Items.Player_Vehicles>> slots = GetVehicleSlots();

            foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
            {
                if (!parkedSlots.Contains(slot.Key))
                    continue;

                if (slot.Value.vehicle != _oldTruckRef)
                    continue;

                slot.Value.vehicle = _newTruckRef;

                if (IsRealRef(_garageCity))
                    slot.Value.stored_vehicle_city = "city." + _garageCity;
            }
        }

        /// <summary>
        /// Sets the driven truck (1.62 player_vehicles model):
        ///   - player.assigned_vehicles points at a slot that holds the new truck; that slot is
        ///     never one of player.my_vehicles (see GetParkedVehicleSlots), and a fresh
        ///     player_vehicles block is added when the save has no spare one,
        ///   - player.assigned_vehicles_mode / my_vehicles_mode are written as "truck",
        ///   - the slot assigned to the truck driven before is released, its parking slot stays
        ///     untouched, so that truck keeps its parking place,
        ///   - the player's garage driver mark moves to the new truck,
        ///   - player.trucks is never modified: the truck stays owned.
        /// Savefiles without any player_vehicles block are pre-1.62 and use
        /// SetCurrentTruckLegacy instead.
        ///
        /// _movePlayerDriverMark: false when the caller already swapped the slots (see
        /// SwapTruckWithDriver); the drivers array then stays as it is.
        /// </summary>
        internal bool SetCurrentTruck(string _truckRef, out string _error, bool _movePlayerDriverMark = true)
        {
            _error = "";

            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                _error = "尚未加载存档，无法设置当前卡车。";
                return false;
            }

            if (!IsRealRef(_truckRef))
            {
                _error = "没有选中有效的卡车。";
                return false;
            }

            List<KeyValuePair<string, Save.Items.Player_Vehicles>> slots = GetVehicleSlots();

            // No player_vehicles slots = pre-1.62 savefile: use the assigned_truck path, which
            // also accepts the truck lent by a running quick job.
            if (slots.Count == 0)
                return SetCurrentTruckLegacy(_truckRef, out _error);

            // A truck lent by the running quick job is not the player's and cannot be assigned.
            if (!IsOwnedTruck(_truckRef))
            {
                _error = "这是当前任务提供的车辆（[快速任务]），不属于玩家，无法设为当前卡车。\r\n请先在游戏里买下该卡车。";
                return false;
            }

            string assignedSlotKey = GetAssignedSlotKey();
            string oldTruckRef = GetCurrentTruckRef();

            // Units owned by player.my_vehicles. The assignment slot must stay outside of it.
            List<string> parkedSlots = GetParkedVehicleSlots();

            string targetAssigned = null;

            // 1) The slot the game already uses - the normal case, it is a dedicated slot.
            if (IsRealRef(assignedSlotKey) && !parkedSlots.Contains(assignedSlotKey))
                foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                    if (slot.Key == assignedSlotKey)
                    {
                        targetAssigned = slot.Key;
                        break;
                    }

            // 2) A spare slot outside the parked list (the game keeps a few of them free).
            if (targetAssigned == null)
                foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                    if (!parkedSlots.Contains(slot.Key) && !IsRealRef(slot.Value.vehicle))
                    {
                        targetAssigned = slot.Key;
                        break;
                    }

            // 3) A slot outside the parked list that only mirrors a truck which is parked in it
            //    anyway - its parking record stays, the slot itself is reused.
            if (targetAssigned == null)
                foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                    if (!parkedSlots.Contains(slot.Key) && IsParkedInSlot(slots, parkedSlots, slot.Value.vehicle))
                    {
                        targetAssigned = slot.Key;
                        break;
                    }

            // 4) The save has no slot left to use: add one, like the game does.
            if (targetAssigned == null)
                targetAssigned = CreateVehicleSlot();

            if (targetAssigned == null)
            {
                _error = "存档里找不到可用的车辆槽位（player_vehicles），请先在游戏里驾驶一次卡车。";
                return false;
            }

            // Release the assignment of the truck that was driven before. Only the assignment
            // slots (outside the parked list) are touched: the parking slot of that truck has to
            // keep pointing at it.
            foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
            {
                if (slot.Key == targetAssigned || parkedSlots.Contains(slot.Key))
                    continue;

                if (IsRealRef(oldTruckRef) && slot.Value.vehicle == oldTruckRef)
                    slot.Value.vehicle = "null";
            }

            // Hand the assignment to the selected truck.
            bool assignedWritten = false;

            foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                if (slot.Key == targetAssigned)
                {
                    slot.Value.vehicle = _truckRef;
                    slot.Value.stored_vehicle_city = "null";

                    assignedWritten = true;
                }

            // A slot created above is not part of the list taken before.
            if (!assignedWritten)
            {
                Save.Items.Player_Vehicles newSlot = null;

                try
                {
                    newSlot = SiiNunitData.SiiNitems[targetAssigned] as Save.Items.Player_Vehicles;
                }
                catch
                {
                    newSlot = null;
                }

                if (newSlot != null)
                {
                    newSlot.vehicle = _truckRef;
                    newSlot.stored_vehicle_city = "null";
                }
            }

            // 无城市的已拥有车辆停车槽为无效残留，释放以避免车辆被判定为重复使用。
            foreach (KeyValuePair<string, Save.Items.Player_Vehicles> slot in slots)
                if (parkedSlots.Contains(slot.Key) && IsOwnedTruck(slot.Value.vehicle)
                    && !IsRealRef(slot.Value.stored_vehicle_city))
                    slot.Value.vehicle = "null";

            try
            {
                SiiNunitData.Player.assigned_vehicles = targetAssigned;

                // Which vehicle category is in use. The game writes "truck" here while a truck is
                // driven (1.62 sample: assigned_vehicles_mode = truck with a Peterbilt assigned),
                // and it is the field the game reads back on load.
                SiiNunitData.Player.assigned_vehicles_mode = "truck";

                // my_vehicles_mode follows the driven vehicle type the same way (sample: "truck"
                // while the truck is driven, "car" while the car is).
                SiiNunitData.Player.my_vehicles_mode = "truck";
            }
            catch
            {
                _error = "写入 player.assigned_vehicles 失败。";
                return false;
            }

            // 交换卡车时车位已换好，玩家司机条目不移动
            if (_movePlayerDriverMark)
                MovePlayerDriverMark(oldTruckRef, _truckRef);

            return true;
        }

        /// <summary>
        /// Sets the driven truck for pre-1.62 savefiles (no player_vehicles slots):
        /// player.assigned_truck is written, and a truck lent by a running quick job is moved
        /// out of player_job.company_truck.
        /// </summary>
        private bool SetCurrentTruckLegacy(string _truckRef, out string _error)
        {
            _error = "";

            SiiNunitData.Player.assigned_truck = _truckRef;

            if (SiiNunitData.Player_Job != null)
            {
                if (!IsOwnedTruck(_truckRef))
                {
                    // the truck lent by the running quick job becomes the driven one
                    SiiNunitData.NamelessIgnoreList.Remove(_truckRef);

                    SiiNunitData.Player_Job.company_truck = _truckRef;
                }
                else if (IsRealRef(SiiNunitData.Player_Job.company_truck))
                {
                    if (SiiNunitData.Player_Job.company_truck != "null")
                        SiiNunitData.NamelessIgnoreList.Add(SiiNunitData.Player_Job.company_truck);

                    SiiNunitData.Player_Job.company_truck = "null";
                }
            }

            return true;
        }
        //Buttons
        public void buttonTruckReFuel_Click(object sender, EventArgs e)
        {
            UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);

            if (SelectedUserCompanyTruck == null)
                return;

            SelectedUserCompanyTruck.TruckMainData.fuel_relative = 1;

            UpdateTruckPanelFuel();
        }

        public void buttonTruckRepair_Click(object sender, EventArgs e)
        {
            UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);

            if (SelectedUserCompanyTruck == null)
                return;

            SelectedUserCompanyTruck.TruckMainData.engine_wear = 0;
            SelectedUserCompanyTruck.TruckMainData.transmission_wear = 0;
            SelectedUserCompanyTruck.TruckMainData.chassis_wear = 0;
            SelectedUserCompanyTruck.TruckMainData.cabin_wear = 0;
            SelectedUserCompanyTruck.TruckMainData.wheels_wear = new List<Save.DataFormat.SCS_Float>();

            SelectedUserCompanyTruck.TruckMainData.engine_wear_unfixable = 0;
            SelectedUserCompanyTruck.TruckMainData.transmission_wear_unfixable = 0;
            SelectedUserCompanyTruck.TruckMainData.chassis_wear_unfixable = 0;
            SelectedUserCompanyTruck.TruckMainData.cabin_wear_unfixable = 0;
            SelectedUserCompanyTruck.TruckMainData.wheels_wear_unfixable = new List<Save.DataFormat.SCS_Float>();

            SelectedUserCompanyTruck.TruckMainData.integrity_odometer = 0;
            SelectedUserCompanyTruck.TruckMainData.integrity_odometer_float_part = 0;

            for (byte i = 0; i < 5; i++)
                UpdateTruckPanelProgressBar(i);

            CheckTruckRepair();
        }
        public void buttonElRepair_Click(object sender, EventArgs e)
        {
            Button curbtn = sender as Button;
            byte bi = Convert.ToByte(curbtn.Name.Substring(19));

            UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);

            if (SelectedUserCompanyTruck == null)
                return;

            switch (bi)
            {
                case 0:
                    SelectedUserCompanyTruck.TruckMainData.engine_wear = 0;
                    SelectedUserCompanyTruck.TruckMainData.engine_wear_unfixable = 0;

                    break;
                case 1:
                    SelectedUserCompanyTruck.TruckMainData.transmission_wear = 0;
                    SelectedUserCompanyTruck.TruckMainData.transmission_wear_unfixable = 0;
                    break;
                case 2:
                    SelectedUserCompanyTruck.TruckMainData.chassis_wear = 0;
                    SelectedUserCompanyTruck.TruckMainData.chassis_wear_unfixable = 0;
                    break;
                case 3:
                    SelectedUserCompanyTruck.TruckMainData.cabin_wear = 0;
                    SelectedUserCompanyTruck.TruckMainData.cabin_wear_unfixable = 0;
                    break;
                case 4:
                    SelectedUserCompanyTruck.TruckMainData.wheels_wear = new List<Save.DataFormat.SCS_Float>();
                    SelectedUserCompanyTruck.TruckMainData.wheels_wear_unfixable = new List<Save.DataFormat.SCS_Float>();
                    break;
            }

            UpdateTruckPanelProgressBar(bi);
            CheckTruckRepair();
        }
        public void buttonElRepair_EnabledChanged(object sender, EventArgs e)
        {
            Button tmp = sender as Button;

            if (tmp.Enabled)
                tmp.BackgroundImage = RepairImg;
            else
                tmp.BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(RepairImg);
        }

        public void buttonRefuel_EnabledChanged(object sender, EventArgs e)
        {
            Button tmp = sender as Button;

            if (tmp.Enabled)
                tmp.BackgroundImage = RefuelImg;
            else
                tmp.BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(RefuelImg);
        }
        //"Select current truck" - jumps the dropdown to the truck the player is driving
        private void buttonUserTruckSelectCurrent_Click(object sender, EventArgs e)
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                UpdateStatusBarMessage.ShowMessageBox(this, "尚未加载存档。", "玩家当前卡车", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string currentTruckRef = GetCurrentTruckRef();

            if (!IsRealRef(currentTruckRef) || !IsTruckInList(currentTruckRef))
            {
                // Nothing is driven right now (or the driven truck is not listed because the save
                // has no accessories for it) - say so instead of leaving the click without any
                // visible reaction.
                UpdateStatusBarMessage.ShowMessageBox(this,
                    "没能找到玩家当前驾驶的卡车。\r\n"
                    + "如果游戏里正在驾驶卡车，请重新载入该存档后再试；"
                    + "客车 / 小车模式下没有当前卡车。",
                    "玩家当前卡车", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            comboBoxUserTruckCompanyTrucks.SelectedValue = currentTruckRef;

            if (comboBoxUserTruckCompanyTrucks.SelectedIndex >= 0)
                comboBoxUserTruckCompanyTrucks.Focus();
        }

        //True when the given truck link has a row in the truck dropdown.
        private bool IsTruckInList(string _truckRef)
        {
            DataTable combDT = comboBoxUserTruckCompanyTrucks.DataSource as DataTable;

            if (combDT == null)
                return false;

            foreach (DataRow row in combDT.Rows)
                if (row[0].ToString() == _truckRef)
                    return true;

            return false;
        }

        /// <summary>
        /// 「设为当前卡车」流程的本地化文案：当前语言缺失该键时回退到代码里的英文基准。
        /// lang 文件里的换行写成字面量 \r\n，这里统一还原成真实换行再交给消息框。
        /// </summary>
        private static string TruckSwitchText(string _key, string _englishText)
        {
            string text = GetLocalizedText(_key, _englishText);

            if (String.IsNullOrEmpty(text))
                text = _englishText;

            return text.Replace("\\r\\n", Environment.NewLine);
        }

        //"Set as current truck" - writes the selected truck as the one the player drives
        private void buttonUserTruckSwitchCurrent_Click(object sender, EventArgs e)
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                UpdateStatusBarMessage.ShowMessageBox(this,
                    TruckSwitchText("truckSetCurrentNoSave", "No save file is loaded, so the current truck cannot be set."),
                    TruckSwitchText("truckSetCurrentTitle", "Set as Current Truck"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DataRowView selectedRow = comboBoxUserTruckCompanyTrucks.SelectedItem as DataRowView;

            if (selectedRow == null)
            {
                UpdateStatusBarMessage.ShowMessageBox(this,
                    TruckSwitchText("truckSetCurrentSelectFirst", "Select a truck from the list first."),
                    TruckSwitchText("truckSetCurrentTitle", "Set as Current Truck"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // column 0 = the truck link (player.trucks / the truck lent by the running job)
            string truckRef = selectedRow.Row[0].ToString();

            if (!IsRealRef(truckRef))
                return;

            // A truck lent by the running quick job cannot be the player's current truck.
            if (!IsOwnedTruck(truckRef))
            {
                UpdateStatusBarMessage.ShowMessageBox(this,
                    TruckSwitchText("truckSetCurrentQuickJob",
                        "This vehicle is provided by the current job ([Quick Job]) and does not belong to the player, "
                        + "so it cannot be set as the current truck.\r\nBuy this truck in the game first."),
                    TruckSwitchText("truckSetCurrentTitle", "Set as Current Truck"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string error = "";

            // A truck that is driven by an AI driver cannot simply be taken over: ask what should
            // happen to that driver first.
            string previousTruckRef = GetCurrentTruckRef();
            string newTruckDriver = GetTruckDriverRef(truckRef);
            string swapDriverRef = null;

            if (IsRealRef(newTruckDriver))
            {
                // Name of the driver; the link itself is used as the placeholder when this build
                // has no name for it (same as the truck list shows).
                string driverName = GetDriverDisplayName(newTruckDriver);

                // 文案模板放在语言文件里（{0} = 司机名），三种选择用同一份模板翻译。
                DialogResult driverAnswer = UpdateStatusBarMessage.ShowMessageBox(this,
                    string.Format(TruckSwitchText("truckSetCurrentSwapText",
                        "This truck is already used by the AI driver {0}. Swap the trucks?\r\n\r\n"
                        + "Yes: swap the trucks (the game's default behaviour)\r\n"
                        + "No: {0} will have no truck available\r\n"
                        + "Cancel: cancel the operation and keep everything unchanged"), driverName),
                    TruckSwitchText("truckSetCurrentSwapCaption", "Swap trucks?"),
                    // 可中途取消调换，存档保持原样。
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);

                if (driverAnswer == DialogResult.Yes)
                {
                    swapDriverRef = newTruckDriver;
                }
                else if (driverAnswer != DialogResult.No)
                {
                    // 「取消」（以及关闭对话框的异常返回值）：中止操作，不写回任何记录。
                    return;
                }
            }

            // 交换卡车：先换车位（玩家车位放目标车、司机车位放玩家旧车），
            // 然后写 player.assigned_vehicles；车位不存在时不写任何记录。
            bool swapWithDriver = IsRealRef(swapDriverRef) && IsRealRef(previousTruckRef) && previousTruckRef != truckRef;

            if (swapWithDriver && !SwapTruckWithDriver(truckRef, previousTruckRef, swapDriverRef, out error))
            {
                UpdateStatusBarMessage.ShowMessageBox(this, error,
                    TruckSwitchText("truckSetCurrentSwapTitle", "Swap trucks"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 交换分支里车位已经换好，玩家司机条目必须留在原车位，所以不让它再挪标记。
            if (!SetCurrentTruck(truckRef, out error, !swapWithDriver))
            {
                UpdateStatusBarMessage.ShowMessageBox(this, error,
                    TruckSwitchText("truckSetCurrentTitle", "Set as Current Truck"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 「否」分支不换车位，司机侧保持原样。

            // Rebuild the list: the "in use" mark moves to the truck that was selected, and the
            // dropdown is left on the new current truck.
            FillUserCompanyTrucksList();

            UpdateStatusBarMessage.ShowMessageBox(this,
                TruckSwitchText("truckSetCurrentDone",
                    "The selected truck has been set as the player's current truck.\r\n"
                    + "Click \"Save savegame\" to write the file, then load that savegame in the game."),
                TruckSwitchText("truckSetCurrentTitle", "Set as Current Truck"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void buttonUserTruckVehicleEditor_Click(object sender, EventArgs e)
        {
            // The editor supports the pre-1.62 accessory layout only. On the 1.62 saveformat
            // the accessory links do not match the blocks, so building the editor data throws
            // (missing block / changed attribute). Show a plain notice instead of the raw
            // exception.
            try
            {
                UserTruckDictionary.TryGetValue(comboBoxUserTruckCompanyTrucks.SelectedValue.ToString(), out UserCompanyTruckData SelectedUserCompanyTruck);

                if (SelectedUserCompanyTruck == null)
                    return;

                Dictionary<string, dynamic> partsDict = new Dictionary<string, dynamic>();

                foreach (string acc in SelectedUserCompanyTruck.TruckMainData.accessories)
                {
                    partsDict.Add(acc, SiiNunitData.SiiNitems[acc]);
                }

                FormVehicleEditor frm = new FormVehicleEditor(SelectedUserCompanyTruck.TruckMainData, partsDict);
                frm.StartPosition = FormStartPosition.CenterParent;
                DialogResult dr = frm.ShowDialog(this);

                if (dr == DialogResult.OK)
                {
                    List<string> newAccList = new List<string>();

                    foreach (KeyValuePair<string, dynamic> item in frm.Accessories)
                    {
                        newAccList.Add(item.Key);
                    }

                    //Remove acc link
                    List<string> removeAcc = new List<string>();

                    removeAcc = SelectedUserCompanyTruck.TruckMainData.accessories.Except(newAccList).ToList();

                    SiiNunitData.NamelessIgnoreList.AddRange(removeAcc);

                    foreach (string acc in removeAcc)
                    {
                        SelectedUserCompanyTruck.TruckMainData.accessories.Remove(acc);
                    }

                    //Add Acc
                    List<string> addAcc = new List<string>();

                    addAcc = newAccList.Except(SelectedUserCompanyTruck.TruckMainData.accessories).ToList();

                    foreach (string acc in addAcc)
                    {
                        SiiNunitData.SiiNitems.Add(acc, frm.Accessories[acc]);
                    }

                    SiiNunitData.NamelessControlList.AddRange(addAcc);

                    SelectedUserCompanyTruck.TruckMainData.accessories.AddRange(addAcc);
                }
            }
            catch
            {
                UpdateStatusBarMessage.ShowMessageBox(this, GetLocalizedText("messageUnderDevelopment", "Work In Progress"), GetLocalizedText("FormVehicleEditor", "Vehicle Editor"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        //Share buttons
        // TODO(1.62): 配色共享当前不可用。UserCompanyTruckData 上没有 paintjob 的 PartData 存储，
        // 取数据与写回两行因此被注释掉：复制只产出空的 "TruckPaint"，粘贴只解析不写入。
        // 两个按钮在设计器里 Enabled = false，用户点不到。
        // 恢复步骤：给 UserCompanyTruckData 加回 paintjob 的 PartData → 取消下面两处注释 →
        // 在设计器里打开按钮。
        private void buttonTruckPaintCopy_Click(object sender, EventArgs e)
        {
            string tempPaint = "TruckPaint\r\n";

            List<string> paintstr = new List<string>();
            //List<string> paintstr = UserTruckDictionary[comboBoxUserTruckCompanyTrucks.SelectedValue.ToString()].Parts.Find(xp => xp.PartType == "paintjob").PartData;

            foreach (string temp in paintstr)
            {
                tempPaint += temp + "\r\n";
            }

            string tmpString = BitConverter.ToString(Utilities.ZipDataUtilities.zipText(tempPaint)).Replace("-", "");
            Clipboard.SetText(tmpString);
            MessageBox.Show("Paint sharing is not available in this build yet - nothing was copied.");
        }

        private void buttonTruckPaintPaste_Click(object sender, EventArgs e)
        {
            try
            {
                string inputData = Utilities.ZipDataUtilities.unzipText(Clipboard.GetText());
                string[] Lines = inputData.Split(new string[] { "\r\n" }, StringSplitOptions.None);

                if (Lines[0] == "TruckPaint")
                {
                    List<string> paintstr = new List<string>();
                    for (int i = 1; i < Lines.Length; i++)
                    {
                        paintstr.Add(Lines[i]);
                    }

                    //UserTruckDictionary[comboBoxUserTruckCompanyTrucks.SelectedValue.ToString()].Parts.Find(xp => xp.PartType == "paintjob").PartData = paintstr;

                    // TODO(1.62): the write-back line above is commented out, so report that state
                    // instead of a success that did not happen.
                    MessageBox.Show("Paint sharing is not available in this build yet - nothing was written.");
                }
                else
                    MessageBox.Show("Wrong data. Expected Paint data but\r\n" + Lines[0] + "\r\nwas found.");
            }
            catch
            {
                MessageBox.Show("Something gone wrong with decoding.");
            }
        }
        //end Share buttons
        //end User Trucks tab
    }
}