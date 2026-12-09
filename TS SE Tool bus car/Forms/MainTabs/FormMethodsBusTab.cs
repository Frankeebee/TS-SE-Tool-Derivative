/*
   TS SE Tool Bus Car 0.1.0.0
   Bus mode adaptation of TS SE Tool.

   The bus page reuses the truck page widgets (combobox + details + repair/refuel +
   share settings) and only replaces the data source and a few strings, so both builds
   stay close together.

   This file owns:
     - main tab layout (档案 / 公司 / 客车 / 旅游任务 / 合约任务)
     - the passenger satisfaction entry point (small person button)
     - bus specific vehicle helpers (model name, "current bus" bookkeeping)
*/
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    public partial class FormMain
    {
        #region state

        private bool busUiBuilt = false;

        private Button buttonBusPassengers;
        private readonly ToolTip BusActionTooltip = new ToolTip();

        private CheckBox[,] busSkillButtons = new CheckBox[6, 6];

        // ETS2 bus skills cap at 3 points each (the truck template this was ported
        // from used 6). Only the first BusSkillMaxPoints columns of busSkillButtons
        // are ever populated; the rest stay null and are skipped via null checks.
        private const int BusSkillMaxPoints = 3;

        private Panel panelBusDriversPlaceholder;
        private Label labelBusDriversPlaceholderCaption;
        private Label labelBusDriversPlaceholderHint;
        private Panel panelBusGarage;
        private ListView listViewBusGarage;
        private Label labelBusGarageSummary;
        private Label labelBusGarageHint;
        private Font busGarageCurrentFont;

        // 客车/小车没有雇员司机功能，该页是占位提示，不是被移除的页面。
        private const string BusNoDriversText = "Hired drivers are not available in 1.62 bus mode";

        /// <summary>
        /// "Microsoft Sans Serif" has no CJK face, so a Bold Chinese label gets its
        /// weight synthesised by GDI and the strokes smear at 9pt. Microsoft YaHei
        /// ships a real bold face and keeps the glyphs crisp.
        /// </summary>
        private static Font CreateBusBoldFont(float _size)
        {
            string[] families = { "Microsoft YaHei UI", "Microsoft YaHei" };

            foreach (string family in families)
            {
                Font candidate = new Font(family, _size, FontStyle.Bold);

                if (string.Equals(candidate.Name, family, StringComparison.OrdinalIgnoreCase))
                    return candidate;

                candidate.Dispose();
            }

            return new Font("Microsoft Sans Serif", _size, FontStyle.Bold);
        }

        #endregion

        #region build

        internal void BuildBusUi()
        {
            if (busUiBuilt)
                return;

            busUiBuilt = true;

            RemoveTruckOnlyTabs();

            // The freight page is the ATS car dispatch market, the cargo page is the
            // ETS2 bus contract page. ApplyMainTabLayout decides per game mode which one is
            // visible and how the freight page is labelled; the page contents are built by
            // FormMethodsBusJobTab (bus markets) and FormMethodsCarTab (dispatch market).
            WireBusTruckTab();
            PatchDriversTab();
            BuildDriversPlaceholder();
            BuildBusGaragePage();

            if (tabControlCompanyBottomData != null)
            {
                tabControlCompanyBottomData.SelectedIndexChanged -= tabControlCompanyBottomData_BusModeSelected;
                tabControlCompanyBottomData.SelectedIndexChanged += tabControlCompanyBottomData_BusModeSelected;
            }
        }

        private void BuildDriversPlaceholder()
        {
            if (tabPageDrivers == null || panelBusDriversPlaceholder != null)
                return;

            Control stock = tabPageDrivers.Controls["tableLayoutPanelCompanyBottomDataDrivers"];

            if (stock != null)
                stock.Visible = false;

            panelBusDriversPlaceholder = new Panel();
            panelBusDriversPlaceholder.Name = "panelBusDriversPlaceholder";
            panelBusDriversPlaceholder.Dock = DockStyle.Fill;
            panelBusDriversPlaceholder.BackColor = tabPageDrivers.BackColor;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 5;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            Label caption = new Label();
            caption.Name = "labelBusDriversPlaceholderCaption";
            caption.Text = BusNoDriversText;
            caption.Font = CreateBusBoldFont(13F);
            caption.AutoSize = true;
            caption.Anchor = AnchorStyles.None;
            caption.ForeColor = Color.FromKnownColor(KnownColor.ControlDarkDark);
            labelBusDriversPlaceholderCaption = caption;

            // Startup default only. ApplyDriversPlaceholderTexts overwrites this on the first
            // ApplyGameModeTexts pass, once the bus/car wording is known, so the hard-coded
            // GetLocalizedText("bcColBus", "Bus") here is never left on screen in car mode - keep the two texts in step.
            Label hint = new Label();
            hint.Name = "labelBusDriversPlaceholderHint";
            hint.Text = GetLocalizedText("bcBusDriversHint", "Bus profiles have no driver data. Hire / fire is disabled because writing drivers would make the save unloadable.");
            hint.Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Regular);
            hint.AutoSize = true;
            hint.Anchor = AnchorStyles.None;
            hint.Margin = new Padding(3, 10, 3, 3);
            hint.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            labelBusDriversPlaceholderHint = hint;

            layout.Controls.Add(caption, 0, 1);
            layout.Controls.Add(hint, 0, 2);

            panelBusDriversPlaceholder.Controls.Add(layout);
            tabPageDrivers.Controls.Add(panelBusDriversPlaceholder);
            panelBusDriversPlaceholder.BringToFront();
        }

        /// <summary>
        /// Refreshes the drivers-page wording. The page is a placeholder in both modes because
        /// the 1.62 game has no employee-driver feature for buses / cars at all - so it reads as
        /// "not available yet", not as a permanent removal. If a future version ships drivers,
        /// this page has to be rebuilt (it stays a placeholder until then). Its wording only
        /// follows the game mode here: the bus build says 客车, the ATS car build says 小车.
        /// Called from ApplyGameModeTexts so a language / game switch always refreshes it.
        /// </summary>
        private void ApplyDriversPlaceholderTexts(bool _carMode)
        {
            if (labelBusDriversPlaceholderCaption != null)
                labelBusDriversPlaceholderCaption.Text = DriversDisabledText;

            if (labelBusDriversPlaceholderHint != null)
                labelBusDriversPlaceholderHint.Text = _carMode
                    ? GetLocalizedText("bcCarDriversHint", "Car profiles have no driver data. Hire / fire is disabled because writing drivers would make the save unloadable.")
                    : GetLocalizedText("bcBusDriversHint", "Bus profiles have no driver data. Hire / fire is disabled because writing drivers would make the save unloadable.");

            // hire / fire tooltips and the click notice also carry the game wording
            DisableBusModeDriverEditing();
        }

        private void tabControlCompanyBottomData_BusModeSelected(object sender, EventArgs e)
        {
            if (tabPageGarages == null || tabControlCompanyBottomData.SelectedTab != tabPageGarages)
                return;

            // The 车库 page is one flat vehicle list in both game modes, but the rows come from
            // different player collections: ATS cars -> player.cars + player_vehicles, ETS2 buses
            // -> player.buses. Dispatch on the mode so each build fills only its own list.
            if (IsCarMode)
                FillCarGaragesList();
            else
                FillBusGaragesList();
        }

        private void RemoveTruckOnlyTabs()
        {
            // Trailer / convoy tabs never exist in the bus-car build (both modes).
            // The convoy page is removed wholesale, so its legacy "Work In Progress" label
            // (labelWorkInProgressConvoyTools) never shows even though the designer still holds it.
            if (tabControlMain.TabPages.Contains(tabPageTrailer))
                tabControlMain.TabPages.Remove(tabPageTrailer);

            if (tabControlMain.TabPages.Contains(tabPageConvoyTools))
                tabControlMain.TabPages.Remove(tabPageConvoyTools);

            // The 合约任务 tab stays in the collection here: ApplyMainTabLayout owns tab-set
            // membership and visibility, while the bus contract page content is built once by
            // BuildBusJobMarketPages (FormMethodsBusJobTab).
        }

        // Tab-page image indexes in the TabpagesImages list (see MethodsReadWrite.LoadExtImages).
        private const int ImageIndexCarCompany = 1;
        private const int ImageIndexCarTruck = 2;
        private const int ImageIndexCarDispatchMarket = 4;
        private const int ImageIndexBusCargoMarket = 5;
        private const int ImageIndexBusTouristJob = 7;
        private const int ImageIndexBusCompany = 8;
        private const int ImageIndexBusTruck = 9;

        /// <summary>
        /// Per-game-mode main tab layout:
        ///   bus (ETS2): 档案 / 公司 / 客车 / 旅游任务 / 合约任务  (original wording + bus icons)
        ///   car (ATS) : 档案 / 公司 / 小车 / 调度市场           (contract tab hidden)
        /// Called from ApplyGameModeTexts, which runs at startup, on language change and on
        /// every ETS2/ATS toggle, so the layout always matches the current game.
        /// </summary>
        private void ApplyMainTabLayout(bool carMode)
        {
            if (tabControlMain == null)
                return;

            // 公司 tab icon: car_comp_man (car) / comp_man = bus_comp_man.png (bus).
            if (tabPageCompany != null)
                tabPageCompany.ImageIndex = carMode ? ImageIndexCarCompany : ImageIndexBusCompany;

            // 小车 / 客车 tab icon: car_service (car) / truck_service = bus_service.png (bus).
            if (tabPageTruck != null)
                tabPageTruck.ImageIndex = carMode ? ImageIndexCarTruck : ImageIndexBusTruck;

            // 旅游任务 / 调度市场: label and icon are shared by the same TabPage; the content is
            // rebuilt per mode by BuildBusJobMarketPages / BuildCarDispatchMarketPage.
            if (tabPageFreightMarket != null)
            {
                tabPageFreightMarket.Text = carMode ? GetLocalizedText("bcTabDispatchMarket", "Dispatch Market") : GetLocalizedText("bcTabTouristJobs", "Tourist Jobs");
                tabPageFreightMarket.ImageIndex = carMode ? ImageIndexCarDispatchMarket : ImageIndexBusTouristJob;
            }

            // 合约任务 tab: only in bus mode.
            if (tabPageCargoMarket != null)
            {
                bool present = tabControlMain.TabPages.Contains(tabPageCargoMarket);

                if (carMode && present)
                {
                    tabControlMain.TabPages.Remove(tabPageCargoMarket);
                }
                else if (!carMode && !present)
                {
                    // 追加到旅游任务之后，得到 旅游任务 → 合约任务 的顺序。
                    tabControlMain.TabPages.Add(tabPageCargoMarket);
                    tabPageCargoMarket.ImageIndex = ImageIndexBusCargoMarket;
                }
            }
        }

        /// <summary>
        /// Keeps the truck page layout, but puts the passenger-satisfaction icon button right
        /// next to the "set as current" button, in the same style as the wrench / refuel
        /// buttons (flat, no border, icon only).
        /// </summary>
        private void WireBusTruckTab()
        {
            if (tableLayoutPanelUserTruckControls == null || buttonUserTruckSwitchCurrent == null)
                return;

            // Same font as the "玩家当前客车" button so both rows look identical.
            Font buttonFont = buttonUserTruckSelectCurrent != null
                ? buttonUserTruckSelectCurrent.Font
                : new Font("Microsoft Sans Serif", 8.25F, FontStyle.Regular);

            buttonUserTruckSwitchCurrent.Text = GetLocalizedText("bcSetCurrentBus", "Set as Current Bus");
            buttonUserTruckSwitchCurrent.Font = buttonFont;
            buttonUserTruckSwitchCurrent.AutoEllipsis = true;

            if (buttonBusPassengers == null)
            {
                buttonBusPassengers = new Button();
                buttonBusPassengers.Name = "buttonBusPassengers";
                buttonBusPassengers.Text = "";
                buttonBusPassengers.FlatStyle = FlatStyle.Flat;
                buttonBusPassengers.FlatAppearance.BorderSize = 0;
                buttonBusPassengers.BackgroundImageLayout = ImageLayout.Zoom;
                buttonBusPassengers.UseVisualStyleBackColor = true;
                buttonBusPassengers.Click += buttonBusPassengers_Click;
            }

            // The two buttons live in a two column table: the switch button takes the rest of
            // the cell, the passenger button is a square icon button sized exactly like the
            // wrench / refuel columns so the whole row reads as one group.
            int passengerWidth = 54;

            Control parent = buttonUserTruckSwitchCurrent.Parent;
            TableLayoutPanel table = parent as TableLayoutPanel;
            int column = 0, row = 0;

            if (table != null)
            {
                column = table.GetColumn(buttonUserTruckSwitchCurrent);
                row = table.GetRow(buttonUserTruckSwitchCurrent);

                table.Controls.Remove(buttonUserTruckSwitchCurrent);
            }
            else if (parent != null)
            {
                parent.Controls.Remove(buttonUserTruckSwitchCurrent);
            }

            TableLayoutPanel holder = new TableLayoutPanel();
            holder.Name = "panelBusCurrentControls";
            holder.Dock = DockStyle.Fill;
            holder.Margin = new Padding(3);
            holder.Padding = new Padding(0);
            holder.ColumnCount = 2;
            holder.RowCount = 1;
            holder.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            holder.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, passengerWidth));
            holder.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            buttonUserTruckSwitchCurrent.Dock = DockStyle.Fill;
            buttonUserTruckSwitchCurrent.Margin = new Padding(0);
            buttonUserTruckSwitchCurrent.Width = 0; // docked, the column decides

            buttonBusPassengers.Dock = DockStyle.Fill;
            buttonBusPassengers.Margin = new Padding(6, 0, 0, 0);
            buttonBusPassengers.Width = 0;

            holder.Controls.Add(buttonUserTruckSwitchCurrent, 0, 0);
            holder.Controls.Add(buttonBusPassengers, 1, 0);

            if (table != null)
                table.Controls.Add(holder, column, row);
            else if (parent != null)
                parent.Controls.Add(holder);

            BusActionTooltip.SetToolTip(buttonBusPassengers, GetLocalizedText("bcTooltipPassengerSatisfaction", "Passenger satisfaction (edit by leg)"));
            BusActionTooltip.SetToolTip(buttonUserTruckSwitchCurrent, GetLocalizedText("bcTooltipSetCurrentBus", "Set the selected bus as the current vehicle"));

            if (comboBoxUserTruckCompanyTrucks != null)
            {
                comboBoxUserTruckCompanyTrucks.SelectedIndexChanged -= comboBoxBusSelectionChanged;
                comboBoxUserTruckCompanyTrucks.SelectedIndexChanged += comboBoxBusSelectionChanged;

                UpdateBusActionState();
            }

            // keep all four buttons on the same row height as the baseline button
            if (buttonUserTruckSelectCurrent != null && buttonUserTruckSelectCurrent.Parent is TableLayoutPanel)
            {
                holder.Height = tableLayoutPanelUserTruckControls.Height
                                - tableLayoutPanelUserTruckControls.Padding.Vertical;
            }
        }

        private void comboBoxBusSelectionChanged(object sender, EventArgs e)
        {
            if (IsCarMode)
            {
                UpdateCarActionState();
                return;
            }

            UpdateBusActionState();
        }

        /// <summary>
        /// Keeps the two bus-row buttons in sync with the selection:
        ///   - the switch button is only enabled for an owned bus (a quick job [快] lends the
        ///     bus to the player, so it cannot be made the current vehicle);
        ///   - the passenger-satisfaction icon is the game's job_market_bus art in its normal
        ///     gray + orange colours as soon as the profile owns / drives any bus, and drops to
        ///     a flat gray when the profile has no bus at all.
        /// </summary>
        private void UpdateBusActionState()
        {
            if (buttonBusPassengers != null)
            {
                if (IsCarMode)
                {
                    // 小车 mode: this button is the cargo-info entry point, never the
                    // passenger-satisfaction icon. Keep the cargo art on every refresh.
                    if (CarCargoIcon != null)
                        buttonBusPassengers.BackgroundImage = CarCargoIcon;

                    BusActionTooltip.SetToolTip(buttonBusPassengers, GetLocalizedText("bcCarTooltipCargoDamage", "Cargo info / damage (click to repair cargo)"));
                }
                else
                {
                    bool hasBus = HasAnyBus();

                    if (hasBus && BusPassengerIconActive != null)
                        buttonBusPassengers.BackgroundImage = BusPassengerIconActive;
                    else if (BusPassengerIconIdle != null)
                        buttonBusPassengers.BackgroundImage = BusPassengerIconIdle;

                    // The tooltip names the task type and the interval being driven, so the
                    // button already answers "which task / which leg" before the dialog opens.
                    string summary = BusSatisfactionService.Describe(SiiNunitData);

                    BusActionTooltip.SetToolTip(buttonBusPassengers,
                        hasBus ? summary : summary + GetLocalizedText("bcNoBusesSuffix", " (no buses)"));
                }
            }

            if (buttonUserTruckSwitchCurrent == null)
                return;

            if (comboBoxUserTruckCompanyTrucks == null || comboBoxUserTruckCompanyTrucks.SelectedValue == null)
            {
                buttonUserTruckSwitchCurrent.Enabled = false;
                return;
            }

            string selectedRef = comboBoxUserTruckCompanyTrucks.SelectedValue.ToString();

            buttonUserTruckSwitchCurrent.Enabled = IsOwnedBus(selectedRef);
        }

        /// <summary>
        /// True when the loaded profile has at least one bus to show: an owned bus
        /// (player.buses) or the vehicle lent by a running bus job ([快]). Read straight from
        /// the save so a truck profile that happens to be open never lights the icon up.
        /// </summary>
        private bool HasAnyBus()
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
                return false;

            try
            {
                if (SiiNunitData.Player.buses != null && SiiNunitData.Player.buses.Any(IsRealRef))
                    return true;
            }
            catch
            { }

            return IsRealRef(GetCurrentBusJobVehicleRef());
        }

        private void PatchDriversTab()
        {
            // 1.62 bus mode has no employee-driver feature at all: the page stays visible as a
            // placeholder but is inert - "not in the game yet", not a permanent disable.
            if (listBoxUserCompanyDrivers != null)
            {
                listBoxUserCompanyDrivers.Click -= listBoxUserCompanyDrivers_BusModeClick;
                listBoxUserCompanyDrivers.Click += listBoxUserCompanyDrivers_BusModeClick;
            }

            DisableBusModeDriverEditing();
        }

        /// <summary>
        /// Wording for the disabled-driver notices. The bus build says 客车; the ATS car
        /// build must say 小车, so every reachable notice asks this property instead of using
        /// BusNoDriversText directly.
        /// </summary>
        private string DriversDisabledText
        {
            get { return IsCarMode ? GetLocalizedText("bcCarNoDrivers", "Hired drivers are not available in 1.62 car mode") : GetLocalizedText("bcBusNoDrivers", BusNoDriversText); }
        }

        /// <summary>
        /// Hiring / firing must not be reachable: a bus / car profile has no employee-driver
        /// slots (the 1.62 game has no driver feature yet), and writing one would produce a save
        /// the game cannot load. This is a placeholder state, not a permanent removal - a version
        /// that adds drivers would have to rewire these buttons.
        /// </summary>
        internal void DisableBusModeDriverEditing()
        {
            if (buttonUserCompanyDriversHire != null)
            {
                buttonUserCompanyDriversHire.Enabled = false;
                BusActionTooltip.SetToolTip(buttonUserCompanyDriversHire, DriversDisabledText);
            }

            if (buttonUserCompanyDriversFire != null)
            {
                buttonUserCompanyDriversFire.Enabled = false;
                BusActionTooltip.SetToolTip(buttonUserCompanyDriversFire, DriversDisabledText);
            }
        }

        private void listBoxUserCompanyDrivers_BusModeClick(object sender, EventArgs e)
        {
            MessageBox.Show(this,
                DriversDisabledText,
                "TS SE Tool Bus Car",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        /// <summary>
        /// Bus profiles do not buy / sell garages: the stock page is replaced by one flat list
        /// of every owned bus, with the city it currently sits in (driven or parked).
        /// The stock widgets stay instantiated (only hidden) because the shared company-tab
        /// code still references them.
        /// </summary>
        private void BuildBusGaragePage()
        {
            if (tabPageGarages == null || panelBusGarage != null)
                return;

            Control stock = tabPageGarages.Controls["tableLayoutPanelCompanyBottomDataGarages"];

            if (stock != null)
                stock.Visible = false;

            panelBusGarage = new Panel();
            panelBusGarage.Name = "panelBusGarage";
            panelBusGarage.Dock = DockStyle.Fill;
            panelBusGarage.BackColor = tabPageGarages.BackColor;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));

            labelBusGarageSummary = new Label();
            labelBusGarageSummary.Name = "labelBusGarageSummary";
            labelBusGarageSummary.Dock = DockStyle.Fill;
            labelBusGarageSummary.TextAlign = ContentAlignment.MiddleLeft;
            labelBusGarageSummary.Font = CreateBusBoldFont(9F);
            labelBusGarageSummary.Text = GetLocalizedText("bcNoSaveLoaded", "No save loaded");

            // 客车车库表是全体 Bus/Car 列表的样式基准，其它页直接复用，不再单独设置字体/边框/表头。
            BusCarTableListView garageTable = new BusCarTableListView();
            garageTable.Name = "listViewBusGarage";
            garageTable.Dock = DockStyle.Fill;
            garageTable.ApplyBusGarageStyle();
            garageTable.Columns.Add(GetLocalizedText("bcColBus", "Bus"), 150);
            garageTable.Columns.Add(GetLocalizedText("bcColLicensePlate", "License plate"), 84);
            garageTable.Columns.Add(GetLocalizedText("bcColStatus", "Status"), 88);
            garageTable.Columns.Add(GetLocalizedText("bcColCity", "City"), 110);
            garageTable.Columns.Add(GetLocalizedText("bcColMileage", "Mileage"), 76);

            listViewBusGarage = garageTable;

            labelBusGarageHint = new Label();
            labelBusGarageHint.Name = "labelBusGarageHint";
            labelBusGarageHint.Dock = DockStyle.Fill;
            labelBusGarageHint.TextAlign = ContentAlignment.MiddleLeft;
            labelBusGarageHint.Font = new Font("Microsoft Sans Serif", 8F, FontStyle.Regular);
            labelBusGarageHint.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            labelBusGarageHint.Text = GetLocalizedText("bcGarageHintBusLine1", "Current = the bus being driven; In garage = parked in a city where you own a garage;")
                + Environment.NewLine +
                GetLocalizedText("bcGarageHintBusLine2", "In city = parked in a city without your garage; Not parked = no parking position for this vehicle in the save.");

            layout.Controls.Add(labelBusGarageSummary, 0, 0);
            layout.Controls.Add(listViewBusGarage, 0, 1);
            layout.Controls.Add(labelBusGarageHint, 0, 2);

            panelBusGarage.Controls.Add(layout);
            tabPageGarages.Controls.Add(panelBusGarage);
            panelBusGarage.BringToFront();

            // Apply the captions for the currently selected game right away; the fill methods
            // refresh them again once a save is loaded.
            ConfigureGaragePageCaptions(IsCarMode);
        }

        /// <summary>
        /// The garage page is one flat list of owned vehicles in both game modes, so only the
        /// captions change: buses in bus mode, cars in the ATS car mode.
        /// </summary>
        private void ConfigureGaragePageCaptions(bool _carMode)
        {
            if (listViewBusGarage != null && listViewBusGarage.Columns.Count >= 5)
            {
                // Re-applied on every language change, so all captions must be re-set here.
                listViewBusGarage.Columns[0].Text = _carMode ? GetLocalizedText("bcColCar", "Car") : GetLocalizedText("bcColBus", "Bus");
                listViewBusGarage.Columns[1].Text = GetLocalizedText("bcColLicensePlate", "License plate");
                listViewBusGarage.Columns[2].Text = GetLocalizedText("bcColStatus", "Status");
                listViewBusGarage.Columns[3].Text = GetLocalizedText("bcColCity", "City");
                listViewBusGarage.Columns[4].Text = GetLocalizedText("bcColMileage", "Mileage");
            }

            if (labelBusGarageHint != null)
                labelBusGarageHint.Text = _carMode
                    ? GetLocalizedText("bcGarageHintCarLine1", "Current = the car being driven; In garage = parked in a city where you own a garage;")
                      + Environment.NewLine
                      + GetLocalizedText("bcGarageHintCarLine2", "In city = parked in a city without your garage; Not parked = no parking position for this vehicle in the save.")
                    : GetLocalizedText("bcGarageHintBusLine1", "Current = the bus being driven; In garage = parked in a city where you own a garage;")
                      + Environment.NewLine
                      + GetLocalizedText("bcGarageHintBusLine2", "In city = parked in a city without your garage; Not parked = no parking position for this vehicle in the save.");

            // No save is open: the label is created before the language is applied, so it has to
            // be refreshed here instead of waiting for a fill pass that never comes.
            if (labelBusGarageSummary != null && (SiiNunitData == null || SiiNunitData.Player == null))
                labelBusGarageSummary.Text = GetLocalizedText("bcNoSaveLoaded", "No save loaded");
        }

        /// <summary>
        /// Fills the bus garage list: one row per owned bus. "当前驾驶" = the slot the game
        /// treats as driven; everything else is resolved from player_vehicles.stored_vehicle_city.
        /// </summary>
        internal void FillBusGaragesList()
        {
            if (listViewBusGarage == null)
                return;

            ConfigureGaragePageCaptions(false);

            listViewBusGarage.BeginUpdate();
            listViewBusGarage.Items.Clear();
            ((BusCarTableListView)listViewBusGarage).ResetTableMotion();

            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                if (labelBusGarageSummary != null)
                    labelBusGarageSummary.Text = GetLocalizedText("bcNoSaveLoaded", "No save loaded");

                listViewBusGarage.EndUpdate();
                return;
            }

            List<string> owned = new List<string>();

            try
            {
                if (SiiNunitData.Player.buses != null)
                    owned.AddRange(SiiNunitData.Player.buses.Where(x => IsRealRef(x)));
            }
            catch
            {
                owned.Clear();
            }

            string currentRef = GetCurrentBusRef();

            if (labelBusGarageSummary != null)
                labelBusGarageSummary.Text = string.Format(GetLocalizedText("bcOwnedBusesFormat", "{0} buses owned"), owned.Count);

            foreach (string busRef in owned)
            {
                Vehicle vehicle = FindVehicleBlock(busRef);

                string model = vehicle != null
                    ? TranslateBusModel(ResolveBusModelKey(vehicle))
                    : GetLocalizedText("bcUnknownVehicleType", "Unrecognized vehicle type");

                string city = GetStoredVehicleCity(busRef);
                string state, stateText;

                // Keep the comparison in stable English tokens; only the shown text is translated.
                if (busRef == currentRef)
                    state = "current";
                else if (!IsRealRef(city))
                    state = "notParked";
                else if (IsOwnedGarageCity(city))
                    state = "inGarage";
                else
                    state = "inCity";

                if (state == "current")
                    stateText = GetLocalizedText("bcStateCurrent", "Current");
                else if (state == "notParked")
                    stateText = GetLocalizedText("bcStateNotParked", "Not parked");
                else if (state == "inGarage")
                    stateText = GetLocalizedText("bcStateInGarage", "In garage");
                else
                    stateText = GetLocalizedText("bcStateInCity", "In city");

                ListViewItem row = new ListViewItem(model);
                row.SubItems.Add(ReadPlate(vehicle));
                row.SubItems.Add(stateText);
                row.SubItems.Add(IsRealRef(city) ? TranslateCityName(city) : "--");
                row.SubItems.Add(string.Format("{0:N0} km", ReadOdometer(vehicle)));
                row.Tag = busRef;

                if (busRef == currentRef)
                {
                    if (busGarageCurrentFont == null)
                        busGarageCurrentFont = CreateBusBoldFont(9F);

                    row.Font = busGarageCurrentFont;
                    row.ForeColor = Color.FromArgb(21, 101, 192);
                }
                else if (state == "inGarage")
                {
                    row.SubItems[2].ForeColor = Color.FromArgb(46, 125, 50);
                }

                listViewBusGarage.Items.Add(row);
            }

            if (owned.Count == 0)
            {
                ListViewItem empty = new ListViewItem(GetLocalizedText("bcNoOwnedBuses", "No owned buses in this save"));
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("0 km");
                empty.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
                listViewBusGarage.Items.Add(empty);
            }

            listViewBusGarage.EndUpdate();
        }

        private Vehicle FindVehicleBlock(string _ref)
        {
            if (SiiNunitData == null || !IsRealRef(_ref))
                return null;

            try
            {
                return SiiNunitData.SiiNitems[_ref] as Vehicle;
            }
            catch
            {
                return null;
            }
        }

        private static string ReadPlate(Vehicle _vehicle)
        {
            if (_vehicle == null)
                return "--";

            try
            {
                return CleanPlateText(_vehicle.license_plate.Value);
            }
            catch
            {
                return "--";
            }
        }

        /// <summary>
        /// The plate is stored with SCS markup ("B&lt;img src=/material/ui/lp/germany/b.mat&gt;JF 15|germany").
        /// Drop the country suffix and the tags, and turn the country band into a separator,
        /// which gives the readable form ("B JF 15").
        /// </summary>
        private static string CleanPlateText(string _raw)
        {
            if (string.IsNullOrEmpty(_raw))
                return "--";

            string text = _raw;

            int countrySeparator = text.IndexOf('|');

            if (countrySeparator >= 0)
                text = text.Substring(0, countrySeparator);

            text = System.Text.RegularExpressions.Regex.Replace(text, @"<img[^>]*>", " ");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"<[^>]*>", "");
            text = text.Replace("~", " ");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();

            return string.IsNullOrEmpty(text) ? "--" : text;
        }

        private static long ReadOdometer(Vehicle _vehicle)
        {
            if (_vehicle == null)
                return 0;

            try
            {
                return _vehicle.odometer.ClampToInt64();
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Parking city of any owned vehicle (bus or car). A slot that holds the vehicle and a
        /// city is the parked instance; the game also keeps one slot per driven vehicle. The raw
        /// value carries the "city." prefix.
        /// </summary>
        private string GetStoredVehicleCity(string _vehicleRef)
        {
            foreach (KeyValuePair<string, Player_Vehicles> slot in GetVehicleSlots())
            {
                if (slot.Value == null || slot.Value.vehicle != _vehicleRef)
                    continue;

                string city = NormalizeCityRef(slot.Value.stored_vehicle_city);

                if (IsRealRef(city))
                    return city;
            }

            return "null";
        }

        private static string NormalizeCityRef(string _city)
        {
            if (string.IsNullOrEmpty(_city))
                return "null";

            string city = _city.Trim('"', ' ');

            if (city.StartsWith("city.", StringComparison.OrdinalIgnoreCase))
                city = city.Substring("city.".Length);

            return city;
        }

        private bool IsOwnedGarageCity(string _city)
        {
            if (GaragesList == null || !IsRealRef(_city))
                return false;

            try
            {
                return GaragesList.Any(x => x != null
                                            && x.GarageStatus.ClampToInt32() != 0
                                            && string.Equals(x.GarageName, _city, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        private string TranslateCityName(string _city)
        {
            if (!IsRealRef(_city))
                return "--";

            try
            {
                City city = CitiesList != null
                    ? CitiesList.Find(x => string.Equals(x.CityName, _city, StringComparison.OrdinalIgnoreCase))
                    : null;

                if (city != null && !string.IsNullOrEmpty(city.CityNameTranslated))
                    return city.CityNameTranslated;

                // CitiesList is translated with the loaded language file; read the dictionary
                // directly as well, so the list is localised even before that step ran.
                string translated;

                if (CitiesLngDict != null && CitiesLngDict.TryGetValue(_city, out translated)
                    && !string.IsNullOrEmpty(translated))
                    return translated;
            }
            catch
            { }

            return _city.Replace('_', ' ');
        }

        #endregion

        #region bus helpers

        /// <summary>
        /// True when the loaded profile should use the bus pages.
        ///
        /// The save itself decides: a profile that owns a bus, is running a bus job, or has
        /// player.assigned_vehicles_mode / my_vehicles_mode set to "bus" is a bus profile.
        /// Owning trucks does not make it a truck profile - a 1.62 profile keeps the trucks it
        /// bought before the bus DLC - and the bus pages must not fall back to the truck UI.
        /// </summary>
        internal bool IsBusSave()
        {
            if (SiiNunitData == null)
                return false;

            try
            {
                Player player = SiiNunitData.Player;

                if (player.buses != null && player.buses.Count > 0)
                    return true;

                // quick job: no owned bus at all, only the job vehicle
                if (!string.IsNullOrEmpty(player.current_bus_job) && player.current_bus_job != "null")
                    return true;

                string mode = (player.my_vehicles_mode ?? "").Trim('"', ' ');
                string assignedMode = (player.assigned_vehicles_mode ?? "").Trim('"', ' ');

                return mode == "bus" || assignedMode == "bus";
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Bus test used by the lists: an owned bus, or a vehicle whose accessory tree lives
        /// under /def/vehicle/bus/ (that is how the bus lent by a quick job is recognised).
        /// Trucks and cars never match, so they cannot leak into the bus lists.
        /// </summary>
        private bool IsBusVehicle(string _vehicleRef)
        {
            if (IsOwnedBus(_vehicleRef))
                return true;

            Vehicle vehicle = FindVehicleBlock(_vehicleRef);

            return vehicle != null && !string.IsNullOrEmpty(ResolveBusModelKey(vehicle));
        }

        /// <summary>
        /// Vehicle used by the running bus job. For a quick job this bus is not part of
        /// player.buses - it belongs to the job and is reported as "[快]".
        /// </summary>
        internal string GetCurrentBusJobVehicleRef()
        {
            if (SiiNunitData == null)
                return "null";

            string jobRef;

            try
            {
                jobRef = SiiNunitData.Player.current_bus_job;
            }
            catch
            {
                return "null";
            }

            if (!IsRealRef(jobRef))
                return "null";

            List<string> jobLines = RawSiiBlock.GetLines(SiiNunitData, jobRef);

            if (jobLines == null)
                return "null";

            string busRef = RawSiiBlock.GetRawValue(jobLines, "company_bus");

            return IsRealRef(busRef) ? busRef : "null";
        }

        internal bool IsOwnedBus(string _busRef)
        {
            if (SiiNunitData == null || !IsRealRef(_busRef))
                return false;

            try
            {
                return SiiNunitData.Player.buses != null && SiiNunitData.Player.buses.Contains(_busRef);
            }
            catch
            {
                return false;
            }
        }

        private List<KeyValuePair<string, Player_Vehicles>> GetVehicleSlots()
        {
            List<KeyValuePair<string, Player_Vehicles>> slots = new List<KeyValuePair<string, Player_Vehicles>>();

            if (SiiNunitData == null)
                return slots;

            foreach (KeyValuePair<string, dynamic> item in SiiNunitData.SiiNitems)
            {
                Player_Vehicles slot = null;

                try
                {
                    slot = item.Value as Player_Vehicles;
                }
                catch
                {
                    slot = null;
                }

                if (slot != null)
                    slots.Add(new KeyValuePair<string, Player_Vehicles>(item.Key, slot));
            }

            return slots;
        }

        private static bool IsRealRef(string _ref)
        {
            return !string.IsNullOrEmpty(_ref) && _ref != "null";
        }

        /// <summary>
        /// The bus the player is actually driving is the one sitting in the vehicle slot that
        /// carries a stored city (the parked / driven instance). player.assigned_vehicles alone
        /// is not enough - that was the mistake of an early build.
        ///
        /// Only bus vehicles count: a profile that also parks trucks would otherwise report a
        /// truck as the current bus.
        /// </summary>
        internal string GetCurrentBusRef()
        {
            if (SiiNunitData == null)
                return "null";

            List<KeyValuePair<string, Player_Vehicles>> slots = GetVehicleSlots();

            // 1) the slot with a stored city
            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                if (IsRealRef(slot.Value.vehicle) && IsRealRef(slot.Value.stored_vehicle_city)
                    && IsBusVehicle(slot.Value.vehicle))
                    return slot.Value.vehicle;

            // 2) the assigned slot
            string assigned = null;

            try
            {
                assigned = SiiNunitData.Player.assigned_vehicles;
            }
            catch
            {
                assigned = null;
            }

            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                if (slot.Key == assigned && IsRealRef(slot.Value.vehicle) && IsBusVehicle(slot.Value.vehicle))
                    return slot.Value.vehicle;

            // 3) the bus lent by the running quick job
            string jobBus = GetCurrentBusJobVehicleRef();

            if (IsRealRef(jobBus))
                return jobBus;

            return "null";
        }

        /// <summary>
        /// Switches the driven bus.
        ///
        /// The game keeps two slots pointing at the driven vehicle: the one with the stored
        /// city (parked instance) and player.assigned_vehicles. A manual in-game switch
        /// repoints both and leaves player.buses[] untouched, so that is what we reproduce:
        /// every slot that referenced the old vehicle is repointed, and a stale slot that
        /// referenced the new one (left behind by the first build) is cleared.
        /// </summary>
        internal bool SetCurrentBus(string _busRef, out string _error)
        {
            _error = "";

            if (SiiNunitData == null || !IsRealRef(_busRef))
            {
                _error = GetLocalizedText("bcErrNoBusSelected", "No valid bus selected.");
                return false;
            }

            if (!IsOwnedBus(_busRef))
            {
                _error = GetLocalizedText("bcErrQuickJobBus", "This is the vehicle lent by the current bus job ([Q]) and does not belong to the player, so it cannot be set as the current bus.");
                return false;
            }

            List<KeyValuePair<string, Player_Vehicles>> slots = GetVehicleSlots();

            if (slots.Count == 0)
            {
                _error = GetLocalizedText("bcErrNoVehicleSlots", "The save has no vehicle slots (player_vehicles).");
                return false;
            }

            string citySlotKey = null, assignedSlotKey = null;

            // Only bus slots count: a profile that also parks trucks would otherwise hand its
            // truck slot to the bus switch and repoint the truck to a bus.
            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                if (IsRealRef(slot.Value.vehicle) && IsRealRef(slot.Value.stored_vehicle_city)
                    && IsBusVehicle(slot.Value.vehicle))
                {
                    citySlotKey = slot.Key;
                    break;
                }

            try
            {
                assignedSlotKey = SiiNunitData.Player.assigned_vehicles;
            }
            catch
            {
                assignedSlotKey = null;
            }

            if (citySlotKey == null)
                citySlotKey = assignedSlotKey;

            if (citySlotKey == null)
            {
                _error = GetLocalizedText("bcErrNoCurrentSlot", "No slot found for the currently driven vehicle. Drive a bus once in the game first.");
                return false;
            }

            string oldRef = null;

            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                if (slot.Key == citySlotKey)
                    oldRef = slot.Value.vehicle;

            if (!IsRealRef(oldRef))
            {
                _error = GetLocalizedText("bcErrSlotEmpty", "The current slot holds no vehicle, so the bus to replace is unknown.");
                return false;
            }

            if (oldRef == _busRef)
                return true;

            // the "assigned twin" keeps its own slot (normally the one without a city)
            string twinKey = null;

            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                if (slot.Key != citySlotKey && slot.Value.vehicle == oldRef)
                {
                    twinKey = slot.Key;
                    break;
                }

            if (twinKey == null && assignedSlotKey != null && assignedSlotKey != citySlotKey)
                foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                    if (slot.Key == assignedSlotKey && slot.Value.vehicle == _busRef)
                    {
                        twinKey = slot.Key;
                        break;
                    }

            if (twinKey == null)
                twinKey = citySlotKey;

            // repoint everything that referenced the old vehicle
            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                if (slot.Value.vehicle == oldRef)
                    slot.Value.vehicle = _busRef;

            // clear leftovers: any other slot that still holds a BUS without a parking city
            // is a phantom entry (the game keeps exactly two slots pointing at the driven bus).
            // Truck slots are never touched - another type's assignment must survive a bus switch.
            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
            {
                if (slot.Key == citySlotKey || slot.Key == twinKey)
                    continue;

                if (IsRealRef(slot.Value.vehicle) && !IsRealRef(slot.Value.stored_vehicle_city)
                    && IsBusVehicle(slot.Value.vehicle))
                    slot.Value.vehicle = "null";
            }

            try
            {
                SiiNunitData.Player.assigned_vehicles = twinKey;

                // Which vehicle category is in use. The game writes "bus" here while a bus is
                // driven (ETS2 bus save: assigned_vehicles_mode = "bus"), and IsBusSave() reads
                // the same field. Leaving it at the old value made the game keep showing the
                // truck as the current vehicle until the in-game 使用 → 驾驶 steps were done again.
                SiiNunitData.Player.assigned_vehicles_mode = "bus";
            }
            catch
            {
                _error = GetLocalizedText("bcErrAssignFailed", "Failed to write player.assigned_vehicles.");
                return false;
            }

            return true;
        }

        internal string ResolveBusModelKey(Vehicle _vehicle)
        {
            if (_vehicle == null || _vehicle.accessories == null || SiiNunitData == null)
                return "";

            foreach (string accRef in _vehicle.accessories)
            {
                if (string.IsNullOrEmpty(accRef))
                    continue;

                object block = null;

                try
                {
                    block = SiiNunitData.SiiNitems[accRef];
                }
                catch
                {
                    block = null;
                }

                if (block == null)
                    continue;

                string dataPath = null;

                Vehicle_Paint_job_Accessory paint = block as Vehicle_Paint_job_Accessory;

                if (paint != null)
                    dataPath = paint.data_path;

                if (string.IsNullOrEmpty(dataPath))
                {
                    Vehicle_Accessory acc = block as Vehicle_Accessory;

                    if (acc != null)
                        dataPath = acc.data_path;
                }

                if (string.IsNullOrEmpty(dataPath))
                    continue;

                string[] parts = dataPath.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

                for (int i = 0; i < parts.Length - 1; i++)
                    if (string.Equals(parts[i], "bus", StringComparison.OrdinalIgnoreCase))
                        return parts[i + 1];
            }

            return "";
        }

        internal string TranslateBusModel(string _modelKey)
        {
            if (string.IsNullOrEmpty(_modelKey))
                return GetLocalizedText("bcUnknownVehicleType", "Unrecognized vehicle type");

            string translated = null;

            if (TruckBrandsLngDict != null && TruckBrandsLngDict.TryGetValue(_modelKey, out translated))
                if (!string.IsNullOrEmpty(translated))
                    return translated;

            string pretty = "";

            foreach (string word in _modelKey.Split(new char[] { '.', '_' }, StringSplitOptions.RemoveEmptyEntries))
                pretty += TextUtilities.CapitalizeWord(word) + " ";

            return pretty.TrimEnd(new char[] { ' ' });
        }

        #endregion

        #region passengers

        private void buttonBusPassengers_Click(object sender, EventArgs e)
        {
            if (SiiNunitData == null)
                return;

            // In 小车 mode the same icon button carries the cargo icon and opens 货物信息.
            if (IsCarMode)
            {
                OpenCarCargoDialog();
                return;
            }

            // The language decides whether the "显示中文城市名称（实验性）" option exists at all,
            // so it is passed explicitly instead of relying on the UI culture.
            using (FormBusSatisfactionEditor editor = new FormBusSatisfactionEditor(SiiNunitData,
                       ProgSettingsV != null ? ProgSettingsV.Language : null))
            {
                DialogResult result = editor.ShowDialog(this);

                if (result == DialogResult.OK)
                    FillUserCompanyTrucksList();
            }
        }

        #endregion

        #region game mode texts

        /// <summary>
        /// Text that depends on the selected game. The translation files only carry the
        /// bus wording (客车 / 加载客车存档), so the car mode (ATS) overrides those few
        /// controls at runtime instead of adding a second translation set.
        /// </summary>
        internal void ApplyGameModeTexts()
        {
            bool carMode = GameType == "ATS";

            // Main tab set + labeling depends on the game:
            //   car  → 旅游任务 变 调度市场、隐藏合约任务
            //   bus  → 恢复 旅游任务 / 合约任务 两个客车市场页面
            ApplyMainTabLayout(carMode);

            // ATS gets the real 调度市场 page; ETS2 keeps the two coach market pages.
            if (carMode)
                BuildCarDispatchMarketPage();
            else
                BuildBusJobMarketPages();

            if (tabPageTruck != null)
                tabPageTruck.Text = carMode ? GetLocalizedText("bcColCar", "Car") : GetLocalizedText("bcColBus", "Bus");

            if (groupBoxUserTruckTruck != null)
                groupBoxUserTruckTruck.Text = carMode ? GetLocalizedText("bcColCar", "Car") : GetLocalizedText("bcColBus", "Bus");

            ApplyGameLoadButtonText();
            ApplyDriversPlaceholderTexts(carMode);

            // Language also changes at runtime: re-apply the tooltip / garage captions that
            // are otherwise only set while the widgets are built.
            if (buttonUserTruckSwitchCurrent != null)
                BusActionTooltip.SetToolTip(buttonUserTruckSwitchCurrent, GetLocalizedText("bcTooltipSetCurrentBus", "Set the selected bus as the current vehicle"));

            ConfigureGaragePageCaptions(carMode);

            // A language change also has to re-run the fill, otherwise the "N owned" summary
            // keeps the wording of the previous language.
            if (SiiNunitData != null)
            {
                if (carMode)
                    FillCarGaragesList();
                else
                    FillBusGaragesList();
            }

            if (carMode)
            {
                ShowCarLevelPlaceholder();
                ApplyCarModeUi();
                ApplyCarRecordsLanguage();
                return;
            }

            ApplyCarModeUi();

            // Back on ETS2: restore the real bus level (or the empty state when no save is open).
            if (SiiNunitData != null)
                FormUpdatePlayerLevel();
            else
                ResetLevelDisplay();
        }

        /// <summary>
        /// The load button text is also refreshed by <see cref="CheckSaveControls"/> whenever
        /// the profile list changes, so it asks this helper for the game-specific wording.
        /// The Steam Cloud notice is left untouched.
        /// </summary>
        private void ApplyGameLoadButtonText()
        {
            if (buttonMainLoadSave == null || ResourceManagerMain == null)
                return;

            string steamCloudText = ResourceManagerMain.GetString(buttonMainLoadSave.Name + "SteamCloud");

            if (!string.IsNullOrEmpty(steamCloudText) && buttonMainLoadSave.Text == steamCloudText)
                return;

            buttonMainLoadSave.Text = GameType == "ATS" ? GetLocalizedText("bcLoadCarSave", "Load Car Save") : GetLocalizedText("bcLoadBusSave", "Load Bus Save");
        }

        /// <summary>
        /// ETS2 buses have a real, stored player level (implemented in SetBusPlayerLevel).
        /// ATS cars have no level system at all: their rating is a score evaluated dynamically
        /// from the transport records (see FormMethodsCarTab), not a persisted level. So in ATS
        /// mode the ETS2 bus level is kept off this screen and the label says the car has no
        /// level mechanic - NOT "still being built", because no car level will ever exist.
        /// </summary>
        internal void ShowCarLevelPlaceholder()
        {
            labelPlayerLevelName.Text = GetLocalizedText("bcNoLevelSystem", "No level system (rated by transport record)");
            panelPlayerLevel.BackColor = Color.Transparent;
            labelPlayerLevelNumber.Text = "--";
            labelPlayerExperience.Text = "--";
            labelPlayerExperienceNxtLvlThreshhold.Text = "--";
        }

        private void ResetLevelDisplay()
        {
            labelPlayerLevelName.Text = "*****";
            panelPlayerLevel.BackColor = Color.Transparent;
            labelPlayerLevelNumber.Text = "";
            labelPlayerExperience.Text = "0";
            labelPlayerExperienceNxtLvlThreshhold.Text = "0";
        }

        #endregion
    }
}
