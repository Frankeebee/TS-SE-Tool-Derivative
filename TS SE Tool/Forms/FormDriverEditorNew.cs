using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace TS_SE_Tool
{
    /// <summary>
    /// 司机编辑器：基于当前存档快照编辑 AI 司机技能，并为休息中的司机分配车库库位和卡车。
    /// 复制卡车、取消分配、雇佣/解雇只保留界面，不改动存档字段。
    /// </summary>
    internal sealed class FormDriverEditorNew : Form
    {
        private readonly FormMain mainForm;
        private readonly DriverEditorDocument originalDocument;
        private readonly Dictionary<string, DriverEditorDriver> pendingDrivers;
        private readonly Dictionary<string, DriverEditorAssignmentTarget> pendingAssignments =
            new Dictionary<string, DriverEditorAssignmentTarget>(StringComparer.Ordinal);
        private readonly Dictionary<string, DriverEditorTruckAssignmentTarget> pendingTruckAssignments =
            new Dictionary<string, DriverEditorTruckAssignmentTarget>(StringComparer.Ordinal);
        private readonly DriverEditorImages images;
        private static readonly Color WorkingColor = Color.FromArgb(198, 40, 40);
        private static readonly Color RestingColor = Color.FromArgb(46, 125, 50);
        private readonly CheckBox[,] skillButtons = new CheckBox[5, 6];
        private readonly CheckBox[] adrButtons = new CheckBox[6];
        private readonly DriverEditorSlotBox[] slotBoxes = new DriverEditorSlotBox[5];
        private readonly ToolTip toolTip = new ToolTip();
        private readonly bool chinese;

        private ComboBox comboDriver, comboGarage, comboTruck, comboFilter;
        private Label labelDriver, labelLocation, labelGarageTitle, labelTruckTitle, labelHireHint, labelStage, labelFilter;
        private GroupBox groupSkills, groupGarageTruck;
        private TableLayoutPanel assignmentPanel, footerPanel;
        private Panel selectionHintPanel, slotPanel;
        private Button buttonSave, buttonHire, buttonFire, buttonCancel, buttonCopy, buttonUse;
        private DriverEditorDriver currentDriver;
        private DriverEditorGarage currentGarage;
        private int selectedSlot = -1;
        private bool loading;
        private DriverEditorFilter activeFilter = DriverEditorFilter.All;

        internal FormDriverEditorNew(FormMain owner, DriverEditorDocument document)
        {
            mainForm = owner;
            originalDocument = document ?? new DriverEditorDocument();
            pendingDrivers = originalDocument.Drivers.ToDictionary(x => x.Id, x => x.Clone());
            images = DriverEditorImages.Load(owner);
            chinese = Thread.CurrentThread.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            Icon = Properties.Resources.MainIco;
            BuildLayout();
            BuildSkills();
            BuildSlots();
            ApplyTexts();
            InitializeFilters();
            PopulateDriverList(null);
            UpdateActionState();
        }

        private string T(string key, string english, string chineseText = null)
        {
            return FormMain.GetLocalizedText(key, chinese && chineseText != null ? chineseText : english);
        }

        private void BuildLayout()
        {
            Text = T("FormDriverEditorNew", "Driver editor", "司机编辑器");
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(920, 606);
            MinimumSize = new Size(920, 606);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(240, 240, 240);

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            Controls.Add(root);

            TableLayoutPanel driverPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, Margin = new Padding(0) };
            driverPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
            driverPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            driverPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56));
            driverPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            labelDriver = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            comboDriver = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                Name = "comboBoxDriver"
            };
            comboDriver.SelectedIndexChanged += ComboDriver_SelectedIndexChanged;
            comboDriver.DrawItem += ComboDriver_DrawItem;
            labelFilter = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
            comboFilter = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Name = "comboBoxDriverFilter" };
            comboFilter.SelectedIndexChanged += ComboFilter_SelectedIndexChanged;
            driverPanel.Controls.Add(labelDriver, 0, 0);
            driverPanel.Controls.Add(comboDriver, 1, 0);
            driverPanel.Controls.Add(labelFilter, 2, 0);
            driverPanel.Controls.Add(comboFilter, 3, 0);
            root.Controls.Add(driverPanel, 0, 0);
            labelLocation = new Label { Dock = DockStyle.Fill, AutoEllipsis = true, ForeColor = Color.DimGray, Name = "labelDriverLocation" };
            root.Controls.Add(labelLocation, 0, 1);

            TableLayoutPanel mainPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0, 4, 0, 4) };
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 440));
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.Controls.Add(mainPanel, 0, 2);

            groupSkills = new GroupBox { Dock = DockStyle.Fill, Name = "groupBoxDriverSkill", Margin = new Padding(0, 0, 10, 0) };
            mainPanel.Controls.Add(groupSkills, 0, 0);
            groupGarageTruck = new GroupBox { Dock = DockStyle.Fill, Name = "groupBoxGarageTruck", Margin = new Padding(0) };
            mainPanel.Controls.Add(groupGarageTruck, 1, 0);

            assignmentPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(9) };
            assignmentPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            assignmentPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            assignmentPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            assignmentPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            assignmentPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            groupGarageTruck.Controls.Add(assignmentPanel);
            labelGarageTitle = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font(Font, FontStyle.Bold) };
            assignmentPanel.Controls.Add(labelGarageTitle, 0, 0);
            comboGarage = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Name = "comboBoxGarage" };
            comboGarage.SelectedIndexChanged += ComboGarage_SelectedIndexChanged;
            assignmentPanel.Controls.Add(comboGarage, 0, 1);
            slotPanel = new Panel { Dock = DockStyle.Fill, Name = "panelDriverSlots" };
            assignmentPanel.Controls.Add(slotPanel, 0, 2);
            labelTruckTitle = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font(Font, FontStyle.Bold) };
            assignmentPanel.Controls.Add(labelTruckTitle, 0, 3);

            TableLayoutPanel truckPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            truckPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            truckPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            truckPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            truckPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            comboTruck = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Name = "comboBoxTruck" };
            comboTruck.SelectedIndexChanged += ComboTruck_SelectedIndexChanged;
            truckPanel.Controls.Add(comboTruck, 0, 0);
            buttonCopy = CreateActionButton("buttonCopyTruck", ButtonCopy_Click);
            buttonUse = CreateActionButton("buttonUseTruck", ButtonUse_Click);
            truckPanel.Controls.Add(buttonCopy, 0, 1);
            truckPanel.Controls.Add(buttonUse, 0, 2);
            assignmentPanel.Controls.Add(truckPanel, 0, 4);

            selectionHintPanel = new Panel { Dock = DockStyle.Fill, Visible = false };
            labelHireHint = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true };
            selectionHintPanel.Controls.Add(labelHireHint);
            groupGarageTruck.Controls.Add(selectionHintPanel);
            selectionHintPanel.BringToFront();

            footerPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 1, Margin = new Padding(0) };
            footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8));
            footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8));
            footerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            buttonSave = CreateFooterButton("buttonSave", ButtonSave_Click);
            buttonHire = CreateFooterButton("buttonHire", PendingButton_Click);
            buttonFire = CreateFooterButton("buttonFire", PendingButton_Click);
            buttonCancel = CreateFooterButton("buttonCancel", ButtonCancel_Click);
            footerPanel.Controls.Add(buttonSave, 0, 0);
            footerPanel.Controls.Add(buttonHire, 2, 0);
            footerPanel.Controls.Add(buttonFire, 4, 0);
            footerPanel.Controls.Add(buttonCancel, 6, 0);
            labelStage = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, AutoEllipsis = true,
                ForeColor = Color.DimGray, Margin = new Padding(12, 0, 12, 0)
            };
            footerPanel.Controls.Add(labelStage, 3, 0);
            root.Controls.Add(footerPanel, 0, 3);
            AcceptButton = buttonSave;
            CancelButton = buttonCancel;
        }

        private static Button CreateFooterButton(string name, EventHandler handler)
        {
            Button button = new Button { Name = name, Dock = DockStyle.Fill, Margin = new Padding(0) };
            button.Click += handler;
            return button;
        }

        private static Button CreateActionButton(string name, EventHandler handler)
        {
            Button button = new Button { Name = name, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 5), Enabled = false };
            button.Click += handler;
            return button;
        }

        private void BuildSkills()
        {
            for (int row = 0; row < 6; row++)
            {
                int skillSlot = (row + 1) % 6;
                int top = 18 + row * 70;
                Panel icon = new Panel
                {
                    Name = "driverSkillsPanel" + skillSlot,
                    Location = new Point(10, top), Size = new Size(58, 58),
                    BackgroundImage = images.Skill(skillSlot), BackgroundImageLayout = ImageLayout.Zoom
                };
                groupSkills.Controls.Add(icon);
                Label name = new Label
                {
                    Name = "labelDriverSkill" + skillSlot, AutoSize = true,
                    Location = new Point(73, top + 2),
                    Text = T("labelDriverSkill" + skillSlot, SkillEnglish(row), SkillChinese(row))
                };
                groupSkills.Controls.Add(name);
                toolTip.SetToolTip(icon, T("tooltipdriverSkillsPanel" + skillSlot, SkillEnglish(row), SkillChinese(row)));
            }

            for (int row = 0; row < 5; row++)
            {
                for (int column = 0; column < 6; column++)
                {
                    CheckBox button = CreateSkillButton("buttonSkill" + row + column, 18 + row * 70 + 22, column);
                    int skillRow = row;
                    int skillColumn = column;
                    button.Click += (s, e) => SkillButton_Click(button, skillRow, skillColumn);
                    button.CheckedChanged += SkillButton_CheckedChanged;
                    button.MouseEnter += (s, e) => SkillButton_MouseEnter(button, skillRow, skillColumn);
                    button.MouseLeave += (s, e) => SkillButton_MouseLeave(skillRow);
                    skillButtons[row, column] = button;
                    groupSkills.Controls.Add(button);
                }
            }

            for (int index = 0; index < 6; index++)
            {
                CheckBox button = CreateSkillButton("buttonADR" + index, 18 + 5 * 70 + 22, index);
                int adrIndex = index;
                button.Click += (s, e) => AdrButton_Click(button, adrIndex);
                button.CheckedChanged += AdrButton_CheckedChanged;
                button.MouseEnter += (s, e) => button.BackgroundImage = images.barHover;
                button.MouseLeave += (s, e) => button.BackgroundImage = button.Checked ? images.barOn : images.barOff;
                adrButtons[index] = button;
                groupSkills.Controls.Add(button);
            }
        }

        private CheckBox CreateSkillButton(string name, int top, int column)
        {
            CheckBox button = new CheckBox
            {
                Name = name, Location = new Point(141 + column * 47, top), Size = new Size(42, 42),
                Appearance = Appearance.Button, FlatStyle = FlatStyle.Flat, Text = "", TabStop = false,
                BackgroundImage = images.barOff, BackgroundImageLayout = ImageLayout.Stretch,
                ImageAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void BuildSlots()
        {
            for (int index = 0; index < 5; index++)
            {
                DriverEditorSlotBox box = new DriverEditorSlotBox { Name = "driverSlot" + index, Size = new Size(64, 60) };
                int slot = index;
                box.Click += (s, e) => Slot_Click(slot);
                slotBoxes[index] = box;
                slotPanel.Controls.Add(box);
            }
            slotPanel.Resize += (s, e) => LayoutSlots();
        }

        private void ApplyTexts()
        {
            labelDriver.Text = T("labelDriverName", "Driver name:", "司机名称：");
            labelFilter.Text = T("driverEditorFilter", "Filter:", "筛选：");
            groupSkills.Text = T("groupBoxDriverSkill", "Skills", "技能");
            groupGarageTruck.Text = T("groupBoxGarageTruck", "Garage and truck", "车库和卡车");
            labelGarageTitle.Text = T("driverEditorAssignGarage", "Assign garage", "分配车库");
            labelTruckTitle.Text = T("driverEditorAssignTruck", "Assign truck", "分配卡车");
            buttonSave.Text = T("buttonSave", "Save", "保存");
            buttonHire.Text = T("buttonHire", "Hire", "雇佣");
            buttonFire.Text = T("buttonFire", "Dismiss", "解雇");
            buttonCancel.Text = T("buttonCancel", "Cancel", "取消");
            buttonCopy.Text = T("driverEditorCopyTruck", "Copy this truck", "复制这辆卡车");
            buttonUse.Text = T("driverEditorUseTruck", "Use this truck", "使用这辆卡车");
            labelHireHint.Text = T("driverEditorHireFirst", "Hire the selected driver before assigning a garage or truck.", "请先雇佣当前选择的司机才能分配。");
            labelStage.Text = T("driverEditorReadonlyStage",
                "Skills, garage slots and truck assignments can be saved. Copy, unassign, hire and dismiss are not enabled yet.",
                "可保存技能、库位和卡车分配；复制、取消分配、雇佣/解雇暂未开放。");
            toolTip.SetToolTip(buttonHire, T("driverEditorHirePending", "Hiring will be connected after the hiring flow is verified.", "雇佣流程待验证后接入。"));
            toolTip.SetToolTip(buttonFire, T("driverEditorFirePending", "Dismissal will be connected after the dismissal flow is verified.", "解雇流程待验证后接入。"));
            toolTip.SetToolTip(buttonCopy, T("driverEditorCopyPending", "Copying trucks is not enabled yet.", "复制卡车尚未开放。"));
        }

        private void ComboDriver_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (loading)
                return;
            ApplySelectedDriver();
        }

        private void ComboDriver_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;
            DriverListItem item = comboDriver.Items[e.Index] as DriverListItem;
            Color textColor = item == null ? comboDriver.ForeColor : item.TextColor;
            bool editPortion = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color background = comboDriver.Enabled ? comboDriver.BackColor : SystemColors.Control;
            if (!editPortion && selected)
                background = Color.FromArgb(230, 239, 255);
            using (SolidBrush brush = new SolidBrush(background))
                e.Graphics.FillRectangle(brush, e.Bounds);
            Rectangle textBounds = new Rectangle(e.Bounds.Left + 2, e.Bounds.Top,
                Math.Max(0, e.Bounds.Width - 4), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, item == null ? "" : item.ToString(), e.Font, textBounds, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!editPortion)
                e.DrawFocusRectangle();
        }

        private void ApplySelectedDriver()
        {
            DriverListItem item = comboDriver.SelectedItem as DriverListItem;
            currentDriver = item == null || !pendingDrivers.ContainsKey(item.Id) ? null : pendingDrivers[item.Id];
            selectedSlot = -1;
            toolTip.SetToolTip(comboDriver, currentDriver == null ? ""
                : T("driverEditorDriverId", "Driver ID: ", "司机 ID：") + currentDriver.Id);
            LoadDriverSkills();
            LoadGarages();
            UpdateDriverStatus();
            UpdateActionState();
        }

        private void ComboFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (loading)
                return;
            FilterListItem item = comboFilter.SelectedItem as FilterListItem;
            if (item == null)
                return;
            activeFilter = item.Filter;
            PopulateDriverList(currentDriver == null ? null : currentDriver.Id);
        }

        private void InitializeFilters()
        {
            loading = true;
            comboFilter.Items.Clear();
            comboFilter.Items.Add(new FilterListItem(DriverEditorFilter.All,
                T("driverEditorFilterAll", "All", "全部")));
            comboFilter.Items.Add(new FilterListItem(DriverEditorFilter.Hired,
                T("driverEditorFilterHired", "Hired", "已雇佣")));
            comboFilter.Items.Add(new FilterListItem(DriverEditorFilter.Working,
                T("driverEditorFilterWorking", "Working", "工作中")));
            comboFilter.Items.Add(new FilterListItem(DriverEditorFilter.Resting,
                T("driverEditorFilterResting", "Resting", "休息中")));
            comboFilter.Items.Add(new FilterListItem(DriverEditorFilter.Pool,
                T("driverEditorPool", "Driver pool", "司机池")));
            comboFilter.Items.Add(new FilterListItem(DriverEditorFilter.Dismissed,
                T("driverEditorDismissed", "Dismissed", "已解雇")));
            comboFilter.SelectedIndex = 0;
            activeFilter = DriverEditorFilter.All;
            loading = false;
        }

        private void PopulateDriverList(string preferredId)
        {
            string selectedId = preferredId;
            if (String.IsNullOrEmpty(selectedId) && currentDriver != null)
                selectedId = currentDriver.Id;

            loading = true;
            comboDriver.BeginUpdate();
            comboDriver.Items.Clear();
            int maxWidth = 0;
            foreach (DriverEditorDriver driver in GetFilteredDrivers())
            {
                string text = GetDriverListText(driver);
                comboDriver.Items.Add(new DriverListItem(driver.Id, text, GetDriverStatusColor(driver)));
                maxWidth = Math.Max(maxWidth, TextRenderer.MeasureText(text, comboDriver.Font).Width + 36);
            }
            comboDriver.EndUpdate();

            int selectedIndex = -1;
            if (!String.IsNullOrEmpty(selectedId))
            {
                for (int index = 0; index < comboDriver.Items.Count; index++)
                {
                    if (((DriverListItem)comboDriver.Items[index]).Id == selectedId)
                    {
                        selectedIndex = index;
                        break;
                    }
                }
            }
            if (selectedIndex < 0 && comboDriver.Items.Count > 0)
                selectedIndex = 0;
            comboDriver.SelectedIndex = selectedIndex;
            comboDriver.DropDownWidth = Math.Min(Math.Max(maxWidth, comboDriver.Width), 1100);
            loading = false;
            ApplySelectedDriver();
        }

        private IEnumerable<DriverEditorDriver> GetFilteredDrivers()
        {
            return pendingDrivers.Values
                .Where(MatchesFilter)
                .OrderBy(driver => EmploymentRank(driver.Employment))
                .ThenBy(GroupRank)
                .ThenByDescending(driver => driver.OnDutyTimer);
        }

        private bool MatchesFilter(DriverEditorDriver driver)
        {
            switch (activeFilter)
            {
                case DriverEditorFilter.Hired:
                    return driver.Employment == DriverEditorEmployment.Hired;
                case DriverEditorFilter.Working:
                    return driver.Employment == DriverEditorEmployment.Hired
                        && (driver.State == 2 || driver.State == 4);
                case DriverEditorFilter.Resting:
                    return driver.Employment == DriverEditorEmployment.Hired && driver.State == 1;
                case DriverEditorFilter.Pool:
                    return driver.Employment == DriverEditorEmployment.Pool;
                case DriverEditorFilter.Dismissed:
                    return driver.Employment == DriverEditorEmployment.Dismissed;
                default:
                    return true;
            }
        }

        private static int EmploymentRank(DriverEditorEmployment employment)
        {
            switch (employment)
            {
                case DriverEditorEmployment.Hired:
                    return 0;
                case DriverEditorEmployment.Dismissed:
                    return 1;
                default:
                    return 2;
            }
        }

        private static int GroupRank(DriverEditorDriver driver)
        {
            if (driver.Employment != DriverEditorEmployment.Hired)
                return 0;
            switch (driver.State)
            {
                case 2:
                    return 0;
                case 4:
                    return 1;
                case 1:
                    return 2;
                default:
                    return 3;
            }
        }

        private string GetDriverListText(DriverEditorDriver driver)
        {
            string name = String.IsNullOrEmpty(driver.DisplayName) ? driver.Id : driver.DisplayName;
            string status = DriverStatusText(driver);
            if (driver.Employment != DriverEditorEmployment.Hired)
                return name + " · " + status;

            List<string> parts = new List<string> { name, status };
            string garageSlot = GetCompactGarageSlot(driver);
            if (!String.IsNullOrEmpty(garageSlot))
                parts.Add(garageSlot);
            if (!String.IsNullOrEmpty(driver.TruckName))
                parts.Add(driver.TruckName);
            return String.Join(" · ", parts);
        }

        private Color GetDriverStatusColor(DriverEditorDriver driver)
        {
            if (driver == null)
                return Color.DimGray;
            if (driver.Employment != DriverEditorEmployment.Hired)
                return Color.DimGray;
            switch (driver.WorkStatus)
            {
                case DriverEditorWorkStatus.Resting:
                    return RestingColor;
                case DriverEditorWorkStatus.OnDuty:
                case DriverEditorWorkStatus.HeadingBack:
                case DriverEditorWorkStatus.OnDutyStopped:
                case DriverEditorWorkStatus.HeadingBackStopped:
                    return WorkingColor;
                default:
                    return SystemColors.ControlText;
            }
        }

        private string DriverStatusText(DriverEditorDriver driver)
        {
            if (driver.Employment == DriverEditorEmployment.Pool)
                return T("driverEditorPool", "Driver pool", "司机池");
            if (driver.Employment == DriverEditorEmployment.Dismissed)
                return T("driverEditorDismissed", "Dismissed", "已解雇");

            switch (driver.WorkStatus)
            {
                case DriverEditorWorkStatus.Resting:
                    return T("driverEditorStatusResting", "Resting", "休息中");
                case DriverEditorWorkStatus.OnDuty:
                    return T("driverEditorStatusOnDuty", "On duty", "工作中");
                case DriverEditorWorkStatus.HeadingBack:
                    return T("driverEditorStatusHeadingBack", "Heading back", "返程中");
                case DriverEditorWorkStatus.OnDutyStopped:
                    return T("driverEditorStatusOnDutyStopped", "On duty (stopped to rest)", "工作中（停车休息）");
                case DriverEditorWorkStatus.HeadingBackStopped:
                    return T("driverEditorStatusHeadingBackStopped", "Heading back (stopped to rest)", "返程中（停车休息）");
                default:
                    return String.Format(T("driverEditorStatusUnknown", "State {0}", "状态 {0}"), driver.State);
            }
        }

        private string GetCompactGarageSlot(DriverEditorDriver driver)
        {
            if (driver == null || driver.GarageSlot < 0)
                return "";
            string garage = String.IsNullOrEmpty(driver.GarageName) ? driver.GarageId : driver.GarageName;
            if (String.IsNullOrEmpty(garage))
                return "";
            return String.Format(T("driverEditorGarageSlotCompact", "{0} #{1}", "{0} {1}号位"),
                garage, driver.GarageSlot + 1);
        }

        private void LoadDriverSkills()
        {
            loading = true;
            for (int row = 0; row < 5; row++)
                for (int column = 0; column < 6; column++)
                    skillButtons[row, column].Checked = currentDriver != null && column < currentDriver.Skills[row];
            for (int index = 0; index < 6; index++)
                adrButtons[index].Checked = currentDriver != null && (currentDriver.AdrMask & (1 << index)) != 0;
            loading = false;
        }

        private void LoadGarages()
        {
            loading = true;
            comboGarage.Items.Clear();
            comboGarage.Items.Add(new GarageListItem(null, chinese));
            if (currentDriver != null && currentDriver.Employment == DriverEditorEmployment.Hired)
            {
                foreach (DriverEditorGarage garage in originalDocument.Garages)
                    comboGarage.Items.Add(new GarageListItem(garage, chinese));
            }
            comboGarage.SelectedIndex = 0;
            if (currentDriver != null && currentDriver.GarageId != null)
            {
                for (int index = 1; index < comboGarage.Items.Count; index++)
                {
                    if (((GarageListItem)comboGarage.Items[index]).Id == currentDriver.GarageId)
                    {
                        comboGarage.SelectedIndex = index;
                        break;
                    }
                }
            }
            currentGarage = ((GarageListItem)comboGarage.SelectedItem).Garage;
            loading = false;
            RefreshSlots();

            loading = true;
            comboTruck.Items.Clear();
            comboTruck.Items.Add(new TruckListItem(null, chinese));
            if (currentDriver != null && currentDriver.Employment == DriverEditorEmployment.Hired)
                foreach (DriverEditorTruck truck in originalDocument.Trucks)
                    comboTruck.Items.Add(new TruckListItem(truck, chinese));
            comboTruck.SelectedIndex = 0;
            if (currentDriver != null && !String.IsNullOrEmpty(currentDriver.TruckId))
            {
                for (int index = 1; index < comboTruck.Items.Count; index++)
                {
                    TruckListItem truckItem = comboTruck.Items[index] as TruckListItem;
                    if (truckItem != null && truckItem.Truck != null && truckItem.Truck.Id == currentDriver.TruckId)
                    {
                        comboTruck.SelectedIndex = index;
                        break;
                    }
                }
            }
            loading = false;
        }

        private void UpdateDriverStatus()
        {
            bool hired = currentDriver != null && currentDriver.Employment == DriverEditorEmployment.Hired;
            Color statusColor = GetDriverStatusColor(currentDriver);
            labelLocation.ForeColor = statusColor;
            comboDriver.ForeColor = statusColor;
            assignmentPanel.Visible = hired;
            selectionHintPanel.Visible = !hired;

            if (currentDriver == null)
            {
                string message = originalDocument.Drivers.Count == 0
                    ? T("driverEditorNoDriver", "No editable AI driver was found in this save.", "当前存档中没有可编辑的 AI 司机。")
                    : T("driverEditorNoFilteredDriver", "No drivers match the current filter.", "当前筛选条件下没有司机。");
                labelLocation.Text = message;
                labelHireHint.Text = message;
                toolTip.SetToolTip(labelLocation, message);
                return;
            }

            List<string> parts = new List<string>
            {
                T("driverEditorStatusPrefix", "Status: ", "状态：") + DriverStatusText(currentDriver)
            };

            if (hired)
            {
                string garageSlot = GetCompactGarageSlot(currentDriver);
                parts.Add(String.IsNullOrEmpty(garageSlot)
                    ? T("driverEditorNoGarage", "No assigned garage slot", "未分配车库库位")
                    : garageSlot);

                if (currentDriver.HasJob)
                {
                    if (!String.IsNullOrEmpty(currentDriver.SourceCity)
                        || !String.IsNullOrEmpty(currentDriver.TargetCity))
                        parts.Add(currentDriver.SourceCity + " → " + currentDriver.TargetCity);
                    parts.Add(currentDriver.HasCargo && !String.IsNullOrEmpty(currentDriver.CargoName)
                        ? currentDriver.CargoName
                        : T("driverEditorCargoNone", "N/A", "无货物"));
                    if (currentDriver.RemainingHours >= 0)
                        parts.Add(String.Format(T("driverEditorRemaining", "~{0} h remaining", "剩余约 {0} 小时"),
                            currentDriver.RemainingHours));
                }
                else if (currentDriver.WorkStatus == DriverEditorWorkStatus.Resting)
                {
                    parts.Add(T("driverEditorNoJob", "No job in progress", "无进行中的任务"));
                }
                labelHireHint.Text = "";
            }
            else
            {
                labelHireHint.Text = T("driverEditorHireFirst", "Hire the selected driver before assigning a garage or truck.", "请先雇佣当前选择的司机才能分配。");
            }

            labelLocation.Text = String.Join(" · ", parts);
            toolTip.SetToolTip(labelLocation, BuildDriverTooltip());
        }

        private string BuildDriverTooltip()
        {
            if (currentDriver == null)
                return "";

            StringBuilder builder = new StringBuilder();
            builder.AppendLine(T("driverEditorDriverId", "Driver ID: ", "司机 ID：") + currentDriver.Id);
            builder.AppendLine(T("driverEditorStatusPrefix", "Status: ", "状态：") + DriverStatusText(currentDriver));

            if (currentDriver.Employment == DriverEditorEmployment.Hired)
            {
                string garageSlot = GetCompactGarageSlot(currentDriver);
                builder.AppendLine(T("driverEditorGarage", "Garage: ", "车库：")
                    + (String.IsNullOrEmpty(garageSlot)
                        ? T("driverEditorNoGarage", "No assigned garage slot", "未分配车库库位") : garageSlot));
                if (!String.IsNullOrEmpty(currentDriver.TruckName))
                    builder.AppendLine(T("driverEditorTruck", "Truck: ", "卡车：") + currentDriver.TruckName);

                if (currentDriver.HasJob)
                {
                    builder.AppendLine(T("driverEditorJobRoute", "Job: ", "任务：")
                        + currentDriver.SourceCity + " → " + currentDriver.TargetCity);
                    string companies = currentDriver.SourceCompany ?? "";
                    if (!String.IsNullOrEmpty(currentDriver.TargetCompany))
                        companies = String.IsNullOrEmpty(companies)
                            ? currentDriver.TargetCompany : companies + " → " + currentDriver.TargetCompany;
                    if (!String.IsNullOrEmpty(companies))
                        builder.AppendLine(T("driverEditorJobCompanies", "Companies: ", "公司：") + companies);

                    string cargo = currentDriver.HasCargo && !String.IsNullOrEmpty(currentDriver.CargoName)
                        ? currentDriver.CargoName : T("driverEditorCargoNone", "N/A", "无货物");
                    if (currentDriver.HasCargo && currentDriver.CargoUnits > 0)
                        cargo += " (" + currentDriver.CargoUnits + ")";
                    builder.AppendLine(T("driverEditorJobCargo", "Cargo: ", "货物：") + cargo);

                    if (currentDriver.PlannedDistanceKm > 0)
                        builder.AppendLine(T("driverEditorJobDistance", "Planned distance: ", "计划里程：")
                            + currentDriver.PlannedDistanceKm + " km");
                    if (currentDriver.RemainingHours >= 0)
                        builder.AppendLine(String.Format(T("driverEditorRemaining", "~{0} h remaining", "剩余约 {0} 小时"),
                            currentDriver.RemainingHours));
                }
                else if (currentDriver.WorkStatus == DriverEditorWorkStatus.Resting)
                {
                    builder.AppendLine(T("driverEditorNoJob", "No job in progress", "无进行中的任务"));
                }
            }
            else
            {
                builder.AppendLine(T("driverEditorHireFirst", "Hire the selected driver before assigning a garage or truck.", "请先雇佣当前选择的司机才能分配。"));
            }

            return builder.ToString().TrimEnd();
        }

        private void ComboGarage_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (loading)
                return;
            GarageListItem item = comboGarage.SelectedItem as GarageListItem;
            currentGarage = item == null ? null : item.Garage;
            selectedSlot = -1;
            RefreshSlots();
            UpdateDriverStatus();
        }

        private void RefreshSlots()
        {
            for (int index = 0; index < 5; index++)
            {
                DriverEditorSlot slot = currentGarage == null
                    ? new DriverEditorSlot { Number = index + 1, State = DriverEditorSlotState.Empty }
                    : currentGarage.Slots[index];
                if (slot != null)
                    slot.IsCurrentDriver = currentDriver != null && currentGarage != null && currentDriver.GarageId == currentGarage.Id
                        && currentDriver.GarageSlot == index;
                slotBoxes[index].Slot = slot;
                slotBoxes[index].IsSelected = index == selectedSlot;
                slotBoxes[index].Icon = images.Slot(slot.State);
                toolTip.SetToolTip(slotBoxes[index], GetSlotTooltip(slot));
                slotBoxes[index].Invalidate();
            }
            LayoutSlots();
            UpdateActionState();
        }

        private void LayoutSlots()
        {
            if (slotPanel.Width <= 0)
                return;
            int step = Math.Min(80, Math.Max(65, (slotPanel.Width - 15) / 5));
            int total = step * 5 - 5;
            int left = Math.Max(0, (slotPanel.Width - total) / 2);
            for (int index = 0; index < 5; index++)
                slotBoxes[index].Location = new Point(left + index * step, 13);
        }

        private void Slot_Click(int index)
        {
            if (currentGarage == null)
            {
                if (comboGarage.Items.Count > 1)
                    comboGarage.DroppedDown = true;
                else
                    MessageBox.Show(this, T("driverEditorNoOwnedGarage", "No owned garage is available.", "没有可用的已购车库。"), Text);
                return;
            }
            DriverEditorSlotState state = slotBoxes[index].Slot.State;
            if (state == DriverEditorSlotState.Locked)
            {
                MessageBox.Show(this, T("driverEditorLockedMessage", "This slot is locked by the current garage size.", "该库位已锁定，请升级车库后使用。"), Text);
                return;
            }
            if (state == DriverEditorSlotState.Driver || state == DriverEditorSlotState.TruckAndDriver)
            {
                MessageBox.Show(this, T("driverEditorOccupiedMessage", "This garage slot is already in use. Choose an empty slot or unassign its driver first.", "该车库的位置已被使用，请分配空的位置，或在对应司机编辑界面取消分配。"), Text);
                return;
            }

            if (state == DriverEditorSlotState.Truck)
            {
                selectedSlot = index;
                RefreshSlots();
                return;
            }

            // 空库位：确认后把司机分配到此；司机当前槽位有卡车时，弹窗选择只移动司机还是连卡车一起移动。
            if (!EnsureDriverCanBeAssigned())
                return;
            bool moveTruck;
            if (!ConfirmEmptyAssignment(currentGarage, index, out moveTruck))
                return;
            StageAndRefresh(currentGarage.Id, index, moveTruck);
        }

        private bool EnsureDriverCanBeAssigned()
        {
            if (currentDriver == null)
                return false;
            if (currentDriver.Employment != DriverEditorEmployment.Hired)
            {
                MessageBox.Show(this, T("driverEditorHireFirst",
                    "Hire the selected driver before assigning a garage or truck.",
                    "请先雇佣当前选择的司机才能分配。"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (currentDriver.State != 1)
            {
                MessageBox.Show(this, T("driverEditorWorking",
                    "On a job. Truck and garage changes are not available.",
                    "司机正在工作，换车、换库及分配操作不可用。"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return true;
        }

        private DriverEditorTruck GetCurrentCoLocatedTruck()
        {
            if (currentDriver == null || String.IsNullOrEmpty(currentDriver.TruckId)
                || String.IsNullOrEmpty(currentDriver.GarageId) || currentDriver.GarageSlot < 0)
                return null;
            DriverEditorGarage sourceGarage = originalDocument.Garages
                .FirstOrDefault(x => x.Id == currentDriver.GarageId);
            if (sourceGarage == null || currentDriver.GarageSlot >= sourceGarage.Slots.Count)
                return null;
            DriverEditorSlot sourceSlot = sourceGarage.Slots[currentDriver.GarageSlot];
            if (sourceSlot.State != DriverEditorSlotState.TruckAndDriver)
                return null;
            DriverEditorTruck truck = originalDocument.Trucks
                .FirstOrDefault(x => x.Id == currentDriver.TruckId);
            if (truck == null || truck.GarageId != sourceGarage.Id
                || truck.GarageSlot != currentDriver.GarageSlot)
                return null;
            return truck;
        }

        private bool ConfirmEmptyAssignment(DriverEditorGarage garage, int slot, out bool moveTruck)
        {
            moveTruck = false;
            string driverName = String.IsNullOrEmpty(currentDriver.DisplayName)
                ? currentDriver.Id : currentDriver.DisplayName;
            DriverEditorTruck currentTruck = GetCurrentCoLocatedTruck();
            if (currentTruck != null)
            {
                using (FormDriverEditorAssignModeDialog dialog = new FormDriverEditorAssignModeDialog(
                    driverName, garage.DisplayName, slot + 1, currentTruck.DisplayName))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                        return false;
                    moveTruck = dialog.IncludeTruck;
                    return true;
                }
            }

            string message = String.Format(T("driverEditorAssignToEmptyConfirm",
                "Assign {0} to {1}, slot {2}? The truck in the old slot, if any, stays there.",
                "将 {0} 分配到 {1} 的 {2} 号位？旧库位的卡车（如有）将留在原处。"),
                driverName, garage.DisplayName, slot + 1);
            return MessageBox.Show(this, message, T("driverEditorAssignConfirmTitle", "Assign driver", "分配司机"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private bool ConfirmUseTruck(DriverEditorGarage garage, int slot)
        {
            string driverName = String.IsNullOrEmpty(currentDriver.DisplayName)
                ? currentDriver.Id : currentDriver.DisplayName;
            string message = String.Format(T("driverEditorUseTruckConfirm",
                "Assign {0} to use the truck in {1}, slot {2}? The truck in the old slot, if any, stays there.",
                "将 {0} 分配去使用 {1} 的 {2} 号位卡车？旧库位的卡车（如有）将留在原处。"),
                driverName, garage.DisplayName, slot + 1);
            return MessageBox.Show(this, message, T("driverEditorAssignConfirmTitle", "Assign driver", "分配司机"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private void StageAndRefresh(string garageId, int slot, bool moveTruck)
        {
            if (currentDriver == null || !StageAssignment(garageId, slot, moveTruck))
                return;

            string driverId = currentDriver.Id;
            PopulateDriverList(driverId);
            selectedSlot = slot;
            RefreshSlots();
            UpdateDriverStatus();
            UpdateActionState();
        }

        /// <summary>
        /// 把休息中的司机分配到目标库位（空库位，或已有卡车但无司机的库位）。
        /// moveTruck 为 true 时连同司机当前库位的卡车一起移动。
        /// 只改编辑器快照并登记待提交分配，不写存档。
        /// </summary>
        internal bool StageAssignment(string garageId, int slotIndex, bool moveTruck)
        {
            if (currentDriver == null || currentDriver.Employment != DriverEditorEmployment.Hired
                || currentDriver.State != 1)
                return false;
            DriverEditorGarage targetGarage = originalDocument.Garages
                .FirstOrDefault(x => x.Id == garageId);
            if (targetGarage == null || slotIndex < 0 || slotIndex >= targetGarage.Slots.Count)
                return false;
            DriverEditorSlot targetSlot = targetGarage.Slots[slotIndex];
            if (targetSlot.State != DriverEditorSlotState.Empty && targetSlot.State != DriverEditorSlotState.Truck)
                return false;

            bool targetHasTruck = targetSlot.State == DriverEditorSlotState.Truck;
            if (moveTruck && targetHasTruck)
                return false;
            DriverEditorTruck targetTruck = targetHasTruck
                ? originalDocument.Trucks.FirstOrDefault(x => x.GarageId == targetGarage.Id && x.GarageSlot == slotIndex)
                : null;
            if (targetHasTruck && targetTruck == null)
                return false;

            DriverEditorGarage sourceGarage = null;
            DriverEditorSlot sourceSlot = null;
            if (!String.IsNullOrEmpty(currentDriver.GarageId))
            {
                sourceGarage = originalDocument.Garages.FirstOrDefault(x => x.Id == currentDriver.GarageId);
                if (sourceGarage == null || currentDriver.GarageSlot < 0
                    || currentDriver.GarageSlot >= sourceGarage.Slots.Count)
                    return false;
                sourceSlot = sourceGarage.Slots[currentDriver.GarageSlot];
                if (sourceSlot.State != DriverEditorSlotState.Driver
                    && sourceSlot.State != DriverEditorSlotState.TruckAndDriver)
                    return false;
            }

            DriverEditorTruck currentTruck = moveTruck ? GetCurrentCoLocatedTruck() : null;
            if (moveTruck && currentTruck == null)
                return false;

            if (sourceGarage != null)
            {
                sourceSlot.DriverName = "";
                sourceSlot.IsCurrentDriver = false;
                if (moveTruck)
                {
                    sourceSlot.TruckName = "";
                    sourceSlot.State = DriverEditorSlotState.Empty;
                }
                else
                {
                    sourceSlot.State = sourceSlot.State == DriverEditorSlotState.TruckAndDriver
                        ? DriverEditorSlotState.Truck : DriverEditorSlotState.Empty;
                }
            }

            targetSlot.DriverName = String.IsNullOrEmpty(currentDriver.DisplayName)
                ? currentDriver.Id : currentDriver.DisplayName;
            targetSlot.IsCurrentDriver = false;
            if (moveTruck)
            {
                targetSlot.TruckName = currentTruck.DisplayName;
                targetSlot.State = DriverEditorSlotState.TruckAndDriver;
                currentTruck.GarageId = targetGarage.Id;
                currentTruck.LocationName = targetGarage.DisplayName;
                currentTruck.GarageSlot = slotIndex;
                currentDriver.TruckId = currentTruck.Id;
                currentDriver.TruckName = currentTruck.DisplayName;
            }
            else
            {
                if (targetHasTruck)
                    targetSlot.TruckName = targetTruck.DisplayName;
                targetSlot.State = targetHasTruck
                    ? DriverEditorSlotState.TruckAndDriver : DriverEditorSlotState.Driver;
                currentDriver.TruckId = targetHasTruck ? targetTruck.Id : "";
                currentDriver.TruckName = targetHasTruck ? targetTruck.DisplayName : "";
            }

            currentDriver.GarageId = targetGarage.Id;
            currentDriver.GarageName = targetGarage.DisplayName;
            currentDriver.GarageSlot = slotIndex;

            DriverEditorDriver baseline = originalDocument.Drivers.FirstOrDefault(x => x.Id == currentDriver.Id);
            if (baseline != null && baseline.GarageId == targetGarage.Id && baseline.GarageSlot == slotIndex)
            {
                pendingAssignments.Remove(currentDriver.Id);
            }
            else
            {
                pendingAssignments[currentDriver.Id] = new DriverEditorAssignmentTarget
                {
                    DriverId = currentDriver.Id,
                    GarageId = targetGarage.Id,
                    GarageSlot = slotIndex
                };
            }

            if (moveTruck)
            {
                if (currentTruck.InitialGarageId == targetGarage.Id
                    && currentTruck.InitialGarageSlot == slotIndex)
                {
                    pendingTruckAssignments.Remove(currentTruck.Id);
                }
                else
                {
                    pendingTruckAssignments[currentTruck.Id] = new DriverEditorTruckAssignmentTarget
                    {
                        TruckId = currentTruck.Id,
                        GarageId = targetGarage.Id,
                        GarageSlot = slotIndex
                    };
                }
            }
            return true;
        }

        private void ComboTruck_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (loading)
                return;
            TruckListItem item = comboTruck.SelectedItem as TruckListItem;
            if (item == null || item.Truck == null || String.IsNullOrEmpty(item.Truck.GarageId))
                return;
            for (int index = 0; index < comboGarage.Items.Count; index++)
            {
                if (((GarageListItem)comboGarage.Items[index]).Id == item.Truck.GarageId)
                {
                    comboGarage.SelectedIndex = index;
                    break;
                }
            }
            selectedSlot = item.Truck.GarageSlot;
            RefreshSlots();
        }

        private string GetSlotTooltip(DriverEditorSlot slot)
        {
            string result = String.Format(T("driverEditorSlotNumber", "Slot {0}", "库位 {0}"), slot.Number)
                + Environment.NewLine + slot.GetStatusText((key, english) => T(key, english));
            if (!String.IsNullOrEmpty(slot.DriverName))
                result += Environment.NewLine + T("driverEditorTooltipDriver", "Driver: ", "司机：") + slot.DriverName;
            if (!String.IsNullOrEmpty(slot.TruckName))
                result += Environment.NewLine + T("driverEditorTooltipTruck", "Truck: ", "卡车：") + slot.TruckName;
            if (slot.IsCurrentDriver)
                result += Environment.NewLine + T("driverEditorTooltipCurrent", "Current driver", "当前司机");
            return result;
        }

        private void SkillButton_Click(CheckBox button, int row, int column)
        {
            if (loading || currentDriver == null)
                return;
            for (int index = 0; index < 6; index++)
                skillButtons[row, index].Checked = button.Checked ? index <= column : index < column;
            currentDriver.Skills[row] = button.Checked ? column + 1 : column;
            UpdateActionState();
        }

        private void SkillButton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox button = (CheckBox)sender;
            button.BackgroundImage = button.Checked ? images.barOn : images.barOff;
        }

        private void SkillButton_MouseEnter(CheckBox button, int row, int column)
        {
            for (int index = 0; index < 6; index++)
                if (!skillButtons[row, index].Checked)
                    skillButtons[row, index].BackgroundImage = index <= column ? images.barHover : images.barOff;
        }

        private void SkillButton_MouseLeave(int row)
        {
            for (int index = 0; index < 6; index++)
                skillButtons[row, index].BackgroundImage = skillButtons[row, index].Checked ? images.barOn : images.barOff;
        }

        private void AdrButton_Click(CheckBox button, int index)
        {
            if (loading || currentDriver == null)
                return;
            if (button.Checked)
                currentDriver.AdrMask |= 1 << index;
            else
                currentDriver.AdrMask &= ~(1 << index);
            UpdateActionState();
        }

        private void AdrButton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox button = (CheckBox)sender;
            int index = Array.IndexOf(adrButtons, button);
            if (index >= 0)
                button.Image = images.Adr(index, !button.Checked);
            button.BackgroundImage = button.Checked ? images.barOn : images.barOff;
        }

        private bool HasPendingSkillChanges()
        {
            foreach (DriverEditorDriver original in originalDocument.Drivers)
            {
                DriverEditorDriver edited = pendingDrivers[original.Id];
                if (!DriverEditorDocument.SameSkills(original, edited))
                    return true;
            }
            return false;
        }

        private void UpdateActionState()
        {
            buttonSave.Enabled = HasPendingChanges();
            buttonHire.Enabled = false;
            buttonFire.Enabled = false;
            buttonCopy.Enabled = false;
            buttonUse.Enabled = currentDriver != null
                && currentDriver.Employment == DriverEditorEmployment.Hired
                && GetSelectedSlotState() == DriverEditorSlotState.Truck;
            toolTip.SetToolTip(buttonSave, T("driverEditorSaveHint",
                "Apply skill and assignment changes to the main window; use the main Save command to write the save file.",
                "应用技能和分配修改到主窗口；还需点击主界面保存来写入存档。"));
            toolTip.SetToolTip(buttonUse, GetUseTruckTooltip());
        }

        private bool HasPendingChanges()
        {
            return HasPendingSkillChanges() || pendingAssignments.Count > 0 || pendingTruckAssignments.Count > 0;
        }

        private DriverEditorSlotState GetSelectedSlotState()
        {
            if (selectedSlot < 0 || selectedSlot >= slotBoxes.Length)
                return DriverEditorSlotState.Empty;
            DriverEditorSlot slot = slotBoxes[selectedSlot].Slot;
            return slot == null ? DriverEditorSlotState.Empty : slot.State;
        }

        private string GetUseTruckTooltip()
        {
            if (currentDriver == null)
                return "";
            if (currentDriver.Employment != DriverEditorEmployment.Hired)
                return T("driverEditorHireFirst",
                    "Hire the selected driver before assigning a garage or truck.",
                    "请先雇佣当前选择的司机才能分配。");
            if (currentDriver.State != 1)
                return T("driverEditorWorking",
                    "On a job. Truck and garage changes are not available.",
                    "司机正在工作，换车、换库及分配操作不可用。");
            if (GetSelectedSlotState() != DriverEditorSlotState.Truck)
                return T("driverEditorUseNeedsTruckSlot",
                    "Select a slot that has a truck but no driver, then click this button.",
                    "请先选中“有卡车，无驾驶员”的库位，再点击此按钮。");
            return T("driverEditorUseHint",
                "Assign the current driver to the selected truck. The old slot's truck stays behind.",
                "把当前司机分配到这个库位的卡车；旧库位的卡车留在原处。");
        }

        private void ButtonSave_Click(object sender, EventArgs e)
        {
            if (HasPendingChanges())
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void ButtonCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void PendingButton_Click(object sender, EventArgs e) { }
        private void ButtonCopy_Click(object sender, EventArgs e) { }

        private void ButtonUse_Click(object sender, EventArgs e)
        {
            if (currentGarage == null || selectedSlot < 0 || selectedSlot >= currentGarage.Slots.Count)
                return;
            if (currentGarage.Slots[selectedSlot].State != DriverEditorSlotState.Truck)
                return;
            if (!EnsureDriverCanBeAssigned()
                || !ConfirmUseTruck(currentGarage, selectedSlot))
                return;
            StageAndRefresh(currentGarage.Id, selectedSlot, false);
        }

        internal DriverEditorDriver GetSelectedDriver()
        {
            return currentDriver;
        }

        internal DriverEditorDriver GetPendingDriver(string id)
        {
            return pendingDrivers.ContainsKey(id) ? pendingDrivers[id] : null;
        }

        internal IEnumerable<DriverEditorAssignmentTarget> GetPendingAssignments()
        {
            return pendingAssignments.Values;
        }

        internal IEnumerable<DriverEditorTruckAssignmentTarget> GetPendingTruckAssignments()
        {
            return pendingTruckAssignments.Values;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                images.Dispose();
                toolTip.Dispose();
            }
            base.Dispose(disposing);
        }

        private static string SkillEnglish(int row)
        {
            return new[] { "Long Distance", "High Value Cargo", "Fragile Cargo", "Just-In-Time Delivery", "Ecodriving", "ADR" }[row];
        }

        private static string SkillChinese(int row)
        {
            return new[] { "长途运输", "贵重货物", "易碎货物", "加急运输", "节油驾驶", "危险品" }[row];
        }

        private sealed class DriverListItem
        {
            internal readonly string Id;
            internal readonly Color TextColor;
            private readonly string text;
            internal DriverListItem(string id, string text, Color textColor)
            {
                Id = id;
                this.text = text;
                TextColor = textColor;
            }
            public override string ToString() { return text; }
        }

        private enum DriverEditorFilter
        {
            All,
            Hired,
            Working,
            Resting,
            Pool,
            Dismissed
        }

        private sealed class FilterListItem
        {
            internal readonly DriverEditorFilter Filter;
            private readonly string text;
            internal FilterListItem(DriverEditorFilter filter, string text)
            {
                Filter = filter;
                this.text = text;
            }
            public override string ToString() { return text; }
        }

        private sealed class GarageListItem
        {
            internal readonly DriverEditorGarage Garage;
            internal readonly string Id;
            private readonly bool chinese;
            internal GarageListItem(DriverEditorGarage garage, bool chinese) { Garage = garage; Id = garage == null ? "" : garage.Id; this.chinese = chinese; }
            public override string ToString()
            {
                return Garage == null ? FormMain.GetLocalizedText("driverEditorSelectGarage", chinese ? "-- 请选择已拥有的车库 --" : "-- Select an owned garage --") : Garage.DisplayName;
            }
        }

        private sealed class TruckListItem
        {
            internal readonly DriverEditorTruck Truck;
            private readonly bool chinese;
            internal TruckListItem(DriverEditorTruck truck, bool chinese) { Truck = truck; this.chinese = chinese; }
            public override string ToString()
            {
                return Truck == null ? FormMain.GetLocalizedText("driverEditorSelectTruck", chinese ? "-- 请选择卡车 --" : "-- Select a truck --") : DriverEditorDocument.GetTruckLabel(Truck);
            }
        }
    }
}
