using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    /// <summary>
    /// Per stop interval passenger satisfaction editor.
    ///
    /// One row per interval of the running bus job, read from player_bus_job.stages, so the
    /// list always matches the task (N waypoints -> N+1 intervals). The header names the task
    /// type (quick / company / tourist) and the interval that is currently being driven.
    ///
    /// Four "faces" describe how many passengers of the selected interval sit in each mood; the
    /// counts must add up to the passenger count of that interval, and the resulting
    /// satisfaction is the mean of the bucket values.
    /// The faces are currently shown as matching colours plus text as placeholders; the game's
    /// actual smiley icons are not used yet.
    /// </summary>
    internal sealed class FormBusSatisfactionEditor : Form
    {
        private static readonly Color[] FaceColors =
        {
            Color.FromArgb(76, 175, 80),    // green
            Color.FromArgb(255, 193, 7),    // yellow
            Color.FromArgb(255, 152, 0),    // orange
            Color.FromArgb(244, 67, 54)     // red
        };

        private const int RowHeight = 34;

        private const int HeaderHeight = 76;
        private const int ListHeight = 188;
        private const int CityOptionHeight = 26;
        private const int EditorHeight = 168;
        private const int TotalsHeight = 56;
        private const int BottomHeight = 112;
        private const int RootPaddingVertical = 20;
        private const int FormWidth = 780;

        // The dialog never grows past its designed height: translations that need more lines than
        // the Chinese original make the content scroll instead of pushing the buttons off screen.
        private const int FormHeight = 620;

        // The selected row is marked with a translucent box instead of the opaque system
        // highlight (same treatment as the bus / car garage lists), so the per-row colours
        // (current interval = blue, read only = grey) stay readable on hover.
        private static readonly Color SelectionFill = Color.FromArgb(48, 0, 120, 215);
        private static readonly Color SelectionBorder = Color.FromArgb(130, 0, 120, 215);
        private static readonly Color HoverFill = Color.FromArgb(16, 0, 120, 215);

        private const int CellPadding = 4;

        private readonly SiiNunit _data;
        private readonly string _language;

        /// <summary>Interval index -> staged face counts (only the intervals the user touched).</summary>
        private readonly Dictionary<int, int[]> _staged = new Dictionary<int, int[]>();

        private BusSatisfactionSnapshot _snapshot;
        private BusJobStage _selected;
        private TableLayoutPanel _root;
        private Panel _scrollPanel;

        // The legend row (two or three wrapped lines depending on the language) is measured
        // instead of being pinned to a constant height, so no language gets clipped text.
        private int _bottomHeight = BottomHeight;
        private TableLayoutPanel _bottomPanel;

        private Label _kindLabel;
        private Label _positionLabel;
        private Label _totalsLabel;
        private ListView _rows;
        private CheckBox _showCityNamesBox;
        private Label _editorTitle;
        private NumericUpDown[] _counters;
        private readonly Image[] _faceImages = new Image[4];
        private Label _sumLabel;
        private Label _previewLabel;
        private Button _applyButton;
        private Button _cancelButton;
        private Button _averageButton;
        private Button _verifyButton;
        private Button _allHappyButton;
        private Button _allAngryButton;
        private Button _clearButton;
        private Font _boldFont;

        private bool _loadingCounters;
        private bool _showChineseCities;
        private int _hoverIndex = -1;

        internal FormBusSatisfactionEditor(SiiNunit _sii)
            : this(_sii, CultureInfo.CurrentUICulture.Name)
        {
        }

        internal FormBusSatisfactionEditor(SiiNunit _sii, string _uiLanguage)
        {
            _data = _sii;

            // NB: the field is _language; the parameter is _uiLanguage, otherwise the
            // assignment would just copy the parameter onto itself.
            _language = _uiLanguage ?? "";

            // Only Simplified Chinese has the dictionary; every other language keeps the raw
            // field name and never sees the option.
            _showChineseCities = IsSimplifiedChinese(_language);

            BuildUi();

            _snapshot = BusSatisfactionService.Load(_data);
            LoadSnapshot();
        }

        /// <summary>
        /// Simplified Chinese only. Traditional Chinese (zh-TW / zh-HK / zh-Hant) is excluded,
        /// because the city dictionary is mainland Simplified.
        /// </summary>
        internal static bool IsSimplifiedChinese(string _language)
        {
            if (string.IsNullOrEmpty(_language))
                return false;

            string language = _language.Trim();

            if (!language.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                return false;

            if (language.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;

            return language.IndexOf("TW", StringComparison.OrdinalIgnoreCase) < 0
                && language.IndexOf("HK", StringComparison.OrdinalIgnoreCase) < 0
                && language.IndexOf("MO", StringComparison.OrdinalIgnoreCase) < 0;
        }

        #region UI

        private static Font UiFont(float _size, FontStyle _style)
        {
            foreach (string family in new[] { "Microsoft YaHei UI", "Microsoft YaHei" })
            {
                Font candidate = new Font(family, _size, _style);

                if (string.Equals(candidate.Name, family, StringComparison.OrdinalIgnoreCase))
                    return candidate;

                candidate.Dispose();
            }

            return new Font("Microsoft Sans Serif", _size, _style);
        }

        private void BuildUi()
        {
            Text = FormMain.GetLocalizedText("bcSatFormTitle", "Passenger satisfaction editor (by leg)");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(FormWidth, FormHeight);
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Regular);

            _boldFont = UiFont(9F, FontStyle.Bold);

            TableLayoutPanel root = new TableLayoutPanel();
            _root = root;
            // Not docked: WinForms only builds a scroll range for a freely positioned child.
            root.Dock = DockStyle.None;
            root.Location = new Point(0, 0);
            root.Padding = new Padding(12, 10, 12, 10);
            root.ColumnCount = 1;
            root.RowCount = 6;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, HeaderHeight));   // job header
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, ListHeight));     // interval list
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, CityOptionHeight)); // city names option
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, EditorHeight));   // faces of the selected interval
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, TotalsHeight));   // sum + preview
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, BottomHeight));   // legend / quick / main buttons
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildStageList(), 0, 1);
            root.Controls.Add(BuildCityOption(), 0, 2);
            root.Controls.Add(BuildFaceEditor(), 0, 3);
            root.Controls.Add(BuildTotals(), 0, 4);
            root.Controls.Add(BuildBottom(), 0, 5);

            // Everything lives inside an auto scrolling panel: the content keeps its natural
            // height (translated labels need more lines than the Chinese originals) and the
            // window scrolls instead of cutting the last rows off.
            Panel scroll = new Panel();
            _scrollPanel = scroll;
            scroll.Name = "panelBusSatScroll";
            scroll.Dock = DockStyle.Fill;
            scroll.AutoScroll = true;
            scroll.Controls.Add(root);
            Controls.Add(scroll);

            CancelButton = _cancelButton;

            UpdateFormHeight();
        }

        private Control BuildHeader()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 0, 6);
            panel.ColumnCount = 1;
            panel.RowCount = 3;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _kindLabel = new Label();
            _kindLabel.Name = "labelBusSatKind";
            _kindLabel.Dock = DockStyle.Fill;
            _kindLabel.TextAlign = ContentAlignment.MiddleLeft;
            _kindLabel.Font = UiFont(10F, FontStyle.Bold);
            _kindLabel.Text = FormMain.GetLocalizedText("bcSatKindLoading", "Job type: reading...");
            panel.Controls.Add(_kindLabel, 0, 0);

            _positionLabel = new Label();
            _positionLabel.Name = "labelBusSatPosition";
            _positionLabel.Dock = DockStyle.Fill;
            _positionLabel.TextAlign = ContentAlignment.MiddleLeft;
            _positionLabel.Text = "";
            panel.Controls.Add(_positionLabel, 0, 1);

            _totalsLabel = new Label();
            _totalsLabel.Name = "labelBusSatTotals";
            _totalsLabel.Dock = DockStyle.Fill;
            _totalsLabel.TextAlign = ContentAlignment.MiddleLeft;
            _totalsLabel.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            _totalsLabel.Text = "";
            panel.Controls.Add(_totalsLabel, 0, 2);

            return panel;
        }

        private Control BuildStageList()
        {
            _rows = new ListView();
            _rows.Name = "listViewBusSatStages";
            _rows.Dock = DockStyle.Fill;
            _rows.Margin = new Padding(0, 0, 0, 4);
            _rows.View = View.Details;
            _rows.FullRowSelect = true;
            _rows.MultiSelect = false;
            _rows.HideSelection = false;
            _rows.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _rows.BorderStyle = BorderStyle.FixedSingle;
            _rows.GridLines = false;
            _rows.ShowItemToolTips = true;
            _rows.SelectedIndexChanged += StageSelectionChanged;

            // Owner drawn, like the bus / car garage lists: the system highlight hides the
            // per-row text colours, so the selection is painted as a translucent box instead.
            _rows.OwnerDraw = true;
            _rows.DrawColumnHeader += StageListDrawColumnHeader;
            _rows.DrawItem += StageListDrawItem;
            _rows.DrawSubItem += StageListDrawSubItem;
            _rows.MouseMove += StageListMouseMove;
            _rows.MouseLeave += StageListMouseLeave;

            _rows.Columns.Add(FormMain.GetLocalizedText("bcSatColLeg", "Leg"), 66, HorizontalAlignment.Left);
            _rows.Columns.Add(FormMain.GetLocalizedText("bcSatColRoute", "From → To"), 226, HorizontalAlignment.Left);
            _rows.Columns.Add(FormMain.GetLocalizedText("bcSatColStatus", "Status"), 66, HorizontalAlignment.Left);
            _rows.Columns.Add(FormMain.GetLocalizedText("bcSatColPassengers", "Passengers"), 62, HorizontalAlignment.Left);
            _rows.Columns.Add(FormMain.GetLocalizedText("bcSatColSatisfaction", "Satisfaction"), 86, HorizontalAlignment.Left);
            _rows.Columns.Add(FormMain.GetLocalizedText("bcSatColNote", "Note"), 226, HorizontalAlignment.Left);

            return _rows;
        }

        /// <summary>
        /// FormMain.GetLocalizedText("bcSatChineseCities", "Show Chinese city names (experimental)") — only offered in Simplified Chinese, checked by default,
        /// and it only changes how the stop names are displayed (the save keeps the raw fields).
        /// </summary>
        private Control BuildCityOption()
        {
            Panel panel = new Panel();
            panel.Name = "panelBusSatCityOption";
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 0, 4);

            // Other languages get no option at all (not a hidden control): the city dictionary
            // only carries Simplified Chinese, and the row height is 0 for them anyway.
            if (!IsSimplifiedChinese(_language))
                return panel;

            _showCityNamesBox = new CheckBox();
            _showCityNamesBox.Name = "checkBoxBusSatChineseCities";
            _showCityNamesBox.Text = FormMain.GetLocalizedText("bcSatChineseCities", "Show Chinese city names (experimental)");
            _showCityNamesBox.AutoSize = true;
            _showCityNamesBox.Location = new Point(0, 3);
            _showCityNamesBox.Font = UiFont(9F, FontStyle.Regular);
            _showCityNamesBox.Checked = _showChineseCities;
            _showCityNamesBox.CheckedChanged += CityNamesCheckedChanged;
            panel.Controls.Add(_showCityNamesBox);

            return panel;
        }

        private Control BuildFaceEditor()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 0, 4);
            panel.ColumnCount = 1;
            panel.RowCount = 2;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _editorTitle = new Label();
            _editorTitle.Name = "labelBusSatEditorTitle";
            _editorTitle.Dock = DockStyle.Fill;
            _editorTitle.TextAlign = ContentAlignment.MiddleLeft;
            _editorTitle.Font = UiFont(9F, FontStyle.Bold);
            _editorTitle.Text = FormMain.GetLocalizedText("bcSatSelectLeg", "Select a leg in the list");
            panel.Controls.Add(_editorTitle, 0, 0);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.Margin = new Padding(0);
            grid.ColumnCount = 4;
            grid.RowCount = 4;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30F));   // smiley icon
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62F));   // face name
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88F));   // counter
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));   // one-passenger hint

            // All face rows share one height, so the red row cannot grow.
            for (int r = 0; r < 4; r++)
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));

            _counters = new NumericUpDown[4];

            for (int i = 0; i < 4; i++)
            {
                // Zoom (not StretchImage) keeps every smiley one size and centred in its cell,
                // so the four rows line up with the counters whatever the PNG resolution is.
                Image faceIcon = LoadFaceImage(i);

                PictureBox icon = new PictureBox();
                icon.Name = "pictureBoxBusSatFace" + i.ToString(CultureInfo.InvariantCulture);
                icon.Dock = DockStyle.Fill;
                icon.Margin = new Padding(0, 3, 4, 3);
                icon.SizeMode = PictureBoxSizeMode.Zoom;
                icon.BackColor = Color.Transparent;
                icon.Image = faceIcon;
                grid.Controls.Add(icon, 0, i);

                Label face = new Label();
                face.Name = "labelBusSatFace" + i.ToString(CultureInfo.InvariantCulture);
                face.Text = BusSatisfactionService.FaceName(i);
                face.AutoSize = false;
                face.TextAlign = faceIcon != null ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter;
                face.Dock = DockStyle.Fill;
                face.Margin = new Padding(0, 3, 6, 3);
                face.Font = UiFont(9F, FontStyle.Bold);

                if (faceIcon != null)
                {
                    face.BackColor = Color.Transparent;
                    face.ForeColor = Color.FromArgb(64, 64, 64);
                }
                else
                {
                    face.BackColor = FaceColors[i];
                    face.ForeColor = i == 1 ? Color.Black : Color.White;
                }

                grid.Controls.Add(face, 1, i);

                NumericUpDown counter = new NumericUpDown();
                counter.Name = "numericBusSatFace" + i.ToString(CultureInfo.InvariantCulture);
                counter.Minimum = 0;
                counter.Maximum = 999;
                counter.Value = 0;
                counter.Dock = DockStyle.Fill;
                counter.Margin = new Padding(0, 3, 6, 3);
                counter.TextAlign = HorizontalAlignment.Center;
                counter.ValueChanged += CounterValueChanged;
                _counters[i] = counter;
                grid.Controls.Add(counter, 2, i);

                Label valueHint = new Label();
                valueHint.Name = "labelBusSatValue" + i.ToString(CultureInfo.InvariantCulture);
                valueHint.Text = string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatFaceUnitFormat", "One passenger = {0:0.0}%"), BusSatisfactionService.FaceValues[i] * 100.0);
                valueHint.TextAlign = ContentAlignment.MiddleLeft;
                valueHint.Dock = DockStyle.Fill;
                valueHint.Margin = new Padding(0, 3, 0, 3);
                valueHint.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
                grid.Controls.Add(valueHint, 3, i);
            }

            panel.Controls.Add(grid, 0, 1);

            return panel;
        }

        /// <summary>
        /// Game smiley for face <paramref name="_face"/> (0 = green ... 3 = red) from
        /// img\UI\BusSatisfaction\face_N.png next to the executable; null when that file is
        /// missing, and the row then keeps its plain colour block.
        /// </summary>
        private Image LoadFaceImage(int _face)
        {
            if (_faceImages[_face] != null)
                return _faceImages[_face];

            try
            {
                string file = Path.Combine(Application.StartupPath, "img", "UI", "BusSatisfaction",
                    "face_" + (_face + 1).ToString(CultureInfo.InvariantCulture) + ".png");

                if (!File.Exists(file))
                    return null;

                using (FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read))
                using (Image source = Image.FromStream(stream))
                    _faceImages[_face] = new Bitmap(source);
            }
            catch
            {
                return null;
            }

            return _faceImages[_face];
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                for (int i = 0; i < _faceImages.Length; i++)
                {
                    if (_faceImages[i] != null)
                    {
                        _faceImages[i].Dispose();
                        _faceImages[i] = null;
                    }
                }
            }

            base.Dispose(disposing);
        }

        private Control BuildTotals()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 0, 4);
            panel.ColumnCount = 1;
            panel.RowCount = 2;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _sumLabel = new Label();
            _sumLabel.Name = "labelBusSatSum";
            _sumLabel.Dock = DockStyle.Fill;
            _sumLabel.TextAlign = ContentAlignment.MiddleLeft;
            _sumLabel.Text = FormMain.GetLocalizedText("bcSatSumZero", "Total 0 / 0 passengers");
            panel.Controls.Add(_sumLabel, 0, 0);

            _previewLabel = new Label();
            _previewLabel.Name = "labelBusSatPreview";
            _previewLabel.Dock = DockStyle.Fill;
            _previewLabel.TextAlign = ContentAlignment.MiddleLeft;
            _previewLabel.Font = UiFont(10F, FontStyle.Bold);
            _previewLabel.Text = FormMain.GetLocalizedText("bcSatPreviewZero", "Satisfaction 0.0%");
            panel.Controls.Add(_previewLabel, 0, 1);

            return panel;
        }

        private Control BuildBottom()
        {
            TableLayoutPanel bottom = new TableLayoutPanel();
            _bottomPanel = bottom;
            bottom.Name = "tableLayoutPanelBusSatBottom";
            bottom.Dock = DockStyle.Fill;
            bottom.Margin = new Padding(0);
            bottom.ColumnCount = 1;
            bottom.RowCount = 3;
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));
            bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 39F));

            Label legend = new Label();
            legend.Name = "labelBusSatLegend";
            legend.Dock = DockStyle.Fill;
            legend.TextAlign = ContentAlignment.MiddleLeft;
            legend.Font = UiFont(8F, FontStyle.Regular);
            legend.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            legend.Text = FormMain.GetLocalizedText("bcSatLegendLine1",
                "Leg satisfaction = the mean of its passengers: the current leg uses the passengers on board, completed legs use the ones who got off there, tourist jobs use the whole group.")
                        + Environment.NewLine
                        + FormMain.GetLocalizedText("bcSatLegendLine2",
                "Green → happy (satisfied), yellow → average, orange → unhappy, red → angry. The four faces must add up to this leg's passenger count; all green = 100%.");
            bottom.Controls.Add(legend, 0, 0);

            // Measured, not fixed: the English legend needs one more line than the Chinese one.
            float legendHeight = LegendHeight(legend);
            bottom.RowStyles[0].Height = legendHeight;
            _bottomHeight = (int)Math.Ceiling(legendHeight) + 39 + 39;

            FlowLayoutPanel quickButtons = new FlowLayoutPanel();
            quickButtons.Dock = DockStyle.Fill;
            quickButtons.FlowDirection = FlowDirection.LeftToRight;
            quickButtons.WrapContents = false;
            quickButtons.Margin = new Padding(0);
            bottom.Controls.Add(quickButtons, 0, 1);

            Button average = new Button();
            _averageButton = average;
            average.Name = "buttonBusSatAverage";
            average.Text = FormMain.GetLocalizedText("bcSatBtnAverage", "Use current ratio");
            average.Width = 100;
            average.Height = 30;
            average.Margin = new Padding(0, 4, 6, 4);
            average.Click += buttonAverage_Click;
            quickButtons.Controls.Add(average);

            Button verify = new Button();
            _verifyButton = verify;
            verify.Name = "buttonBusSatVerify";
            verify.Text = FormMain.GetLocalizedText("bcSatBtnVerify", "Verify counts");
            verify.Width = 88;
            verify.Height = 30;
            verify.Margin = new Padding(0, 4, 6, 4);
            verify.Click += buttonVerify_Click;
            quickButtons.Controls.Add(verify);

            Button allHappy = new Button();
            _allHappyButton = allHappy;
            allHappy.Name = "buttonBusSatAllHappy";
            allHappy.Text = FormMain.GetLocalizedText("bcSatBtnAllHappy", "All green (happy)");
            allHappy.Width = 126;
            allHappy.Height = 30;
            allHappy.Margin = new Padding(0, 4, 6, 4);
            allHappy.Click += buttonAllHappy_Click;
            quickButtons.Controls.Add(allHappy);

            Button allAngry = new Button();
            _allAngryButton = allAngry;
            allAngry.Name = "buttonBusSatAllAngry";
            allAngry.Text = FormMain.GetLocalizedText("bcSatBtnAllAngry", "All red (angry)");
            allAngry.Width = 126;
            allAngry.Height = 30;
            allAngry.Margin = new Padding(0, 4, 6, 4);
            allAngry.Click += buttonAllAngry_Click;
            quickButtons.Controls.Add(allAngry);

            Button clearStaged = new Button();
            _clearButton = clearStaged;
            clearStaged.Name = "buttonBusSatClearStaged";
            clearStaged.Text = FormMain.GetLocalizedText("bcSatBtnClear", "Discard all changes");
            clearStaged.Width = 108;
            clearStaged.Height = 30;
            clearStaged.Margin = new Padding(0, 4, 6, 4);
            clearStaged.Click += buttonClearStaged_Click;
            quickButtons.Controls.Add(clearStaged);

            FlowLayoutPanel mainButtons = new FlowLayoutPanel();
            mainButtons.Dock = DockStyle.Fill;
            mainButtons.FlowDirection = FlowDirection.RightToLeft;
            mainButtons.WrapContents = false;
            mainButtons.Margin = new Padding(0);
            bottom.Controls.Add(mainButtons, 0, 2);

            _cancelButton = new Button();
            _cancelButton.Text = FormMain.GetLocalizedText("bcSatBtnCancel", "Cancel");
            _cancelButton.Width = 88;
            _cancelButton.Height = 30;
            _cancelButton.Margin = new Padding(0, 4, 6, 4);
            _cancelButton.DialogResult = DialogResult.Cancel;
            mainButtons.Controls.Add(_cancelButton);

            _applyButton = new Button();
            _applyButton.Name = "buttonBusSatApply";
            _applyButton.Text = FormMain.GetLocalizedText("bcSatBtnApply", "Apply");
            _applyButton.Width = 108;
            _applyButton.Height = 30;
            _applyButton.Margin = new Padding(0, 4, 6, 4);
            _applyButton.Enabled = false;
            _applyButton.Click += buttonApply_Click;
            mainButtons.Controls.Add(_applyButton);

            // Button captions are translated too; widen the ones that would clip their text.
            FitButtonWidth(average);
            FitButtonWidth(verify);
            FitButtonWidth(allHappy);
            FitButtonWidth(allAngry);
            FitButtonWidth(clearStaged);
            FitButtonWidth(_cancelButton);
            FitButtonWidth(_applyButton);

            return bottom;
        }

        /// <summary>Row height a wrapped legend needs at its current font and text.</summary>
        private static float LegendHeight(Label _legend)
        {
            int width = FormWidth - 24 - SystemInformation.VerticalScrollBarWidth;

            Size size = TextRenderer.MeasureText(_legend.Text, _legend.Font, new Size(width, 0),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

            return Math.Max(24F, size.Height + 6F);
        }

        /// <summary>Grows a button so its translated caption is not cut off.</summary>
        private static void FitButtonWidth(Button _button)
        {
            if (_button == null)
                return;

            int width = TextRenderer.MeasureText(_button.Text, _button.Font).Width + 18;

            if (width > _button.Width)
                _button.Width = width;
        }

        #endregion

        #region state

        private void LoadSnapshot()
        {
            UpdateHeader();
            FillStageList();
            FitStageListHeight();

            BusJobStage target = _snapshot.CurrentStage;

            if (target == null)
                target = _snapshot.Stages.FirstOrDefault(x => x.Editable);

            if (target == null && _snapshot.Stages.Count > 0)
                target = _snapshot.Stages[0];

            if (target != null)
                SelectStage(target.Index);
            else
                ShowStage(null);

            UpdatePreview();
        }

        /// <summary>
        /// A 1 interval job must not open a dialog with 6 empty rows: the list keeps room for
        /// 3 rows and grows up to 8, after that it scrolls.
        /// </summary>
        private void FitStageListHeight()
        {
            if (_root == null || _root.RowStyles.Count < 2)
                return;

            int visible = Math.Max(3, Math.Min(8, _snapshot.Stages.Count));
            float height = 28F + visible * 19F;

            _root.RowStyles[1].Height = height;

            UpdateFormHeight();
        }

        /// <summary>
        /// Height is derived from the rows that are actually visible, so the hidden city-name
        /// option (non Chinese languages) does not leave an empty strip behind.
        /// </summary>
        private void UpdateFormHeight()
        {
            if (_root == null || _root.RowStyles.Count < 6)
                return;

            // The city option row only exists for Simplified Chinese; collapse it otherwise so the
            // leftover strip does not push the buttons down.
            bool chineseCities = IsSimplifiedChinese(_language);
            _root.RowStyles[2].Height = chineseCities ? CityOptionHeight : 0;

            // The bottom block (legend + two button rows) is measured, not fixed: apply its real row
            // sum to the root row, otherwise the last button row is clipped by the table.
            int bottomHeight = 0;

            if (_bottomPanel != null)
            {
                for (int i = 0; i < _bottomPanel.RowStyles.Count; i++)
                    bottomHeight += (int)_bottomPanel.RowStyles[i].Height;
            }

            if (bottomHeight <= 0)
                bottomHeight = _bottomHeight;

            _bottomHeight = bottomHeight;
            _root.RowStyles[5].Height = bottomHeight;

            // Content height comes from the rows that really get laid out, never from the consts.
            int content = (int)_root.Padding.Top + (int)_root.Padding.Bottom;

            for (int i = 0; i < _root.RowStyles.Count; i++)
                content += (int)_root.RowStyles[i].Height;

            // The window fits the content; only when even the screen cannot hold it does the
            // panel scroll, so a translated legend never clips the button rows.
            int cap = MaxWindowHeight();
            int height = Math.Min(content, cap);
            bool scrolls = content > height;

            // The table keeps its natural height and its own width (one scrollbar strip narrower
            // when the panel scrolls, so no horizontal scrollbar appears).
            _root.Padding = new Padding(12, 10, 12, 10);
            _root.Size = new Size(FormWidth - (scrolls ? SystemInformation.VerticalScrollBarWidth : 0), content);
            _root.Location = new Point(0, 0);

            ClientSize = new Size(FormWidth, height);

            // Re-assert the scroll range after the client area changed; a docked / stale child
            // otherwise reports nothing to scroll.
            _scrollPanel.AutoScrollMinSize = scrolls ? new Size(0, content) : Size.Empty;
        }

        /// <summary>Tallest window this dialog may open with; the rest is scrolled.</summary>
        private int MaxWindowHeight()
        {
            Screen screen = Screen.FromControl(this);

            return screen == null ? 900 : Math.Max(360, screen.WorkingArea.Height - 80);
        }

        #region city names

        /// <summary>
        /// Stop name as shown in the dialog. With the option ticked the tool's own
        /// cities_translate.txt dictionary (the same one the visited-cities page uses) is
        /// consulted; a city without an entry keeps its raw field name.
        /// </summary>
        private string CityText(string _key, string _raw)
        {
            if (!_showChineseCities || string.IsNullOrEmpty(_key))
                return _raw;

            Dictionary<string, string> cities = FormMain.CitiesLngDict;

            if (cities == null)
                return _raw;

            string translated;

            if (!cities.TryGetValue(_key, out translated) || string.IsNullOrEmpty(translated))
                return _raw;

            return translated;
        }

        private string RouteText(BusJobStage _stage)
        {
            if (_stage == null)
                return "--";

            return CityText(_stage.SourceKey, _stage.SourceCity)
                 + " → " + CityText(_stage.TargetKey, _stage.TargetCity);
        }

        private void CityNamesCheckedChanged(object sender, EventArgs e)
        {
            bool value = _showCityNamesBox.Checked;

            if (value == _showChineseCities)
                return;

            _showChineseCities = value;

            int index = _selected != null ? _selected.Index : -1;

            UpdateHeader();
            FillStageList();

            if (index >= 0)
                SelectStage(index);
            else
                UpdatePreview();
        }

        #endregion

        #region list painting

        private void StageListDrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            e.Graphics.FillRectangle(SystemBrushes.Control, e.Bounds);

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                                    | TextFormatFlags.EndEllipsis | AlignmentFlags(e.Header.TextAlign);

            Rectangle bounds = e.Bounds;
            bounds.X += CellPadding;
            bounds.Width -= CellPadding;

            TextRenderer.DrawText(e.Graphics, e.Header.Text, e.Font, bounds, SystemColors.ControlText, flags);

            using (Pen border = new Pen(SystemColors.ControlDark))
            {
                e.Graphics.DrawLine(border, e.Bounds.Left, e.Bounds.Bottom - 1,
                    e.Bounds.Right, e.Bounds.Bottom - 1);
                e.Graphics.DrawLine(border, e.Bounds.Right - 1, e.Bounds.Top,
                    e.Bounds.Right - 1, e.Bounds.Bottom);
            }
        }

        private void StageListDrawItem(object sender, DrawListViewItemEventArgs e)
        {
            // Intentionally empty. In Details view every cell (including column 0) is drawn by
            // DrawSubItem, and Win32 fires a bare DrawItem when the hovered row changes: painting
            // the row background here would erase the cell text that DrawSubItem already drew,
            // which is exactly what made the labels vanish on hover. The hover case is repaired
            // by the row-local MouseMove invalidate below instead.
        }

        private void StageListDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            bool isFirstCol = e.ColumnIndex == 0;
            bool isLastCol = e.ColumnIndex == _rows.Columns.Count - 1;

            Rectangle cell = e.Bounds;

            if (isLastCol && cell.Right < _rows.ClientSize.Width)
            {
                // Extend the last cell to the control edge so the translucent selection frame
                // does not leave a gap on the right when the columns are narrower than the list.
                cell = new Rectangle(cell.Left, cell.Top,
                    _rows.ClientSize.Width - cell.Left, cell.Height);
            }

            using (SolidBrush background = new SolidBrush(_rows.BackColor))
                e.Graphics.FillRectangle(background, cell);

            if (!e.Item.Selected && e.Item.Index == _hoverIndex)
            {
                using (SolidBrush hover = new SolidBrush(HoverFill))
                    e.Graphics.FillRectangle(hover, cell);
            }

            if (e.Item.Selected)
            {
                using (SolidBrush fill = new SolidBrush(SelectionFill))
                    e.Graphics.FillRectangle(fill, cell);

                using (Pen border = new Pen(SelectionBorder))
                {
                    int left = cell.Left;
                    int top = cell.Top;
                    int right = cell.Right - 1;
                    int bottom = cell.Bottom - 1;

                    e.Graphics.DrawLine(border, left, top, right, top);
                    e.Graphics.DrawLine(border, left, bottom, right, bottom);

                    if (isFirstCol)
                        e.Graphics.DrawLine(border, left, top, left, bottom);

                    if (isLastCol)
                        e.Graphics.DrawLine(border, right, top, right, bottom);
                }
            }

            Rectangle text = e.Bounds;
            text.X += CellPadding;
            text.Width -= CellPadding;

            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, RowFont(e.Item), text, e.Item.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        private static TextFormatFlags AlignmentFlags(HorizontalAlignment _alignment)
        {
            switch (_alignment)
            {
                case HorizontalAlignment.Center:
                    return TextFormatFlags.HorizontalCenter;

                case HorizontalAlignment.Right:
                    return TextFormatFlags.Right;

                default:
                    return TextFormatFlags.Left;
            }
        }

        private Font RowFont(ListViewItem _item)
        {
            if (_item != null && _item.Font != null)
                return _item.Font;

            return _rows.Font;
        }

        /// <summary>
        /// Row-local repaint for the owner drawn list: only the row that lost the pointer and the
        /// row that gained it are invalidated, never the whole control.
        /// </summary>
        private void StageListMouseMove(object sender, MouseEventArgs e)
        {
            ListViewItem item = _rows.GetItemAt(e.X, e.Y);
            int index = item == null ? -1 : item.Index;

            if (index == _hoverIndex)
                return;

            if (_hoverIndex >= 0 && _hoverIndex < _rows.Items.Count)
                _rows.Invalidate(_rows.Items[_hoverIndex].Bounds);

            _hoverIndex = index;

            if (item != null)
                _rows.Invalidate(item.Bounds);
        }

        private void StageListMouseLeave(object sender, EventArgs e)
        {
            if (_hoverIndex < 0)
                return;

            if (_hoverIndex < _rows.Items.Count)
                _rows.Invalidate(_rows.Items[_hoverIndex].Bounds);

            _hoverIndex = -1;
        }

        #endregion

        private void UpdateHeader()
        {
            if (!_snapshot.HasJob)
            {
                _kindLabel.Text = FormMain.GetLocalizedText("bcSatKindNone", "Job type: no job");
                _kindLabel.ForeColor = Color.FromKnownColor(KnownColor.ControlText);
                _positionLabel.Text = _snapshot.Message.Replace("\n", " ");
                _totalsLabel.Text = "";
                return;
            }

            _kindLabel.Text = _snapshot.Supported && !string.IsNullOrEmpty(_snapshot.KindDetail)
                ? string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatKindWithDetail", "Job type: {0} ({1})"), _snapshot.KindText, _snapshot.KindDetail)
                : string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatKindOnly", "Job type: {0}"), _snapshot.KindText);

            _kindLabel.ForeColor = _snapshot.Supported
                ? Color.FromArgb(0x0B, 0x57, 0x94)
                : Color.FromArgb(0xB4, 0x5F, 0x06);

            if (_snapshot.StageCount <= 0)
            {
                _positionLabel.Text = _snapshot.Message.Replace("\n", " ");
                _totalsLabel.Text = "";
                return;
            }

            string position;

            if (_snapshot.CurrentIndex >= 0 && _snapshot.CurrentIndex < _snapshot.Stages.Count)
            {
                BusJobStage current = _snapshot.Stages[_snapshot.CurrentIndex];

                position = string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatPosition",
                        "Legs: {0} ({1} waypoints)   Current leg: {2} / {3}   {4} ({5})"),
                    _snapshot.StageCount, _snapshot.WaypointCount,
                    _snapshot.CurrentIndex + 1, _snapshot.StageCount,
                    RouteText(current), current.StateText);
            }
            else
            {
                position = string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatPositionNoCurrent",
                        "Legs: {0} ({1} waypoints)   Current leg: none (the job reached its last stop and is not settled yet)"),
                    _snapshot.StageCount, _snapshot.WaypointCount);
            }

            _positionLabel.Text = position;

            if (_snapshot.Supported)
            {
                _totalsLabel.Text = string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatTotals",
                        "On board {0} · current leg satisfaction {1:0.0}% · completed {2} / not started {3}"),
                    _snapshot.OnboardCount, _snapshot.OnboardMean * 100.0,
                    _snapshot.CompletedCount, _snapshot.FutureCount);
            }
            else
            {
                _totalsLabel.Text = _snapshot.Message.Replace("\r\n", " ").Replace("\n", " ");
            }
        }

        private void FillStageList()
        {
            _rows.BeginUpdate();
            _hoverIndex = -1;

            try
            {
                _rows.Items.Clear();

                foreach (BusJobStage stage in _snapshot.Stages)
                    _rows.Items.Add(CreateStageRow(stage));
            }
            finally
            {
                _rows.EndUpdate();
            }
        }

        private ListViewItem CreateStageRow(BusJobStage _stage)
        {
            int[] faces;
            bool staged = _staged.TryGetValue(_stage.Index, out faces);
            double mean = staged ? MeanOf(faces) : _stage.Mean;

            ListViewItem item = new ListViewItem(_stage.IndexText);

            item.SubItems.Add(RouteText(_stage));
            item.SubItems.Add(_stage.StateText);
            item.SubItems.Add(_stage.PassengerCount > 0
                ? string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatPassengerCount", "{0} passengers"), _stage.PassengerCount)
                : "—");
            item.SubItems.Add(_stage.PassengerCount > 0
                ? (staged ? "＊" : "") + string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", mean * 100.0)
                : "—");
            item.SubItems.Add(DescribeRow(_stage, staged));

            item.Tag = _stage.Index;
            item.ToolTipText = BuildRowTooltip(_stage);

            if (_stage.IsCurrent)
                item.Font = _boldFont;

            if (!_stage.Editable)
                item.ForeColor = Color.FromKnownColor(KnownColor.GrayText);

            return item;
        }

        private static string DescribeRow(BusJobStage _stage, bool _staged)
        {
            string text;

            if (_stage.Missing)
                text = FormMain.GetLocalizedText("bcSatRowDataMissing", "Leg data missing");
            else if (_stage.IsFuture)
                text = FormMain.GetLocalizedText("bcSatNotStarted", "Not started");
            else if (!string.IsNullOrEmpty(_stage.PassengerSourceText))
                text = _stage.PassengerSourceText;
            else if (!_stage.Editable && _stage.Note.Length > 0)
                text = _stage.Note;
            else
                text = FormMain.GetLocalizedText("bcSatRowNoEditablePassengers", "No editable passengers");

            if (_staged)
                text += FormMain.GetLocalizedText("bcSatRowEditedSuffix", " · edited");

            return text;
        }

        private string BuildRowTooltip(BusJobStage _stage)
        {
            StringBuilder sb = new StringBuilder();

            sb.Append(_stage.IndexText).Append("  ").Append(RouteText(_stage));
            sb.Append(" · ").Append(_stage.StateText);

            if (_stage.StartingSatisfaction >= 0)
                sb.Append("\r\n").Append(FormMain.GetLocalizedText("bcSatTipStarting", "Starting satisfaction: ")).Append(string.Format(CultureInfo.InvariantCulture,
                    "{0:0.0}%", _stage.StartingSatisfaction * 100.0));

            if (_stage.RecordedSatisfaction >= 0)
                sb.Append("\r\n").Append(FormMain.GetLocalizedText("bcSatTipRecorded", "Recorded leg score: ")).Append(string.Format(CultureInfo.InvariantCulture,
                    "{0:0.0}%", _stage.RecordedSatisfaction * 100.0));

            if (_stage.PassengerCount > 0)
                sb.Append("\r\n").Append(FormMain.GetLocalizedText("bcSatTipMean", "Passenger mean: ")).Append(string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatTipMeanValue", "{0:0.0}% ({1} passengers)"), _stage.Mean * 100.0, _stage.PassengerCount));

            if (!_stage.Editable && !string.IsNullOrEmpty(_stage.Note))
                sb.Append("\r\n").Append(_stage.Note);

            return sb.ToString();
        }

        private void SelectStage(int _index)
        {
            foreach (ListViewItem item in _rows.Items)
            {
                if ((int)item.Tag != _index)
                    continue;

                item.Selected = true;
                item.Focused = true;
                item.EnsureVisible();
                break;
            }
        }

        private void StageSelectionChanged(object sender, EventArgs e)
        {
            if (_rows.SelectedItems.Count == 0)
                return;

            int index = (int)_rows.SelectedItems[0].Tag;

            ShowStage(_snapshot.Find(index));
        }

        private void ShowStage(BusJobStage _stage)
        {
            _selected = _stage;

            if (_stage == null)
            {
                _editorTitle.Text = FormMain.GetLocalizedText("bcSatSelectLeg", "Select a leg in the list");
                SetCountersEnabled(false);
                UpdatePreview();
                return;
            }

            if (_stage.Editable)
            {
                string source = string.IsNullOrEmpty(_stage.PassengerSourceText)
                    ? FormMain.GetLocalizedText("bcSatPassengers", "Passengers")
                    : _stage.PassengerSourceText;

                string who = string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatWhoFormat", "{0} · {1} {2} passengers"),
                    _stage.StateText, source, _stage.PassengerCount);

                _editorTitle.Text = string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatEditorTitle", "Edit: {0}   {1} ({2})"), _stage.IndexText, RouteText(_stage), who);
                _editorTitle.ForeColor = Color.FromKnownColor(KnownColor.ControlText);
            }
            else
            {
                _editorTitle.Text = string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatEditorTitleLocked", "{0}   {1}: {2}{3}, not editable"),
                    _stage.IndexText, RouteText(_stage), _stage.StateText,
                    string.IsNullOrEmpty(_stage.Note) ? "" : " (" + _stage.Note + ")");
                _editorTitle.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            }

            int[] faces;

            if (!_staged.TryGetValue(_stage.Index, out faces))
                faces = _stage.CloneFaces();

            _loadingCounters = true;

            try
            {
                for (int i = 0; i < 4; i++)
                    _counters[i].Value = Math.Min(999, Math.Max(0, faces[i]));
            }
            finally
            {
                _loadingCounters = false;
            }

            SetCountersEnabled(_stage.Editable);
            UpdatePreview();
        }

        private void SetCountersEnabled(bool _enabled)
        {
            foreach (NumericUpDown counter in _counters)
                counter.Enabled = _enabled;

            // the quick actions only make sense on an interval that can be written
            if (_averageButton != null) _averageButton.Enabled = _enabled;
            if (_verifyButton != null) _verifyButton.Enabled = _enabled;
            if (_allHappyButton != null) _allHappyButton.Enabled = _enabled;
            if (_allAngryButton != null) _allAngryButton.Enabled = _enabled;
            if (_clearButton != null) _clearButton.Enabled = _staged.Count > 0;
        }

        private void CounterValueChanged(object sender, EventArgs e)
        {
            if (_loadingCounters || _selected == null || !_selected.Editable)
                return;

            _staged[_selected.Index] = new int[]
            {
                (int)_counters[0].Value,
                (int)_counters[1].Value,
                (int)_counters[2].Value,
                (int)_counters[3].Value
            };

            RefreshStageRow(_selected.Index);
            UpdatePreview();
        }

        private void RefreshStageRow(int _index)
        {
            foreach (ListViewItem item in _rows.Items)
            {
                if ((int)item.Tag != _index)
                    continue;

                BusJobStage stage = _snapshot.Find(_index);

                if (stage == null)
                    return;

                int[] faces;
                bool staged = _staged.TryGetValue(_index, out faces);
                double mean = staged ? MeanOf(faces) : stage.Mean;

                item.SubItems[4].Text = stage.PassengerCount > 0
                    ? (staged ? "＊" : "") + string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", mean * 100.0)
                    : "—";
                item.SubItems[5].Text = DescribeRow(stage, staged);
                break;
            }
        }

        private void UpdatePreview()
        {
            if (_selected == null)
            {
                _sumLabel.Text = FormMain.GetLocalizedText("bcSatSumZero", "Total 0 / 0 passengers");
                _sumLabel.ForeColor = Color.FromKnownColor(KnownColor.ControlText);
                _previewLabel.Text = FormMain.GetLocalizedText("bcSatPreviewZero", "Satisfaction 0.0%");
                _applyButton.Enabled = false;
                _applyButton.Text = FormMain.GetLocalizedText("bcSatBtnApply", "Apply");
                return;
            }

            int total = 0;

            for (int i = 0; i < 4; i++)
                total += (int)_counters[i].Value;

            int expected = _selected.PassengerCount;

            _sumLabel.Text = string.Format(CultureInfo.InvariantCulture,
                FormMain.GetLocalizedText("bcSatSumFormat", "{0}Total {1} / {2} passengers"), _selected.IndexText + " ", total, expected);
            _sumLabel.ForeColor = total == expected
                ? Color.FromKnownColor(KnownColor.ControlText)
                : Color.Firebrick;

            double mean = MeanOf(new int[]
            {
                (int)_counters[0].Value,
                (int)_counters[1].Value,
                (int)_counters[2].Value,
                (int)_counters[3].Value
            });

            _previewLabel.Text = string.Format(CultureInfo.InvariantCulture,
                FormMain.GetLocalizedText("bcSatPreviewFormat", "Estimated satisfaction {0:0.0}%"), mean * 100.0);

            _applyButton.Enabled = _snapshot.Supported && _staged.Count > 0;

            if (_clearButton != null)
                _clearButton.Enabled = _staged.Count > 0;
            _applyButton.Text = _staged.Count > 0
                ? string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatApplyStaged", "Apply ({0} legs)"), _staged.Count)
                : FormMain.GetLocalizedText("bcSatBtnApply", "Apply");
        }

        private static double MeanOf(int[] _faces)
        {
            int total = 0;
            double sum = 0;

            for (int i = 0; i < 4; i++)
            {
                total += _faces[i];
                sum += _faces[i] * BusSatisfactionService.FaceValues[i];
            }

            return total > 0 ? sum / total : 0;
        }

        #endregion

        #region actions

        private void buttonAverage_Click(object sender, EventArgs e)
        {
            if (_selected == null || !_selected.Editable)
                return;

            int[] source = _selected.CloneFaces();
            int total = source.Sum();

            if (total == 0)
            {
                _counters[0].Value = _selected.PassengerCount;
                return;
            }

            // keep the proportions stored in the save, scaled to the interval passenger count
            double scale = (double)_selected.PassengerCount / total;
            int[] scaled = new int[4];
            int assigned = 0;

            for (int i = 0; i < 4; i++)
            {
                scaled[i] = (int)Math.Floor(source[i] * scale);
                assigned += scaled[i];
            }

            // put the remainder on the green bucket (visually least surprising)
            scaled[0] += _selected.PassengerCount - assigned;

            _loadingCounters = true;

            try
            {
                for (int i = 0; i < 4; i++)
                    _counters[i].Value = Math.Max(0, scaled[i]);
            }
            finally
            {
                _loadingCounters = false;
            }

            CounterValueChanged(null, EventArgs.Empty);
        }

        private void buttonAllHappy_Click(object sender, EventArgs e)
        {
            if (_selected == null || !_selected.Editable)
                return;

            _loadingCounters = true;

            try
            {
                _counters[1].Value = 0;
                _counters[2].Value = 0;
                _counters[3].Value = 0;
                _counters[0].Value = _selected.PassengerCount;
            }
            finally
            {
                _loadingCounters = false;
            }

            CounterValueChanged(null, EventArgs.Empty);
        }

        private void buttonAllAngry_Click(object sender, EventArgs e)
        {
            if (_selected == null || !_selected.Editable)
                return;

            _loadingCounters = true;

            try
            {
                _counters[0].Value = 0;
                _counters[1].Value = 0;
                _counters[2].Value = 0;
                _counters[3].Value = _selected.PassengerCount;
            }
            finally
            {
                _loadingCounters = false;
            }

            CounterValueChanged(null, EventArgs.Empty);
        }

        private void buttonClearStaged_Click(object sender, EventArgs e)
        {
            if (_staged.Count == 0)
                return;

            _staged.Clear();
            FillStageList();

            int index = _selected != null ? _selected.Index : -1;

            if (index >= 0)
                SelectStage(index);
            else
                UpdatePreview();

            UpdatePreview();
        }

        /// <summary>
        /// Re-reads the save and compares every staged interval with the passengers actually on
        /// file. The typed values are kept, so a manual correction is not thrown away by the
        /// check itself.
        /// </summary>
        private string VerifyCounts(out MessageBoxIcon _icon)
        {
            _icon = MessageBoxIcon.Information;

            if (_data == null)
            {
                _icon = MessageBoxIcon.Warning;
                return FormMain.GetLocalizedText("bcSatNoSave", "No save loaded.");
            }

            int index = _selected != null ? _selected.Index : -1;

            _snapshot = BusSatisfactionService.Load(_data);
            UpdateHeader();
            FillStageList();

            if (index >= 0)
                SelectStage(index);

            if (!_snapshot.HasJob || _snapshot.StageCount == 0)
            {
                _icon = MessageBoxIcon.Warning;
                return string.IsNullOrEmpty(_snapshot.Message) ? FormMain.GetLocalizedText("bcSatVerifyNoLegs", "There are no legs to verify.") : _snapshot.Message;
            }

            BusJobStage stage = index >= 0 ? _snapshot.Find(index) : null;

            if (stage == null)
            {
                _icon = MessageBoxIcon.Warning;
                return FormMain.GetLocalizedText("bcSatSelectLeg", "Select a leg in the list");
            }

            int total = 0;

            for (int i = 0; i < 4; i++)
                total += (int)_counters[i].Value;

            int expected = stage.PassengerCount;

            if (!stage.Editable)
            {
                _icon = MessageBoxIcon.Warning;
                return string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatErrLegNotEditable", "Leg {0} cannot be edited: {1}"), stage.Index + 1, stage.Note);
            }

            if (total == expected)
            {
                return string.Format(CultureInfo.InvariantCulture,
                    FormMain.GetLocalizedText("bcSatVerifyPass",
                        "Verified: the four faces of leg {0} add up to {1}, matching the {1} passengers of this leg."),
                    stage.Index + 1, expected);
            }

            _icon = MessageBoxIcon.Warning;

            return string.Format(CultureInfo.InvariantCulture,
                FormMain.GetLocalizedText("bcSatVerifyMismatch",
                    "Count mismatch: the four faces of leg {0} add up to {1}, but this leg has {2} passengers ({3} off).\r\nUse \"Use current ratio\" to redistribute, or adjust manually and apply again."),
                stage.Index + 1, total, expected, Math.Abs(expected - total));
        }

        private void buttonVerify_Click(object sender, EventArgs e)
        {
            MessageBoxIcon icon;
            string message = VerifyCounts(out icon);

            MessageBox.Show(this, message, FormMain.GetLocalizedText("bcSatBtnVerify", "Verify counts"), MessageBoxButtons.OK, icon);
        }

        private void buttonApply_Click(object sender, EventArgs e)
        {
            List<BusStageEdit> edits = new List<BusStageEdit>();

            foreach (KeyValuePair<int, int[]> pair in _staged)
            {
                BusJobStage stage = _snapshot.Find(pair.Key);

                if (stage == null || !stage.Editable)
                    continue;

                BusStageEdit edit = new BusStageEdit();
                edit.Index = pair.Key;
                edit.Green = pair.Value[0];
                edit.Yellow = pair.Value[1];
                edit.Orange = pair.Value[2];
                edit.Red = pair.Value[3];

                if (edit.Total != stage.PassengerCount)
                {
                    MessageBox.Show(this,
                        string.Format(CultureInfo.InvariantCulture,
                            FormMain.GetLocalizedText("bcSatApplyMismatch",
                                "Leg {0} ({1}): the four faces add up to {2} passengers, but this leg has {3}. They must match."),
                            stage.Index + 1, RouteText(stage), edit.Total, stage.PassengerCount),
                        FormMain.GetLocalizedText("bcSatDialogTitle", "Passenger satisfaction editor"), MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    SelectStage(stage.Index);
                    return;
                }

                edits.Add(edit);
            }

            if (edits.Count == 0)
            {
                MessageBox.Show(this, FormMain.GetLocalizedText("bcSatErrNoEdits", "No legs to write."), FormMain.GetLocalizedText("bcSatDialogTitle", "Passenger satisfaction editor"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string error;

            if (!BusSatisfactionService.Apply(_data, edits, out error))
            {
                MessageBox.Show(this, error, FormMain.GetLocalizedText("bcSatDialogTitle", "Passenger satisfaction editor"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        #endregion
    }
}
