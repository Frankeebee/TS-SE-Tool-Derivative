using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

using TS_SE_Tool.Save.Jobs;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    /// <summary>
    /// ATS 小车「调度市场」页。
    ///
    /// The upper part is a truck-freight-market style composer (filter / source /
    /// destination / cargo + a pending-job list); the lower part is the list of
    /// offers actually stored in the savefile.
    /// </summary>
    public partial class FormMain
    {
        private FuzzyCombo comboBoxCarDispatchSource;
        private TextBox textBoxCarDispatchFilter;
        private ListView listViewCarDispatchJobs;
        private Label labelCarDispatchSummary;

        private int[] carDispatchNaturalWidths;
        private bool carDispatchWidthRetryUsed;

        // Typing in 起点 / 筛选 only restarts this timer: rebuilding the table per keystroke
        // (~20 ms, twice per key) made the edit box lag and swallow repeat backspaces.
        private System.Windows.Forms.Timer carDispatchRefreshTimer;

        // Parsing the 1000 car_offer_data blocks costs ~6 ms; the rows only change when the
        // save file is (re)loaded or a job is written / deleted.
        private List<CarJobOfferRow> carDispatchRowCache;

        // TextRenderer.MeasureText on every cell is the most expensive part of a refresh; the
        // measured width of a string never changes while the font stays the same. Created on
        // first use: the regression harness builds the form without running field initialisers.
        private Dictionary<string, int> carDispatchTextWidths;

        /// <summary>
        /// Sentinel value of the 「异常字段」 entry in the 起点 filter. It is not a savefile
        /// point: selecting it lists every offer whose <c>cargo</c> is <c>null</c> / empty
        /// (the Car Jockey 车辆调运 jobs). Those offers have no cargo id at all, so no cargo
        /// name - Chinese or English - can be shown for them.
        /// </summary>
        private const string CarDispatchAnomalyFilter = "\u0001anomaly";

        private static readonly Color CarDispatchUrgentText = Color.FromArgb(183, 28, 28);

        // ------------------------------------------------------------------
        // page
        // ------------------------------------------------------------------

        internal void BuildCarDispatchMarketPage()
        {
            try
            {
                BuildCarDispatchMarketPageControls();

                if (SiiNunitData != null)
                    FillCarDispatchMarketPage();
            }
            catch (Exception ex)
            {
                // one line so the log writer keeps the stack (it splits on newlines)
                IO_Utilities.ErrorLogWriter("Car dispatch | page build failed: " +
                    ex.ToString().Replace("\r\n", " | ").Replace("\n", " | "));
            }
        }

        private void BuildCarDispatchMarketPageControls()
        {
            TabPage page = tabPageFreightMarket;
            if (page == null) return;

            page.SuspendLayout();
            page.Controls.Clear();
            page.Padding = new Padding(0);
            page.AutoScroll = false;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));

            Panel filterRow = new Panel();
            filterRow.Dock = DockStyle.Fill;
            filterRow.Padding = new Padding(6, 6, 6, 0);

            Label sourceLabel = new Label();
            sourceLabel.Text = FormMain.GetLocalizedText("bcDispOrigin", "Origin");
            sourceLabel.AutoSize = true;
            sourceLabel.Location = new Point(6, 10);

            comboBoxCarDispatchSource = new FuzzyCombo();
            comboBoxCarDispatchSource.Location = new Point(44, 6);
            comboBoxCarDispatchSource.Width = 240;
            comboBoxCarDispatchSource.SelectedValueChanged += delegate { ScheduleCarDispatchRefresh(); };
            comboBoxCarDispatchSource.TextChanged += delegate { ScheduleCarDispatchRefresh(); };

            Label filterLabel = new Label();
            filterLabel.Text = FormMain.GetLocalizedText("bcDispFilter", "Filter");
            filterLabel.AutoSize = true;
            filterLabel.Location = new Point(292, 10);

            textBoxCarDispatchFilter = new TextBox();
            textBoxCarDispatchFilter.Location = new Point(330, 6);
            textBoxCarDispatchFilter.Width = 150;
            textBoxCarDispatchFilter.TextChanged += delegate { ScheduleCarDispatchRefresh(); };

            if (carDispatchRefreshTimer == null)
            {
                carDispatchRefreshTimer = new System.Windows.Forms.Timer();
                carDispatchRefreshTimer.Interval = 180;
                carDispatchRefreshTimer.Tick += delegate
                {
                    carDispatchRefreshTimer.Stop();
                    RefreshCarDispatchPage();
                };
            }

            Button refresh = new Button();
            refresh.Text = FormMain.GetLocalizedText("bcDispRefresh", "Refresh");
            refresh.Location = new Point(488, 5);
            refresh.Width = 66;
            refresh.Click += delegate { FillCarDispatchMarketPage(); };

            filterRow.Controls.Add(sourceLabel);
            filterRow.Controls.Add(comboBoxCarDispatchSource);
            filterRow.Controls.Add(filterLabel);
            filterRow.Controls.Add(textBoxCarDispatchFilter);
            filterRow.Controls.Add(refresh);

            // ---- list ----
            // 复用客车的车库样式（同一 9 pt 字体、单线边框、原生表头与列对齐），
            // 只保留这张表自己的内容自适应列宽和整行提示。
            BusCarTableListView list = new BusCarTableListView();
            list.Name = "listViewCarDispatchJobs";
            list.Dock = DockStyle.Fill;
            list.ApplyBusGarageStyle();
            list.ShowItemToolTips = true;

            if (carDispatchTextWidths != null)
                carDispatchTextWidths.Clear();

            // column order follows the in-game dispatch card: what / from / to / how far /
            // which car / how long. Urgency is carried by the red row colour (and tooltip),
            // so it does not need a column of its own - the tab page is only 570 px wide
            // and the bilingual names are long.
            list.Columns.Add(FormMain.GetLocalizedText("bcDispColCargo", "Cargo"), 130);
            list.Columns.Add(FormMain.GetLocalizedText("bcDispColFrom", "From"), 150);
            list.Columns.Add(FormMain.GetLocalizedText("bcDispColTo", "To"), 150);
            list.Columns.Add(FormMain.GetLocalizedText("bcDispColDistance", "Distance"), 58);
            list.Columns.Add(FormMain.GetLocalizedText("bcDispColCar", "Vehicle"), 100);
            list.Columns.Add(FormMain.GetLocalizedText("bcDispColExpires", "Expires"), 58);

            // 列宽在句柄建立后按内容自适应（车库样式的单元格按列自身对齐，不再整表居中）。
            list.Resize += delegate { ApplyCarDispatchColumnWidths(); };
            list.HandleCreated += delegate { ApplyCarDispatchColumnWidths(); };

            listViewCarDispatchJobs = list;

            Panel listHost = new Panel();
            listHost.Dock = DockStyle.Fill;
            listHost.Padding = new Padding(6, 2, 6, 2);
            listHost.Controls.Add(list);

            Panel actionRow = new Panel();
            actionRow.Dock = DockStyle.Fill;
            actionRow.Padding = new Padding(6, 6, 6, 6);

            Button add = new Button();
            add.Text = FormMain.GetLocalizedText("bcDispAddCargo", "Add cargo");
            add.Location = new Point(6, 4);
            add.Width = 100;
            add.Click += delegate { AddCarDispatchJob(); };

            Button remove = new Button();
            remove.Text = FormMain.GetLocalizedText("bcDispRemoveSelected", "Delete selected");
            remove.Location = new Point(112, 4);
            remove.Width = 90;
            remove.Click += delegate { RemoveSelectedCarDispatchJob(); };

            Label summary = new Label();
            summary.AutoSize = true;
            summary.Location = new Point(212, 9);
            summary.Font = CreateBusBoldFont(9F);
            labelCarDispatchSummary = summary;

            actionRow.Controls.Add(add);
            actionRow.Controls.Add(remove);
            actionRow.Controls.Add(summary);

            layout.Controls.Add(filterRow, 0, 0);
            layout.Controls.Add(listHost, 0, 1);
            layout.Controls.Add(actionRow, 0, 2);

            page.Controls.Add(layout);
            page.ResumeLayout();
        }

        // ------------------------------------------------------------------
        // data
        // ------------------------------------------------------------------

        private CarJobService CarDispatchJobs()
        {
            if (SiiNunitData == null) return null;
            return new CarJobService(SiiNunitData);
        }

        /// <summary>
        /// Coalesces the refreshes triggered by typing: one rebuild 180 ms after the last
        /// keystroke instead of one per keystroke.
        /// </summary>
        private void ScheduleCarDispatchRefresh()
        {
            if (carDispatchRefreshTimer == null)
            {
                RefreshCarDispatchPage();
                return;
            }

            carDispatchRefreshTimer.Stop();
            carDispatchRefreshTimer.Start();
        }

        internal void FillCarDispatchMarketPage()
        {
            // 调度市场只属于 ATS 小车模式；ETS2 客车模式下 tabPageFreightMarket 是
            // 旅游任务页，绝不能在这里重建/覆盖它（否则会显示"存档里没有小车货物任务"）。
            if (GameType != "ATS") return;

            if (comboBoxCarDispatchSource == null || listViewCarDispatchJobs == null)
                BuildCarDispatchMarketPageControls();

            if (comboBoxCarDispatchSource == null || listViewCarDispatchJobs == null)
                return;

            if (carDispatchRefreshTimer != null)
                carDispatchRefreshTimer.Stop();

            // a reload must not keep rows parsed from the previous state of the savefile
            carDispatchRowCache = null;

            CarJobService service = CarDispatchJobs();

            if (service == null)
            {
                comboBoxCarDispatchSource.SetItems(new[] { new FuzzyItem("", FormMain.GetLocalizedText("bcDispAllSources", "All origins"), "all") });
                listViewCarDispatchJobs.Items.Clear();
                ((BusCarTableListView)listViewCarDispatchJobs).ResetTableMotion();

                if (labelCarDispatchSummary != null)
                    labelCarDispatchSummary.Text = FormMain.GetLocalizedText("bcDispNoSave", "Load an ATS car save first");

                return;
            }

            string previous = comboBoxCarDispatchSource.SelectedValue;

            List<FuzzyItem> items = new List<FuzzyItem>();
            items.Add(new FuzzyItem("", FormMain.GetLocalizedText("bcDispAllSources", "All origins"), "all"));

            // 「异常字段」: offers with cargo: null (车辆调运). They carry no cargo id, so the
            // table can only show the raw job id - some cargos likewise have no Chinese name.
            items.Add(new FuzzyItem(CarDispatchAnomalyFilter, FormMain.GetLocalizedText("bcDispAnomaly", "Anomalies"), "anomaly",
                "异常字段 无货物 cargo null 车辆调运 缺少中文 缺少英文 anomalies no cargo cargo null car jockey missing chinese missing english"));

            foreach (string point in service.Points())
                items.Add(new FuzzyItem(point, CarDispatchText.Point(point), point, CarDispatchText.SearchText(point)));

            comboBoxCarDispatchSource.SetItems(items, previous);
            RefreshCarDispatchPage();
        }

        private void RefreshCarDispatchPage()
        {
            ListView list = listViewCarDispatchJobs;
            if (list == null) return;

            CarJobService service = CarDispatchJobs();

            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                ((BusCarTableListView)list).ResetTableMotion();

                if (service == null)
                {
                    if (labelCarDispatchSummary != null)
                        labelCarDispatchSummary.Text = FormMain.GetLocalizedText("bcDispNoSave", "Load an ATS car save first");
                    return;
                }

                string sourceFilter = comboBoxCarDispatchSource == null ? "" : comboBoxCarDispatchSource.SelectedValue;
                string textFilter = textBoxCarDispatchFilter == null ? "" : textBoxCarDispatchFilter.Text.Trim();

                // 「异常字段」 is a pseudo point, not a savefile value: it selects the offers
                // whose cargo id is null (车辆调运 / Car Jockey). Part of the cargos have no
                // Chinese name in the ATS locale either, and those keep their raw cargo id.
                bool anomalyOnly = string.Equals(sourceFilter, CarDispatchAnomalyFilter, StringComparison.Ordinal);

                List<CarJobOfferRow> rows = carDispatchRowCache;

                if (rows == null)
                {
                    rows = service.Rows(false);
                    carDispatchRowCache = rows;
                }

                long gameTime = service.GameTime();
                int shown = 0;

                // longest remaining first inside each state, so the rows the player can still
                // take sit above the nearly-expired ones
                IEnumerable<CarJobOfferRow> ordered = rows
                    .OrderBy(r => r.IsExpired ? 1 : 0)
                    .ThenByDescending(r => r.Expiration);

                foreach (CarJobOfferRow row in ordered)
                {
                    if (anomalyOnly)
                    {
                        if (!CarDispatchText.IsAnomalousCargo(row))
                            continue;
                    }
                    else if (!string.IsNullOrEmpty(sourceFilter) &&
                             !string.Equals(row.Source, sourceFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (textFilter.Length > 0 && !CarDispatchText.Matches(row, textFilter))
                        continue;

                    ListViewItem item = new ListViewItem(CarDispatchText.CargoLabel(row));
                    item.SubItems.Add(CarDispatchText.Point(row.Source));
                    item.SubItems.Add(CarDispatchText.Point(row.Target));
                    item.SubItems.Add(row.DistanceKm.ToString(CultureInfo.InvariantCulture) + " km");
                    item.SubItems.Add(CarDispatchText.Car(row.Car));
                    item.SubItems.Add(CarDispatchText.Remaining(gameTime, row.Expiration));
                    item.ToolTipText = BuildCarDispatchTooltip(row, gameTime);
                    item.Tag = row;

                    if (row.IsExpired)
                        item.ForeColor = SystemColors.GrayText;
                    else if (row.Urgency > 0)
                        item.ForeColor = CarDispatchUrgentText;

                    list.Items.Add(item);
                    shown++;
                }

                if (shown == 0)
                {
                    ListViewItem empty = new ListViewItem(rows.Count == 0
                        ? FormMain.GetLocalizedText("bcDispNoOffers", "No car cargo offers in the save")
                        : FormMain.GetLocalizedText("bcDispNoMatch", "No offers match the filter"));
                    empty.SubItems.Add("--");
                    empty.SubItems.Add("--");
                    empty.SubItems.Add("--");
                    empty.SubItems.Add("--");
                    empty.SubItems.Add("--");
                    empty.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
                    list.Items.Add(empty);
                }

                if (labelCarDispatchSummary != null)
                {
                    int expired = rows.Count(r => r.IsExpired);
                    labelCarDispatchSummary.Text = string.Format(
                        FormMain.GetLocalizedText("bcDispSummary", "{0} offers / showing {1} · {2} free slots · {3} expired"),
                        rows.Count, shown, service.EmptySlotCount(), expired);
                }
            }
            catch (Exception ex)
            {
                IO_Utilities.ErrorLogWriter("Car dispatch | refresh failed: " + ex.Message);
            }
            finally
            {
                list.EndUpdate();
            }

            AutoSizeCarDispatchColumns();
        }

        // ------------------------------------------------------------------
        // table contents (look and painting: BusCarTableListView.ApplyBusGarageStyle)
        // ------------------------------------------------------------------

        private static string BuildCarDispatchTooltip(CarJobOfferRow _row, long _gameTime)
        {
            StringBuilder text = new StringBuilder();
            text.Append(FormMain.GetLocalizedText("bcDispTipCargo", "Cargo: ")).AppendLine(CarDispatchText.CargoLabel(_row));
            text.Append(FormMain.GetLocalizedText("bcDispTipCargoId", "Cargo id: ")).AppendLine(_row.Cargo);
            text.Append(FormMain.GetLocalizedText("bcDispTipJobId", "Job id: ")).AppendLine(_row.Job);
            text.Append(FormMain.GetLocalizedText("bcDispTipSource", "Origin: ")).AppendLine(CarDispatchText.Point(_row.Source));
            text.Append(FormMain.GetLocalizedText("bcDispTipTarget", "Destination: ")).AppendLine(CarDispatchText.Point(_row.Target));
            text.Append(FormMain.GetLocalizedText("bcDispTipDistance", "Distance: ")).Append(_row.DistanceKm.ToString(CultureInfo.InvariantCulture)).AppendLine(" km");

            text.Append(FormMain.GetLocalizedText("bcDispTipCar", "Vehicle: ")).Append(CarDispatchText.Car(_row.Car));
            if (!string.IsNullOrEmpty(_row.Car))
                text.Append("（").Append(_row.Car).Append("）");

            text.AppendLine();
            text.Append(FormMain.GetLocalizedText("bcDispTipExpires", "Expires: ")).AppendLine(CarDispatchText.Remaining(_gameTime, _row.Expiration));
            text.Append(FormMain.GetLocalizedText("bcDispTipUrgent", "Urgent: ")).Append(_row.Urgency > 0
                ? FormMain.GetLocalizedText("bcYes", "Yes")
                : FormMain.GetLocalizedText("bcNo", "No"));

            return text.ToString();
        }

        /// <summary>
        /// TextRenderer.MeasureText is by far the slowest part of a refresh and the same cell
        /// texts repeat on every keystroke, so the result is memoised per string (the font is
        /// fixed for the lifetime of the page). The column-level fitting is done by the caller
        /// <see cref="ApplyCarDispatchColumnWidths"/>.
        /// </summary>
        private int MeasureCarDispatchText(string _text, Font _font, TextFormatFlags _flags)
        {
            if (string.IsNullOrEmpty(_text))
                return 0;

            if (carDispatchTextWidths == null)
                carDispatchTextWidths = new Dictionary<string, int>(StringComparer.Ordinal);

            int width;

            if (carDispatchTextWidths.TryGetValue(_text, out width))
                return width;

            width = TextRenderer.MeasureText(_text, _font, Size.Empty, _flags).Width;

            carDispatchTextWidths[_text] = width;

            return width;
        }

        private void AutoSizeCarDispatchColumns()
        {
            ListView list = listViewCarDispatchJobs;
            if (list == null || list.Columns.Count == 0)
                return;

            const int cellPadding = 20;
            const int minimumWidth = 30;

            // the vehicle column is naturally short (paint suffix removed), so it does not
            // need the same ceiling as the bilingual cargo / route names
            int[] maximums = { 420, 420, 420, 100, 150, 152 };

            int columnCount = list.Columns.Count;
            int[] widths = new int[columnCount];
            HashSet<string>[] measured = new HashSet<string>[columnCount];

            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;

            for (int i = 0; i < columnCount; i++)
            {
                measured[i] = new HashSet<string>(StringComparer.Ordinal);

                string header = list.Columns[i].Text ?? "";
                widths[i] = MeasureCarDispatchText(header, list.Font, flags);
            }

            foreach (ListViewItem item in list.Items)
            {
                for (int i = 0; i < columnCount; i++)
                {
                    string text = i == 0
                        ? item.Text
                        : (i < item.SubItems.Count ? item.SubItems[i].Text : "");

                    if (string.IsNullOrEmpty(text) || !measured[i].Add(text))
                        continue;

                    int width = MeasureCarDispatchText(text, list.Font, flags);

                    if (width > widths[i])
                        widths[i] = width;
                }
            }

            for (int i = 0; i < columnCount; i++)
            {
                int width = Math.Max(minimumWidth, widths[i] + cellPadding);
                int ceiling = i < maximums.Length ? maximums[i] : 320;

                widths[i] = Math.Min(width, ceiling);
            }

            carDispatchNaturalWidths = widths;
            ApplyCarDispatchColumnWidths();
        }

        /// <summary>
        /// Fits the measured widths into the visible client area: 里程 / 车辆 / 到期 keep their
        /// measured width and the remaining space is split evenly between 货物 / 起点 / 终点,
        /// so the three long bilingual columns always match and the table never scrolls
        /// horizontally inside the ~570 pt wide dispatch tab.
        /// </summary>
        private void ApplyCarDispatchColumnWidths()
        {
            ListView list = listViewCarDispatchJobs;

            if (list == null || list.Columns.Count == 0 || carDispatchNaturalWidths == null)
                return;

            // ColumnHeader.TextAlign / Width go through ListView.SetColumnInfo, which throws
            // "无法设置 ColumnInfo" when the native control has no handle yet. Resize fires
            // during the initial layout, i.e. before the list is created, so the widths are
            // re-applied from HandleCreated instead.
            if (!list.IsHandleCreated || list.IsDisposed)
                return;

            int columnCount = list.Columns.Count;
            if (carDispatchNaturalWidths.Length != columnCount)
                return;

            int[] minimums = { 104, 104, 104, 54, 80, 92 };
            int[] widths = new int[columnCount];

            Array.Copy(carDispatchNaturalWidths, widths, columnCount);

            int available = list.ClientSize.Width - 4;

            if (list.Items.Count > 0)
                available -= SystemInformation.VerticalScrollBarWidth;

            if (available < 360)
                available = 360;

            // Mileage / vehicle / expiry keep their measured width; everything that is left is
            // split evenly between 货物 / 起点 / 终点. Without this the three long bilingual
            // columns ended up with different widths (136 px next to 198 px) because an even
            // subtraction from unequal natural widths is not an even result.
            int fixedTotal = 0;

            for (int i = 3; i < columnCount; i++)
            {
                int width = Math.Max(minimums[i], widths[i]);
                widths[i] = width;
                fixedTotal += width;
            }

            int textTotal = available - fixedTotal;
            int minimumTextTotal = minimums[0] + minimums[1] + minimums[2];

            if (textTotal < minimumTextTotal)
                textTotal = minimumTextTotal;

            const int maximumTextWidth = 340;

            int each = textTotal / 3;
            int remainder = textTotal - each * 3;

            for (int i = 0; i < 3; i++)
            {
                int width = each + (i < remainder ? 1 : 0);
                widths[i] = Math.Min(width, maximumTextWidth);
            }

            try
            {
                list.BeginUpdate();

                for (int i = 0; i < columnCount; i++)
                {
                    list.Columns[i].Width = widths[i];
                }
            }
            catch (InvalidOperationException)
            {
                // The native column collection is still being created (Resize can fire from
                // inside the ListView's own handle creation). Retry once on the message loop;
                // HandleCreated / the next resize also re-applies the widths.
                ScheduleCarDispatchWidthRetry(list);
            }
            finally
            {
                if (!list.IsDisposed)
                    list.EndUpdate();
            }
        }

        private void ScheduleCarDispatchWidthRetry(ListView _list)
        {
            if (carDispatchWidthRetryUsed || _list == null || _list.IsDisposed || !_list.IsHandleCreated)
                return;

            carDispatchWidthRetryUsed = true;

            try
            {
                _list.BeginInvoke((MethodInvoker)delegate { ApplyCarDispatchColumnWidths(); });
            }
            catch (InvalidOperationException)
            {
                // the handle disappeared between the check and the post; nothing to do
            }
        }

        // ------------------------------------------------------------------
        // actions
        // ------------------------------------------------------------------

        private void AddCarDispatchJob()
        {
            CarJobService service = CarDispatchJobs();

            if (service == null)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispNoSaveVersion", "Load an ATS 1.62 car save first."),
                                FormMain.GetLocalizedText("bcDispCaption", "Dispatch market"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (service.Points().Count == 0 || service.CargoJobs().Count == 0)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispNoReference", "The save has no car offers to copy from, so no new cargo offer can be generated."),
                                FormMain.GetLocalizedText("bcDispCaption", "Dispatch market"),
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (FormCarDispatchAdd dialog = new FormCarDispatchAdd(service))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                List<CarJobRequest> requests = dialog.Requests;
                int done = 0;
                List<string> errors = new List<string>();

                foreach (CarJobRequest request in requests)
                {
                    CarJobResult result = service.Generate(request);

                    if (result.Ok)
                    {
                        done++;
                        foreach (string warning in result.Warnings)
                            IO_Utilities.LogWriter("Car dispatch | " + result.Uid + " | " + warning);
                    }
                    else
                    {
                        errors.Add(result.Error);
                    }
                }

                // the offers just changed: drop the parsed rows before refreshing
                carDispatchRowCache = null;
                RefreshCarDispatchPage();

                string message = string.Format(FormMain.GetLocalizedText("bcDispWritten", "Wrote {0} of {1} cargo offers."), done, requests.Count);
                if (errors.Count > 0)
                    message += "\n\n" + FormMain.GetLocalizedText("bcDispFailuresHeader", "Failure reasons:") + "\n" + string.Join("\n", errors.ToArray());

                MessageBox.Show(message, FormMain.GetLocalizedText("bcDispResultCaption", "Job generation result"), MessageBoxButtons.OK,
                                errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }

        private void RemoveSelectedCarDispatchJob()
        {
            CarJobService service = CarDispatchJobs();
            if (service == null || listViewCarDispatchJobs == null) return;

            if (listViewCarDispatchJobs.SelectedItems.Count == 0)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispSelectRow", "Select a job in the list first."),
                                FormMain.GetLocalizedText("bcDispCaption", "Dispatch market"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            CarJobOfferRow row = listViewCarDispatchJobs.SelectedItems[0].Tag as CarJobOfferRow;
            if (row == null || string.IsNullOrEmpty(row.Uid)) return;

            if (MessageBox.Show(FormMain.GetLocalizedText("bcDispDeleteConfirm", "Delete this job? Its slot becomes free again and the game refills it on the next refresh."),
                                FormMain.GetLocalizedText("bcDispCaption", "Dispatch market"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (service.Clear(row.Uid))
            {
                carDispatchRowCache = null;
                RefreshCarDispatchPage();
            }
        }
    }

    // ------------------------------------------------------------------
    // presentation helpers
    // ------------------------------------------------------------------

    internal static class CarDispatchText
    {
        private static bool _namesLoaded;
        private static readonly Dictionary<string, string[]> _names =
            new Dictionary<string, string[]>(StringComparer.Ordinal);

        private static bool Chinese
        {
            get
            {
                FormMain form = UpdateStatusBarMessage.MainForm;
                string language = form != null && form.ProgSettingsV != null
                    ? form.ProgSettingsV.Language
                    : Thread.CurrentThread.CurrentUICulture.Name;

                return (language ?? "").StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// Loads lang\Default\car_dispatch_names.txt (type;id;en;zh_cn), an offline
        /// export of the ATS locale files.
        /// </summary>
        private static void EnsureNames()
        {
            if (_namesLoaded) return;
            _namesLoaded = true;

            string path = Path.Combine(Application.StartupPath, "lang", "Default", "car_dispatch_names.txt");

            if (!File.Exists(path))
                path = Path.Combine(Directory.GetCurrentDirectory(), "lang", "Default", "car_dispatch_names.txt");

            if (!File.Exists(path)) return;

            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string text = line.Trim();
                    if (text.Length == 0 || text.StartsWith("#")) continue;

                    string[] parts = text.Split(';');
                    if (parts.Length < 4) continue;

                    _names[parts[0] + ";" + parts[1]] = new[] { parts[2], parts[3] };
                }
            }
            catch (Exception ex)
            {
                IO_Utilities.ErrorLogWriter("Car dispatch | car_dispatch_names.txt: " + ex.Message);
            }
        }

        private static string NameEn(string _type, string _id, string _fallback)
        {
            EnsureNames();
            string[] pair;
            return _names.TryGetValue(_type + ";" + _id, out pair) && pair.Length > 0 && pair[0].Length > 0
                ? pair[0] : _fallback;
        }

        private static string NameZh(string _type, string _id)
        {
            EnsureNames();
            string[] pair;
            return _names.TryGetValue(_type + ";" + _id, out pair) && pair.Length > 1
                ? pair[1] : "";
        }

        /// <summary>Chinese mode: 中文（English）. English mode: English only.</summary>
        private static string Bilingual(string _en, string _zh)
        {
            if (Chinese)
            {
                if (string.IsNullOrEmpty(_zh)) return _en;
                if (string.IsNullOrEmpty(_en) || string.Equals(_zh, _en, StringComparison.Ordinal)) return _zh;
                return _zh + "（" + _en + "）";
            }

            return string.IsNullOrEmpty(_en) ? _zh : _en;
        }

        internal static string Point(string _point)
        {
            if (string.IsNullOrEmpty(_point) || _point == "null") return "--";

            string[] parts = _point.Split('.');
            string company = parts.Length > 1 ? string.Join(".", parts.Take(parts.Length - 1).ToArray()) : _point;
            string city = parts[parts.Length - 1];

            string companyEn = NameEn("company", company, Prettify(company));
            string companyZh = NameZh("company", company);
            string cityEn = NameEn("city", city, Prettify(city));
            string cityZh = NameZh("city", city);

            return Bilingual(companyEn, companyZh) + " · " + Bilingual(cityEn, cityZh);
        }

        /// <summary>Raw id + English + Chinese names, used by the fuzzy combos.</summary>
        internal static string SearchText(string _point)
        {
            if (string.IsNullOrEmpty(_point)) return "";

            string[] parts = _point.Split('.');
            string company = parts.Length > 1 ? string.Join(".", parts.Take(parts.Length - 1).ToArray()) : _point;
            string city = parts[parts.Length - 1];

            return _point + " " +
                   NameEn("company", company, Prettify(company)) + " " + NameZh("company", company) + " " +
                   NameEn("city", city, Prettify(city)) + " " + NameZh("city", city);
        }

        internal static string CompanyOf(string _point)
        {
            if (string.IsNullOrEmpty(_point)) return "";
            int dot = _point.LastIndexOf('.');
            return dot > 0 ? _point.Substring(0, dot) : _point;
        }

        internal static string Company(string _company)
        {
            if (string.IsNullOrEmpty(_company)) return "--";
            return Bilingual(NameEn("company", _company, Prettify(_company)), NameZh("company", _company));
        }

        internal static string CompanySearchText(string _company)
        {
            if (string.IsNullOrEmpty(_company)) return "";
            return _company + " " + NameEn("company", _company, Prettify(_company)) + " " + NameZh("company", _company);
        }

        internal static string City(string _city)
        {
            if (string.IsNullOrEmpty(_city)) return "--";
            return Bilingual(NameEn("city", _city, Prettify(_city)), NameZh("city", _city));
        }

        internal static string CitySearchText(string _city)
        {
            if (string.IsNullOrEmpty(_city)) return "";
            return _city + " " + NameEn("city", _city, Prettify(_city)) + " " + NameZh("city", _city);
        }

        internal static string CityCountry(string _city)
        {
            if (string.IsNullOrEmpty(_city)) return "";

            EnsureNames();
            string[] pair;
            return _names.TryGetValue("citycountry;" + _city, out pair) && pair.Length > 0 ? pair[0] : "";
        }

        internal static string CityOf(string _point)
        {
            if (string.IsNullOrEmpty(_point)) return "";
            int dot = _point.LastIndexOf('.');
            return dot >= 0 && dot + 1 < _point.Length ? _point.Substring(dot + 1) : _point;
        }

        /// <summary>
        /// Cargo display name for an id.
        ///
        /// Two gaps exist in the source data, both intentional:
        /// 1. Some <c>car_cargo.*</c> ids have no Chinese name in the ATS locale (and are
        ///    absent from <c>car_dispatch_names.txt</c>). They are shown with their raw id so
        ///    the row is never blank.
        /// 2. Car Jockey (车辆调运) offers store <c>cargo: null</c> - there is no cargo at all,
        ///    so no name (Chinese or English) exists; the caller falls back to the job id.
        /// </summary>
        internal static string Cargo(string _cargo)
        {
            if (string.IsNullOrEmpty(_cargo) || _cargo == "null") return "--";

            string id = _cargo.StartsWith("car_cargo.", StringComparison.Ordinal)
                ? _cargo.Substring("car_cargo.".Length) : _cargo;
            string full = "car_cargo." + id;

            string en = NameEn("cargo", full, "");
            string zh = NameZh("cargo", full);

            if (string.IsNullOrEmpty(zh) && !Chinese)
            {
                FormMain form = UpdateStatusBarMessage.MainForm;
                zh = Lookup(form == null ? null : form.CargoLngDict, id, "");
            }

            // no localized name for this cargo id: keep the id visible instead of a blank
            if (string.IsNullOrEmpty(en) && string.IsNullOrEmpty(zh))
                return _cargo;

            return Bilingual(en, zh);
        }

        /// <summary>
        /// Cargo cell for one offer. A jockey (车辆调运) offer carries cargo: null, so the
        /// original job id is shown rather than "--"; an unknown cargo id keeps its own id.
        /// </summary>
        internal static string CargoLabel(CarJobOfferRow _row)
        {
            string name = Cargo(_row.Cargo);

            if (name != "--")
                return name;

            if (!string.IsNullOrEmpty(_row.Cargo) && _row.Cargo != "null")
                return _row.Cargo;

            if (!string.IsNullOrEmpty(_row.Job) && _row.Job != "null")
                return _row.Job;

            return "--";
        }

        /// <summary>
        /// True when the offer has no cargo id at all (<c>cargo: null</c> / empty). Those are
        /// the Car Jockey (车辆调运) offers: the game itself has no cargo for them, so no
        /// Chinese name can exist. They are what the 「异常字段」 filter lists.
        /// </summary>
        internal static bool IsAnomalousCargo(CarJobOfferRow _row)
        {
            if (_row == null)
                return true;

            return string.IsNullOrEmpty(_row.Cargo) ||
                   string.Equals(_row.Cargo, "null", StringComparison.OrdinalIgnoreCase);
        }

        internal static string CargoSearchText(string _cargo)
        {
            if (string.IsNullOrEmpty(_cargo)) return "";

            string id = _cargo.StartsWith("car_cargo.", StringComparison.Ordinal)
                ? _cargo.Substring("car_cargo.".Length) : _cargo;
            string full = "car_cargo." + id;

            return _cargo + " " + NameEn("cargo", full, id) + " " + NameZh("cargo", full);
        }

        internal static string Car(string _car)
        {
            if (string.IsNullOrEmpty(_car) || _car == "null") return "--";

            string[] parts = _car.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            int keep = parts.Length;

            // drop the paint suffix (…_red / …_azure_gray / …_blue_brittany) so the vehicle
            // column stays narrow; the full id is still shown in the row tooltip
            while (keep > 1 && IsCarPaint(parts[keep - 1]))
                keep--;

            if (keep <= 0)
                return _car.Replace('_', ' ');

            string[] words = new string[keep];

            for (int i = 0; i < keep; i++)
                words[i] = parts[i].Length == 0
                    ? parts[i]
                    : char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);

            return string.Join(" ", words);
        }

        private static bool IsCarPaint(string _token)
        {
            switch ((_token ?? "").ToLowerInvariant())
            {
                case "white":
                case "black":
                case "silver":
                case "gray":
                case "grey":
                case "red":
                case "blue":
                case "green":
                case "yellow":
                case "orange":
                case "brown":
                case "gold":
                case "beige":
                case "azure":
                case "stone":
                case "brittany":
                case "chrome":
                case "purple":
                case "pink":
                    return true;
            }

            return false;
        }

        internal static string Country(string _code)
        {
            if (string.IsNullOrEmpty(_code)) return "--";

            string en = NameEn("country", _code, Prettify(_code));
            string zh = NameZh("country", _code);

            return Bilingual(en, zh);
        }

        internal static string CountrySearchText(string _code)
        {
            if (string.IsNullOrEmpty(_code)) return "";
            return _code + " " + NameEn("country", _code, Prettify(_code)) + " " + NameZh("country", _code);
        }

        internal static string Remaining(long _gameTime, long _expiration)
        {
            long minutes = _expiration - _gameTime;

            if (minutes <= 0) return FormMain.GetLocalizedText("bcDispExpired", "Expired");
            if (_expiration >= CarJobService.EmptyExpiration) return FormMain.GetLocalizedText("bcDispLongTerm", "Long-term");

            long days = minutes / 1440;
            long hours = (minutes % 1440) / 60;
            long mins = minutes % 60;

            // keep the minutes: offers expire within a few hundred minutes, so "3 小时" hid
            // the part that actually decides whether the job is still worth taking
            if (days > 0)
            {
                return hours > 0
                    ? string.Format(FormMain.GetLocalizedText("bcDispDaysHoursMins", "{0} days {1} h {2} min"), days, hours, mins)
                    : string.Format(FormMain.GetLocalizedText("bcDispDaysMins", "{0} days {1} min"), days, mins);
            }

            if (hours > 0)
            {
                return mins > 0
                    ? string.Format(FormMain.GetLocalizedText("bcDispHoursMins", "{0} h {1} min"), hours, mins)
                    : string.Format(FormMain.GetLocalizedText("bcDispHours", "{0} h"), hours);
            }

            return string.Format(FormMain.GetLocalizedText("bcDispMins", "{0} min"), mins);
        }

        /// <summary>Fuzzy match on raw ids, English and Chinese names.</summary>
        internal static bool Matches(CarJobOfferRow _row, string _filter)
        {
            if (_row == null || string.IsNullOrEmpty(_filter)) return true;

            string needle = _filter.Trim().ToLowerInvariant();

            return Hit(_row.Source, needle) || Hit(_row.Target, needle) ||
                   Hit(_row.Cargo, needle) || Hit(_row.Job, needle) ||
                   Hit(_row.Car, needle) ||
                   Hit(Point(_row.Source), needle) || Hit(Point(_row.Target), needle) ||
                   Hit(SearchText(_row.Source), needle) || Hit(SearchText(_row.Target), needle) ||
                   Hit(Cargo(_row.Cargo), needle) || Hit(CargoSearchText(_row.Cargo), needle) ||
                   Hit(Car(_row.Car), needle);
        }

        private static bool Hit(string _value, string _needle)
        {
            return !string.IsNullOrEmpty(_value) && _value.ToLowerInvariant().Contains(_needle);
        }

        internal static string Lookup(Dictionary<string, string> _dict, string _key, string _fallback)
        {
            string value;

            if (_dict != null && _dict.TryGetValue(_key, out value) && !string.IsNullOrWhiteSpace(value))
                return value;

            return _fallback;
        }

        private static string Prettify(string _value)
        {
            if (string.IsNullOrEmpty(_value)) return "";
            return string.Join(" ", _value.Replace('_', ' ').Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Length == 0 ? x : char.ToUpperInvariant(x[0]) + x.Substring(1)));
        }
    }

    /// <summary>One item shown by a <see cref="FuzzyCombo"/>.</summary>
    internal sealed class FuzzyItem
    {
        internal readonly string Value;
        internal readonly string Display;
        internal readonly string Alias;
        internal readonly string Extra;

        internal FuzzyItem(string _value, string _display, string _alias, string _extra = null)
        {
            Value = _value ?? "";
            Display = string.IsNullOrEmpty(_display) ? Value : _display;
            Alias = string.IsNullOrEmpty(_alias) ? Value : _alias;
            Extra = _extra ?? "";
        }

        internal bool Matches(string _query)
        {
            if (string.IsNullOrEmpty(_query)) return true;

            string q = _query.Trim().ToLowerInvariant();

            return Value.ToLowerInvariant().Contains(q) ||
                   Display.ToLowerInvariant().Contains(q) ||
                   Alias.ToLowerInvariant().Contains(q) ||
                   Extra.ToLowerInvariant().Contains(q);
        }

        public override string ToString()
        {
            return Display;
        }
    }

    /// <summary>
    /// ComboBox that accepts typed Chinese or English and filters / completes on
    /// both the localized display text and the raw savefile id.
    /// </summary>
    internal sealed class FuzzyCombo : ComboBox
    {
        private List<FuzzyItem> _all = new List<FuzzyItem>();
        private bool _busy;
        private bool _suppressPopupRefresh;
        private bool _filterScheduled;
        private string _pendingFilter;
        private int _dropDownItemCount;

        // Same translucent blue the dispatch table paints behind its selected row.
        private static readonly Color HighlightFill = Color.FromArgb(48, 0, 120, 215);
        private static readonly Color HighlightBorder = Color.FromArgb(130, 0, 120, 215);

        internal FuzzyCombo()
        {
            DropDownStyle = ComboBoxStyle.DropDown;

            // The dropdown list below already narrows on every keystroke, so the built-in
            // autocomplete is switched off: SuggestAppend kept overwriting what the user typed
            // with a whole entry ("el" became "18 Wheels · 埃尔多拉多（El Dorado）"), and that
            // rewritten text then filtered the list down to that single entry.
            AutoCompleteMode = AutoCompleteMode.None;
            AutoCompleteSource = AutoCompleteSource.None;

            // Owner-draw only affects the dropdown rows (the edit box is a native control), so
            // the highlight can use the table's translucent blue instead of the system's
            // saturated one.
            DrawMode = DrawMode.OwnerDrawFixed;
            SyncItemHeight();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            SyncItemHeight();
        }

        private void SyncItemHeight()
        {
            // DrawMode is still Normal while the base constructor runs; setting ItemHeight then
            // throws, so bail out until the constructor switched to OwnerDrawFixed.
            if (DrawMode == DrawMode.Normal)
                return;

            int height = TextRenderer.MeasureText("国Ag", Font).Height + 4;

            if (height > 4 && height != ItemHeight)
                ItemHeight = height;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            // WinForms sometimes reports index 0 for an empty list; guard both ends.
            if (e.Index < 0 || e.Index >= Items.Count)
                return;

            object entry = Items[e.Index];
            FuzzyItem item = entry as FuzzyItem;
            string text = item == null ? (entry == null ? "" : entry.ToString()) : item.Display;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (SolidBrush background = new SolidBrush(BackColor))
                e.Graphics.FillRectangle(background, e.Bounds);

            if (selected)
            {
                using (SolidBrush fill = new SolidBrush(HighlightFill))
                    e.Graphics.FillRectangle(fill, e.Bounds);

                using (Pen border = new Pen(HighlightBorder))
                    e.Graphics.DrawRectangle(border, e.Bounds.Left, e.Bounds.Top,
                        e.Bounds.Width - 1, e.Bounds.Height - 1);
            }

            Rectangle textBounds = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top,
                Math.Max(0, e.Bounds.Width - 8), e.Bounds.Height);

            TextRenderer.DrawText(e.Graphics, text, Font, textBounds, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        /// <summary>
        /// Widens the dropdown to fit the longest entry, so bilingual names such as
        /// 「机械备件（Spare Machine Parts）」 are not cut off in a 180 px box.
        /// Measuring hundreds of strings is far too slow to do on every keystroke, so this only
        /// runs when the candidate list changes.
        /// </summary>
        private void SyncDropDownWidth()
        {
            int widest = Width;

            foreach (FuzzyItem item in _all)
            {
                if (string.IsNullOrEmpty(item.Display))
                    continue;

                widest = Math.Max(widest,
                    TextRenderer.MeasureText(item.Display, Font).Width + 16);
            }

            DropDownWidth = Math.Max(Width, Math.Min(widest, 620));
        }

        internal new string SelectedValue
        {
            get
            {
                FuzzyItem item = SelectedItem as FuzzyItem;
                if (item != null) return item.Value;

                string typed = Text ?? "";
                foreach (FuzzyItem candidate in _all)
                {
                    if (string.Equals(candidate.Display, typed, StringComparison.Ordinal) ||
                        string.Equals(candidate.Alias, typed, StringComparison.Ordinal) ||
                        string.Equals(candidate.Value, typed, StringComparison.Ordinal))
                        return candidate.Value;
                }

                return "";
            }
            set
            {
                foreach (FuzzyItem item in Items)
                {
                    if (string.Equals(item.Value, value, StringComparison.Ordinal))
                    {
                        _busy = true;
                        SelectedItem = item;
                        _busy = false;
                        return;
                    }
                }

                foreach (FuzzyItem item in _all)
                {
                    if (string.Equals(item.Value, value, StringComparison.Ordinal))
                    {
                        Rebuild(value);
                        SelectedItem = item;
                        return;
                    }
                }

                SelectedIndex = -1;
                Text = "";
            }
        }

        internal void SetItems(IEnumerable<FuzzyItem> _items, string _keepValue = null)
        {
            _all = _items == null ? new List<FuzzyItem>() : _items.ToList();
            Rebuild(_keepValue);
        }

        internal void SelectItem(FuzzyItem _item)
        {
            if (_item == null)
                return;

            _busy = true;

            try
            {
                // ComboBox looks items up by reference, and the caller passes a freshly built
                // FuzzyItem, so SelectedItem = _item was silently ignored and the previous
                // selection (usually index 0) stayed. Resolve the instance by Value instead.
                FuzzyItem match = FindByValue(Items.Cast<FuzzyItem>(), _item.Value);

                if (match == null && FindByValue(_all, _item.Value) != null)
                {
                    // the entry is filtered out by the last typed text: restore the full list
                    Items.Clear();

                    foreach (FuzzyItem candidate in _all)
                        Items.Add(candidate);

                    match = FindByValue(Items.Cast<FuzzyItem>(), _item.Value);
                }

                if (match != null)
                    SelectedItem = match;
            }
            finally
            {
                _busy = false;
            }
        }

        private static FuzzyItem FindByValue(IEnumerable<FuzzyItem> _items, string _value)
        {
            foreach (FuzzyItem item in _items)
            {
                if (item != null && string.Equals(item.Value, _value, StringComparison.Ordinal))
                    return item;
            }

            return null;
        }

        /// <summary>
        /// Picks one entry of the complete list at random. Setting SelectedIndex straight from
        /// outside fires TextChanged, whose handler refilters Items and drops the selection
        /// again (that is why 随机生成货物 looked dead), so the pick is made with _busy set and
        /// the full list restored first.
        /// </summary>
        internal bool SelectRandom(Random _random)
        {
            if (_all.Count == 0)
                return false;

            _busy = true;

            try
            {
                if (Items.Count != _all.Count)
                {
                    Items.Clear();

                    foreach (FuzzyItem item in _all)
                        Items.Add(item);
                }

                if (Items.Count == 0)
                    return false;

                SelectedIndex = _random.Next(Items.Count);

                return SelectedItem != null;
            }
            finally
            {
                _busy = false;
            }
        }

        private void Rebuild(string _keepValue)
        {
            FillItems(_all);
            SyncDropDownWidth();

            if (!string.IsNullOrEmpty(_keepValue))
            {
                foreach (FuzzyItem item in Items)
                {
                    if (string.Equals(item.Value, _keepValue, StringComparison.Ordinal))
                    {
                        _busy = true;
                        SelectedItem = item;
                        _busy = false;
                        return;
                    }
                }
            }

            if (Items.Count > 0 && string.IsNullOrEmpty(Text))
            {
                _busy = true;
                SelectedIndex = 0;
                _busy = false;
            }
        }

        private void FillItems(IEnumerable<FuzzyItem> _items)
        {
            List<FuzzyItem> items = _items as List<FuzzyItem> ?? _items.ToList();

            _busy = true;

            try
            {
                // one native batch instead of one CB_ADDSTRING per entry plus a repaint each time
                BeginUpdate();

                try
                {
                    Items.Clear();

                    if (items.Count > 0)
                        Items.AddRange(items.ToArray());
                }
                finally
                {
                    EndUpdate();
                }
            }
            finally
            {
                _busy = false;
            }

            RefreshDropDownHeight();
        }

        /// <summary>
        /// The native popup keeps the height it was opened with, so clearing the text while the
        /// list is open left a one-row sliver holding hundreds of entries. WinForms only applies
        /// a new height when the popup opens, so it is reopened when the list grew.
        /// </summary>
        private void RefreshDropDownHeight()
        {
            // never reopen the popup while it is being opened (OnDropDown rebuilds the list)
            if (_suppressPopupRefresh || !DroppedDown || Items.Count <= _dropDownItemCount)
                return;

            _busy = true;

            try
            {
                DroppedDown = false;
                DroppedDown = true;

                _dropDownItemCount = Items.Count;
            }
            catch (InvalidOperationException)
            {
                // handle went away (the dialog is closing): nothing to redraw
            }
            finally
            {
                _busy = false;
            }
        }

        /// <summary>
        /// True when the edit box still shows the entry that is currently selected, i.e. the
        /// text was written by the combo itself and not typed by the user.
        /// </summary>
        private bool ShowsCurrentSelection()
        {
            FuzzyItem selected = SelectedItem as FuzzyItem;

            if (selected == null)
                return false;

            string text = Text ?? "";

            return string.Equals(text, selected.Display, StringComparison.Ordinal) ||
                   string.Equals(text, selected.Alias, StringComparison.Ordinal) ||
                   string.Equals(text, selected.Value, StringComparison.Ordinal);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);

            if (_busy)
                return;

            // Picking an entry copies its display text into the box. Filtering on that text used
            // to collapse the list to the single entry that had just been picked, so after the
            // text was cleared the dropdown still offered only the previous city - the 起点 box
            // looked stuck. Text that mirrors the current selection therefore leaves the list
            // untouched; only real typing narrows it.
            if (ShowsCurrentSelection())
                return;

            // Rebuilding Items *inside* the edit control's own change notification makes the
            // native edit re-sync its text and caret, which scrambled typed input ("denver"
            // ended up as "verned") and left ghosts behind on delete. The rebuild is posted to
            // the message loop instead, once the keystroke has been fully handled.
            ScheduleFilter(Text);
        }

        private void ScheduleFilter(string _typed)
        {
            _pendingFilter = _typed;

            if (_filterScheduled || !IsHandleCreated || IsDisposed)
                return;

            _filterScheduled = true;

            try
            {
                BeginInvoke(new MethodInvoker(RunScheduledFilter));
            }
            catch (InvalidOperationException)
            {
                // no message loop (control is being torn down): filter right away
                _filterScheduled = false;
                ApplyFilter(_pendingFilter);
            }
        }

        private void RunScheduledFilter()
        {
            _filterScheduled = false;

            string typed = _pendingFilter;

            if (typed == null || IsDisposed || !string.Equals(typed, Text, StringComparison.Ordinal))
                return;

            int caret = SelectionStart;
            int selection = SelectionLength;

            ApplyFilter(typed);

            // keep the caret where the user left it even if rebuilding the list moved it
            if (SelectionStart != caret || SelectionLength != selection)
            {
                int length = Text.Length;

                SelectionStart = Math.Min(caret, length);
                SelectionLength = Math.Min(selection, length - SelectionStart);
            }
        }

        /// <summary>
        /// Puts every candidate back as soon as an entry is picked out of a narrowed list, so
        /// reopening the dropdown - or clearing the box - immediately shows the other cities.
        /// </summary>
        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);

            // While the list is open the user is still browsing it (and moving with the arrow
            // keys fires this for every row); rebuilding Items there would fight the popup.
            // OnDropDown puts the full list back the next time the box is opened.
            if (_busy || SelectedIndex < 0 || DroppedDown || Items.Count == _all.Count)
                return;

            FuzzyItem selected = SelectedItem as FuzzyItem;

            if (selected != null)
                RestoreAllItemsKeepingSelection(selected.Value);
        }

        /// <summary>Reopening an unfiltered box must list everything, not the last filtered set.</summary>
        protected override void OnDropDown(EventArgs e)
        {
            FuzzyItem selected = SelectedItem as FuzzyItem;

            _suppressPopupRefresh = true;

            try
            {
                if (string.IsNullOrEmpty(Text) || ShowsCurrentSelection())
                    RestoreAllItemsKeepingSelection(selected == null ? null : selected.Value);
            }
            finally
            {
                _suppressPopupRefresh = false;
            }

            _dropDownItemCount = Items.Count;

            base.OnDropDown(e);
        }

        private void RestoreAllItemsKeepingSelection(string _keepValue)
        {
            if (Items.Count == _all.Count)
                return;

            _busy = true;

            try
            {
                BeginUpdate();

                try
                {
                    Items.Clear();

                    if (_all.Count > 0)
                        Items.AddRange(_all.ToArray());

                    // Items.Clear() dropped the selection (and the text with it); put the entry
                    // back so the box keeps showing what the user picked.
                    if (!string.IsNullOrEmpty(_keepValue))
                    {
                        foreach (FuzzyItem item in Items)
                        {
                            if (string.Equals(item.Value, _keepValue, StringComparison.Ordinal))
                            {
                                SelectedItem = item;
                                break;
                            }
                        }
                    }
                }
                finally
                {
                    EndUpdate();
                }
            }
            finally
            {
                _busy = false;
            }

            SyncDropDownWidth();
            RefreshDropDownHeight();
        }

        private void ApplyFilter(string _typed)
        {
            List<FuzzyItem> visible = _all.Where(x => x.Matches(_typed)).ToList();

            if (visible.Count == Items.Count)
            {
                bool same = true;

                for (int i = 0; i < visible.Count; i++)
                {
                    if (!ReferenceEquals(visible[i], Items[i])) { same = false; break; }
                }

                if (same)
                    return;
            }

            FillItems(visible);
        }
    }

    internal sealed class CarDispatchPendingJob
    {
        internal readonly CarJobRequest Request;
        internal readonly string Text;

        internal CarDispatchPendingJob(CarJobRequest _request, string _text)
        {
            Request = _request;
            Text = _text;
        }

        public override string ToString()
        {
            return Text;
        }
    }

    // ------------------------------------------------------------------
    // truck-style add dialog
    // ------------------------------------------------------------------

    internal sealed class FormCarDispatchAdd : Form
    {
        private readonly CarJobService _service;
        private readonly Dictionary<string, string> _cityCountries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // CityToCountry.csv is shared with ETS2. Its European codes must never classify an
        // ATS city (havre, MT was showing up as france), so they are rejected even when the
        // ATS-derived mapping is missing.
        private static readonly HashSet<string> Ets2CountryCodes =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "france", "germany", "italy", "spain", "portugal", "netherlands", "belgium",
                "luxembourg", "uk", "united_kingdom", "england", "scotland", "wales",
                "ireland", "denmark", "sweden", "norway", "finland", "poland", "czech",
                "slovakia", "hungary", "austria", "switzerland", "slovenia", "croatia",
                "romania", "bulgaria", "greece", "estonia", "latvia", "lithuania",
                "russia", "belarus", "turkey", "iceland", "serbia", "macedonia",
                "jordan", "lebanon", "israel"
            };
        private readonly List<CarDispatchPendingJob> _pending = new List<CarDispatchPendingJob>();

        private FuzzyCombo _filterCountry;
        private FuzzyCombo _filterCompany;
        private FuzzyCombo _sourceCity;
        private FuzzyCombo _sourceCompany;
        private FuzzyCombo _targetCity;
        private FuzzyCombo _targetCompany;
        private FuzzyCombo _cargo;

        private CheckBox _checkRandom;
        private CheckBox _checkFilterSource;
        private CheckBox _checkFilterTarget;
        private CheckBox _checkAllowExpired;
        private ListBox _pendingList;

        private bool _dialogBusy;
        private readonly Random _random = new Random();

        internal List<CarJobRequest> Requests { get; private set; }

        internal FormCarDispatchAdd(CarJobService _service)
        {
            this._service = _service;

            LoadCountries();
            BuildUi();
            LoadFilterLists();
            RefreshRouteLists();
            RefreshCargoList();
        }

        private void LoadCountries()
        {
            string path = Path.Combine(Application.StartupPath, "lang", "CityToCountry.csv");

            if (!File.Exists(path))
                path = Path.Combine(Directory.GetCurrentDirectory(), "lang", "CityToCountry.csv");

            if (!File.Exists(path)) return;

            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string text = line.Trim();
                    if (text.Length == 0 || text.StartsWith("[")) continue;

                    string[] parts = text.Split(';');
                    if (parts.Length < 2) continue;

                    if (!_cityCountries.ContainsKey(parts[0].Trim()))
                        _cityCountries[parts[0].Trim()] = parts[1].Trim();
                }
            }
            catch (Exception ex)
            {
                IO_Utilities.ErrorLogWriter("Car dispatch | CityToCountry.csv: " + ex.Message);
            }
        }

        private void BuildUi()
        {
            Text = FormMain.GetLocalizedText("bcDispAddTitle", "Add car cargo offers");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(620, 520);
            Font = SystemFonts.MessageBoxFont;

            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispFilter", "Filter"), 6, 27));
            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispCountry", "Country/Region"), 66, 6));
            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispCompany", "Company"), 258, 6));

            // captions for the two columns of the 起点 / 终点 rows: without them the two
            // identical-looking combos did not say which one is the city and which the company
            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispCity", "City"), 66, 44));
            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispCompany", "Company"), 258, 44));

            _filterCountry = new FuzzyCombo();
            _filterCountry.Location = new Point(66, 22);
            _filterCountry.Width = 180;
            _filterCountry.SelectedValueChanged += delegate { if (!_dialogBusy) RefreshRouteLists(); };

            _filterCompany = new FuzzyCombo();
            _filterCompany.Location = new Point(258, 22);
            _filterCompany.Width = 180;
            _filterCompany.SelectedValueChanged += delegate { if (!_dialogBusy) RefreshRouteLists(); };

            _checkRandom = MakeCheck(FormMain.GetLocalizedText("bcDispRandom", "Random"), 444, 24);
            _checkFilterSource = MakeCheck(FormMain.GetLocalizedText("bcDispFilterSource", "Filter origin"), 444, 58);
            _checkFilterTarget = MakeCheck(FormMain.GetLocalizedText("bcDispFilterTarget", "Filter destination"), 444, 86);

            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispOrigin", "Origin"), 6, 62));
            _sourceCity = new FuzzyCombo();
            _sourceCity.Location = new Point(66, 58);
            _sourceCity.Width = 180;

            _sourceCompany = new FuzzyCombo();
            _sourceCompany.Location = new Point(258, 58);
            _sourceCompany.Width = 180;
            _sourceCompany.SelectedValueChanged += delegate
            {
                if (!_dialogBusy && _checkRandom.Checked) PickRandomCargo();
            };

            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispDestination", "Destination"), 6, 90));
            _targetCity = new FuzzyCombo();
            _targetCity.Location = new Point(66, 86);
            _targetCity.Width = 180;

            _targetCompany = new FuzzyCombo();
            _targetCompany.Location = new Point(258, 86);
            _targetCompany.Width = 180;

            Controls.Add(MakeLabel(FormMain.GetLocalizedText("bcDispCargo", "Cargo"), 6, 118));
            _cargo = new FuzzyCombo();
            _cargo.Location = new Point(66, 114);
            _cargo.Width = 372;
            _cargo.DropDownHeight = 320;

            Controls.AddRange(new Control[]
            {
                _filterCountry, _filterCompany, _checkRandom, _checkFilterSource, _checkFilterTarget,
                _sourceCity, _sourceCompany, _targetCity, _targetCompany, _cargo
            });

            Button add = new Button();
            add.Text = FormMain.GetLocalizedText("bcDispAddToList", "Add job to list");
            add.Location = new Point(66, 146);
            add.Size = new Size(372, 28);
            add.Click += delegate { AddPending(); };

            Button random = new Button();
            random.Text = FormMain.GetLocalizedText("bcDispRandomize", "Randomize cargo");
            random.Location = new Point(444, 146);
            random.Size = new Size(150, 28);
            random.Click += delegate { RandomizeAll(); };

            Controls.Add(add);
            Controls.Add(random);

            _pendingList = new ListBox();
            _pendingList.Location = new Point(6, 182);
            _pendingList.Size = new Size(598, 258);
            _pendingList.ScrollAlwaysVisible = true;
            Controls.Add(_pendingList);

            _checkAllowExpired = MakeCheck(FormMain.GetLocalizedText("bcDispReuseExpired", "Reuse expired offers when no free slot"), 6, 452);
            Controls.Add(_checkAllowExpired);

            Button write = new Button();
            write.Text = FormMain.GetLocalizedText("bcDispWriteSave", "Write to save");
            write.Location = new Point(320, 448);
            write.Size = new Size(100, 28);
            write.Click += delegate { WritePending(); };

            Button clear = new Button();
            clear.Text = FormMain.GetLocalizedText("bcDispClearList", "Clear list");
            clear.Location = new Point(426, 448);
            clear.Size = new Size(90, 28);
            clear.Click += delegate { _pending.Clear(); _pendingList.Items.Clear(); };

            Button close = new Button();
            close.Text = FormMain.GetLocalizedText("bcDispClose", "Close");
            close.Location = new Point(522, 448);
            close.Size = new Size(82, 28);
            close.DialogResult = DialogResult.Cancel;

            Controls.Add(write);
            Controls.Add(clear);
            Controls.Add(close);

            AcceptButton = write;
            CancelButton = close;
        }

        private static Label MakeLabel(string _text, int _x, int _y)
        {
            Label label = new Label();
            label.Text = _text;
            label.AutoSize = true;
            label.Location = new Point(_x, _y);
            return label;
        }

        private static CheckBox MakeCheck(string _text, int _x, int _y)
        {
            CheckBox box = new CheckBox();
            box.Text = _text;
            box.AutoSize = true;
            box.Location = new Point(_x, _y);
            return box;
        }

        // ------------------------------------------------------------------
        // filter-driven lists
        // ------------------------------------------------------------------

        private List<string> Points()
        {
            return _service.Points();
        }

        private void LoadFilterLists()
        {
            List<FuzzyItem> countries = new List<FuzzyItem>();
            countries.Add(new FuzzyItem("", FormMain.GetLocalizedText("bcDispAll", "All"), "all"));

            HashSet<string> codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string point in Points())
            {
                string city = CarDispatchText.CityOf(point);
                string code = CountryCodeOf(city);
                if (!string.IsNullOrEmpty(code))
                    codes.Add(code);
            }

            foreach (string code in codes.OrderBy(x => CarDispatchText.Country(x), StringComparer.OrdinalIgnoreCase))
                countries.Add(new FuzzyItem(code, CarDispatchText.Country(code), code, CarDispatchText.CountrySearchText(code)));

            _filterCountry.SetItems(countries);

            List<FuzzyItem> companies = new List<FuzzyItem>();
            companies.Add(new FuzzyItem("", FormMain.GetLocalizedText("bcDispAll", "All"), "all"));

            foreach (string company in Points().Select(CarDispatchText.CompanyOf)
                         .Where(x => x.Length > 0).Distinct()
                         .OrderBy(x => CarDispatchText.Company(x), StringComparer.OrdinalIgnoreCase))
            {
                companies.Add(new FuzzyItem(company, CarDispatchText.Company(company), company,
                                            CarDispatchText.CompanySearchText(company)));
            }

            _filterCompany.SetItems(companies);
        }

        private string CountryCodeOf(string _city)
        {
            // The ATS def data (emitted as citycountry) is authoritative.
            string defCode = CarDispatchText.CityCountry(_city);
            if (!string.IsNullOrEmpty(defCode))
                return defCode;

            // Fallback for saves newer than the generated table: use the shared city table
            // only when it points at a non-European (i.e. North American) region.
            string code;
            if (_cityCountries.TryGetValue(_city, out code) &&
                !string.IsNullOrEmpty(code) &&
                !Ets2CountryCodes.Contains(code))
                return code;

            return "";
        }

        private bool InFilter(string _point)
        {
            string city = CarDispatchText.CityOf(_point);
            string company = CarDispatchText.CompanyOf(_point);

            string country = _filterCountry.SelectedValue;
            string filterCompany = _filterCompany.SelectedValue;

            if (!string.IsNullOrEmpty(country))
            {
                string code = CountryCodeOf(city);
                if (!string.Equals(code, country, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            if (!string.IsNullOrEmpty(filterCompany) &&
                !string.Equals(company, filterCompany, StringComparison.OrdinalIgnoreCase))
                return false;

            return true;
        }

        private List<FuzzyItem> CityItems(bool _source)
        {
            string sourceCity = _sourceCity.SelectedValue;
            string sourceCompany = _sourceCompany.SelectedValue;

            List<string> cities = Points().Where(InFilter)
                .Select(CarDispatchText.CityOf)
                .Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!_source)
            {
                if (_checkFilterSource.Checked && !string.IsNullOrEmpty(sourceCity))
                    cities.RemoveAll(x => string.Equals(x, sourceCity, StringComparison.OrdinalIgnoreCase));

                if (_checkFilterTarget.Checked && !string.IsNullOrEmpty(sourceCompany))
                    cities.RemoveAll(x => !Points().Any(p =>
                        string.Equals(CarDispatchText.CityOf(p), x, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(CarDispatchText.CompanyOf(p), sourceCompany, StringComparison.OrdinalIgnoreCase)));
            }

            return cities.OrderBy(x => CarDispatchText.City(x), StringComparer.OrdinalIgnoreCase)
                .Select(x => new FuzzyItem(x, CarDispatchText.City(x), x, CarDispatchText.CitySearchText(x)))
                .ToList();
        }

        private List<FuzzyItem> CompanyItems(bool _source, string _city)
        {
            if (string.IsNullOrEmpty(_city)) return new List<FuzzyItem>();

            string sourceCompany = _sourceCompany.SelectedValue;

            List<string> companies = Points().Where(InFilter)
                .Where(p => string.Equals(CarDispatchText.CityOf(p), _city, StringComparison.OrdinalIgnoreCase))
                .Select(CarDispatchText.CompanyOf)
                .Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!_source && _checkFilterTarget.Checked && !string.IsNullOrEmpty(sourceCompany))
                companies.RemoveAll(x => string.Equals(x, sourceCompany, StringComparison.OrdinalIgnoreCase));

            return companies.OrderBy(x => CarDispatchText.Company(x), StringComparer.OrdinalIgnoreCase)
                .Select(x => new FuzzyItem(x, CarDispatchText.Company(x), x,
                                           CarDispatchText.CompanySearchText(x)))
                .ToList();
        }

        private void RefreshRouteLists()
        {
            _dialogBusy = true;
            try
            {
                string oldSourceCity = _sourceCity.SelectedValue;
                string oldSourceCompany = _sourceCompany.SelectedValue;
                string oldTargetCity = _targetCity.SelectedValue;
                string oldTargetCompany = _targetCompany.SelectedValue;

                _sourceCity.SetItems(CityItems(true), oldSourceCity);
                _sourceCompany.SetItems(CompanyItems(true, _sourceCity.SelectedValue), oldSourceCompany);

                _targetCity.SetItems(CityItems(false), oldTargetCity);
                _targetCompany.SetItems(CompanyItems(false, _targetCity.SelectedValue), oldTargetCompany);
            }
            finally
            {
                _dialogBusy = false;
            }
        }

        private void RefreshCargoList()
        {
            List<FuzzyItem> items = new List<FuzzyItem>();

            foreach (CarCargoJob pair in _service.CargoJobs())
            {
                string value = pair.Cargo + "|" + pair.Job;
                string display = CarDispatchText.Cargo(pair.Cargo) + "  [" + pair.Job + "]";
                items.Add(new FuzzyItem(value, display, pair.Cargo,
                                        CarDispatchText.CargoSearchText(pair.Cargo)));
            }

            _cargo.SetItems(items);
        }

        // ------------------------------------------------------------------
        // pending jobs
        // ------------------------------------------------------------------

        private bool TryBuildRequest(out CarJobRequest _request)
        {
            _request = null;

            string sourceCity = _sourceCity.SelectedValue;
            string sourceCompany = _sourceCompany.SelectedValue;
            string targetCity = _targetCity.SelectedValue;
            string targetCompany = _targetCompany.SelectedValue;

            if (string.IsNullOrEmpty(sourceCity) || string.IsNullOrEmpty(sourceCompany) ||
                string.IsNullOrEmpty(targetCity) || string.IsNullOrEmpty(targetCompany))
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispPickRoute", "Select the complete origin and destination first."), Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            if (_cargo.SelectedItem == null)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispPickCargo", "Select a cargo first."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            FuzzyItem cargoItem = _cargo.SelectedItem as FuzzyItem;
            string[] pair = string.IsNullOrEmpty(cargoItem.Value) ? new string[0] : cargoItem.Value.Split('|');

            if (pair.Length < 2)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispCargoIncomplete", "The cargo definition is incomplete, select it again."), Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            List<string> cars = _service.Cars();
            string car = cars.Count > 0 ? cars[_random.Next(cars.Count)] : "";

            _request = new CarJobRequest();
            _request.Source = sourceCompany + "." + sourceCity;
            _request.Target = targetCompany + "." + targetCity;
            _request.Cargo = pair[0];
            _request.Job = pair[1];
            _request.Car = car;
            _request.Units = 1;
            _request.Urgency = 0;
            _request.DistanceKm = _service.ResolveDistanceKm(_request.Source, _request.Target);
            _request.ExpirationTime = _service.GameTime() + CarJobService.DefaultLifetimeMinutes;
            _request.AllowReuseExpired = _checkAllowExpired.Checked;

            string error = _service.Validate(_request);
            if (error != null)
            {
                MessageBox.Show(string.Format(FormMain.GetLocalizedText("bcDispCannotAdd", "Cannot add: {0}"), error), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void AddPending()
        {
            CarJobRequest request;
            if (!TryBuildRequest(out request)) return;

            string text = CarDispatchText.Cargo(request.Cargo) + "  " +
                          CarDispatchText.Point(request.Source) + " ▶ " +
                          CarDispatchText.Point(request.Target);

            _pending.Add(new CarDispatchPendingJob(request, text));
            _pendingList.Items.Add(_pending[_pending.Count - 1]);

            // like the truck market: the destination becomes the next source
            _dialogBusy = true;
            _sourceCity.SelectedValue = _targetCity.SelectedValue;
            _sourceCompany.SelectedValue = _targetCompany.SelectedValue;
            _dialogBusy = false;

            RefreshRouteLists();
        }

        private void PickRandomCargo()
        {
            _cargo.SelectRandom(_random);
        }

        private void RandomizeAll()
        {
            RefreshRouteLists();

            List<FuzzyItem> sources = CityItems(true);

            if (sources.Count == 0)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispNoSourceCities",
                                    "No origin city is available under the current filter. Set “Country/Region” or “Company” back to “All” and then randomize again."),
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Random random = _random;

            _dialogBusy = true;

            try
            {
                _sourceCity.SelectItem(sources[random.Next(sources.Count)]);

                // the company list belongs to the city, so rebuild it before picking one
                List<FuzzyItem> sourceCompanies = CompanyItems(true, _sourceCity.SelectedValue);

                if (sourceCompanies.Count > 0)
                {
                    FuzzyItem company = sourceCompanies[random.Next(sourceCompanies.Count)];
                    _sourceCompany.SetItems(sourceCompanies, company.Value);
                }

                // never pick the same city as both ends when there is an alternative
                List<FuzzyItem> targets = CityItems(false)
                    .Where(x => !string.Equals(x.Value, _sourceCity.SelectedValue,
                                               StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (targets.Count == 0)
                    targets = CityItems(false);

                if (targets.Count > 0)
                {
                    _targetCity.SelectItem(targets[random.Next(targets.Count)]);

                    List<FuzzyItem> targetCompanies = CompanyItems(false, _targetCity.SelectedValue);

                    if (targetCompanies.Count > 0)
                    {
                        FuzzyItem company = targetCompanies[random.Next(targetCompanies.Count)];
                        _targetCompany.SetItems(targetCompanies, company.Value);
                    }
                }
            }
            finally
            {
                _dialogBusy = false;
            }

            // rebuild the full cargo list (it may still be filtered by an old typed text)
            // before picking one of its entries
            RefreshCargoList();
            PickRandomCargo();
        }

        private void WritePending()
        {
            if (_pending.Count == 0)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcDispAddFirst", "Add the job to the list first."), Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int free = _service.EmptySlotCount();
            if (free < _pending.Count && !_checkAllowExpired.Checked)
            {
                MessageBox.Show(string.Format(FormMain.GetLocalizedText("bcDispNotEnoughSlots",
                                    "Only {0} free slots are left, which is not enough for {1} jobs. Reduce the number of jobs or tick “Reuse expired offers when no free slot”."),
                                free, _pending.Count),
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Requests = _pending.Select(x => x.Request).ToList();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
