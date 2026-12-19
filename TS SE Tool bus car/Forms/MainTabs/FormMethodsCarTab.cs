/*
   TS SE Tool Bus Car 0.1.0.0 / car (ATS passenger car) mode

   The ATS "small car" game mode (1.62) has no skills and no experience points: the
   game rates a driver from the transport records in economy.car_job_log. This file
   owns everything that differs from the bus page:

     - profile tab: transport-record list + rating summary (replaces skills / level)
     - car page: owned cars and the car lent by the running job
     - repair vehicle (existing truck widgets) and repair cargo (player_car_job)

   The transport list is read-only by default. "尝试编辑" unlocks a row editor only
   after an explicit risk confirmation; edits go straight into the raw
   car_job_log_entry fields.

   The car blocks (player_car_job, car_job_log_entry) stay Unidentified on purpose:
   editing their raw lines keeps the round-trip guarantee for every unknown field.
*/
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    public partial class FormMain
    {
#region state

        private GroupBox groupBoxCarRecords;
        private ListView listViewCarRecords;
        private TableLayoutPanel tableLayoutPanelCarRecordsLayout;
        private Label labelCarRecordsSummary;
        private Label labelCarRecordsBonus;
        private Label labelCarRecordsHint;
        private Button buttonCarRecordsEdit;
        private Button buttonCarRecordsDistanceUnit;
        private Font carRecordFont;
        private Font carRecordStarFont;
        private int carRecordStarColumnIndex = -1;
        private int carRecordDistanceColumnIndex = -1;

        // 运输记录列表的里程单位，独立于全局单位设置。
        private const string CarRecordDistanceUnitMiles = "mi";
        private const string CarRecordDistanceUnitKilometres = "km";
        private string carRecordDistanceUnit = CarRecordDistanceUnitMiles;

        // Column positions of the transport-record list. The star and distance columns are
        // tracked by index (not by header text) so a localised header cannot break them.
        private const int CarRecordStarsColumn = 0;
        private const int CarRecordDistanceColumn = 5;


        private bool carRecordEditMode;

        private const string CarRecordsGroupKey = "bcCarRecGroup";

        // 快递员评级 is the average rating_lvl of the newest 25 transports; the perfect-delivery
        // counter (完美运输纪录) is kept over the whole log instead.
        private const int CarRatingWindow = 25;
        private const string CarLoadButtonTooltipKey = "bcCarLoadSaveTooltip";

        // The list is dense: 7.5 pt at 96 dpi is the base size. The real DPI is applied when the
        // list is built and CarRecordFontSafetyPx (2..4 px) is added on top, so a scaled ListView
        // row never clips the glyph box.
        private const float CarRecordBaseFontPoints = 7.5F;
        private const int CarRecordFontSafetyPx = 3;

        private const string CarRecordFullStar = "★";
        private const string CarRecordEmptyStar = "☆";

        /// <summary>
        /// ATS uses the car page; ETS2 keeps the bus page untouched.
        /// </summary>
        internal bool IsCarMode
        {
            get { return string.Equals(GameType, "ATS", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>
        /// One row of economy.car_job_log. Values are read from the raw block so every
        /// attribute the game adds later is left exactly as it is.
        /// </summary>
        private sealed class CarJobRecord
        {
            internal string EntryRef = "";
            internal string Source = "";
            internal string Destination = "";
            internal string Cargo = "";
            internal string Job = "";
            internal string AssignedCar = "";
            internal long Reward;
            internal long Fines;
            internal long TravelledDistance;
            internal long PlannedDistance;
            internal double CargoDamage;
            internal int Rating;
            internal int CargoSatisfaction;
            internal int TimeSatisfaction;
            internal int CarSatisfaction;
            internal bool IsQuickJob;
            internal long ProvisionalReward;
            internal long StartTime;
            internal long EndTime;

            /// <summary>
            /// 完美运输：游戏评为五星的记录，加成按连续次数计算。
            /// </summary>
            internal bool IsPerfect
            {
                get { return Rating >= 5; }
            }
        }

        /// <summary>
        /// Bus/Car 列表共用控件：外观统一用 <see cref="ApplyBusGarageStyle"/>，不要另设字体、边框或绘制事件。
        /// 高亮按实际流逝时间插值，每帧先铺不透明底色再画高亮与文字。
        /// </summary>
        private sealed class BusCarTableListView : ListView
        {
            private const int WM_HSCROLL = 0x0114;
            private const int WM_VSCROLL = 0x0115;
            private const int WM_MOUSEWHEEL = 0x020A;
            private const int SB_LINEUP = 0;
            private const int SB_LINEDOWN = 1;
            private const int LVM_SETEXTENDEDLISTVIEWSTYLE = 0x1036;
            private const int LVS_EX_DOUBLEBUFFER = 0x00010000;

            // 指数阻尼时间常数（越小跟手越紧，约 3*Tau 完成 95% 位移）
            private const float HoverSlideTau = 0.022F;
            private const float HoverFadeTau = 0.024F;
            private const float SelectionSlideTau = 0.028F;
            private const float SelectionFadeTau = 0.028F;

            // 大跨度快速甩鼠时，起跳距离夹紧在目标附近，避免高亮条横扫多行造成扫频残影
            private const float MaxSlideJumpRows = 1.6F;

            private const int HoverMaxAlpha = 26;
            private const int SelectionMaxAlpha = 46;
            private const int SelectionBorderIdleAlpha = 115;
            private const int SelectionBorderMovingAlpha = 72;

            // 渐进式滚轮每步间隔：把单帧 3 行大跳变拆成平滑逐行步进
            private const float ScrollStepIntervalNormal = 0.014F;
            private const float ScrollStepIntervalFast = 0.007F;

            private static readonly Color AccentColor = Color.FromArgb(0, 120, 215);

            [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
            private static extern int DwmFlush();

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr _hWnd, int _msg, IntPtr _wParam, IntPtr _lParam);

            private readonly Stopwatch motionClock = new Stopwatch();
            private readonly ManualResetEventSlim vsyncWake = new ManualResetEventSlim(false);
            private readonly Dictionary<int, SolidBrush> blendedBrushCache = new Dictionary<int, SolidBrush>();
            private SolidBrush cachedBackBrush;
            private Color cachedBackColor = Color.Empty;

            private Thread vsyncThread;
            private volatile bool vsyncActive;
            private volatile bool vsyncDisposed;
            private int framePosted;

            private int hoveredIndex = -1;
            private float hoverY;
            private float hoverHeight;
            private float hoverAlpha;
            private Rectangle lastHoverRect = Rectangle.Empty;
            private int lastHoverAlphaByte;

            private int selectedIndex = -1;
            private float selY;
            private float selHeight;
            private float selAlpha;
            private Rectangle lastSelRect = Rectangle.Empty;
            private int lastSelAlphaByte;
            private bool lastSelBorderMoving;

            // 收到滚动消息后置位，提示下一次绘制先把高亮坐标校准到行的新位置
            private bool scrollSyncPending;

            private int wheelDeltaRemainder;
            private int pendingScrollLines;
            private float scrollStepAccumulator;

            // 仅运输记录使用星号字体；其余表都用车库样式的 9 pt 正文。
            internal Font FirstColumnFont { get; set; }

            // 仅运输记录整表居中（并因此自绘表头）；车库样式保持列自身对齐 + 原生表头。
            internal bool CenterAllCells { get; set; }

            /// <summary>
            /// 客车车库表格样式：9 pt 正文、单线边框、原生表头、整行选中、按列对齐。
            /// </summary>
            internal void ApplyBusGarageStyle()
            {
                View = View.Details;
                FullRowSelect = true;
                HideSelection = false;
                MultiSelect = false;
                GridLines = false;
                HeaderStyle = ColumnHeaderStyle.Nonclickable;
                BorderStyle = BorderStyle.FixedSingle;
                Scrollable = true;
                Font = CompanyUiFont;
                CenterAllCells = false;
            }

            internal BusCarTableListView()
            {
                DoubleBuffered = true;
                OwnerDraw = true;
                SetStyle(ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.AllPaintingInWmPaint, true);

                DrawColumnHeader += DrawContinuousColumnHeader;
                DrawItem += DrawContinuousItem;
                DrawSubItem += DrawContinuousSubItem;
            }

            internal void ResetTableMotion()
            {
                StopTableMotion();
                hoveredIndex = -1;
                selectedIndex = -1;
                hoverY = 0F;
                hoverHeight = 0F;
                hoverAlpha = 0F;
                selY = 0F;
                selHeight = 0F;
                selAlpha = 0F;
                lastHoverRect = Rectangle.Empty;
                lastSelRect = Rectangle.Empty;
                lastHoverAlphaByte = 0;
                lastSelAlphaByte = 0;
                lastSelBorderMoving = false;
                scrollSyncPending = false;
                wheelDeltaRemainder = 0;
                pendingScrollLines = 0;
                scrollStepAccumulator = 0F;
                Invalidate();
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);

                // 显式开启原生 SysListView32 双缓冲，避免滚动和局部重绘撕裂
                SendMessage(Handle, LVM_SETEXTENDEDLISTVIEWSTYLE,
                    (IntPtr)LVS_EX_DOUBLEBUFFER, (IntPtr)LVS_EX_DOUBLEBUFFER);

                SyncSelectionImmediate();
            }

            protected override void OnHandleDestroyed(EventArgs e)
            {
                StopTableMotion();
                base.OnHandleDestroyed(e);
            }

            protected override void OnVisibleChanged(EventArgs e)
            {
                base.OnVisibleChanged(e);
                if (!Visible)
                    StopTableMotion();
            }

            protected override void OnBackColorChanged(EventArgs e)
            {
                base.OnBackColorChanged(e);
                DisposeCachedBrushes();
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);

                ListViewItem item = GetItemAt(e.X, e.Y);
                int nextIndex = item == null ? -1 : item.Index;

                if (nextIndex == hoveredIndex)
                    return;

                hoveredIndex = nextIndex;
                if (hoveredIndex >= 0 && hoveredIndex < Items.Count)
                {
                    Rectangle bounds = Items[hoveredIndex].Bounds;
                    if (bounds.Height > 0)
                    {
                        if (hoverAlpha <= 0.02F || hoverHeight <= 0F)
                        {
                            hoverY = bounds.Top;
                            hoverHeight = bounds.Height;
                        }
                        else
                        {
                            float maxJump = bounds.Height * MaxSlideJumpRows;
                            float diff = bounds.Top - hoverY;
                            if (Math.Abs(diff) > maxJump)
                                hoverY = bounds.Top - Math.Sign(diff) * maxJump;
                        }
                    }
                }

                StartTableMotion();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);

                if (hoveredIndex == -1 && hoverAlpha <= 0F)
                    return;

                hoveredIndex = -1;
                StartTableMotion();
            }

            protected override void OnItemSelectionChanged(ListViewItemSelectionChangedEventArgs e)
            {
                base.OnItemSelectionChanged(e);

                int nextSelected = SelectedIndices.Count > 0 ? SelectedIndices[0] : -1;
                if (nextSelected == selectedIndex)
                    return;

                selectedIndex = nextSelected;

                if (!IsHandleCreated)
                {
                    selAlpha = selectedIndex >= 0 ? 1F : 0F;
                    return;
                }

                if (selectedIndex >= 0 && selectedIndex < Items.Count)
                {
                    Rectangle bounds = Items[selectedIndex].Bounds;
                    if (bounds.Height > 0)
                    {
                        if (selAlpha <= 0.02F || selHeight <= 0F)
                        {
                            selY = bounds.Top;
                            selHeight = bounds.Height;
                        }
                        else
                        {
                            float maxJump = bounds.Height * MaxSlideJumpRows;
                            float diff = bounds.Top - selY;
                            if (Math.Abs(diff) > maxJump)
                                selY = bounds.Top - Math.Sign(diff) * maxJump;
                        }
                    }
                }

                StartTableMotion();
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_MOUSEWHEEL &&
                    Items.Count > 0 &&
                    (ModifierKeys & (Keys.Control | Keys.Shift)) == Keys.None &&
                    SystemInformation.MouseWheelScrollLines > 0)
                {
                    int delta = unchecked((short)(((long)m.WParam >> 16) & 0xFFFF));
                    if (delta != 0)
                    {
                        // 反向滚动时立刻清空残余步数，保证手感零迟滞
                        if ((delta > 0 && pendingScrollLines > 0) ||
                            (delta < 0 && pendingScrollLines < 0))
                        {
                            pendingScrollLines = 0;
                            wheelDeltaRemainder = 0;
                        }

                        wheelDeltaRemainder += delta;
                        int notches = wheelDeltaRemainder / 120;
                        if (notches != 0)
                        {
                            wheelDeltaRemainder -= notches * 120;
                            int linesToAdd = -notches * SystemInformation.MouseWheelScrollLines;
                            pendingScrollLines += linesToAdd;

                            // 限制极端高速甩滚轮的队列上限，避免滞后
                            if (pendingScrollLines > 24) pendingScrollLines = 24;
                            if (pendingScrollLines < -24) pendingScrollLines = -24;

                            // 首行立即滚动（零输入延迟），其余行对齐 VSync 渐进步进
                            int dir = Math.Sign(pendingScrollLines);
                            if (dir != 0)
                            {
                                pendingScrollLines -= dir;
                                scrollStepAccumulator = 0F;
                                StepScrollLine(dir);
                            }

                            if (pendingScrollLines != 0)
                                StartTableMotion();
                        }

                        m.Result = IntPtr.Zero;
                        return;
                    }
                }

                // 滚动消息一进来就置位：原生控件在这次调用里就会重绘，
                // 绘制时必须按行的新位置校准高亮（见 DrawContinuousItem）。
                if (m.Msg == WM_VSCROLL || m.Msg == WM_HSCROLL)
                    scrollSyncPending = true;

                base.WndProc(ref m);

                if (m.Msg == WM_VSCROLL || m.Msg == WM_HSCROLL)
                    SyncMotionAfterScroll();
            }

            private void StepScrollLine(int _direction)
            {
                if (!IsHandleCreated || IsDisposed || Items.Count == 0)
                    return;

                SendMessage(Handle, WM_VSCROLL,
                    (IntPtr)(_direction > 0 ? SB_LINEDOWN : SB_LINEUP),
                    IntPtr.Zero);
            }

            private void SyncSelectionImmediate()
            {
                if (!IsHandleCreated || Items.Count == 0)
                    return;

                selectedIndex = SelectedIndices.Count > 0 ? SelectedIndices[0] : -1;
                if (selectedIndex >= 0 && selectedIndex < Items.Count)
                {
                    Rectangle bounds = Items[selectedIndex].Bounds;
                    if (bounds.Height > 0)
                    {
                        selY = bounds.Top;
                        selHeight = bounds.Height;
                        selAlpha = 1F;
                    }
                }
            }

            /// <summary>
            /// 滚动后立刻把选中条锁定在所属行、把悬停条重新命中到当前鼠标下方的行，
            /// 防止滚动期间高亮滞后漂移形成错位残影。
            /// </summary>
            private void SyncMotionAfterScroll()
            {
                if (!IsHandleCreated || IsDisposed || Items.Count == 0)
                    return;

                if (selectedIndex >= 0 && selectedIndex < Items.Count)
                {
                    Rectangle selBounds = Items[selectedIndex].Bounds;
                    if (selBounds.Height > 0)
                    {
                        selY = selBounds.Top;
                        selHeight = selBounds.Height;
                    }
                }

                Point cursorClient = PointToClient(Cursor.Position);
                if (ClientRectangle.Contains(cursorClient))
                {
                    ListViewItem underCursor = GetItemAt(cursorClient.X, cursorClient.Y);
                    hoveredIndex = underCursor == null ? -1 : underCursor.Index;
                    if (hoveredIndex >= 0 && hoveredIndex < Items.Count)
                    {
                        Rectangle hoverBounds = Items[hoveredIndex].Bounds;
                        if (hoverBounds.Height > 0)
                        {
                            hoverY = hoverBounds.Top;
                            hoverHeight = hoverBounds.Height;
                            if (hoverAlpha < 1F)
                                hoverAlpha = 1F;
                        }
                    }
                }
                else
                {
                    hoveredIndex = -1;
                }

                lastHoverRect = GetCurrentHoverRect();
                lastSelRect = GetCurrentSelectionRect();
                lastHoverAlphaByte = (int)Math.Round(hoverAlpha * HoverMaxAlpha);
                lastSelAlphaByte = (int)Math.Round(selAlpha * SelectionMaxAlpha);

                // 原生滚动会把自绘高亮像素一起搬走；旧框的新位置取决于本次滚动距离，
                // 只标脏原坐标无法清掉它。重绘完整客户区，确保每一行都从真实状态重新绘制。
                Invalidate(ClientRectangle, false);
            }

            /// <summary>
            /// 绘制前校准高亮坐标；不设置 DrawDefault，避免系统重复绘制文字。
            /// </summary>
            private void DrawContinuousItem(object _sender, DrawListViewItemEventArgs _e)
            {
                // 动画之外，以及任何一次滚动引起的重绘，都必须按行的真实位置落笔：
                // 滚动把整张表整体移位，缓存的行坐标已经不再指向原来那一行。
                if (!vsyncActive || scrollSyncPending)
                    SnapBarsToRows();
            }

            /// <summary>
            /// 按当前行 Bounds 校准高亮坐标；行滚出可见区时隐藏对应高亮。
            /// </summary>
            private void SnapBarsToRows()
            {
                if (selectedIndex >= 0 && selectedIndex < Items.Count)
                {
                    Rectangle bounds = Items[selectedIndex].Bounds;

                    if (bounds.Height > 0)
                    {
                        selY = bounds.Top;
                        selHeight = bounds.Height;
                    }
                    else
                    {
                        // 选中行已滚出可见区，框不该留在屏幕上的任何位置
                        selHeight = 0F;
                    }
                }

                if (hoveredIndex >= 0 && hoveredIndex < Items.Count)
                {
                    Rectangle bounds = Items[hoveredIndex].Bounds;

                    if (bounds.Height > 0)
                    {
                        hoverY = bounds.Top;
                        hoverHeight = bounds.Height;
                    }
                    else
                    {
                        hoverHeight = 0F;
                    }
                }

                scrollSyncPending = false;
            }

            private void EnsureVsyncThread()
            {
                if (vsyncThread != null)
                    return;

                vsyncThread = new Thread(VsyncLoop);
                vsyncThread.IsBackground = true;
                vsyncThread.Name = "BusCarTableVsync";
                vsyncThread.Start();
            }

            private void StartTableMotion()
            {
                if (IsDisposed || Disposing || !IsHandleCreated || !Visible)
                    return;

                // 仅在从静止转为运动时重置秒表，运动中绝不重置，避免丢失经过时间
                if (!vsyncActive)
                {
                    motionClock.Restart();
                    vsyncActive = true;
                    EnsureVsyncThread();
                    vsyncWake.Set();
                }
            }

            private void StopTableMotion()
            {
                vsyncActive = false;
                vsyncWake.Reset();
                motionClock.Reset();
            }

            private void VsyncLoop()
            {
                Stopwatch flushWatch = new Stopwatch();
                MethodInvoker frameInvoker = AdvanceTableMotion;

                while (!vsyncDisposed)
                {
                    if (!vsyncActive)
                    {
                        try
                        {
                            vsyncWake.Wait();
                        }
                        catch (ObjectDisposedException)
                        {
                            break;
                        }
                        continue;
                    }

                    flushWatch.Restart();
                    int hr = -1;
                    try
                    {
                        hr = DwmFlush();
                    }
                    catch
                    {
                        hr = -1;
                    }

                    // 若 DWM 不可用或立即返回（如远程桌面/无合成环境），安全退化为短休眠
                    if (hr != 0 || flushWatch.ElapsedMilliseconds < 2)
                        Thread.Sleep(8);

                    if (vsyncDisposed || !vsyncActive)
                        continue;

                    // 严格保证消息队列中最多只有 1 帧待处理，不堆积、不卡输入
                    if (Interlocked.CompareExchange(ref framePosted, 1, 0) != 0)
                        continue;

                    try
                    {
                        if (!IsDisposed && IsHandleCreated)
                            BeginInvoke(frameInvoker);
                        else
                            Interlocked.Exchange(ref framePosted, 0);
                    }
                    catch
                    {
                        Interlocked.Exchange(ref framePosted, 0);
                    }
                }
            }

            private void AdvanceTableMotion()
            {
                try
                {
                    if (IsDisposed || Disposing || !IsHandleCreated || !Visible)
                    {
                        StopTableMotion();
                        return;
                    }

                    float dt = (float)motionClock.Elapsed.TotalSeconds;
                    motionClock.Restart();
                    if (dt < 0.001F) dt = 0.001F;
                    if (dt > 0.05F) dt = 0.05F;

                    if (pendingScrollLines != 0)
                    {
                        scrollStepAccumulator += dt;
                        float interval = Math.Abs(pendingScrollLines) > 3
                            ? ScrollStepIntervalFast
                            : ScrollStepIntervalNormal;

                        int steps = 0;
                        while (pendingScrollLines != 0 && scrollStepAccumulator >= interval && steps < 3)
                        {
                            scrollStepAccumulator -= interval;
                            int dir = Math.Sign(pendingScrollLines);
                            pendingScrollLines -= dir;
                            StepScrollLine(dir);
                            steps++;
                        }
                    }

                    bool hoverMoving = UpdateBarMotion(
                        hoveredIndex,
                        dt,
                        HoverSlideTau,
                        HoverFadeTau,
                        ref hoverY,
                        ref hoverHeight,
                        ref hoverAlpha);

                    bool selMoving = UpdateBarMotion(
                        selectedIndex,
                        dt,
                        SelectionSlideTau,
                        SelectionFadeTau,
                        ref selY,
                        ref selHeight,
                        ref selAlpha);

                    Rectangle curHoverRect = GetCurrentHoverRect();
                    Rectangle curSelRect = GetCurrentSelectionRect();
                    int curHoverAlphaByte = (int)Math.Round(hoverAlpha * HoverMaxAlpha);
                    int curSelAlphaByte = (int)Math.Round(selAlpha * SelectionMaxAlpha);
                    bool curSelBorderMoving = IsSelectionMoving();

                    Rectangle dirty = Rectangle.Empty;

                    if (curHoverRect != lastHoverRect || curHoverAlphaByte != lastHoverAlphaByte)
                    {
                        dirty = UnionRect(dirty, lastHoverRect);
                        dirty = UnionRect(dirty, curHoverRect);
                        lastHoverRect = curHoverRect;
                        lastHoverAlphaByte = curHoverAlphaByte;
                    }

                    if (curSelRect != lastSelRect ||
                        curSelAlphaByte != lastSelAlphaByte ||
                        curSelBorderMoving != lastSelBorderMoving)
                    {
                        dirty = UnionRect(dirty, lastSelRect);
                        dirty = UnionRect(dirty, curSelRect);
                        lastSelRect = curSelRect;
                        lastSelAlphaByte = curSelAlphaByte;
                        lastSelBorderMoving = curSelBorderMoving;
                    }

                    if (!dirty.IsEmpty)
                    {
                        int headerBottom = GetHeaderBottom();
                        int top = Math.Max(headerBottom, dirty.Top - 1);
                        int bottom = Math.Min(ClientSize.Height, dirty.Bottom + 1);
                        if (bottom > top && ClientSize.Width > 0)
                        {
                            // 这里只标脏、不调用 Update() 强制同步重绘：滚动条拖动时原生滚动
                            // 循环正占用着显示表面，自绘行插进去会和它抢同一帧，表现为拖动闪烁。
                            // 交给消息循环按帧合并后，动画速度不变，但不会与滚动相互打断。
                            Invalidate(new Rectangle(0, top, ClientSize.Width, bottom - top));
                        }
                    }

                    if (!hoverMoving && !selMoving && pendingScrollLines == 0)
                        StopTableMotion();
                }
                finally
                {
                    Interlocked.Exchange(ref framePosted, 0);
                }
            }

            private bool UpdateBarMotion(
                int _targetIndex,
                float _dt,
                float _slideTau,
                float _fadeTau,
                ref float _y,
                ref float _height,
                ref float _alpha)
            {
                bool hasTarget = _targetIndex >= 0 && _targetIndex < Items.Count;
                float targetAlpha = hasTarget ? 1F : 0F;
                bool moving = false;

                float fadeFactor = 1F - (float)Math.Exp(-_dt / _fadeTau);
                _alpha += (targetAlpha - _alpha) * fadeFactor;
                if (Math.Abs(targetAlpha - _alpha) <= 0.008F)
                    _alpha = targetAlpha;
                else
                    moving = true;

                if (hasTarget)
                {
                    Rectangle targetBounds = Items[_targetIndex].Bounds;
                    if (targetBounds.Height > 0)
                    {
                        if (_height <= 0F)
                        {
                            _y = targetBounds.Top;
                            _height = targetBounds.Height;
                        }
                        else
                        {
                            float slideFactor = 1F - (float)Math.Exp(-_dt / _slideTau);
                            _y += (targetBounds.Top - _y) * slideFactor;
                            _height += (targetBounds.Height - _height) * slideFactor;

                            if (Math.Abs(targetBounds.Top - _y) <= 0.35F)
                                _y = targetBounds.Top;
                            else
                                moving = true;

                            if (Math.Abs(targetBounds.Height - _height) <= 0.35F)
                                _height = targetBounds.Height;
                            else
                                moving = true;
                        }
                    }
                }

                return moving;
            }

            private Rectangle GetCurrentHoverRect()
            {
                if (hoverAlpha <= 0.004F || hoverHeight <= 0.5F)
                    return Rectangle.Empty;

                return new Rectangle(0, (int)Math.Round(hoverY),
                    Math.Max(1, ClientSize.Width), (int)Math.Round(hoverHeight));
            }

            private Rectangle GetCurrentSelectionRect()
            {
                if (selAlpha <= 0.004F || selHeight <= 0.5F)
                    return Rectangle.Empty;

                return new Rectangle(0, (int)Math.Round(selY),
                    Math.Max(1, ClientSize.Width), (int)Math.Round(selHeight));
            }

            private bool IsSelectionMoving()
            {
                if (selectedIndex < 0 || selectedIndex >= Items.Count)
                    return false;

                return Math.Abs(selY - Items[selectedIndex].Bounds.Top) > 1.0F;
            }

            private int GetHeaderBottom()
            {
                if (IsHandleCreated && Items.Count > 0)
                {
                    ListViewItem top = TopItem;
                    if (top != null)
                    {
                        int y = top.Bounds.Top;
                        if (y > 0 && y < ClientSize.Height)
                            return y;
                    }
                }
                return 0;
            }

            private static Rectangle UnionRect(Rectangle _a, Rectangle _b)
            {
                if (_a.IsEmpty) return _b;
                if (_b.IsEmpty) return _a;
                return Rectangle.Union(_a, _b);
            }

            private SolidBrush GetBackBrush()
            {
                if (cachedBackBrush == null || cachedBackColor != BackColor)
                {
                    DisposeCachedBrushes();
                    cachedBackColor = BackColor;
                    cachedBackBrush = new SolidBrush(BackColor);
                }
                return cachedBackBrush;
            }

            private SolidBrush GetBlendedBrush(int _alpha)
            {
                int a = Math.Max(0, Math.Min(255, _alpha));
                if (cachedBackColor != BackColor)
                    GetBackBrush();

                SolidBrush brush;
                if (!blendedBrushCache.TryGetValue(a, out brush))
                {
                    brush = new SolidBrush(BlendColor(BackColor, AccentColor, a));
                    blendedBrushCache[a] = brush;
                }
                return brush;
            }

            private static Color BlendColor(Color _bg, Color _fg, int _alpha)
            {
                int a = Math.Max(0, Math.Min(255, _alpha));
                int inv = 255 - a;
                int r = (_fg.R * a + _bg.R * inv + 127) / 255;
                int g = (_fg.G * a + _bg.G * inv + 127) / 255;
                int b = (_fg.B * a + _bg.B * inv + 127) / 255;
                return Color.FromArgb(255, r, g, b);
            }

            private void DisposeCachedBrushes()
            {
                if (cachedBackBrush != null)
                {
                    cachedBackBrush.Dispose();
                    cachedBackBrush = null;
                }

                foreach (SolidBrush brush in blendedBrushCache.Values)
                    brush.Dispose();
                blendedBrushCache.Clear();
            }

            private void DrawContinuousColumnHeader(object _sender,
                DrawListViewColumnHeaderEventArgs _e)
            {
                if (!CenterAllCells)
                {
                    _e.DrawDefault = true;
                    return;
                }

                _e.Graphics.FillRectangle(SystemBrushes.Control, _e.Bounds);
                TextRenderer.DrawText(_e.Graphics, _e.Header.Text, _e.Font, _e.Bounds,
                    SystemColors.ControlText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

                using (Pen border = new Pen(SystemColors.ControlDark))
                {
                    _e.Graphics.DrawLine(border, _e.Bounds.Left, _e.Bounds.Bottom - 1,
                        _e.Bounds.Right, _e.Bounds.Bottom - 1);
                    _e.Graphics.DrawLine(border, _e.Bounds.Right - 1, _e.Bounds.Top,
                        _e.Bounds.Right - 1, _e.Bounds.Bottom);
                }
            }

            private void DrawContinuousSubItem(object _sender, DrawListViewSubItemEventArgs _e)
            {
                // 兼容程序初始化阶段预先选中某行而尚未收到事件的情况
                if (selectedIndex < 0 && _e.Item.Selected)
                {
                    selectedIndex = _e.ItemIndex;
                    selY = _e.Bounds.Top;
                    selHeight = _e.Bounds.Height;
                    selAlpha = 1F;
                }

                bool firstColumn = _e.ColumnIndex == 0;
                bool lastColumn = _e.ColumnIndex == Columns.Count - 1;
                Rectangle backgroundBounds = _e.Bounds;

                if (lastColumn && backgroundBounds.Right < ClientSize.Width)
                    backgroundBounds.Width = ClientSize.Width - backgroundBounds.Left;

                _e.Graphics.FillRectangle(GetBackBrush(), backgroundBounds);

                int hoverA = (int)Math.Round(hoverAlpha * HoverMaxAlpha);
                int selA = (int)Math.Round(selAlpha * SelectionMaxAlpha);

                Rectangle hoverRect = hoverA > 0 && hoverHeight > 0.5F
                    ? new Rectangle(backgroundBounds.Left, (int)Math.Round(hoverY),
                        backgroundBounds.Width, (int)Math.Round(hoverHeight))
                    : Rectangle.Empty;

                Rectangle selRect = selA > 0 && selHeight > 0.5F
                    ? new Rectangle(backgroundBounds.Left, (int)Math.Round(selY),
                        backgroundBounds.Width, (int)Math.Round(selHeight))
                    : Rectangle.Empty;

                Rectangle hoverClip = hoverRect.IsEmpty
                    ? Rectangle.Empty
                    : Rectangle.Intersect(backgroundBounds, hoverRect);

                Rectangle selClip = selRect.IsEmpty
                    ? Rectangle.Empty
                    : Rectangle.Intersect(backgroundBounds, selRect);

                if (!hoverClip.IsEmpty)
                    _e.Graphics.FillRectangle(GetBlendedBrush(hoverA), hoverClip);

                if (!selClip.IsEmpty)
                    _e.Graphics.FillRectangle(GetBlendedBrush(selA), selClip);

                if (!hoverClip.IsEmpty && !selClip.IsEmpty)
                {
                    Rectangle overlap = Rectangle.Intersect(hoverClip, selClip);
                    if (!overlap.IsEmpty)
                        _e.Graphics.FillRectangle(GetBlendedBrush(Math.Min(255, hoverA + selA)), overlap);
                }

                if (!selClip.IsEmpty)
                {
                    int maxBorderAlpha = IsSelectionMoving()
                        ? SelectionBorderMovingAlpha
                        : SelectionBorderIdleAlpha;
                    int borderA = (int)Math.Round(selAlpha * maxBorderAlpha);

                    if (borderA > 0)
                    {
                        using (Pen border = new Pen(BlendColor(BackColor, AccentColor, borderA)))
                        {
                            int clipLeft = selClip.Left;
                            int clipRight = selClip.Right - 1;
                            int clipTop = selClip.Top;
                            int clipBottom = selClip.Bottom - 1;

                            if (selRect.Top >= backgroundBounds.Top &&
                                selRect.Top < backgroundBounds.Bottom)
                            {
                                _e.Graphics.DrawLine(border, clipLeft, selRect.Top, clipRight, selRect.Top);
                            }

                            int selBottomLine = selRect.Bottom - 1;
                            if (selBottomLine >= backgroundBounds.Top &&
                                selBottomLine < backgroundBounds.Bottom)
                            {
                                _e.Graphics.DrawLine(border, clipLeft, selBottomLine, clipRight, selBottomLine);
                            }

                            if (firstColumn)
                                _e.Graphics.DrawLine(border, backgroundBounds.Left, clipTop, backgroundBounds.Left, clipBottom);

                            if (lastColumn)
                                _e.Graphics.DrawLine(border, backgroundBounds.Right - 1, clipTop, backgroundBounds.Right - 1, clipBottom);
                        }
                    }
                }

                Font font = firstColumn && FirstColumnFont != null
                    ? FirstColumnFont
                    : (_e.SubItem.Font ?? Font);

                TextFormatFlags alignment = TextFormatFlags.Left;

                if (CenterAllCells || (_e.ColumnIndex < Columns.Count &&
                    Columns[_e.ColumnIndex].TextAlign == HorizontalAlignment.Center))
                    alignment = TextFormatFlags.HorizontalCenter;
                else if (_e.ColumnIndex < Columns.Count &&
                    Columns[_e.ColumnIndex].TextAlign == HorizontalAlignment.Right)
                    alignment = TextFormatFlags.Right;

                Rectangle textBounds = _e.Bounds;
                if (!CenterAllCells)
                {
                    if (alignment == TextFormatFlags.Left)
                    {
                        textBounds.X += 6;
                        textBounds.Width = Math.Max(0, textBounds.Width - 6);
                    }
                    else if (alignment == TextFormatFlags.Right)
                    {
                        textBounds.Width = Math.Max(0, textBounds.Width - 6);
                    }
                }

                TextRenderer.DrawText(_e.Graphics, _e.SubItem.Text, font, textBounds,
                    _e.SubItem.ForeColor,
                    alignment | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis);
            }

            protected override void Dispose(bool _disposing)
            {
                if (_disposing)
                {
                    vsyncDisposed = true;
                    vsyncActive = false;
                    vsyncWake.Set();

                    if (vsyncThread != null && vsyncThread.IsAlive)
                        vsyncThread.Join(100);

                    if (vsyncThread == null || !vsyncThread.IsAlive)
                        vsyncWake.Dispose();

                    DisposeCachedBrushes();
                }

                base.Dispose(_disposing);
            }
        }
        #endregion

        #region build

        internal void BuildCarUi()
        {
            BuildCarRecordsPage();
            // 货损入口是详情区的独立按钮，点击打开 FormCarCargoEditor 修复货损（cargo_damage 归零）。
            ApplyCarModeUi();
        }

        /// <summary>
        /// 小车档案无等级和技能，用运输记录列表替代等级框和技能格。
        /// </summary>
        private void BuildCarRecordsPage()
        {
            if (tabPageProfile == null || groupBoxCarRecords != null)
                return;

            groupBoxCarRecords = new GroupBox();
            groupBoxCarRecords.Name = "groupBoxCarRecords";
            groupBoxCarRecords.Text = GetLocalizedText(CarRecordsGroupKey, "Transport history");
            groupBoxCarRecords.Location = new Point(6, 6);
            groupBoxCarRecords.Size = new Size(420, 520);
            groupBoxCarRecords.TabStop = false;
            groupBoxCarRecords.Visible = false;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Name = "tableLayoutPanelCarRecordsLayout";
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.Padding = new Padding(6, 4, 6, 4);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            // the bonus label carries the rating / perfect-streak breakdown; the row grows to
            // the measured label height in UpdateCarRecordsBonusRowHeight()
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

            tableLayoutPanelCarRecordsLayout = layout;

            labelCarRecordsSummary = new Label();
            labelCarRecordsSummary.Name = "labelCarRecordsSummary";
            labelCarRecordsSummary.Dock = DockStyle.Fill;
            labelCarRecordsSummary.TextAlign = ContentAlignment.MiddleLeft;
            labelCarRecordsSummary.Font = CompanyUiFont;
            labelCarRecordsSummary.Text = GetLocalizedText("bcCarRecSummaryEmpty", "Courier rating -- · 0 transports");

            labelCarRecordsBonus = new Label();
            labelCarRecordsBonus.Name = "labelCarRecordsBonus";
            labelCarRecordsBonus.Dock = DockStyle.Fill;
            labelCarRecordsBonus.TextAlign = ContentAlignment.MiddleLeft;
            labelCarRecordsBonus.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            labelCarRecordsBonus.Text = GetLocalizedText("bcCarRecBonusEmpty", "Estimated bonus --");
            labelCarRecordsBonus.Margin = new Padding(0, 0, 0, 2);

            listViewCarRecords = new BusCarTableListView();
            listViewCarRecords.Name = "listViewCarRecords";
            listViewCarRecords.Dock = DockStyle.Fill;
            listViewCarRecords.View = View.Details;
            listViewCarRecords.FullRowSelect = true;
            listViewCarRecords.HideSelection = false;
            listViewCarRecords.MultiSelect = false;
            listViewCarRecords.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            listViewCarRecords.BorderStyle = BorderStyle.FixedSingle;
            listViewCarRecords.ShowItemToolTips = true;
            listViewCarRecords.Scrollable = true;
            listViewCarRecords.Font = new Font("Segoe UI", 7.5F, FontStyle.Regular);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColStars", "Rating"), 36);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColJob", "Job"), 64);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColDay", "Day"), 22);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColFrom", "From"), 70);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColTo", "To"), 70);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColDistance", "Distance"), 48);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColDuration", "Duration"), 42);
            listViewCarRecords.Columns.Add(GetLocalizedText("bcCarRecColIncome", "Income"), 40);

            // Every field box is centred; widths are recalculated from the longest text
            // after the list is filled (see AutoSizeCarRecordColumns).
            for (int i = 0; i < listViewCarRecords.Columns.Count; i++)
            {
                listViewCarRecords.Columns[i].TextAlign = HorizontalAlignment.Center;

                if (i == CarRecordStarsColumn)
                    carRecordStarColumnIndex = i;

                if (i == CarRecordDistanceColumn)
                    carRecordDistanceColumnIndex = i;
            }

            UpdateCarRecordFont();

            listViewCarRecords.DoubleClick += listViewCarRecords_DoubleClick;

            // 连贯效果由 BusCarTableListView 统一负责；这里只声明原表的居中和星号字体，
            // 不再挂接另一套 Draw/MouseMove，避免两套绘制相互覆盖。
            BusCarTableListView recordsTable = (BusCarTableListView)listViewCarRecords;
            recordsTable.CenterAllCells = true;
            recordsTable.FirstColumnFont = carRecordStarFont;

            TableLayoutPanel footer = new TableLayoutPanel();
            footer.Name = "tableLayoutPanelCarRecordsFooter";
            footer.Dock = DockStyle.Fill;
            footer.Margin = new Padding(0);
            footer.ColumnCount = 3;
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80F));
            footer.RowCount = 1;
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            labelCarRecordsHint = new Label();
            labelCarRecordsHint.Name = "labelCarRecordsHint";
            labelCarRecordsHint.Dock = DockStyle.Fill;
            labelCarRecordsHint.TextAlign = ContentAlignment.MiddleLeft;
            labelCarRecordsHint.Font = new Font("Segoe UI", 8F, FontStyle.Regular);
            labelCarRecordsHint.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            labelCarRecordsHint.Text = GetLocalizedText("bcCarRecHintReadOnly", "Read-only mode: the records are shown for reference only.");

            // 单位切换只作用于这张运输记录表：默认英里，和工具本身的单位设置互不影响。
            buttonCarRecordsDistanceUnit = new Button();
            buttonCarRecordsDistanceUnit.Name = "buttonCarRecordsDistanceUnit";
            buttonCarRecordsDistanceUnit.Text = GetLocalizedText("bcCarRecSwitchToKm", "Show km");
            buttonCarRecordsDistanceUnit.Dock = DockStyle.Fill;
            buttonCarRecordsDistanceUnit.Margin = new Padding(4, 10, 0, 10);
            buttonCarRecordsDistanceUnit.UseVisualStyleBackColor = true;
            buttonCarRecordsDistanceUnit.Click += buttonCarRecordsDistanceUnit_Click;
            BusActionTooltip.SetToolTip(buttonCarRecordsDistanceUnit,
                GetLocalizedText("bcCarRecUnitTooltip1", "Switches the unit of the Distance column only (miles mi / kilometres km).")
                + "\r\n"
                + GetLocalizedText("bcCarRecUnitTooltip2", "It is independent of the unit setting of the other pages and defaults to miles as ATS does."));

            buttonCarRecordsEdit = new Button();
            buttonCarRecordsEdit.Name = "buttonCarRecordsEdit";
            buttonCarRecordsEdit.Text = GetLocalizedText("bcCarRecEditStart", "Experimental Edit");
            buttonCarRecordsEdit.Dock = DockStyle.Fill;
            buttonCarRecordsEdit.Margin = new Padding(4, 10, 0, 10);
            buttonCarRecordsEdit.UseVisualStyleBackColor = true;
            buttonCarRecordsEdit.Click += buttonCarRecordsEdit_Click;
            BusActionTooltip.SetToolTip(buttonCarRecordsEdit,
                GetLocalizedText("bcCarRecEditTooltip1", "Once enabled, double-click a record to change its rating and satisfaction values, or to edit the complete raw data of the record.")
                + "\r\n"
                + GetLocalizedText("bcCarRecEditTooltip2", "Editing save fields directly can corrupt the save; back it up first."));

            footer.Controls.Add(labelCarRecordsHint, 0, 0);
            footer.Controls.Add(buttonCarRecordsDistanceUnit, 1, 0);
            footer.Controls.Add(buttonCarRecordsEdit, 2, 0);

            layout.Controls.Add(labelCarRecordsSummary, 0, 0);
            layout.Controls.Add(labelCarRecordsBonus, 0, 1);
            layout.Controls.Add(listViewCarRecords, 0, 2);
            layout.Controls.Add(footer, 0, 3);

            groupBoxCarRecords.Controls.Add(layout);
            tabPageProfile.Controls.Add(groupBoxCarRecords);
            groupBoxCarRecords.BringToFront();

            UpdateCarRecordsModeUi();
            UpdateCarRecordsDistanceUnitUi();
            UpdateCarRecordsBonusRowHeight();
        }

        /// <summary>
        /// 刷新运输记录页文案（控件由代码创建，不经过控件名语言键）。
        /// </summary>
        internal void ApplyCarRecordsLanguage()
        {
            if (tabPageProfile == null || groupBoxCarRecords == null)
                return;

            groupBoxCarRecords.Text = GetLocalizedText(CarRecordsGroupKey, "Transport history");

            if (listViewCarRecords != null && listViewCarRecords.Columns.Count > CarRecordDistanceColumn)
            {
                listViewCarRecords.Columns[CarRecordStarsColumn].Text = GetLocalizedText("bcCarRecColStars", "Rating");
                listViewCarRecords.Columns[1].Text = GetLocalizedText("bcCarRecColJob", "Job");
                listViewCarRecords.Columns[2].Text = GetLocalizedText("bcCarRecColDay", "Day");
                listViewCarRecords.Columns[3].Text = GetLocalizedText("bcCarRecColFrom", "From");
                listViewCarRecords.Columns[4].Text = GetLocalizedText("bcCarRecColTo", "To");
                listViewCarRecords.Columns[CarRecordDistanceColumn].Text = GetLocalizedText("bcCarRecColDistance", "Distance");
                listViewCarRecords.Columns[6].Text = GetLocalizedText("bcCarRecColDuration", "Duration");
                listViewCarRecords.Columns[7].Text = GetLocalizedText("bcCarRecColIncome", "Income");
            }

            if (buttonCarRecordsDistanceUnit != null)
            {
                BusActionTooltip.SetToolTip(buttonCarRecordsDistanceUnit,
                    GetLocalizedText("bcCarRecUnitTooltip1", "Switches the unit of the Distance column only (miles mi / kilometres km).")
                    + "\r\n"
                    + GetLocalizedText("bcCarRecUnitTooltip2", "It is independent of the unit setting of the other pages and defaults to miles as ATS does."));
            }

            if (buttonCarRecordsEdit != null)
            {
                BusActionTooltip.SetToolTip(buttonCarRecordsEdit,
                    GetLocalizedText("bcCarRecEditTooltip1", "Once enabled, double-click a record to change its rating and satisfaction values, or to edit the complete raw data of the record.")
                    + "\r\n"
                    + GetLocalizedText("bcCarRecEditTooltip2", "Editing save fields directly can corrupt the save; back it up first."));
            }

            UpdateCarRecordsModeUi();
            UpdateCarRecordsDistanceUnitUi();

            if (SiiNunitData != null)
            {
                // re-fills the summary, the bonus block and the row tooltips in the new language
                FillCarRecordsList();
            }
            else
            {
                labelCarRecordsSummary.Text = GetLocalizedText("bcCarRecSummaryEmpty", "Courier rating -- · 0 transports");
                labelCarRecordsBonus.Text = GetLocalizedText("bcCarRecBonusEmpty", "Estimated bonus --");
            }
        }

        /// <summary>
        /// 字体像素高 = DPI 缩放后的基准值 + CarRecordFontSafetyPx，再换回点。
        /// </summary>
        private Font CreateCarRecordFont()
        {
            float dpi = ResolveCarRecordDpi();
            float basePixels = CarRecordBaseFontPoints * dpi / 72F;
            float pixels = basePixels + CarRecordFontSafetyPx;
            float points = pixels * 72F / dpi;

            if (points < 6F)
                points = 6F;

            return new Font("Segoe UI", points, FontStyle.Regular, GraphicsUnit.Point);
        }

        private float ResolveCarRecordDpi()
        {
            try
            {
                if (listViewCarRecords != null && listViewCarRecords.DeviceDpi > 0)
                    return listViewCarRecords.DeviceDpi;
            }
            catch
            { }

            try
            {
                using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                    if (graphics != null && graphics.DpiY > 0)
                        return graphics.DpiY;
            }
            catch
            { }

            return 96F;
        }

        /// <summary>
        /// 星级字体：Microsoft YaHei 含 ★/☆ 字形，避免 GDI 回退和合成粗体。
        /// </summary>
        private static Font CreateCarRecordStarFont(float _sizePoints)
        {
            string[] families = { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI Symbol" };

            foreach (string family in families)
            {
                Font candidate = new Font(family, _sizePoints, FontStyle.Bold, GraphicsUnit.Point);

                if (string.Equals(candidate.Name, family, StringComparison.OrdinalIgnoreCase))
                    return candidate;

                candidate.Dispose();
            }

            return new Font("Microsoft Sans Serif", _sizePoints, FontStyle.Bold, GraphicsUnit.Point);
        }

        private void UpdateCarRecordFont()
        {
            if (listViewCarRecords == null)
                return;

            Font font = CreateCarRecordFont();

            if (carRecordFont != null && Math.Abs(carRecordFont.SizeInPoints - font.SizeInPoints) < 0.05F)
            {
                font.Dispose();
            }
            else
            {
                Font previous = carRecordFont;

                carRecordFont = font;
                listViewCarRecords.Font = font;

                // the font we created last time is ours to release; the form's default font is not
                if (previous != null)
                    previous.Dispose();
            }

            if (carRecordStarFont != null)
                carRecordStarFont.Dispose();

            carRecordStarFont = CreateCarRecordStarFont(carRecordFont.SizeInPoints);

            BusCarTableListView recordsTable = listViewCarRecords as BusCarTableListView;
            if (recordsTable != null)
                recordsTable.FirstColumnFont = carRecordStarFont;
        }

        #endregion

        #region game mode

        /// <summary>
        /// Applies every car / bus difference. Called from ApplyGameModeTexts (language
        /// change and game switch) and once after the form is built.
        /// </summary>
        internal void ApplyCarModeUi()
        {
            bool carMode = IsCarMode;

            if (groupBoxProfilePlayerLevel != null)
                groupBoxProfilePlayerLevel.Visible = !carMode;

            if (groupBoxProfileSkill != null)
                groupBoxProfileSkill.Visible = !carMode;

            if (groupBoxCarRecords != null)
            {
                groupBoxCarRecords.Visible = carMode;
                LayoutCarRecordsProfilePage();
            }

            // car page buttons: the truck row (set current + repair / refuel / settings).
            //    The small icon button is reused: in 小车 mode it is the cargo-info entry
            //    point (cargo.dds) that opens 货物信息 / 货损程度 / 修复货物.
            if (buttonBusPassengers != null)
            {
                buttonBusPassengers.Visible = true;

                if (carMode)
                {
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

                    string summary = BusSatisfactionService.Describe(SiiNunitData);

                    BusActionTooltip.SetToolTip(buttonBusPassengers,
                        hasBus ? summary : summary + GetLocalizedText("bcNoBusesSuffix", " (no buses)"));
                }
            }

            // 小车模式“修全部”的悬停文案：车损与货损一起修，客车模式用原文案。
            Button repairAllButton = tableLayoutPanelUserTruckControls == null
                ? null
                : tableLayoutPanelUserTruckControls.Controls.Find("buttonTruckRepair", true).FirstOrDefault() as Button;

            if (repairAllButton != null && toolTipMain != null && ResourceManagerMain != null)
            {
                toolTipMain.SetToolTip(repairAllButton, carMode
                    ? GetLocalizedText("bcCarRepairAllTooltip", "Repair this car and the cargo damage")
                    : ResourceManagerMain.GetTooltipString("buttonTruckRepair", Thread.CurrentThread.CurrentUICulture));
            }

            TableLayoutPanel holder = buttonUserTruckSwitchCurrent == null
                ? null
                : buttonUserTruckSwitchCurrent.Parent as TableLayoutPanel;

            if (holder != null && holder.Name == "panelBusCurrentControls" && holder.ColumnStyles.Count > 1)
                holder.ColumnStyles[1].Width = 54F;

            if (buttonUserTruckSelectCurrent != null)
                buttonUserTruckSelectCurrent.Text = carMode
                    ? GetLocalizedText("bcCarCurrent", "Player's current car")
                    : BusTranslation("buttonUserTruckSelectCurrent", "玩家当前客车");

            if (buttonUserTruckSwitchCurrent != null)
            {
                buttonUserTruckSwitchCurrent.Text = carMode
                    ? GetLocalizedText("bcCarSetCurrent", "Set as current car")
                    : BusTranslation("buttonUserTruckSwitchCurrent", "设为当前客车");

                if (carMode)
                {
                    // the car page can switch the driven car now (SetCurrentCar); the enabled
                    // state follows the selected row in UpdateCarActionState
                    buttonUserTruckSwitchCurrent.Enabled = false;
                    BusActionTooltip.SetToolTip(buttonUserTruckSwitchCurrent, GetLocalizedText("bcCarSwitchTooltip", "Set the selected car as the driven vehicle"));
                }
                else
                {
                    BusActionTooltip.SetToolTip(buttonUserTruckSwitchCurrent, "把选中的客车设为当前驾驶车辆");
                }
            }

            // 小车模式把四个含“客车”的共享按钮文案改为“小车”；这些按钮当前不可用。
            ApplyShareCaption(buttonShareTruckWholeTruckCopy, "buttonShareTruckWholeTruckCopy",
                "复制所有客车设置", GetLocalizedText("bcCarCopyAll", "Copy all car settings"), carMode);
            ApplyShareCaption(buttonShareTruckWholeTruckPaste, "buttonShareTruckWholeTruckPaste",
                "粘贴所有客车设置", GetLocalizedText("bcCarPasteAll", "Paste all car settings"), carMode);
            ApplyShareCaption(buttonShareTruckTruckDetailsCopy, "buttonShareTruckTruckDetailsCopy",
                "复制客车数据", GetLocalizedText("bcCarCopyData", "Copy car data"), carMode);
            ApplyShareCaption(buttonShareTruckTruckDetailsPaste, "buttonShareTruckTruckDetailsPaste",
                "粘贴客车数据", GetLocalizedText("bcCarPasteData", "Paste car data"), carMode);

            if (groupBoxUserTruckShareTruckSettings != null)
                groupBoxUserTruckShareTruckSettings.Text = carMode
                    ? GetLocalizedText("bcCarShareGroup", "Share car settings")
                    : BusTranslation("groupBoxUserTruckShareTruckSettings", "分享客车设置");

            // car "驾驶舱" part icon: swap the ETS2 placeholder for the dedicated car cabin
            //    art in 小车 mode, and restore the bus art when switching back.
            if (tableLayoutPanelTruckDetails != null)
            {
                Control[] cabinPanels = tableLayoutPanelTruckDetails.Controls.Find("TruckPartImg3", true);

                if (cabinPanels.Length > 0)
                {
                    Panel cabinPanel = cabinPanels[0] as Panel;

                    if (cabinPanel != null)
                    {
                        Image cabinArt = carMode && CarCabinIcon != null
                            ? CarCabinIcon
                            : (TruckPartsImg != null && TruckPartsImg.Length > 3 ? TruckPartsImg[3] : null);

                        if (cabinArt != null)
                            cabinPanel.BackgroundImage = new Bitmap(cabinArt, 32, 32);
                    }
                }
            }

            // 加载小车存档 tooltip: Simplified Chinese only
            if (buttonMainLoadSave != null)
            {
                bool zhCN = IsSimplifiedChineseUi();
                BusActionTooltip.SetToolTip(buttonMainLoadSave, carMode && zhCN
                    ? GetLocalizedText(CarLoadButtonTooltipKey, "In game version 1.62 the Chinese name is “passenger car”; the tool keeps the common name “car”.")
                    : "");
}

            if (carMode)
            {
                // the list may be shown on another monitor / scaling than when it was built
                UpdateCarRecordFont();
                FillCarRecordsList();
            }
            else
            {
                // leaving the car mode always drops the edit unlock
                carRecordEditMode = false;
                UpdateCarRecordsModeUi();
            }

            // company pages + vehicle list hold mode-specific rows (buses / cars / the stock
            //    truck garages). Refresh them on every mode switch, otherwise the previous mode's
            //    content stays on screen until the user clicks the page again (that missing
            //    refresh is what made the garage page still show trucks in car mode).
            if (listViewBusGarage != null)
                ConfigureGaragePageCaptions(carMode);

            if (SiiNunitData != null)
            {
                if (carMode)
                    FillCarGaragesList();
                else if (IsBusSave())
                    FillBusGaragesList();

                FillUserCompanyTrucksList();
            }
        }

        /// <summary>
        /// 小车档案页布局：左侧颜色列，右侧运输记录列表；客车模式恢复原布局。
        /// </summary>
        private void LayoutCarRecordsProfilePage()
        {
            LayoutProfileTab();
        }

        /// <summary>
        /// A share-settings caption: car mode uses the 小车 wording, bus mode keeps the
        /// normal translated text (the language file has no car-specific entry).
        /// </summary>
        private static void ApplyShareCaption(Control _control, string _resourceKey,
            string _busFallback, string _carText, bool _carMode)
        {
            if (_control == null)
                return;

            _control.Text = _carMode ? _carText : BusTranslation(_resourceKey, _busFallback);
        }

        private static string BusTranslation(string _controlName, string _fallback)
        {
            try
            {
                FormMain form = Application.OpenForms.OfType<FormMain>().FirstOrDefault();

                if (form != null && form.ResourceManagerMain != null)
                {
                    string text = form.ResourceManagerMain.GetString(_controlName);

                    if (!string.IsNullOrEmpty(text))
                        return text;
                }
            }
            catch
            { }

            return _fallback;
        }

        private static bool IsSimplifiedChineseUi()
        {
            string name = Thread.CurrentThread.CurrentUICulture.Name;

            return string.Equals(name, "zh-CN", StringComparison.OrdinalIgnoreCase)
                   || name.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase);
        }

        #endregion

        #region transport records (read-only by default)

        /// <summary>
        /// Fills the profile list with economy.car_job_log entries, newest first.
        /// ATS car profiles have no experience points, so this list *is* the rating stat.
        /// </summary>
        internal void FillCarRecordsList()
        {
            if (listViewCarRecords == null)
                return;

            if (groupBoxCarRecords != null && tabPageProfile != null)
                LayoutCarRecordsProfilePage();

            List<CarJobRecord> records = ReadCarJobRecords();

            listViewCarRecords.BeginUpdate();
            listViewCarRecords.Items.Clear();
            ((BusCarTableListView)listViewCarRecords).ResetTableMotion();

            List<CarJobRecord> ratingWindow = TakeNewestRecords(records, CarRatingWindow);

            double averageRating = ratingWindow.Count > 0
                ? ratingWindow.Average(x => (double)x.Rating)
                : 0;

            labelCarRecordsSummary.Text = records.Count > 0
                ? string.Format(GetLocalizedText("bcCarRecSummaryFormat", "Courier rating {0:0.0} / 5.0 (last {1}) · {2} transports"),
                    averageRating, Math.Min(CarRatingWindow, records.Count), records.Count)
                : GetLocalizedText("bcCarRecSummaryEmpty", "Courier rating -- · 0 transports");

            labelCarRecordsBonus.Text = BuildCarBonusText(records, averageRating);
            UpdateCarRecordsBonusRowHeight();

            for (int i = records.Count - 1; i >= 0; i--)
            {
                CarJobRecord item = records[i];

                string sourceCompany, sourceCity, targetCompany, targetCity;
                SplitLocationRef(item.Source, out sourceCompany, out sourceCity);
                SplitLocationRef(item.Destination, out targetCompany, out targetCity);

                ListViewItem row = new ListViewItem(FormatCarRecordStars(item.Rating));
                row.SubItems.Add(TranslateCarCargo(item.Cargo));
                row.SubItems.Add(FormatCarRecordDay(item.StartTime));
                row.SubItems.Add(TranslateCityName(sourceCity));
                row.SubItems.Add(TranslateCityName(targetCity));
                row.SubItems.Add(FormatCarRecordDistance(item.TravelledDistance));
                row.SubItems.Add(FormatCarRecordDuration(item.StartTime, item.EndTime));
                row.SubItems.Add(item.Reward.ToString(CultureInfo.InvariantCulture));
                row.ToolTipText = BuildCarRecordTooltip(item, sourceCompany, sourceCity, targetCompany, targetCity);
                row.Tag = item.EntryRef;

                // the distance cell keeps its record so the 英里/公里 toggle can re-format the
                // column without re-reading the savefile
                if (carRecordDistanceColumnIndex >= 0 && carRecordDistanceColumnIndex < row.SubItems.Count)
                    row.SubItems[carRecordDistanceColumnIndex].Tag = item;

                bool failed = item.Reward <= 0 && item.Rating <= 0;

                if (failed)
                {
                    row.ForeColor = Color.FromArgb(183, 28, 28);
                }
                else if (item.Rating >= 5)
                {
                    row.ForeColor = Color.FromArgb(21, 101, 192);
                }

                listViewCarRecords.Items.Add(row);
            }

            if (records.Count == 0)
            {
                ListViewItem empty = new ListViewItem(GetLocalizedText("bcCarRecNoRecords", "No transports yet"));
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
                listViewCarRecords.Items.Add(empty);
            }

            listViewCarRecords.EndUpdate();

            AutoSizeCarRecordColumns();
        }

        /// <summary>
        /// Makes every column as wide as its longest text (header or any cell) and centres
        /// the text. The ListView then scrolls horizontally when the sum of the widths is
        /// wider than the list itself.
        /// </summary>
        private void AutoSizeCarRecordColumns()
        {
            if (listViewCarRecords == null || listViewCarRecords.Columns.Count == 0)
                return;

            const int cellPadding = 18;
            const int minimumWidth = 26;

            int columnCount = listViewCarRecords.Columns.Count;
            int[] widths = new int[columnCount];

TextFormatFlags measureFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;

            for (int i = 0; i < columnCount; i++)
            {
                string header = listViewCarRecords.Columns[i].Text ?? "";

                widths[i] = TextRenderer.MeasureText(header, listViewCarRecords.Font,
                    Size.Empty, measureFlags).Width;

                // the star cells are drawn with their own bold symbol font, so the column has to
                // fit five of those glyphs even before the first row exists
                if (IsCarRecordStarColumn(i) && carRecordStarFont != null)
                {
                    string five = new string(CarRecordFullStar[0], 5);

                    widths[i] = Math.Max(widths[i],
                        TextRenderer.MeasureText(five, carRecordStarFont, Size.Empty, measureFlags).Width);
                }
            }

            foreach (ListViewItem item in listViewCarRecords.Items)
            {
                for (int i = 0; i < columnCount; i++)
                {
                    string text = i == 0
                        ? item.Text
                        : (i < item.SubItems.Count ? item.SubItems[i].Text : "");

                    if (string.IsNullOrEmpty(text))
                        continue;

                    Font font = IsCarRecordStarColumn(i) && carRecordStarFont != null
                        ? carRecordStarFont
                        : listViewCarRecords.Font;

                    int width = TextRenderer.MeasureText(text, font,
                        Size.Empty, measureFlags).Width;

                    if (width > widths[i])
                        widths[i] = width;
                }
            }

            listViewCarRecords.BeginUpdate();

            for (int i = 0; i < columnCount; i++)
            {
                listViewCarRecords.Columns[i].TextAlign = HorizontalAlignment.Center;
                listViewCarRecords.Columns[i].Width = Math.Max(minimumWidth, widths[i] + cellPadding);
            }

            listViewCarRecords.EndUpdate();
        }

        private bool IsCarRecordStarColumn(int _columnIndex)
        {
            return _columnIndex >= 0 && _columnIndex == carRecordStarColumnIndex;
        }

        internal void ClearCarRecords()
        {
            if (listViewCarRecords != null)
            {
                listViewCarRecords.Items.Clear();
                ((BusCarTableListView)listViewCarRecords).ResetTableMotion();
            }

            if (labelCarRecordsSummary != null)
                labelCarRecordsSummary.Text = GetLocalizedText("bcCarRecSummaryEmpty", "Courier rating -- · 0 transports");

            if (labelCarRecordsBonus != null)
            {
                labelCarRecordsBonus.Text = GetLocalizedText("bcCarRecBonusEmpty", "Estimated bonus --");
                UpdateCarRecordsBonusRowHeight();
            }

            carRecordEditMode = false;
            UpdateCarRecordsModeUi();
        }

        /// <summary>
        /// 额外奖励 = 评级加成（最近 25 条均值）+ 完美运输加成（全日志计数），两者相加。
        /// </summary>
        private static string BuildCarBonusText(List<CarJobRecord> _records, double _averageRating)
        {
            if (_records == null || _records.Count <= 0)
                return GetLocalizedText("bcCarRecBonusEmpty", "Estimated bonus --");

            double ratingBonus = CalculateRatingBonus(_averageRating);

            long perfectStreak = CalculatePerfectStreak(_records);
            long perfectTotal = _records.Count(x => x.IsPerfect);

            double perfectBonus = CalculatePerfectBonus(perfectStreak);
            double totalBonus = ratingBonus + perfectBonus;

            StringBuilder bonusText = new StringBuilder();
            bonusText.AppendLine(string.Format(GetLocalizedText("bcCarRecBonusStreak", "Consecutive perfect transports (five stars): {0} · {1} in total"),
                perfectStreak, perfectTotal));
            bonusText.AppendLine(string.Format(GetLocalizedText("bcCarRecBonusRating", "Base bonus of the current rating (last {0} transports): {1:+0.0;-0.0;0.0}%"),
                CarRatingWindow, ratingBonus));
            bonusText.AppendLine(string.Format(GetLocalizedText("bcCarRecBonusPerfect", "Extra perfect-transport bonus (five-star streak): {0:+0.0;-0.0;0.0}%"),
                perfectBonus));
            bonusText.Append(string.Format(GetLocalizedText("bcCarRecBonusTotal", "Total extra bonus: {0:+0.0;-0.0;0.0}%"),
                totalBonus));

            return bonusText.ToString();
        }

        /// <summary>
        /// 按 StartTime 稳定升序遍历，返回日志末尾的连续五星记录数，而非历史最长连续段。
        /// </summary>
        private static long CalculatePerfectStreak(List<CarJobRecord> _records)
        {
            if (_records == null || _records.Count <= 0)
                return 0;

            List<CarJobRecord> ordered = _records.OrderBy(x => x.StartTime).ToList();

            long best = 0;
            long run = 0;

            foreach (CarJobRecord record in ordered)
            {
                if (record.IsPerfect)
                {
                    run++;

                    if (run > best)
                        best = run;
                }
                else
                {
                    run = 0;
                }
            }

            return best;
        }

        /// <summary>
        /// 取最近 _count 条运输记录，按开始时间稳定排序。
        /// </summary>
        private static List<CarJobRecord> TakeNewestRecords(List<CarJobRecord> _records, int _count)
        {
            if (_records == null)
                return new List<CarJobRecord>();

            if (_records.Count <= _count)
                return _records;

            List<CarJobRecord> ordered = _records.OrderBy(x => x.StartTime).ToList();

            return ordered.GetRange(ordered.Count - _count, _count);
        }

        /// <summary>
        /// 按最近 25 条运输的平均评级计算评级加成。
        /// </summary>
        private static double CalculateRatingBonus(double _rating)
        {
            if (_rating <= 2.5)
                return 0.0;
            else if (_rating <= 3.5)
                return 10.0;
            else if (_rating <= 4.5)
                return 20.0;
            else if (_rating <= 5.0)
                return 30.0;
            else
                return 30.0;
        }

        /// <summary>
        /// 按全日志最长连续五星次数计算完美运输加成。
        /// </summary>
        private static double CalculatePerfectBonus(long _perfectCount)
        {
            if (_perfectCount <= 1)
                return 0.0;
            else if (_perfectCount <= 4)
                return 1.0;
            else if (_perfectCount <= 9)
                return 3.0;
            else if (_perfectCount <= 19)
                return 5.0;
            else
                return 10.0;
        }

        private void UpdateCarRecordsModeUi()
        {
            if (buttonCarRecordsEdit != null)
                buttonCarRecordsEdit.Text = carRecordEditMode
                    ? GetLocalizedText("bcCarRecEditExit", "Exit Edit Mode")
                    : GetLocalizedText("bcCarRecEditStart", "Experimental Edit");

            if (labelCarRecordsHint == null)
                return;

            if (carRecordEditMode)
            {
                labelCarRecordsHint.Text = GetLocalizedText("bcCarRecHintEdit", "Edit mode: double-click a record to change its rating or its raw data.");
                labelCarRecordsHint.ForeColor = Color.FromArgb(183, 28, 28);
            }
            else
            {
                labelCarRecordsHint.Text = GetLocalizedText("bcCarRecHintReadOnly", "Read-only mode: the records are shown for reference only.");
                labelCarRecordsHint.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            }
        }

        /// <summary>
        /// The bonus label carries four lines (perfect streak, rating bonus, perfect bonus,
        /// total), so its row is sized from the measured text instead of a fixed height -
        /// otherwise the last lines are clipped at 96 dpi and at every higher scaling factor.
        /// </summary>
        private void UpdateCarRecordsBonusRowHeight()
        {
            if (tableLayoutPanelCarRecordsLayout == null || labelCarRecordsBonus == null)
                return;

            TableLayoutPanel layout = tableLayoutPanelCarRecordsLayout;

            if (layout.RowStyles.Count < 2)
                return;

            // the group box has a fixed width, so its client area is the reliable measure here -
            // the label itself may still be unlaid-out (100 px default) when this runs at build
            int width = 0;

            if (groupBoxCarRecords != null)
                width = groupBoxCarRecords.ClientSize.Width - layout.Padding.Horizontal - 24;

            if (width <= 0 && labelCarRecordsBonus.Width > 0)
                width = labelCarRecordsBonus.Width;

            if (width <= 0)
                width = 360;

            Size measured = TextRenderer.MeasureText(labelCarRecordsBonus.Text, labelCarRecordsBonus.Font,
                new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl);

            // a one-line text ("预计收益增幅 --") keeps the compact height; the four-line
            // summary takes what it needs, capped so the list always keeps usable rows
            float height = Math.Max(24F, Math.Min(110F, measured.Height + 10F));

            if (Math.Abs(layout.RowStyles[1].Height - height) < 0.5F)
                return;

            layout.RowStyles[1].Height = height;
        }

        /// <summary>
        /// 按钮显示切换后的单位：当前英里显示“切换公里”，当前公里显示“切换英里”。
        /// </summary>
        private void UpdateCarRecordsDistanceUnitUi()
        {
            if (buttonCarRecordsDistanceUnit == null)
                return;

            bool miles = !string.Equals(carRecordDistanceUnit, CarRecordDistanceUnitKilometres,
                StringComparison.OrdinalIgnoreCase);

            buttonCarRecordsDistanceUnit.Text = miles
                ? GetLocalizedText("bcCarRecSwitchToKm", "Show km")
                : GetLocalizedText("bcCarRecSwitchToMiles", "Show mi");
        }

        private void buttonCarRecordsDistanceUnit_Click(object sender, EventArgs e)
        {
            bool miles = !string.Equals(carRecordDistanceUnit, CarRecordDistanceUnitKilometres,
                StringComparison.OrdinalIgnoreCase);

            carRecordDistanceUnit = miles ? CarRecordDistanceUnitKilometres : CarRecordDistanceUnitMiles;

            UpdateCarRecordsDistanceUnitUi();
            RefreshCarRecordDistances();
        }

        /// <summary>
        /// Re-formats the 里程 column (and the row tooltips, which repeat the distance) for the
        /// current unit. Only presentation changes: the raw travelled_distance/planned_distance
        /// values in the savefile are never rewritten.
        /// </summary>
        private void RefreshCarRecordDistances()
        {
            if (listViewCarRecords == null || carRecordDistanceColumnIndex < 0)
                return;

            listViewCarRecords.BeginUpdate();

            try
            {
                foreach (ListViewItem row in listViewCarRecords.Items)
                {
                    if (carRecordDistanceColumnIndex >= row.SubItems.Count)
                        continue;

                    CarJobRecord record = row.SubItems[carRecordDistanceColumnIndex].Tag as CarJobRecord;

                    if (record == null)
                        continue;

                    row.SubItems[carRecordDistanceColumnIndex].Text =
                        FormatCarRecordDistance(record.TravelledDistance);
                    row.ToolTipText = BuildCarRecordTooltip(record);
                }
            }
            finally
            {
                listViewCarRecords.EndUpdate();
            }

            AutoSizeCarRecordColumns();
        }

        private void buttonCarRecordsEdit_Click(object sender, EventArgs e)
        {
            if (!IsCarMode)
                return;

            if (carRecordEditMode)
            {
                carRecordEditMode = false;
                UpdateCarRecordsModeUi();
                return;
            }

            string carRecordRiskText = GetLocalizedText("bcCarRecRiskLine1",
                    "\"Experimental Edit\" directly modifies raw fields in your save file (car_job_log_entry), bypassing game validation.")
                + Environment.NewLine + Environment.NewLine
                + GetLocalizedText("bcCarRecRiskLine2",
                    "Double-click an entry to edit its star rating and three satisfaction metrics, or directly edit the entry's complete raw data (the actual text in the save file, containing all fields). Raw data will overwrite the entire entry block—only modify fields you recognize.")
                + Environment.NewLine + Environment.NewLine
                + GetLocalizedText("bcCarRecRiskLine3",
                    "Incorrect edits may corrupt your save file (preventing it from loading), cause glitched delivery logs, or break star rating statistics. If you are unfamiliar with the game's save file structure, do NOT use this feature.")
                + Environment.NewLine + Environment.NewLine
                + GetLocalizedText("bcCarRecRiskLine4",
                    "Backing up your save in this tool first is strongly recommended. After applying changes, you must also click “Save” on the main screen.")
                + Environment.NewLine + Environment.NewLine
                + GetLocalizedText("bcCarRecRiskQuestion", "Are you sure you want to enable Edit Mode?");

            DialogResult result = MessageBox.Show(this,
                carRecordRiskText,
                GetLocalizedText("bcCarRecRiskCaption", "Warning - Experimental Edit"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);

            if (result != DialogResult.Yes)
                return;

            carRecordEditMode = true;
            UpdateCarRecordsModeUi();
        }

        private void listViewCarRecords_DoubleClick(object sender, EventArgs e)
        {
            if (!IsCarMode || !carRecordEditMode)
                return;

            if (listViewCarRecords.SelectedItems.Count == 0)
                return;

            string entryRef = listViewCarRecords.SelectedItems[0].Tag as string;

            if (!IsRealRef(entryRef))
                return;

List<string> lines = RawSiiBlock.GetLines(SiiNunitData, entryRef);

            if (lines == null)
                return;

            CarJobRecord item = ParseCarJobRecord(entryRef, lines);

            if (item == null)
                return;

            // the editor works on the block exactly as the savefile holds it, so a record can be
            // repaired beyond the four rating values
            string rawText = string.Join(Environment.NewLine, lines.ToArray());

            using (FormCarRecordEditor editor = new FormCarRecordEditor(item.Cargo, item.Source, item.Destination,
                item.Rating, item.CargoSatisfaction, item.TimeSatisfaction, item.CarSatisfaction, rawText))
            {
                editor.StartPosition = FormStartPosition.CenterParent;

                if (editor.ShowDialog(this) != DialogResult.OK)
                    return;

                ApplyCarRecordRawText(entryRef, editor.RawText);
            }

            FillCarRecordsList();
        }

        /// <summary>
        /// Writes the whole edited block back (header + every attribute + closing brace). The
        /// counters of the editor rewrite their own attribute inside the same text, so this is
        /// the only write path and the raw text is always authoritative.
        /// </summary>
        private bool ApplyCarRecordRawText(string _entryRef, string _rawText)
        {
            List<string> newLines = RawSiiBlock.SplitLines(_rawText);
            string error = RawSiiBlock.ValidateEntryLines(newLines, _entryRef);

            if (error != null)
            {
                MessageBox.Show(this,
                    GetLocalizedText("bcCarRecRawNotWritten", "The raw data was not written back:") + Environment.NewLine + Environment.NewLine + error,
                    GetLocalizedText("bcCarRecRawInvalid", "Invalid raw data"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!RawSiiBlock.ReplaceLines(SiiNunitData, _entryRef, newLines))
            {
                MessageBox.Show(this,
                    GetLocalizedText("bcCarRecRawMissing", "The raw block of this transport record was not found in the save; nothing was changed."),
                    GetLocalizedText("bcCarRecEditCaption", "Edit transport record"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Writes an integer attribute into a raw block, adding the line when an older save
        /// does not have it yet.
        /// </summary>
        private static void SetRawInt(IList<string> _lines, string _field, int _value)
        {
            RawSiiBlock.SetInt(_lines, _field, _value);
        }

        private List<CarJobRecord> ReadCarJobRecords()
        {
            List<CarJobRecord> records = new List<CarJobRecord>();

            if (SiiNunitData == null || SiiNunitData.Economy == null)
                return records;

            string logRef = null;

            try
            {
                logRef = SiiNunitData.Economy.car_job_log;
            }
            catch
            {
                return records;
            }

            if (!IsRealRef(logRef))
                return records;

            Car_job_Log log = null;

            try
            {
                object block;

                if (SiiNunitData.SiiNitems.TryGetValue(logRef, out block))
                    log = block as Car_job_Log;
            }
            catch
            {
                log = null;
            }

            if (log == null || log.entries == null)
                return records;

            foreach (string entryRef in log.entries)
            {
                if (!IsRealRef(entryRef))
                    continue;

                List<string> lines = RawSiiBlock.GetLines(SiiNunitData, entryRef);

                if (lines == null)
                    continue;

                CarJobRecord item = ParseCarJobRecord(entryRef, lines);

                if (item != null)
                    records.Add(item);
            }

            return records;
        }

        private static CarJobRecord ParseCarJobRecord(string _entryRef, IList<string> _lines)
        {
            CarJobRecord item = new CarJobRecord();

            item.EntryRef = _entryRef;
            item.Source = RawSiiBlock.GetRawValue(_lines, "source") ?? "";
            item.Destination = RawSiiBlock.GetRawValue(_lines, "destination") ?? "";
            item.Cargo = CleanQuotes(RawSiiBlock.GetRawValue(_lines, "cargo"));
            item.Job = CleanQuotes(RawSiiBlock.GetRawValue(_lines, "job"));
            item.AssignedCar = CleanQuotes(RawSiiBlock.GetRawValue(_lines, "assigned_car"));
            item.Reward = GetLong(_lines, "reward");
            item.Fines = GetLong(_lines, "fines");
            item.TravelledDistance = GetLong(_lines, "travelled_distance");
            item.PlannedDistance = GetLong(_lines, "planned_distance");
            item.CargoDamage = RawSiiBlock.GetDouble(_lines, "cargo_damage", 0);
            item.Rating = RawSiiBlock.GetInt(_lines, "rating_lvl", 0);
            item.CargoSatisfaction = RawSiiBlock.GetInt(_lines, "cargo_satisfaction", 0);
            item.TimeSatisfaction = RawSiiBlock.GetInt(_lines, "time_satisfaction", 0);
            item.CarSatisfaction = RawSiiBlock.GetInt(_lines, "car_satisfaction", 0);
            item.ProvisionalReward = GetLong(_lines, "provisional_reward");
            item.StartTime = GetLong(_lines, "start_time");
            item.EndTime = GetLong(_lines, "end_time");

            string quick = RawSiiBlock.GetRawValue(_lines, "is_quick_job");
            item.IsQuickJob = string.Equals(quick, "true", StringComparison.OrdinalIgnoreCase);

            return item;
        }

        private static long GetLong(IList<string> _lines, string _field)
        {
            string raw = RawSiiBlock.GetRawValue(_lines, _field);

            long value;

            if (!string.IsNullOrEmpty(raw)
                && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                return value;

            return 0;
        }

        private static string CleanQuotes(string _value)
        {
            if (_value == null)
                return "";

            return _value.Trim().Trim('"');
        }

/// <summary>
        /// 将 rating_lvl 限制到 0–5，并用 ★/☆ 格式化为五个星级字符。
        /// </summary>
        private static string FormatCarRecordStars(int _rating)
        {
            int full = _rating < 0 ? 0 : (_rating > 5 ? 5 : _rating);

            StringBuilder stars = new StringBuilder(10);

            for (int i = 0; i < 5; i++)
                stars.Append(i < full ? CarRecordFullStar : CarRecordEmptyStar);

            return stars.ToString();
        }

        private static string FormatCarRecordDay(long _gameMinutes)
        {
            if (_gameMinutes <= 0)
                return "--";

            return ((_gameMinutes / 1440) + 1).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 运输记录里程：存档存公里，按本列表单位换算。
        /// </summary>
        private string FormatCarRecordDistance(long _kilometres)
        {
            bool miles = !string.Equals(carRecordDistanceUnit, CarRecordDistanceUnitKilometres,
                StringComparison.OrdinalIgnoreCase);

            double distance = miles ? _kilometres * km_to_mile : _kilometres;
            string unit = miles ? CarRecordDistanceUnitMiles : CarRecordDistanceUnitKilometres;

            return distance.ToString("0", CultureInfo.InvariantCulture) + " " + unit;
        }

        private static string FormatCarRecordDuration(long _startTime, long _endTime)
        {
            long minutes = _endTime - _startTime;

            if (minutes <= 0)
                return "--";

            if (minutes < 1)
                minutes = 1;

            long hours = minutes / 60;
            long mins = minutes % 60;

            if (hours == 0)
                return string.Format("{0}m", mins);
            else
                return string.Format("{0}h {1}m", hours, mins);
        }

        private static void SplitLocationRef(string _ref, out string _company, out string _city)
        {
            _company = "";
            _city = "";

            string value = CleanQuotes(_ref);

            if (value.Length == 0)
                return;

            if (value.StartsWith("company.", StringComparison.OrdinalIgnoreCase))
                value = value.Substring("company.".Length);

            string[] parts = value.Split(new char[] { '.' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 3)
            {
                _company = parts[parts.Length - 2];
                _city = parts[parts.Length - 1];
            }
            else if (parts.Length == 2)
            {
                _company = parts[0];
                _city = parts[1];
            }
            else
            {
                _city = value;
            }
        }

        private string BuildCarRecordTooltip(CarJobRecord _item)
        {
            string sourceCompany, sourceCity, targetCompany, targetCity;

            SplitLocationRef(_item.Source, out sourceCompany, out sourceCity);
            SplitLocationRef(_item.Destination, out targetCompany, out targetCity);

            return BuildCarRecordTooltip(_item, sourceCompany, sourceCity, targetCompany, targetCity);
        }

        private string BuildCarRecordTooltip(CarJobRecord _item, string _sourceCompany, string _sourceCity,
                                             string _targetCompany, string _targetCity)
        {
            List<string> lines = new List<string>();

            lines.Add(string.Format(GetLocalizedText("bcCarRecTipDay", "Day {0}  {1}"),
                _item.StartTime > 0 ? (_item.StartTime / 1440) + 1 : 0,
                FormatCarRecordClock(_item.StartTime)));

            lines.Add(string.Format("{0} · {1} → {2} · {3}",
                TranslateCarCompany(_sourceCompany), TranslateCityName(_sourceCity),
                TranslateCarCompany(_targetCompany), TranslateCityName(_targetCity)));

            lines.Add(string.Format(GetLocalizedText("bcCarRecTipJob", "Job: {0}{1}"),
                TranslateCarCargo(_item.Cargo),
                _item.IsQuickJob ? GetLocalizedText("bcCarRecTipQuickJob", " (quick job)") : ""));
            lines.Add(string.Format(GetLocalizedText("bcCarRecTipDistance", "Distance: {0} (planned {1})"),
                FormatCarRecordDistance(_item.TravelledDistance),
                FormatCarRecordDistance(_item.PlannedDistance)));
            lines.Add(string.Format(GetLocalizedText("bcCarRecTipDuration", "Duration: {0} (h:mm)"), FormatCarRecordDuration(_item.StartTime, _item.EndTime)));
            lines.Add(string.Format(GetLocalizedText("bcCarRecTipRating", "Rating (rating_lvl): {0}/5 · satisfaction cargo {1}/2 · time {2}/2 · vehicle {3}/2"),
                _item.Rating, _item.CargoSatisfaction, _item.TimeSatisfaction, _item.CarSatisfaction));
            lines.Add(string.Format(GetLocalizedText("bcCarRecTipIncome", "Income: {0} (game estimate {1})"),
                _item.Reward.ToString("N0", CultureInfo.InvariantCulture),
                _item.ProvisionalReward.ToString("N0", CultureInfo.InvariantCulture)));
            lines.Add(string.Format(GetLocalizedText("bcCarRecTipCargoDamage", "Cargo damage: {0:0.0}% (historical record, cannot be repaired)"), _item.CargoDamage));

            if (!string.IsNullOrEmpty(_item.AssignedCar))
                lines.Add(GetLocalizedText("bcCarRecTipVehicle", "Vehicle: ") + _item.AssignedCar);

            return string.Join("\r\n", lines);
        }

        private static string FormatCarRecordClock(long _gameMinutes)
        {
            if (_gameMinutes <= 0)
                return "--";

            long minutesOfDay = _gameMinutes % 1440;

            return string.Format("{0:00}:{1:00}", minutesOfDay / 60, minutesOfDay % 60);
        }

        private string TranslateCarCompany(string _company)
        {
            if (string.IsNullOrEmpty(_company))
                return "--";

            try
            {
                string translated;

                if (CompaniesLngDict != null && CompaniesLngDict.TryGetValue(_company, out translated)
                    && !string.IsNullOrEmpty(translated))
                    return translated;
            }
            catch
            { }

            return PrettifyCode(_company);
        }

        private string TranslateCarCargo(string _cargo)
        {
            if (string.IsNullOrEmpty(_cargo))
                return "--";

            try
            {
                string translated;

                if (CargoLngDict != null && CargoLngDict.TryGetValue(_cargo, out translated)
                    && !string.IsNullOrEmpty(translated))
                    return translated;
            }
            catch
            { }

            // The car cargo ids are short and readable as-is ("pdoc", "prod_smpl");
            // keeping the raw id is both exact and narrow enough for the list column.
            return _cargo;
        }

        private static string PrettifyCode(string _code)
        {
            if (string.IsNullOrEmpty(_code))
                return "--";

            string text = _code.Replace('_', ' ').Trim();

            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text);
        }

        #endregion

        #region car job helpers

        internal string GetCurrentCarJobVehicleRef()
        {
            if (SiiNunitData == null)
                return "null";

            List<string> lines = GetCurrentCarJobBlockLines();

            if (lines == null)
                return "null";

            string carRef = RawSiiBlock.GetRawValue(lines, "company_car");

            return IsRealRef(carRef) ? carRef.Trim() : "null";
        }

        /// <summary>
        /// player_car_job is still an Unidentified block: the running job (and its cargo
        /// damage) is read and written as raw lines so nothing else changes.
        /// </summary>
        private List<string> GetCurrentCarJobBlockLines()
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
                return null;

            string jobRef;

            try
            {
                jobRef = SiiNunitData.Player.current_car_job;
            }
            catch
            {
                return null;
            }

            if (!IsRealRef(jobRef))
                return null;

            return RawSiiBlock.GetLines(SiiNunitData, jobRef);
        }

        /// <summary>
        /// Owned cars as stored in the save (player.cars). A car lent by a running job is not
        /// owned and must not appear here.
        /// </summary>
        internal List<string> GetOwnedCarRefs()
        {
            List<string> owned = new List<string>();

            if (SiiNunitData == null || SiiNunitData.Player == null)
                return owned;

            try
            {
                if (SiiNunitData.Player.cars != null)
                    owned.AddRange(SiiNunitData.Player.cars.Where(x => IsRealRef(x)));
            }
            catch
            {
                owned.Clear();
            }

            return owned;
        }

        /// <summary>
        /// 当前使用的小车：任务借车优先，否则取 assigned_vehicles 指定的车位。
        /// </summary>
        internal string GetCurrentCarRef()
        {
            if (SiiNunitData == null || SiiNunitData.Player == null)
                return "null";

            string jobCar = GetCurrentCarJobVehicleRef();

            if (IsRealRef(jobCar))
                return jobCar;

            if (!IsCarVehicleMode())
                return "null";

            string assigned = null;

            try
            {
                assigned = SiiNunitData.Player.assigned_vehicles;
            }
            catch
            {
                assigned = null;
            }

            foreach (KeyValuePair<string, Player_Vehicles> slot in GetVehicleSlots())
                if (slot.Key == assigned && IsRealRef(slot.Value.vehicle) && IsOwnedCar(slot.Value.vehicle))
                    return slot.Value.vehicle;

            return "null";
        }

        /// <summary>
        /// 仅读取 assigned_vehicles_mode；字段缺失或为空时按旧存档兼容为小车模式。
        /// </summary>
        private bool IsCarVehicleMode()
        {
            string mode;

            try
            {
                mode = SiiNunitData.Player.assigned_vehicles_mode;
            }
            catch
            {
                return true;
            }

            if (string.IsNullOrEmpty(mode))
                return true;

            return string.Equals(mode, "car", StringComparison.OrdinalIgnoreCase);
        }

        internal bool IsOwnedCar(string _carRef)
        {
            if (SiiNunitData == null || SiiNunitData.Player == null || !IsRealRef(_carRef))
                return false;

            try
            {
                return SiiNunitData.Player.cars != null && SiiNunitData.Player.cars.Contains(_carRef);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 切换当前小车：重指 assigned_vehicles 和停车车位，两个模式字段写为 car。
        /// </summary>
        internal bool SetCurrentCar(string _carRef, out string _error)
        {
            _error = "";

            if (SiiNunitData == null || SiiNunitData.Player == null)
            {
                _error = GetLocalizedText("bcSatNoSave", "No save loaded.");
                return false;
            }

            if (!IsRealRef(_carRef) || !IsOwnedCar(_carRef))
            {
                _error = GetLocalizedText("bcCarNoSelection", "No valid owned car is selected.");
                return false;
            }

            List<KeyValuePair<string, Player_Vehicles>> slots = GetVehicleSlots();

            if (slots.Count == 0)
            {
                _error = GetLocalizedText("bcCarNoVehicleSlots", "The save has no vehicle slots (player_vehicles).");
                return false;
            }

            string assignedSlotKey;

            try
            {
                assignedSlotKey = SiiNunitData.Player.assigned_vehicles;
            }
            catch
            {
                assignedSlotKey = null;
            }

            // The parked slot of the car in use. Only slots holding an OWNED CAR count - the same
            // profile also parks trucks in this list and they must not be taken for the car slot.
            string carSlotKey = null, oldCarRef = null;

            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                if (IsOwnedCar(slot.Value.vehicle) && IsRealRef(NormalizeCityRef(slot.Value.stored_vehicle_city)))
                {
                    carSlotKey = slot.Key;
                    oldCarRef = slot.Value.vehicle;
                    break;
                }

            // No parked car (e.g. it was just bought): fall back to the car assigned right now.
            if (carSlotKey == null)
                foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                    if (slot.Key == assignedSlotKey && IsOwnedCar(slot.Value.vehicle))
                    {
                        carSlotKey = slot.Key;
                        oldCarRef = slot.Value.vehicle;
                        break;
                    }

            // Still nothing: take the first slot that holds an owned car.
            if (carSlotKey == null)
                foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                    if (IsOwnedCar(slot.Value.vehicle))
                    {
                        carSlotKey = slot.Key;
                        oldCarRef = slot.Value.vehicle;
                        break;
                    }

            if (carSlotKey == null)
            {
                _error = GetLocalizedText("bcCarNoUsableSlot", "No usable vehicle slot was found; drive the car in the game once first.");
                return false;
            }

            // The assigned slot must not be a truck's parking slot: keep it when it is empty,
            // holds a car, or already points at the car being switched to.
            string targetAssigned = null;

            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
            {
                if (slot.Key != assignedSlotKey)
                    continue;

                bool blocksTruckParking = IsRealRef(slot.Value.vehicle)
                                          && !IsOwnedCar(slot.Value.vehicle)
                                          && IsRealRef(NormalizeCityRef(slot.Value.stored_vehicle_city));

                if (!blocksTruckParking)
                    targetAssigned = slot.Key;
            }

            if (targetAssigned == null)
                foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                    if (slot.Key != carSlotKey && !IsRealRef(slot.Value.vehicle))
                    {
                        targetAssigned = slot.Key;
                        break;
                    }

            if (targetAssigned == null)
                targetAssigned = carSlotKey;

            if (oldCarRef != _carRef)
            {
                // repoint the parked slot and the assigned twin of the car that was in use
                foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
                    if (slot.Value.vehicle == oldCarRef)
                        slot.Value.vehicle = _carRef;
            }

            foreach (KeyValuePair<string, Player_Vehicles> slot in slots)
            {
                if (slot.Key == carSlotKey)
                    slot.Value.vehicle = _carRef;

                if (slot.Key == targetAssigned)
                    slot.Value.vehicle = _carRef;
            }

            try
            {
                SiiNunitData.Player.assigned_vehicles = targetAssigned;
                SiiNunitData.Player.assigned_vehicles_mode = "car";
                SiiNunitData.Player.my_vehicles_mode = "car";
            }
            catch
            {
                _error = GetLocalizedText("bcCarAssignFailed", "Failed to write player.assigned_vehicles.");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 在车库页列出已拥有小车；当前驾驶、城市和州来自 player_vehicles 车位。
        /// </summary>
        internal void FillCarGaragesList()
        {
            if (listViewBusGarage == null)
                return;

            ConfigureGaragePageCaptions(true);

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

            List<string> owned = GetOwnedCarRefs();
            string currentRef = GetCurrentCarRef();

            if (labelBusGarageSummary != null)
                labelBusGarageSummary.Text = string.Format(GetLocalizedText("bcCarGarageSummary", "Owned cars: {0}"), owned.Count);

            foreach (string carRef in owned)
            {
                Vehicle vehicle = FindVehicleBlock(carRef);

                string model = vehicle != null
                    ? TranslateCarModel(ResolveCarModelKey(vehicle))
                    : GetLocalizedText("bcCarUnknownModel", "Unknown model");

                string city = GetStoredVehicleCity(carRef);
                bool parkedInGarage = false;
                string state;

                if (carRef == currentRef)
                    state = GetLocalizedText("bcCarStateCurrent", "Current");
                else if (!IsRealRef(city))
                    state = GetLocalizedText("bcCarStateUnparked", "Not parked");
                else if (IsOwnedGarageCity(city))
                {
                    state = GetLocalizedText("bcCarStateInGarage", "Parked in garage");
                    parkedInGarage = true;
                }
                else
                    state = GetLocalizedText("bcCarStateInCity", "Parked in city");

                ListViewItem row = new ListViewItem(model);
                row.SubItems.Add(ReadPlate(vehicle));
                row.SubItems.Add(state);
                row.SubItems.Add(IsRealRef(city) ? TranslateCityName(city) : "--");
                row.SubItems.Add(string.Format("{0:N0} km", ReadOdometer(vehicle)));
                row.Tag = carRef;

                if (carRef == currentRef)
                {
                    if (busGarageCurrentFont == null)
                        busGarageCurrentFont = CompanyUiFont;

                    row.Font = busGarageCurrentFont;
                    row.ForeColor = Color.FromArgb(21, 101, 192);
                }
                else if (parkedInGarage)
                    row.SubItems[2].ForeColor = Color.FromArgb(46, 125, 50);

                listViewBusGarage.Items.Add(row);
            }

            if (owned.Count == 0)
            {
                ListViewItem empty = new ListViewItem(GetLocalizedText("bcCarNoOwnedCars", "No owned cars in the save"));
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("--");
                empty.SubItems.Add("0 km");
                empty.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
                listViewBusGarage.Items.Add(empty);
            }

            listViewBusGarage.EndUpdate();
        }

        /// <summary>
        /// 按当前模式填充车库页；读档后调用。
        /// </summary>
        internal void FillGarageListForCurrentMode()
        {
            if (IsCarMode)
                FillCarGaragesList();
            else
                FillBusGaragesList();
        }

        internal string ResolveCarModelKey(Vehicle _vehicle)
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
                    if (string.Equals(parts[i], "car", StringComparison.OrdinalIgnoreCase))
                        return parts[i + 1];
            }

            return "";
        }

        internal string TranslateCarModel(string _modelKey)
        {
            if (string.IsNullOrEmpty(_modelKey))
                return GetLocalizedText("bcCarUnknownModel", "Unknown model");

            string translated = null;

            if (TruckBrandsLngDict != null && TruckBrandsLngDict.TryGetValue(_modelKey, out translated))
                if (!string.IsNullOrEmpty(translated))
                    return translated;

            // 1.62 小车品牌名回退表，键为 /def/vehicle/car/ 下的文件夹名。
            switch (_modelKey.ToLowerInvariant())
            {
                case "ford.victoria_06":
                    return "Ford Crown Victoria 2006";
                case "ford.f150_23":
                    return "Ford F-150";
                case "ford.bronco_24":
                    return "Ford Bronco 2024";
                case "ford.mustang_67":
                    return "Ford Mustang 1967";
            }

            string pretty = "";

            foreach (string word in _modelKey.Split(new char[] { '.', '_' }, StringSplitOptions.RemoveEmptyEntries))
                pretty += TextUtilities.CapitalizeWord(word) + " ";

            return pretty.TrimEnd(new char[] { ' ' });
        }

        /// <summary>
        /// 仅对自有小车启用“设为当前小车”，并同步刷新车库列表。
        /// </summary>
        internal void UpdateCarActionState()
        {
            if (!IsCarMode)
                return;

            if (buttonUserTruckSwitchCurrent != null)
            {
                string selectedCar = null;

                if (comboBoxUserTruckCompanyTrucks != null && comboBoxUserTruckCompanyTrucks.SelectedValue != null)
                    selectedCar = comboBoxUserTruckCompanyTrucks.SelectedValue.ToString();

                bool owned = IsOwnedCar(selectedCar);

                buttonUserTruckSwitchCurrent.Enabled = owned;
                BusActionTooltip.SetToolTip(buttonUserTruckSwitchCurrent,
                    owned ? GetLocalizedText("bcCarSwitchTooltip", "Set the selected car as the driven vehicle")
                          : GetLocalizedText("bcCarQuickJobTooltip", "This vehicle is provided by the job (quick job), not owned by the player, so it cannot be set as the current car"));
            }

            FillCarGaragesList();
        }

        #endregion

        #region cargo damage

        /// <summary>
        /// 打开当前小车任务的货物信息窗（含修复货损）。
        /// </summary>
        internal void OpenCarCargoDialog()
        {
            if (!IsCarMode || SiiNunitData == null)
                return;

            List<string> lines = GetCurrentCarJobBlockLines();
            bool hasJob = lines != null;

            string cargoRaw = hasJob ? CleanQuotes(RawSiiBlock.GetRawValue(lines, "cargo")) : "";
            string cargoName = TranslateCarCargo(cargoRaw);

            string sourceRaw = hasJob ? CleanQuotes(RawSiiBlock.GetRawValue(lines, "source_company")) : "";
            string targetRaw = hasJob ? CleanQuotes(RawSiiBlock.GetRawValue(lines, "target_company")) : "";
            string sourceCity, targetCity, sourceCompany, targetCompany;
            SplitLocationRef(sourceRaw, out sourceCompany, out sourceCity);
            SplitLocationRef(targetRaw, out targetCompany, out targetCity);

            string route = TranslateCarCompany(sourceCompany) + " → " + TranslateCarCompany(targetCompany);
            string detail = string.Format(GetLocalizedText("bcCarCargoDetailJob", "Job: {0}"), hasJob ? CleanQuotes(RawSiiBlock.GetRawValue(lines, "job")) : "--")
                + "\r\n"
                + string.Format(GetLocalizedText("bcCarCargoDetailDistance", "Planned distance: {0}    Driven: {1}"),
                    hasJob ? FormatCarRecordDistance(GetLong(lines, "planned_distance")) : "--",
                    hasJob ? FormatCarRecordDistance(GetLong(lines, "travelled_distance")) : "--");

            double damage = hasJob ? RawSiiBlock.GetDouble(lines, "cargo_damage", 0) : 0;

            using (FormCarCargoEditor editor = new FormCarCargoEditor(SiiNunitData, cargoName, route, detail, damage, hasJob))
            {
                editor.StartPosition = FormStartPosition.CenterParent;
                DialogResult result = editor.ShowDialog(this);

                if (result == DialogResult.OK)
                {
                    FillUserCompanyTrucksList();
                }
            }
        }

        /// <summary>
        /// 小车模式“修全部”：车损与 cargo_damage 一并清零；返回是否写入。
        /// </summary>
        internal bool RepairCarCargoDamage()
        {
            if (!IsCarMode)
                return false;

            List<string> lines = GetCurrentCarJobBlockLines();

            if (lines == null)
                return false;

            if (!RawSiiBlock.SetRawValue(lines, "cargo_damage", RawSiiBlock.FormatFloat(0)))
            {
                int close = lines.FindLastIndex(x => x != null && x.Trim() == "}");

                if (close < 0)
                    close = lines.Count;

                lines.Insert(close, " cargo_damage: " + RawSiiBlock.FormatFloat(0));
            }


            return true;
        }

        #endregion
    }
}


