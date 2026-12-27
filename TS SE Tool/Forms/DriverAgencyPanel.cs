using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace TS_SE_Tool
{
    internal class DriverAgencyEntry
    {
        internal string CityID;
        internal string CityEN;
        internal string CityZH;
        internal string RegionKey;
        internal string RegionEN;
        internal string RegionZH;
        internal bool Unlocked;
    }

    /// <summary>
    /// 司机介绍所页面：行高、图标、字体和绘制方式沿用司机列表页
    /// （tableLayoutPanelCompanyBottomDataDrivers / listBoxUserCompanyDrivers）。
    /// </summary>
    internal class DriverAgencyPanel : Panel
    {
        private const int HeaderRowHeight = 40;
        private const int FooterRowHeight = 64;
        private const int ListItemMargin = 3;
        private const float ListIconSize = 32f;
        private const int ReferenceWidth = 544;

        private readonly List<DriverAgencyEntry> entries = new List<DriverAgencyEntry>();
        private Dictionary<string, string> citiesLngDict = new Dictionary<string, string>();
        private Dictionary<string, string> countriesLngDict = new Dictionary<string, string>();
        private bool isChineseUI;

        private TableLayoutPanel layoutAgencyRoot;
        private Panel panelAgencyHeader;
        private Label labelAgencyTitle;
        private Label labelAgencyUnlocked;
        private Label labelAgencyDivider;
        private Label labelAgencyTotal;
        private ListBox listBoxAgencies;
        private TableLayoutPanel layoutAgencyBottom;
        private DriverTabBigButton buttonAgencyUnlock;
        private DriverTabBigButton buttonAgencyCancelUnlock;
        private DriverAgencyCompactButton buttonAgencyDriverList;
        private DriverAgencyCompactButton buttonAgencyDriverEditor;
        private DriverAgencyCompactButton buttonAgencySelectAll;
        private DriverAgencyCompactButton buttonAgencyUnSelectAll;

        internal event EventHandler UnlockRequested;
        internal event EventHandler CancelUnlockRequested;
        internal event EventHandler DriverListRequested;
        internal event EventHandler DriverEditorRequested;

        internal DriverAgencyPanel()
        {
            // 占满 tableLayoutPanelCompanyBottomDataDrivers 的整格，留白与司机列表页一致。
            this.Margin = new Padding(0);
            this.Dock = DockStyle.Fill;
            this.Visible = false;
            BuildUI();
        }

        internal void FocusList()
        {
            // 切换完成后异步把焦点交给列表，避免焦点落到“解锁”按钮上出现蓝色焦点框。
            if (listBoxAgencies == null || !IsHandleCreated)
                return;

            BeginInvoke((Action)(() =>
            {
                if (listBoxAgencies.CanFocus)
                    listBoxAgencies.Focus();
            }));
        }

        private void BuildUI()
        {
            // 沿用 tabPageDrivers 的字体与尺寸体系，不覆盖面板 Font，保证页头与司机列表一致。
            layoutAgencyRoot = new TableLayoutPanel();
            layoutAgencyRoot.Dock = DockStyle.Fill;
            layoutAgencyRoot.Margin = new Padding(0);
            layoutAgencyRoot.Padding = new Padding(0);
            layoutAgencyRoot.ColumnCount = 1;
            layoutAgencyRoot.RowCount = 3;
            layoutAgencyRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layoutAgencyRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, HeaderRowHeight));
            layoutAgencyRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layoutAgencyRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, FooterRowHeight));
            layoutAgencyRoot.Size = new Size(ReferenceWidth, 393);

            BuildHeader();

            listBoxAgencies = new ListBox();
            listBoxAgencies.Name = "listBoxAgencies";
            listBoxAgencies.Dock = DockStyle.Fill;
            listBoxAgencies.DrawMode = DrawMode.OwnerDrawFixed;
            listBoxAgencies.ItemHeight = FormMain.CompanyListRowHeight;
            listBoxAgencies.IntegralHeight = false;
            listBoxAgencies.SelectionMode = SelectionMode.MultiExtended;
            listBoxAgencies.Font = FormMain.CompanyUiFont;
            listBoxAgencies.DrawItem += listBoxAgencies_DrawItem;
            layoutAgencyRoot.Controls.Add(listBoxAgencies, 0, 1);

            BuildFooter();

            this.Controls.Add(layoutAgencyRoot);
        }

        private void BuildHeader()
        {
            panelAgencyHeader = new Panel();
            panelAgencyHeader.Name = "panelAgencyHeader";
            panelAgencyHeader.Dock = DockStyle.Fill;
            panelAgencyHeader.Margin = new Padding(0);
            panelAgencyHeader.Size = new Size(ReferenceWidth, HeaderRowHeight);

            labelAgencyTitle = new Label();
            labelAgencyTitle.Name = "labelAgencyTitle";
            labelAgencyTitle.AutoSize = true;
            labelAgencyTitle.Location = new Point(3, 14);
            labelAgencyTitle.TextAlign = ContentAlignment.MiddleLeft;

            labelAgencyUnlocked = new Label();
            labelAgencyUnlocked.Name = "labelAgencyUnlocked";
            labelAgencyUnlocked.AutoSize = false;
            labelAgencyUnlocked.Size = new Size(25, 13);
            labelAgencyUnlocked.Location = new Point(460, 14);
            labelAgencyUnlocked.TextAlign = ContentAlignment.MiddleRight;
            labelAgencyUnlocked.Text = "0";

            labelAgencyDivider = new Label();
            labelAgencyDivider.Name = "labelAgencyDivider";
            labelAgencyDivider.AutoSize = true;
            labelAgencyDivider.Location = new Point(491, 14);
            labelAgencyDivider.Text = "|";

            labelAgencyTotal = new Label();
            labelAgencyTotal.Name = "labelAgencyTotal";
            labelAgencyTotal.AutoSize = true;
            labelAgencyTotal.Location = new Point(506, 14);
            labelAgencyTotal.TextAlign = ContentAlignment.MiddleCenter;
            labelAgencyTotal.Text = "0";

            panelAgencyHeader.Controls.Add(labelAgencyTotal);
            panelAgencyHeader.Controls.Add(labelAgencyDivider);
            panelAgencyHeader.Controls.Add(labelAgencyUnlocked);
            panelAgencyHeader.Controls.Add(labelAgencyTitle);

            panelAgencyHeader.Resize += (s, e) => LayoutHeaderLabels();
            labelAgencyTotal.TextChanged += (s, e) => LayoutHeaderLabels();
            labelAgencyDivider.TextChanged += (s, e) => LayoutHeaderLabels();

            layoutAgencyRoot.Controls.Add(panelAgencyHeader, 0, 0);
        }

        private void BuildFooter()
        {
            // 与司机列表底栏一致：行高 64、左右 6 / 上下 3 内边距，主按钮复用 DriverTabBigButton。
            layoutAgencyBottom = new TableLayoutPanel();
            layoutAgencyBottom.Name = "layoutAgencyBottom";
            layoutAgencyBottom.Dock = DockStyle.Fill;
            layoutAgencyBottom.Margin = new Padding(0);
            layoutAgencyBottom.Padding = new Padding(6, 3, 6, 3);
            layoutAgencyBottom.ColumnCount = 3;
            layoutAgencyBottom.RowCount = 1;
            layoutAgencyBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            layoutAgencyBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            layoutAgencyBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            layoutAgencyBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layoutAgencyBottom.Size = new Size(ReferenceWidth, FooterRowHeight);

            buttonAgencyUnlock = CreateBigButton("buttonAgencyUnlock");
            buttonAgencyUnlock.Click += (s, e) => { if (UnlockRequested != null) UnlockRequested(this, EventArgs.Empty); };
            layoutAgencyBottom.Controls.Add(buttonAgencyUnlock, 0, 0);

            buttonAgencyCancelUnlock = CreateBigButton("buttonAgencyCancelUnlock");
            buttonAgencyCancelUnlock.Click += (s, e) => { if (CancelUnlockRequested != null) CancelUnlockRequested(this, EventArgs.Empty); };
            layoutAgencyBottom.Controls.Add(buttonAgencyCancelUnlock, 1, 0);

            TableLayoutPanel layoutAgencyAux = new TableLayoutPanel();
            layoutAgencyAux.Name = "layoutAgencyAux";
            layoutAgencyAux.Dock = DockStyle.Fill;
            // 上下 2px 外边距 + 1px 按钮间距：紧凑按钮与左侧大按钮上下齐平，
            // 并给中文字体留足上下空间，避免“司机列表”等文字底部被裁切。
            layoutAgencyAux.Margin = new Padding(3, 2, 3, 2);
            layoutAgencyAux.Padding = new Padding(0);
            layoutAgencyAux.ColumnCount = 2;
            layoutAgencyAux.RowCount = 2;
            layoutAgencyAux.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layoutAgencyAux.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layoutAgencyAux.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layoutAgencyAux.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

            buttonAgencyDriverList = CreateCompactButton("buttonAgencyDriverList");
            buttonAgencyDriverList.Click += (s, e) => { if (DriverListRequested != null) DriverListRequested(this, EventArgs.Empty); };
            layoutAgencyAux.Controls.Add(buttonAgencyDriverList, 0, 0);

            buttonAgencyDriverEditor = CreateCompactButton("buttonAgencyDriverEditor");
            buttonAgencyDriverEditor.Click += (s, e) => { if (DriverEditorRequested != null) DriverEditorRequested(this, EventArgs.Empty); };
            layoutAgencyAux.Controls.Add(buttonAgencyDriverEditor, 0, 1);

            buttonAgencySelectAll = CreateCompactButton("buttonAgencySelectAll");
            buttonAgencySelectAll.Click += buttonAgencySelectAll_Click;
            layoutAgencyAux.Controls.Add(buttonAgencySelectAll, 1, 0);

            buttonAgencyUnSelectAll = CreateCompactButton("buttonAgencyUnSelectAll");
            buttonAgencyUnSelectAll.Click += buttonAgencyUnSelectAll_Click;
            layoutAgencyAux.Controls.Add(buttonAgencyUnSelectAll, 1, 1);

            layoutAgencyBottom.Controls.Add(layoutAgencyAux, 2, 0);
            layoutAgencyRoot.Controls.Add(layoutAgencyBottom, 0, 2);
        }

        private DriverTabBigButton CreateBigButton(string name)
        {
            DriverTabBigButton button = new DriverTabBigButton();
            button.Name = name;
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(3);
            button.UseVisualStyleBackColor = true;
            return button;
        }

        private DriverAgencyCompactButton CreateCompactButton(string name)
        {
            DriverAgencyCompactButton button = new DriverAgencyCompactButton();
            button.Name = name;
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(1);
            button.Font = new Font("Microsoft YaHei UI", 8.25F);
            button.UseVisualStyleBackColor = true;
            return button;
        }

        private void LayoutHeaderLabels()
        {
            if (panelAgencyHeader == null || labelAgencyTitle == null)
                return;

            int width = panelAgencyHeader.ClientSize.Width;
            if (width <= 0)
                width = ReferenceWidth;

            // 与司机列表 panel1 的停靠位置保持一致：标题左 3px；右侧计数距右边缘
            // 依次为 59/44/13px（544px 宽时即 460、491、506）。
            float scale = width / (float)ReferenceWidth;
            int unlockedRight = width - (int)Math.Round(59f * scale);
            int dividerRight = width - (int)Math.Round(44f * scale);
            int totalRight = width - (int)Math.Round(13f * scale);

            labelAgencyTotal.Location = new Point(totalRight - labelAgencyTotal.Width, 14);
            labelAgencyDivider.Location = new Point(dividerRight - labelAgencyDivider.Width, 14);
            labelAgencyUnlocked.Location = new Point(unlockedRight - labelAgencyUnlocked.Width, 14);
        }

        private static string FirstLine(string text)
        {
            string[] lines = (text ?? "").Replace("\\r\\n", "\r\n")
                .Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
            return lines.Length > 0 ? lines[0] : "";
        }

        private static void SetBigButtonText(DriverTabBigButton button, string title, string subtitle)
        {
            button.AccessibleName = FirstLine(title) + "\r\n" + FirstLine(subtitle);
            button.Invalidate();
        }

        internal void RefreshTexts()
        {
            labelAgencyTitle.Text = FirstLine(FormMain.GetLocalizedText("formDriverAgencyCaption", "Recruitment Agencies"));

            SetBigButtonText(buttonAgencyUnlock,
                FormMain.GetLocalizedText("formDriverAgencyUnlock", "Unlock"),
                FormMain.GetLocalizedText("formDriverAgencyUnlockHint", "Unlock selected agencies"));
            SetBigButtonText(buttonAgencyCancelUnlock,
                FormMain.GetLocalizedText("formDriverAgencyCancelUnlock", "Cancel Unlock"),
                FormMain.GetLocalizedText("formDriverAgencyCancelUnlockHint", "Cancel unlock for selected agencies"));

            buttonAgencyDriverList.Caption = FirstLine(FormMain.GetLocalizedText("labelUserCompanyDrivers", "Drivers List"));
            buttonAgencyDriverEditor.Caption = FirstLine(FormMain.DriverEditorComingSoonTitle);
            buttonAgencySelectAll.Caption = FirstLine(FormMain.GetLocalizedText("buttonUserCompanyDriversSelectAll", "Select All"));
            buttonAgencyUnSelectAll.Caption = FirstLine(FormMain.GetLocalizedText("buttonUserCompanyDriversUnSelectAll", "Unselect All"));

            LayoutHeaderLabels();
            listBoxAgencies.Invalidate();
        }

        internal void LoadAgencies(string gameType, List<string> unlockedRecruitments,
            Dictionary<string, string> citiesLngDict, Dictionary<string, string> countriesLngDict)
        {
            this.citiesLngDict = citiesLngDict ?? new Dictionary<string, string>();
            this.countriesLngDict = countriesLngDict ?? new Dictionary<string, string>();
            this.isChineseUI = Thread.CurrentThread.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

            HashSet<string> unlocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (unlockedRecruitments != null)
            {
                foreach (string raw in unlockedRecruitments)
                {
                    string token = DealerCatalog.NormalizeToken(raw);
                    if (!string.IsNullOrEmpty(token))
                        unlocked.Add(token);
                }
            }

            entries.Clear();
            listBoxAgencies.BeginUpdate();
            try
            {
                listBoxAgencies.Items.Clear();

                string csvPath = Path.Combine(Directory.GetCurrentDirectory(), "lang", "driver_agencies.csv");
                if (File.Exists(csvPath))
                {
                    using (StreamReader reader = new StreamReader(csvPath, Encoding.UTF8))
                    {
                        if (reader.ReadLine() != null)
                        {
                            string line;
                            while ((line = reader.ReadLine()) != null)
                            {
                                if (line.Length == 0)
                                    continue;

                                string[] parts = line.Split(',');
                                if (parts.Length < 7)
                                    continue;

                                if (!String.Equals(parts[0], gameType, StringComparison.OrdinalIgnoreCase))
                                    continue;

                                DriverAgencyEntry entry = new DriverAgencyEntry();
                                entry.CityID = parts[1];
                                entry.CityEN = parts[2];
                                entry.CityZH = parts[3];
                                entry.RegionKey = parts[4];
                                entry.RegionEN = parts[5];
                                entry.RegionZH = parts[6];
                                entry.Unlocked = unlocked.Contains(entry.CityID);
                                entries.Add(entry);
                                listBoxAgencies.Items.Add(entry);
                            }
                        }
                    }
                }

                listBoxAgencies.TopIndex = 0;
            }
            finally
            {
                listBoxAgencies.EndUpdate();
            }

            RefreshUnlockedState();
        }

        /// <summary>
        /// 返回本次操作的目标介绍所：有选中项时取选中项，未选中时取全部。
        /// </summary>
        internal List<DriverAgencyEntry> GetTargetEntries()
        {
            List<DriverAgencyEntry> result = new List<DriverAgencyEntry>();
            if (listBoxAgencies.SelectedIndices.Count > 0)
            {
                foreach (int index in listBoxAgencies.SelectedIndices)
                {
                    if (index >= 0 && index < entries.Count)
                        result.Add(entries[index]);
                }
            }
            else
            {
                result.AddRange(entries);
            }
            return result;
        }

        /// <summary>
        /// 存档卸载后调用：清空介绍所列表、选中状态与计数，页面回到空白。
        /// </summary>
        internal void ClearAgencies()
        {
            entries.Clear();

            listBoxAgencies.BeginUpdate();
            try
            {
                listBoxAgencies.Items.Clear();
                listBoxAgencies.ClearSelected();
            }
            finally
            {
                listBoxAgencies.EndUpdate();
            }

            listBoxAgencies.TopIndex = 0;
            RefreshUnlockedState();
        }

        internal void RefreshUnlockedState()
        {
            int unlockedCount = 0;
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].Unlocked)
                    unlockedCount++;

            labelAgencyUnlocked.Text = unlockedCount.ToString();
            labelAgencyTotal.Text = entries.Count.ToString();
            LayoutHeaderLabels();
            listBoxAgencies.Invalidate();
        }

        private string GetCityText(DriverAgencyEntry entry)
        {
            string translated;
            if (citiesLngDict.TryGetValue(entry.CityID, out translated) && !String.IsNullOrEmpty(translated))
                return translated;

            return isChineseUI ? entry.CityZH : entry.CityEN;
        }

        private string GetRegionText(DriverAgencyEntry entry)
        {
            string translated;
            if (countriesLngDict.TryGetValue(entry.RegionKey, out translated) && !String.IsNullOrEmpty(translated))
                return translated;

            return isChineseUI ? entry.RegionZH : entry.RegionEN;
        }

        private void listBoxAgencies_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= entries.Count)
                return;

            DriverAgencyEntry entry = entries[e.Index];

            e.DrawBackground();

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Brush textBrush = selected ? SystemBrushes.HighlightText : new SolidBrush(e.ForeColor);

            try
            {
                // 与司机列表一致的抗锯齿 / ClearType 设置，消除图标和文字锯齿。
                FormMain.ConfigureCompanyListGraphics(e.Graphics);

                RectangleF iconRect = new RectangleF(
                    e.Bounds.Left + ListItemMargin,
                    e.Bounds.Top + (e.Bounds.Height - ListIconSize) / 2f,
                    ListIconSize,
                    ListIconSize);

                FormMain.DrawCompanyListIcon(e.Graphics, iconRect,
                    entry.Unlocked ? FormMain.CompanyListIconKind.OrangeCircle : FormMain.CompanyListIconKind.GrayCircle);

                string cityText = GetCityText(entry);
                string regionText = "[" + GetRegionText(entry) + "]";

                Font font = FormMain.CompanyUiFont;

                using (StringFormat cityFormat = new StringFormat(StringFormat.GenericDefault))
                using (StringFormat regionFormat = new StringFormat())
                {
                    cityFormat.Alignment = StringAlignment.Near;
                    cityFormat.LineAlignment = StringAlignment.Near;
                    cityFormat.FormatFlags |= StringFormatFlags.NoWrap;
                    cityFormat.Trimming = StringTrimming.EllipsisCharacter;

                    regionFormat.Alignment = StringAlignment.Far;
                    regionFormat.LineAlignment = StringAlignment.Near;
                    regionFormat.FormatFlags |= StringFormatFlags.NoWrap;

                    SizeF regionSize = e.Graphics.MeasureString(regionText, font);
                    float regionX = e.Bounds.Right - regionSize.Width - ListItemMargin;
                    float regionY = e.Bounds.Top + (e.Bounds.Height - regionSize.Height) / 2f;

                    SizeF citySize = e.Graphics.MeasureString(cityText, font);
                    float cityX = e.Bounds.Left + ListIconSize + 3 * ListItemMargin;
                    float cityY = e.Bounds.Top + (e.Bounds.Height - citySize.Height) / 2f;
                    float maxCityWidth = Math.Max(10f, regionX - cityX - 6f);

                    e.Graphics.DrawString(cityText, font, textBrush,
                        new RectangleF(cityX, cityY, Math.Min(citySize.Width, maxCityWidth), citySize.Height),
                        cityFormat);

                    e.Graphics.DrawString(regionText, font, textBrush,
                        new RectangleF(regionX, regionY, regionSize.Width, regionSize.Height),
                        regionFormat);
                }
            }
            finally
            {
                if (!selected)
                    textBrush.Dispose();
            }

            e.DrawFocusRectangle();
        }

        private void buttonAgencySelectAll_Click(object sender, EventArgs e)
        {
            int topIndex = listBoxAgencies.TopIndex;

            listBoxAgencies.BeginUpdate();
            try
            {
                for (int i = 0; i < listBoxAgencies.Items.Count; i++)
                    listBoxAgencies.SetSelected(i, true);
            }
            finally
            {
                listBoxAgencies.EndUpdate();
            }

            // 批量勾选时保持当前浏览位置，避免列表自动跳到末尾。
            if (topIndex >= 0 && topIndex < listBoxAgencies.Items.Count)
                listBoxAgencies.TopIndex = topIndex;
        }

        private void buttonAgencyUnSelectAll_Click(object sender, EventArgs e)
        {
            int topIndex = listBoxAgencies.TopIndex;

            listBoxAgencies.BeginUpdate();
            try
            {
                listBoxAgencies.ClearSelected();
            }
            finally
            {
                listBoxAgencies.EndUpdate();
            }

            if (topIndex >= 0 && topIndex < listBoxAgencies.Items.Count)
                listBoxAgencies.TopIndex = topIndex;
        }
    }

    /// <summary>
    /// 司机介绍所底栏的紧凑按钮：系统 Button 在 22px 高度下会裁掉中文字形下沿，
    /// 因此自绘文字并在按钮区域内垂直居中，中英文都不被裁切。
    /// </summary>
    internal class DriverAgencyCompactButton : Button
    {
        private string caption = "";

        internal string Caption
        {
            get { return caption; }
            set
            {
                caption = value ?? "";
                AccessibleName = caption;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            if (caption.Length == 0)
                return;

            TextRenderer.DrawText(e.Graphics, caption, Font,
                new Rectangle(0, 0, Width, Height), SystemColors.ControlText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
