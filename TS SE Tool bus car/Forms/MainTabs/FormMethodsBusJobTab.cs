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
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
using TS_SE_Tool.Save.Jobs;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    /// <summary>
    /// 旅游任务 (tourist) and 合约任务 (contract) tabs.
    ///
    /// Both read and write <c>bus_stop.lines_offer[]</c> -&gt; <c>line_offer_data</c>
    /// through <see cref="BusJobService"/>. The pages are built in code because the
    /// designer pages were repurposed from the truck market tabs and cleared at
    /// runtime in bus mode.
    ///
    /// Names are shown through <see cref="FormMain.CitiesLngDict"/>
    /// (lang\&lt;lang&gt;\cities_translate.txt, generated from the game locale).
    /// A stop without a dictionary entry falls back to its raw savefile id, so a
    /// new DLC never produces an empty cell.
    /// </summary>
    public partial class FormMain
    {
        private const string BusTouristTabKind = BusJobService.KindTourist;
        private const string BusContractTabKind = BusJobService.KindRegular;

        /// <summary>线路列（起点 ▶ 终点）在任务表里的下标，只有它会随可见宽度伸缩。</summary>
        private const int BusJobRouteColumn = 1;

        private ComboBox comboBoxBusTouristCity;
        private ComboBox comboBoxBusContractCity;

        private ListView listViewBusTouristJobs;
        private ListView listViewBusContractJobs;

        private Label labelBusTouristSummary;
        private Label labelBusContractSummary;

        // 用户拖动过列标题分隔线后，列宽由用户说了算：后续 Resize / 刷新
        // 不再强行把「路线」列撑满，否则刚拖好的列宽会被立刻覆盖，表现为拖不动。
        private bool busTouristColumnsUserSized;
        private bool busContractColumnsUserSized;
        private bool busJobColumnWidthChanging;

        // ------------------------------------------------------------------
        // localization
        // ------------------------------------------------------------------

        /// <summary>
        /// "city.berlin" -&gt; 柏林, "viewpoints.deberlin" -&gt; 柏林市中心.
        /// Anything the dictionary does not know keeps its savefile id.
        /// </summary>
        internal static string LocalizeStopRepr(string _repr)
        {
            if (string.IsNullOrEmpty(_repr)) return "";

            string key;

            if (_repr.StartsWith("viewpoints.", StringComparison.Ordinal))
                key = _repr;                                        // dictionary keeps the whole id
            else if (_repr.StartsWith("city.", StringComparison.Ordinal))
                key = _repr.Substring("city.".Length);              // dictionary keys are bare city ids
            else
                key = _repr;

            string value;

            if (CitiesLngDict != null &&
                CitiesLngDict.TryGetValue(key, out value) &&
                !string.IsNullOrWhiteSpace(value))
                return value;

            return JobOfferRow.ShortName(_repr);
        }

        /// <summary>"bus_stop.city.berlin" -&gt; "柏林 (berlin)"</summary>
        internal static string LocalizeStopName(string _stopName)
        {
            string repr = JobOfferRow.ReprOf(_stopName);
            string localized = LocalizeStopRepr(repr);
            string raw = JobOfferRow.ShortName(repr);

            if (localized == raw) return raw;

            return localized + " (" + raw + ")";
        }

        // --------------------------------------------------------------
        // in-game market row formatting
        //
        // The savefile only stores the market offer itself (bus_stop.lines_offer[]
        // -> line_offer_data); the reward is computed by the game at runtime, so it
        // is reproduced here. The two constants match the live 1.62 profile exactly
        // (reward = (sum of leg km + base) * rate; every sample row matched euro-for-euro,
        // and the game prints the rate as "€15.00 / km").
        // --------------------------------------------------------------
        private const long BusRewardPerKm = 15;   // the "€15.00 / km" the game shows
        private const long BusRewardBaseKm = 40;  // fixed extra km folded into the payout
        private const long BusStageMinutes = 15;  // def: bus_economy_data.sii offer_additional_time_stage_m

        private static long BusReward(JobOfferRow _row)
        {
            return (_row.TotalKm + BusRewardBaseKm) * BusRewardPerKm;
        }

        /// <summary>Route exactly like the game: contract "起点 ▶ 终点"; tourist "起点 ◀▶ 观景点".</summary>
        private static string BusRouteText(JobOfferRow _row, bool _tourist)
        {
            if (_row == null || _row.Targets.Count == 0) return FormMain.GetLocalizedText("bcJobEmptySlot", "(empty slot)");

            string source = LocalizeStopRepr(JobOfferRow.ReprOf(_row.Source));

            if (_tourist)
                return source + " ◀▶ " + LocalizeStopRepr(_row.Targets[0]);

            return source + " ▶ " + LocalizeStopRepr(_row.Targets[_row.Targets.Count - 1]);
        }

        /// <summary>Minutes-of-day -> "HH:MM".</summary>
        private static string ClockText(long _minuteOfDay)
        {
            long m = ((_minuteOfDay % 1440) + 1440) % 1440;
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }

        /// <summary>
        /// Arrival time the way the game shows it (verified against a live 1.62 save):
        ///   contract - arrival at the final destination = departure + all leg times
        ///              + 15 min per extra stage (offer_additional_time_stage_m)
        ///   tourist  - arrival at the viewpoint = departure + the first leg only
        /// "+1" marks a time that rolls past midnight.
        /// </summary>
        private static string BusArrivalText(JobOfferRow _row, bool _tourist)
        {
            long arrive;

            if (_tourist)
                arrive = _row.DepartureMinuteOfDay + _row.FirstLegMinutes;
            else
                arrive = _row.DepartureMinuteOfDay + _row.TotalDrivingMinutes + _row.TotalFerryMinutes
                       + BusStageMinutes * Math.Max(0, _row.Targets.Count - 1);

            return ClockText(arrive) + (arrive >= 1440 ? " +1" : "");
        }

        private static string BusRewardText(JobOfferRow _row)
        {
            return "€" + BusReward(_row).ToString("N0");
        }

        private static string BusRewardPerKmText()
        {
            return "€" + BusRewardPerKm + ".00";
        }

        /// <summary>
        /// A contract offer can carry several intermediate stops but the list's 路线 column only
        /// shows 起点 ▶ 终点; the 停靠 column gives the stop count (the game hides them behind
        /// "Number of Stops"). Activating a contract row opens the full stop list in a small window.
        /// </summary>
        private static void ShowBusRouteDetail(ListView _list)
        {
            if (_list == null || _list.SelectedItems.Count == 0) return;

            JobOfferRow row = _list.SelectedItems[0].Tag as JobOfferRow;
            if (row == null || row.Targets.Count == 0) return;

            List<string> stops = new List<string>();
            stops.Add(LocalizeStopRepr(JobOfferRow.ReprOf(row.Source)));
            foreach (string t in row.Targets)
                stops.Add(LocalizeStopRepr(t));

            using (Form dialog = new Form())
            {
                dialog.Text = FormMain.GetLocalizedText("bcJobWaypoints", "Waypoints");
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MinimizeBox = false;
                dialog.MaximizeBox = false;
                dialog.ShowInTaskbar = false;
                dialog.ClientSize = new Size(360, 300);
                dialog.Font = SystemFonts.MessageBoxFont;

                ListBox box = new ListBox();
                box.Dock = DockStyle.Fill;
                box.IntegralHeight = false;
                box.Font = SystemFonts.MessageBoxFont;

                for (int i = 0; i < stops.Count; i++)
                    box.Items.Add((i + 1) + ". " + stops[i]);

                Panel host = new Panel();
                host.Dock = DockStyle.Fill;
                host.Padding = new Padding(12, 12, 12, 8);
                host.Controls.Add(box);

                Button close = new Button();
                close.Text = FormMain.GetLocalizedText("bcJobClose", "Close");
                close.DialogResult = DialogResult.OK;
                close.Dock = DockStyle.Bottom;
                close.Height = 30;

                dialog.Controls.Add(host);
                dialog.Controls.Add(close);
                dialog.AcceptButton = close;
                dialog.CancelButton = close;

                dialog.ShowDialog(_list.FindForm());
            }
        }

        /// <summary>Full stop chain, e.g. "布尔诺 ▶ 布拉格 ▶ 德累斯顿 ▶ 柏林".</summary>
        private static string RouteChainText(JobOfferRow _row)
        {
            List<string> parts = new List<string>();
            parts.Add(LocalizeStopRepr(JobOfferRow.ReprOf(_row.Source)));

            foreach (string t in _row.Targets)
                parts.Add(LocalizeStopRepr(t));

            return string.Join(" ▶ ", parts.ToArray());
        }

        /// <summary>Body of the FormMain.GetLocalizedText("bcJobResultTitle", "Job generation result") message: the fields that were written.</summary>
        private static string BusJobResultText(JobOfferRow _row, List<string> _warnings)
        {
            List<string> lines = new List<string>();
            lines.Add(FormMain.GetLocalizedText("bcJobSuccessHeader", "Job generated successfully. The following fields were added:"));
            lines.Add("");

            if (_row != null)
            {
                bool isTourist = string.Equals(_row.Kind, BusJobService.KindTourist, StringComparison.Ordinal);

                lines.Add(FormMain.GetLocalizedText("bcJobFieldType", "Type: ") + (isTourist ? FormMain.GetLocalizedText("bcJobKindTourist", "Tourist") : FormMain.GetLocalizedText("bcJobKindContract", "Contract")));
                lines.Add(FormMain.GetLocalizedText("bcJobFieldSource", "Source stop: ") + LocalizeStopRepr(JobOfferRow.ReprOf(_row.Source)));
                lines.Add((isTourist ? FormMain.GetLocalizedText("bcJobFieldViewpoint", "Viewpoint: ") : FormMain.GetLocalizedText("bcJobFieldWaypoints", "Waypoints: ")) +
                          (isTourist ? BusRouteText(_row, true) : RouteChainText(_row)));
                lines.Add(FormMain.GetLocalizedText("bcJobFieldStops", "Stops: ") + (isTourist ? "-" : (_row.Targets.Count + 1).ToString()));
                lines.Add(FormMain.GetLocalizedText("bcJobFieldDeparture", "Departure: ") + ClockText(_row.DepartureMinuteOfDay));
                lines.Add(FormMain.GetLocalizedText("bcJobFieldArrival", "Arrival: ") + BusArrivalText(_row, isTourist));
                lines.Add(FormMain.GetLocalizedText("bcJobFieldReward", "Reward: ") + BusRewardText(_row) + "  (" + BusRewardPerKmText() + "/km)");
                lines.Add(FormMain.GetLocalizedText("bcJobFieldVehicle", "Bus: ") + _row.Vehicle);
            }

            if (_warnings != null && _warnings.Count > 0)
            {
                lines.Add("");
                lines.Add(FormMain.GetLocalizedText("bcJobFieldTips", "Notes:"));
                foreach (string w in _warnings)
                    lines.Add("· " + w);
            }

            return string.Join(Environment.NewLine, lines.ToArray());
        }

        /// <summary>White magnifier on a transparent background (drawn, no image asset).</summary>
        private static Control MakeSearchButton()
        {
            return new MagnifierButton();
        }

        /// <summary>Borderless transparent square that paints a white magnifier.</summary>
        private sealed class MagnifierButton : Control
        {
            internal MagnifierButton()
            {
                Width = 28;
                Height = 26;
                TabStop = false;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.SupportsTransparentBackColor |
                         ControlStyles.UserPaint |
                         ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.ResizeRedraw, true);
                BackColor = Color.Transparent;
            }

            protected override void OnPaint(PaintEventArgs _e)
            {
                _e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Color.White, 2f))
                {
                    _e.Graphics.DrawEllipse(pen, 6f, 5f, 11f, 11f);
                    _e.Graphics.DrawLine(pen, 15.5f, 14.5f, 21f, 20f);
                }
            }
        }

        /// <summary>Matches the english savefile id ("berlin") or the chinese label ("柏林").</summary>
        private static bool BusStopMatches(BusStopItem _item, string _query)
        {
            if (_item == null) return false;

            string q = _query == null ? "" : _query.Trim();
            if (q.Length == 0) return true;

            if (_item.StopName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;   // english / id
            if (_item.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true; // chinese label

            return false;
        }

        /// <summary>
        /// Popup search box shown under the magnifier: filters the 起点站 list live and selects
        /// the picked city. Every page owns its own combo, so the selection always lands on the
        /// page the magnifier belongs to (旅游任务 vs 合约任务).
        /// </summary>
        private void ShowBusCitySearch(ComboBox _city, Control _anchor, string _kind)
        {
            if (_city == null) return;

            Form popup = new Form();
            popup.FormBorderStyle = FormBorderStyle.FixedSingle;
            popup.StartPosition = FormStartPosition.Manual;
            popup.ShowInTaskbar = false;
            popup.MinimizeBox = false;
            popup.MaximizeBox = false;
            popup.ClientSize = new Size(280, 230);
            popup.Font = SystemFonts.MessageBoxFont;
            popup.Text = FormMain.GetLocalizedText("bcJobSearchCity", "Search city");

            popup.Location = _anchor.PointToScreen(new Point(0, _anchor.Height + 2));

            TextBox query = new TextBox();
            query.Dock = DockStyle.Top;

            ListBox results = new ListBox();
            results.Dock = DockStyle.Fill;
            results.IntegralHeight = false;

            Action refill = delegate
            {
                results.BeginUpdate();
                results.Items.Clear();

                foreach (object entry in _city.Items)
                {
                    BusStopItem stop = entry as BusStopItem;
                    if (BusStopMatches(stop, query.Text))
                        results.Items.Add(stop);
                }

                results.EndUpdate();
            };

            Action commit = delegate
            {
                BusStopItem picked = results.SelectedItem as BusStopItem;
                if (picked == null) return;

                _city.SelectedItem = picked;
                popup.Close();
                RefreshBusJobPage(_kind);
            };

            query.TextChanged += delegate { refill(); };

            results.Click += delegate { commit(); };
            results.KeyDown += delegate (object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; commit(); }
            };

            query.KeyDown += delegate (object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Down && results.Items.Count > 0)
                {
                    e.SuppressKeyPress = true;
                    results.SelectedIndex = 0;
                    results.Focus();
                }
                else if (e.KeyCode == Keys.Enter && results.Items.Count > 0)
                {
                    e.SuppressKeyPress = true;
                    results.SelectedIndex = 0;
                    commit();
                }
            };

            // Deactivate closes the popup; the flag avoids an early close while Show() settles.
            bool ready = false;
            popup.Shown += delegate { ready = true; query.Focus(); };
            popup.Deactivate += delegate { if (ready) popup.Close(); };

            popup.Controls.Add(results);
            popup.Controls.Add(query);
            popup.Show(_anchor.FindForm());

            refill();
        }

        /// <summary>ComboBox entry: shows the localized name, carries the savefile name.</summary>
        private sealed class BusStopItem
        {
            internal readonly string StopName;

            internal BusStopItem(string _stopName)
            {
                StopName = _stopName;
            }

            public override string ToString()
            {
                return LocalizeStopName(StopName);
            }
        }

        // ------------------------------------------------------------------
        // build
        // ------------------------------------------------------------------

        internal void BuildBusJobMarketPages()
        {
            // Idempotent: every return to ETS2 mode calls this again, so both coach market
            // pages are rebuilt from scratch on the same TabPages.
            try
            {
                BuildBusJobMarketPage(tabPageFreightMarket, BusTouristTabKind);
                BuildBusJobMarketPage(tabPageCargoMarket, BusContractTabKind);

                // a language switch rebuilds the pages, so re-apply the loaded savefile
                if (SiiNunitData != null)
                    FillBusJobMarketPages();
            }
            catch (Exception ex)
            {
                IO_Utilities.ErrorLogWriter("Bus jobs | page build failed: " + ex.Message);
            }
        }

        private void BuildBusJobMarketPage(TabPage _page, string _kind)
        {
            if (_page == null) return;

            bool tourist = _kind == BusTouristTabKind;

            _page.SuspendLayout();
            // Wipe the stock designer content before building the real page. The host pages still
            // carry legacy "Work In Progress" placeholder labels from the truck designer
            // (labelWorkInProgressCargoMarket on the cargo page, labelWorkInProgressConvoyTools on
            // the convoy page); clearing / removing those pages is what keeps them off screen now
            // that every tab has real content.
            _page.Controls.Clear();

            // 两个宿主页来自卡车设计器、内边距不同（货运 3 / 货物 0），统一为 0 才能让
            // 两张表落在同一位置。
            _page.Padding = new Padding(0);
            _page.AutoScroll = false;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            // 单列若不写列样式会按内容 AutoSize，两页宽度就会不一致，这里用百分比列宽。
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));

            // ---- filter row ----
            Panel filterRow = new Panel();
            filterRow.Dock = DockStyle.Fill;
            filterRow.Padding = new Padding(6, 6, 6, 0);

            Label caption = new Label();
            caption.Text = FormMain.GetLocalizedText("bcJobSourceStop", "Source stop");
            caption.AutoSize = true;
            caption.Location = new Point(6, 10);

            // Measured, not fixed: "Source stop" / 起点站 differ a lot in width, and a fixed
            // 62px offset put the combo box on top of the caption, cutting the city name.
            int cityLeft = Math.Max(62, TextRenderer.MeasureText(caption.Text, caption.Font).Width + 14);

            ComboBox city = new ComboBox();
            city.DropDownStyle = ComboBoxStyle.DropDownList;
            city.Location = new Point(cityLeft, 6);
            city.Width = Math.Max(120, 362 - cityLeft);
            city.Name = tourist ? "comboBoxBusTouristCity" : "comboBoxBusContractCity";

            Button refresh = new Button();
            refresh.Text = FormMain.GetLocalizedText("bcJobRefresh", "Refresh");
            refresh.Location = new Point(370, 5);
            refresh.Width = 70;
            refresh.Click += delegate { RefreshBusJobPage(_kind); };

            // grey magnifier: search the 起点站 city list by english or chinese name
            Control search = MakeSearchButton();
            search.Location = new Point(446, 4);
            search.Click += delegate { ShowBusCitySearch(city, search, _kind); };

            filterRow.Controls.Add(caption);
            filterRow.Controls.Add(city);
            filterRow.Controls.Add(refresh);
            filterRow.Controls.Add(search);

            // ---- list ----
            // 旅游任务 / 合约任务复用客车的车库样式：同一字体、单线边框、原生表头与列对齐，
            // 不再为这两张表单独设置外观。
            BusCarTableListView list = new BusCarTableListView();
            list.Dock = DockStyle.Fill;
            list.ApplyBusGarageStyle();
            // columns: 类型 | 路线（起点 ▶ 终点）| 停靠 | 出发 | 到达 | 报酬 | €/km
            // (mirrors the in-game 旅游任务 / 合约任务 market rows; 停靠 is the stop count
            //  including the source and shows "-" for tourist offers)
            list.Columns.Add(FormMain.GetLocalizedText("bcJobColType", "Type"), 44);
            list.Columns.Add(FormMain.GetLocalizedText("bcJobColRoute", "Route"), 254);
            list.Columns.Add(FormMain.GetLocalizedText("bcJobColStops", "Stops"), 40, HorizontalAlignment.Right);
            list.Columns.Add(FormMain.GetLocalizedText("bcJobColDeparture", "Departure"), 50, HorizontalAlignment.Center);
            list.Columns.Add(FormMain.GetLocalizedText("bcJobColArrival", "Arrival"), 74, HorizontalAlignment.Center);
            list.Columns.Add(FormMain.GetLocalizedText("bcJobColReward", "Reward"), 74, HorizontalAlignment.Right);
            list.Columns.Add("€/km", 54, HorizontalAlignment.Right);
            list.Name = tourist ? "listViewBusTouristJobs" : "listViewBusContractJobs";

            // 「路线」列初次布局随宽度伸缩；用户拖动过列宽后改为用户优先，后续 Resize/刷新不再覆盖。
            if (tourist) busTouristColumnsUserSized = false;
            else busContractColumnsUserSized = false;

            list.ColumnWidthChanged += delegate
            {
                if (busJobColumnWidthChanging) return;   // 程序自动伸缩，不算用户拖动
                if (tourist) busTouristColumnsUserSized = true;
                else busContractColumnsUserSized = true;
            };

            list.Resize += delegate
            {
                if (tourist ? !busTouristColumnsUserSized : !busContractColumnsUserSized)
                    FitBusJobColumns(list);
            };
            list.HandleCreated += delegate
            {
                if (tourist ? !busTouristColumnsUserSized : !busContractColumnsUserSized)
                    FitBusJobColumns(list);
            };

            // a contract row carries hidden intermediate stops; activating it shows them.
            // tourist offers are always out-and-back, so the row already says it all.
            if (!tourist)
                list.ItemActivate += delegate { ShowBusRouteDetail(list); };

            Panel listHost = new Panel();
            listHost.Dock = DockStyle.Fill;
            listHost.Padding = new Padding(6, 2, 6, 2);
            listHost.Controls.Add(list);

            // ---- action row ----
            Panel actionRow = new Panel();
            actionRow.Dock = DockStyle.Fill;
            actionRow.Padding = new Padding(6, 6, 6, 6);

            Button add = new Button();
            add.Text = tourist ? FormMain.GetLocalizedText("bcJobAddTourist", "Add tourist job") : FormMain.GetLocalizedText("bcJobAddContract", "Add contract job");
            add.Location = new Point(6, 4);
            add.Width = 130;
            add.Click += delegate { AddBusJob(_kind); };

            Button remove = new Button();
            remove.Text = FormMain.GetLocalizedText("bcJobRemoveSelected", "Remove selected");
            remove.Location = new Point(142, 4);
            remove.Width = 90;
            remove.Click += delegate { RemoveSelectedBusJob(_kind); };

            Label summary = new Label();
            summary.Text = "";
            summary.AutoSize = true;
            summary.Location = new Point(242, 9);
            summary.Name = tourist ? "labelBusTouristSummary" : "labelBusContractSummary";

            actionRow.Controls.Add(add);
            actionRow.Controls.Add(remove);
            actionRow.Controls.Add(summary);

            layout.Controls.Add(filterRow, 0, 0);
            layout.Controls.Add(listHost, 0, 1);
            layout.Controls.Add(actionRow, 0, 2);

            _page.Controls.Add(layout);

            if (tourist)
            {
                comboBoxBusTouristCity = city;
                listViewBusTouristJobs = list;
                labelBusTouristSummary = summary;
            }
            else
            {
                comboBoxBusContractCity = city;
                listViewBusContractJobs = list;
                labelBusContractSummary = summary;
            }

            city.SelectedIndexChanged += delegate { RefreshBusJobPage(_kind); };

            _page.ResumeLayout();
        }

        /// <summary>「路线」列撑满剩余宽度，其余六列固定，整表无横向滚动条。</summary>
        private void FitBusJobColumns(ListView _list)
        {
            if (_list == null || _list.IsDisposed || !_list.IsHandleCreated || _list.Columns.Count < 7)
                return;

            int fixedWidth = 0;

            for (int i = 0; i < _list.Columns.Count; i++)
            {
                if (i == BusJobRouteColumn)
                    continue;

                fixedWidth += _list.Columns[i].Width;
            }

            int available = _list.ClientSize.Width - fixedWidth - 4;

            if (available < 160)
                available = 160;

            // 忽略这次程序自动伸缩触发的 ColumnWidthChanged，只有用户拖动才算数。
            busJobColumnWidthChanging = true;
            try
            {
                _list.Columns[BusJobRouteColumn].Width = available;
            }
            catch (InvalidOperationException)
            {
                // 原生列集合还没建好（Resize 可能在句柄创建过程中触发），
                // HandleCreated 与下一次 Resize 会再校正一次。
            }
            finally
            {
                busJobColumnWidthChanging = false;
            }
        }

        // ------------------------------------------------------------------
        // data
        // ------------------------------------------------------------------

        private BusJobService BusJobs()
        {
            if (SiiNunitData == null) return null;
            return new BusJobService(SiiNunitData);
        }

        /// <summary>Fills both pages - called from PopulateFormControls after a save loads.</summary>
        internal void FillBusJobMarketPages()
        {
            // 旅游 / 合约任务只属于 ETS2 客车模式；ATS 小车模式下 tabPageFreightMarket
            // 是调度市场页，不能在这里填充，否则会覆盖调度市场。
            if (GameType == "ATS") return;

            try
            {
                FillBusJobCityList(BusTouristTabKind);
                FillBusJobCityList(BusContractTabKind);

                RefreshBusJobPage(BusTouristTabKind);
                RefreshBusJobPage(BusContractTabKind);
            }
            catch (Exception ex)
            {
                IO_Utilities.ErrorLogWriter("Bus jobs | refresh failed: " + ex.Message);
            }
        }

        private void FillBusJobCityList(string _kind)
        {
            ComboBox city = _kind == BusTouristTabKind ? comboBoxBusTouristCity : comboBoxBusContractCity;
            if (city == null) return;

            BusJobService service = BusJobs();
            if (service == null)
            {
                city.Items.Clear();
                return;
            }

            string previous = SelectedStopName(city);

            city.BeginUpdate();
            try
            {
                city.Items.Clear();

                foreach (string name in service.StopNames(true))
                    city.Items.Add(new BusStopItem(name));

                int index = -1;

                if (previous != null)
                {
                    for (int i = 0; i < city.Items.Count; i++)
                    {
                        BusStopItem item = city.Items[i] as BusStopItem;
                        if (item != null && item.StopName == previous) { index = i; break; }
                    }
                }

                if (index >= 0)
                    city.SelectedIndex = index;
                else if (city.Items.Count > 0)
                    city.SelectedIndex = 0;
            }
            finally
            {
                city.EndUpdate();
            }
        }

        private static string SelectedStopName(ComboBox _city)
        {
            if (_city == null) return null;

            BusStopItem item = _city.SelectedItem as BusStopItem;
            return item == null ? null : item.StopName;
        }

        private void RefreshBusJobPage(string _kind)
        {
            bool tourist = _kind == BusTouristTabKind;

            ComboBox city = tourist ? comboBoxBusTouristCity : comboBoxBusContractCity;
            ListView list = tourist ? listViewBusTouristJobs : listViewBusContractJobs;
            Label summary = tourist ? labelBusTouristSummary : labelBusContractSummary;

            if (city == null || list == null) return;

            BusJobService service = BusJobs();

            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                ((BusCarTableListView)list).ResetTableMotion();

                string stopName = SelectedStopName(city);

                if (service == null || stopName == null)
                {
                    if (summary != null) summary.Text = FormMain.GetLocalizedText("bcJobLoadSaveFirst", "Load a bus save first");
                    return;
                }

                List<JobOfferRow> rows = service.Rows(stopName, _kind, false);

                foreach (JobOfferRow row in rows)
                {
                    ListViewItem item = new ListViewItem(tourist ? FormMain.GetLocalizedText("bcJobKindTourist", "Tourist") : FormMain.GetLocalizedText("bcJobKindContract", "Contract"));
                    item.SubItems.Add(BusRouteText(row, tourist));
                    item.SubItems.Add(tourist ? "-" : (row.Targets.Count + 1).ToString());
                    item.SubItems.Add(ClockText(row.DepartureMinuteOfDay));
                    item.SubItems.Add(BusArrivalText(row, tourist));
                    item.SubItems.Add(BusRewardText(row));
                    item.SubItems.Add(BusRewardPerKmText());
                    item.Tag = row;
                    if (row.IsExpired) item.ForeColor = SystemColors.GrayText;
                    list.Items.Add(item);
                }

                if (summary != null)
                {
                    int expired = rows.Count(r => r.IsExpired);
                    summary.Text = string.Format(FormMain.GetLocalizedText("bcJobSummary", "{0} jobs{1}"), rows.Count, expired > 0 ? string.Format(FormMain.GetLocalizedText("bcJobSummaryExpired", ", {0} expired"), expired) : "");
                }
            }
            catch (Exception ex)
            {
                IO_Utilities.ErrorLogWriter("Bus jobs | refresh page failed: " + ex.Message);
            }
            finally
            {
                list.EndUpdate();
                // 行数变化会带来/收回竖向滚动条，可见宽度随之改变，这里再收一次列宽；
                // 用户已手动拖动过列宽时保持原样，避免把刚拖好的宽度覆盖掉。
                if (!(tourist ? busTouristColumnsUserSized : busContractColumnsUserSized))
                    FitBusJobColumns(list);
            }
        }

        private static string FormatRemaining(long _gameTime, long _expiration)
        {
            long minutes = _expiration - _gameTime;
            if (minutes <= 0) return FormMain.GetLocalizedText("bcJobExpired", "Expired");

            if (minutes >= 1440) return string.Format(FormMain.GetLocalizedText("bcJobDays", "{0} days"), minutes / 1440);
            return string.Format(FormMain.GetLocalizedText("bcJobHours", "{0} hours"), minutes / 60);
        }

        private string SelectedBusJobUid(string _kind)
        {
            bool tourist = _kind == BusTouristTabKind;
            ListView list = tourist ? listViewBusTouristJobs : listViewBusContractJobs;

            if (list == null || list.SelectedItems.Count == 0) return null;

            JobOfferRow row = list.SelectedItems[0].Tag as JobOfferRow;
            return row == null ? null : row.Uid;
        }

        // ------------------------------------------------------------------
        // actions
        // ------------------------------------------------------------------

        private void AddBusJob(string _kind)
        {
            BusJobService service = BusJobs();

            if (service == null)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcJobErrNoSave", "Load an ETS2 1.62 bus save first."), FormMain.GetLocalizedText("bcJobDialogTitle", "Tourist / contract jobs"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool tourist = _kind == BusTouristTabKind;

            ComboBox city = tourist ? comboBoxBusTouristCity : comboBoxBusContractCity;
            string stopName = SelectedStopName(city);

            if (stopName == null)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcJobErrNoSource", "Select a source stop first."), FormMain.GetLocalizedText("bcJobDialogTitle", "Tourist / contract jobs"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (FormBusJobAdd dialog = new FormBusJobAdd(service, stopName, _kind))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                BusJobRequest request = dialog.Request;
                BusJobResult result = service.Generate(request);

                if (!result.Ok)
                {
                    MessageBox.Show(FormMain.GetLocalizedText("bcJobErrGenerateFailed", "Generation failed: ") + result.Error, FormMain.GetLocalizedText("bcJobDialogTitle", "Tourist / contract jobs"),
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (result.Warnings.Count > 0)
                    IO_Utilities.LogWriter("Bus jobs | " + result.Uid + " | " +
                                           string.Join(" ; ", result.Warnings.ToArray()));

                RefreshBusJobPage(_kind);

                MessageBox.Show(BusJobResultText(result.Row, result.Warnings),
                                FormMain.GetLocalizedText("bcJobResultTitle", "Job generation result"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void RemoveSelectedBusJob(string _kind)
        {
            BusJobService service = BusJobs();
            if (service == null) return;

            string uid = SelectedBusJobUid(_kind);
            if (uid == null)
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcJobErrNoSelection", "Select a job in the list first."), FormMain.GetLocalizedText("bcJobDialogTitle", "Tourist / contract jobs"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(FormMain.GetLocalizedText("bcJobConfirmDelete", "Delete this job? The slot becomes empty and the game refills it on the next refresh."),
                                FormMain.GetLocalizedText("bcJobDialogTitle", "Tourist / contract jobs"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            service.Clear(uid);
            RefreshBusJobPage(_kind);
        }
    }

    /// <summary>
    /// Minimal route composer for one bus offer. Tourist mode only asks for a
    /// viewpoint (the return leg is added automatically); contract mode builds a
    /// 1..9 stop route from the city list.
    ///
    /// The mileage shown here is the tool's own estimate (exact legs seen in the
    /// savefile first, then a shortest path over the city graph). The game keeps
    /// its own route length and may display a different number.
    /// </summary>
    internal sealed class FormBusJobAdd : Form
    {
        private readonly BusJobService _service;
        private readonly string _stopName;
        private readonly string _kind;
        private readonly bool _tourist;

        private ComboBox _comboBoxPick;
        private ListBox _listBoxRoute;
        private CheckBox _checkLongLife;
        private Label _labelDistance;

        internal BusJobRequest Request { get; private set; }

        internal FormBusJobAdd(BusJobService _service, string _stopName, string _kind)
        {
            this._service = _service;
            this._stopName = _stopName;
            this._kind = _kind;
            this._tourist = _kind == BusJobService.KindTourist;

            BuildUi();

            UpdateDistancePreview();
        }

        private void BuildUi()
        {
            Text = _tourist ? FormMain.GetLocalizedText("bcJobAddTourist", "Add tourist job") : FormMain.GetLocalizedText("bcJobAddContract", "Add contract job");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(500, 336);
            Font = SystemFonts.MessageBoxFont;

            Label sourceLabel = new Label();
            sourceLabel.Text = FormMain.GetLocalizedText("bcJobFieldSource", "Source stop: ") + FormMain.LocalizeStopName(_stopName);
            sourceLabel.AutoSize = true;
            sourceLabel.Location = new Point(12, 12);

            Label pickLabel = new Label();
            pickLabel.Text = _tourist ? FormMain.GetLocalizedText("bcJobViewpoint", "Viewpoint") : FormMain.GetLocalizedText("bcJobDestination", "Destination");
            pickLabel.AutoSize = true;
            pickLabel.Location = new Point(12, 44);

            _comboBoxPick = new ComboBox();
            _comboBoxPick.DropDownStyle = ComboBoxStyle.DropDownList;
            // The label is language dependent ("Destination" is much wider than 目的地), so the
            // picker starts after the measured label instead of at a hard coded 76 px - that
            // overlap hid the first letters of the label and of the city name.
            int pickLeft = Math.Max(76, pickLabel.Right + 8);

            _comboBoxPick.Location = new Point(pickLeft, 40);
            _comboBoxPick.Width = 406 - pickLeft;
            _comboBoxPick.SelectedIndexChanged += delegate { UpdateDistancePreview(); };

            foreach (string name in _tourist ? _service.StopNames(false) : _service.StopNames(true))
            {
                string repr = JobOfferRow.ReprOf(name);
                if (!_tourist && repr == JobOfferRow.ReprOf(_stopName)) continue;
                _comboBoxPick.Items.Add(new RouteItem(repr));
            }

            if (_comboBoxPick.Items.Count > 0) _comboBoxPick.SelectedIndex = 0;

            Button addButton = new Button();
            addButton.Text = FormMain.GetLocalizedText("bcJobAdd", "Add");
            addButton.Location = new Point(414, 39);
            addButton.Width = 66;
            addButton.Click += delegate { AddToRoute(); };

            _listBoxRoute = new ListBox();
            _listBoxRoute.Location = new Point(pickLeft, 74);
            _listBoxRoute.Size = new Size(406 - pickLeft, 140);

            Button removeButton = new Button();
            removeButton.Text = FormMain.GetLocalizedText("bcJobRemoveLast", "Remove last");
            removeButton.Location = new Point(414, 74);
            removeButton.Width = 66;
            removeButton.Height = 26;
            removeButton.Click += delegate
            {
                if (_listBoxRoute.Items.Count > 0)
                    _listBoxRoute.Items.RemoveAt(_listBoxRoute.Items.Count - 1);
                UpdateDistancePreview();
            };

            Button clearButton = new Button();
            clearButton.Text = FormMain.GetLocalizedText("bcJobClear", "Clear");
            clearButton.Location = new Point(414, 106);
            clearButton.Width = 66;
            clearButton.Height = 26;
            clearButton.Click += delegate { _listBoxRoute.Items.Clear(); UpdateDistancePreview(); };

            _labelDistance = new Label();
            _labelDistance.Location = new Point(76, 220);
            _labelDistance.Size = new Size(404, 34);
            _labelDistance.Text = "";

            // [change] no mileage input box: the service always resolves each leg by itself
            //          (savefile leg -> city graph -> 300 km fallback). The 里程/提示 labels are
            //          gone with it - the estimate shown above is what actually gets written.
            _checkLongLife = new CheckBox();
            _checkLongLife.Text = FormMain.GetLocalizedText("bcJobLongLife", "Long-lived (so the game does not refresh it away)");
            _checkLongLife.AutoSize = true;
            _checkLongLife.Checked = true;
            _checkLongLife.Location = new Point(12, 262);

            Button okButton = new Button();
            okButton.Text = FormMain.GetLocalizedText("bcJobGenerate", "Generate");
            okButton.DialogResult = DialogResult.OK;
            okButton.Location = new Point(336, 300);
            okButton.Width = 72;
            okButton.Click += delegate { BuildRequest(); };

            Button cancelButton = new Button();
            cancelButton.Text = FormMain.GetLocalizedText("bcJobCancel", "Cancel");
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.Location = new Point(414, 300);
            cancelButton.Width = 66;

            AcceptButton = okButton;
            CancelButton = cancelButton;

            Controls.Add(sourceLabel);
            Controls.Add(pickLabel);
            Controls.Add(_comboBoxPick);
            Controls.Add(addButton);
            Controls.Add(_listBoxRoute);
            Controls.Add(removeButton);
            Controls.Add(clearButton);
            Controls.Add(_labelDistance);
            Controls.Add(_checkLongLife);
            Controls.Add(okButton);
            Controls.Add(cancelButton);

            if (_tourist)
            {
                _listBoxRoute.Enabled = false;
                addButton.Enabled = false;
                removeButton.Enabled = false;
                clearButton.Enabled = false;
            }

            FormClosing += delegate (object sender, FormClosingEventArgs e)
            {
                if (DialogResult != DialogResult.OK) return;

                if (BuildRequest()) return;

                e.Cancel = true;
            };
        }

        private void AddToRoute()
        {
            RouteItem item = _comboBoxPick.SelectedItem as RouteItem;
            if (item == null) return;

            if (_listBoxRoute.Items.Contains(item))
            {
                MessageBox.Show(FormMain.GetLocalizedText("bcJobErrDuplicateStop", "This stop is already on the route."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_listBoxRoute.Items.Count >= BusJobService.MaxTargets)
            {
                MessageBox.Show(string.Format(FormMain.GetLocalizedText("bcJobErrTooManyStops", "A route takes at most {0} destinations (10 stops including the final one)."), BusJobService.MaxTargets),
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _listBoxRoute.Items.Add(item);
            UpdateDistancePreview();
        }

        private List<string> CurrentRoute()
        {
            List<string> route = new List<string>();

            if (_tourist)
            {
                RouteItem pick = _comboBoxPick.SelectedItem as RouteItem;
                if (pick == null) return route;

                route.Add(pick.Repr);
                route.Add(JobOfferRow.ReprOf(_stopName));
                return route;
            }

            foreach (object entry in _listBoxRoute.Items)
            {
                RouteItem item = entry as RouteItem;
                if (item != null) route.Add(item.Repr);
            }

            return route;
        }

        /// <summary>Shows what the tool would write, leg by leg.</summary>
        private void UpdateDistancePreview()
        {
            if (_labelDistance == null) return;

            List<string> route = CurrentRoute();

            if (route.Count == 0)
            {
                _labelDistance.Text = FormMain.GetLocalizedText("bcJobNoDestination", "No destination selected yet.");
                _labelDistance.ForeColor = SystemColors.GrayText;
                return;
            }

            string previous = JobOfferRow.ReprOf(_stopName);
            long total = 0;
            int unknown = 0;
            List<string> legs = new List<string>();

            foreach (string target in route)
            {
                long km = _service.ResolveDistanceKm(previous, target);

                if (km > 0) { total += km; legs.Add(km.ToString()); }
                else { unknown++; legs.Add("?"); }

                previous = target;
            }

            string text = FormMain.GetLocalizedText("bcJobEstimatePrefix", "Estimated distance: ") + string.Join(" + ", legs.ToArray()) + " = " + total + " km";

            if (unknown > 0)
                text += string.Format(FormMain.GetLocalizedText("bcJobEstimateUnknown", " ({0} legs cannot be estimated and are counted as 300 km)"), unknown);

            _labelDistance.Text = text;
            _labelDistance.ForeColor = unknown > 0 ? Color.Firebrick : SystemColors.ControlText;
        }

        private bool BuildRequest()
        {
            BusJobRequest request = new BusJobRequest();
            request.StopName = _stopName;
            request.Kind = _kind;
            request.LifetimeMinutes = _checkLongLife.Checked ? 100000 : 1800;

            request.Targets.AddRange(CurrentRoute());

            if (request.Targets.Count == 0)
            {
                MessageBox.Show(_tourist ? FormMain.GetLocalizedText("bcJobErrSelectViewpoint", "Select a viewpoint.") : FormMain.GetLocalizedText("bcJobErrAddDestination", "Add at least one destination."),
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            string error = _service.Validate(request);
            if (error != null)
            {
                MessageBox.Show(error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // [change] mileage is always resolved inside the service (savefile leg -> city graph
            //          -> 300 km fallback); nothing is taken from the UI any more.
            Request = request;
            return true;
        }

        /// <summary>ComboBox/ListBox entry that shows the localized name.</summary>
        private sealed class RouteItem
        {
            internal readonly string Repr;

            internal RouteItem(string _repr)
            {
                Repr = _repr;
            }

            public override string ToString()
            {
                return FormMain.LocalizeStopRepr(Repr);
            }

            public override bool Equals(object _other)
            {
                RouteItem item = _other as RouteItem;
                return item != null && item.Repr == Repr;
            }

            public override int GetHashCode()
            {
                return Repr.GetHashCode();
            }
        }
    }
}
