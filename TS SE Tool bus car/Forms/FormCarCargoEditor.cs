using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    /// <summary>
    /// 小车（ATS）“货物信息”弹窗：点击小车页的货物图标后显示当前运输任务的
    /// 货物、路线、里程与货损程度，并提供“修复货物”按钮（把 cargo_damage 写 0）。
    /// 显示用的文本由 FormMain 预先翻译好后传入；写盘只通过 RawSiiBlock 改
    /// player_car_job 的 cargo_damage 一行，其余字段原样保留。
    /// </summary>
    internal sealed class FormCarCargoEditor : Form
    {
        private readonly SiiNunit _data;
        private double _damage;
        private readonly bool _hasJob;

        private Label _damageText;
        private Panel _damageBar;
        private Button _repairButton;
        private Label _statusLabel;

        internal FormCarCargoEditor(SiiNunit _sii, string _cargo, string _route,
                                    string _detail, double damage, bool hasJob)
        {
            _data = _sii;
            _hasJob = hasJob;
            _damage = damage < 0 ? 0 : (damage > 1 ? 1 : damage);

            BuildUi(_cargo, _route, _detail);
            UiFonts.Apply(this);
            LoadDamage();
        }

        #region UI

        private void BuildUi(string _cargo, string _route, string _detail)
        {
            Text = FormMain.GetLocalizedText("bcCargoDlgTitle", "Cargo info");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 320);
            Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Regular);

            // Explicit row layout: DockStyle.Top stacks in reverse add order, which would
            // show the fields bottom-up. A TableLayoutPanel keeps them in a fixed order.
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(14);
            root.ColumnCount = 1;
            root.RowCount = 9;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            Controls.Add(root);

            Label header = new Label();
            header.Name = "labelCarCargoHeader";
            header.Dock = DockStyle.Fill;
            header.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Regular);
            header.Text = string.Format(FormMain.GetLocalizedText("bcCargoDlgCargo", "Cargo: {0}"),
                string.IsNullOrEmpty(_cargo) ? "--" : _cargo);
            root.Controls.Add(header, 0, 0);

            Label route = new Label();
            route.Name = "labelCarCargoRoute";
            route.Dock = DockStyle.Fill;
            route.Text = string.Format(FormMain.GetLocalizedText("bcCargoDlgRoute", "Route: {0}"),
                string.IsNullOrEmpty(_route) ? "--" : _route);
            root.Controls.Add(route, 0, 1);

            Label detail = new Label();
            detail.Name = "labelCarCargoDetail";
            detail.Dock = DockStyle.Fill;
            detail.Text = _detail ?? "";
            detail.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            root.Controls.Add(detail, 0, 2);

            Label damageCaption = new Label();
            damageCaption.Text = FormMain.GetLocalizedText("bcCargoDlgDamageCaption", "Cargo damage");
            damageCaption.Dock = DockStyle.Fill;
            damageCaption.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
            root.Controls.Add(damageCaption, 0, 3);

            _damageBar = new Panel();
            _damageBar.Name = "panelCarCargoDamageBar";
            _damageBar.Dock = DockStyle.Fill;
            _damageBar.BorderStyle = BorderStyle.FixedSingle;
            _damageBar.Paint += damageBar_Paint;
            root.Controls.Add(_damageBar, 0, 4);

            _damageText = new Label();
            _damageText.Name = "labelCarCargoDamageText";
            _damageText.Dock = DockStyle.Fill;
            _damageText.TextAlign = ContentAlignment.MiddleCenter;
            root.Controls.Add(_damageText, 0, 5);

            _statusLabel = new Label();
            _statusLabel.Name = "labelCarCargoStatus";
            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.ForeColor = Color.FromKnownColor(KnownColor.GrayText);
            _statusLabel.Text = _hasJob ? "" : FormMain.GetLocalizedText("bcCargoDlgNoJob", "There is no running car transport job.");
            root.Controls.Add(_statusLabel, 0, 6);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.WrapContents = false;

            Button close = new Button();
            close.Text = FormMain.GetLocalizedText("bcCargoDlgClose", "Close");
            close.Width = 84;
            close.Height = 30;
            close.Margin = new Padding(6, 4, 0, 4);
            close.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(close);

            _repairButton = new Button();
            _repairButton.Name = "buttonCarCargoRepairDialog";
            _repairButton.Text = FormMain.GetLocalizedText("bcCargoDlgRepair", "Repair cargo (damage to zero)");
            _repairButton.Width = 168;
            _repairButton.Height = 30;
            _repairButton.Margin = new Padding(0, 4, 6, 4);
            _repairButton.Click += repairButton_Click;
            buttons.Controls.Add(_repairButton);

            root.Controls.Add(buttons, 0, 8);
            CancelButton = close;
        }

        private void damageBar_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = _damageBar.ClientRectangle;

            g.Clear(Color.White);

            if (_damage > 0.0001)
            {
                int fill = (int)(bounds.Width * _damage);
                using (SolidBrush brush = new SolidBrush(Graphics_TSSET.GetProgressbarColor((float)_damage)))
                    g.FillRectangle(brush, 0, 0, fill, bounds.Height);
            }
        }

        private void LoadDamage()
        {
            if (!_hasJob)
                _damageText.Text = FormMain.GetLocalizedText("bcCargoDlgDamageNone", "Cargo damage: --");
            else if (_damage <= 0.0001)
                _damageText.Text = FormMain.GetLocalizedText("bcCargoDlgDamageZero", "Cargo damage 0% (cargo intact)");
            else
                _damageText.Text = string.Format(FormMain.GetLocalizedText("bcCargoDlgDamagePercent", "Cargo damage {0:0.0}%"), _damage * 100.0);

            _repairButton.Enabled = _hasJob && _damage > 0.0001;
            _damageBar.Invalidate();
        }

        #endregion

        #region actions

        private void repairButton_Click(object sender, EventArgs e)
        {
            if (!_hasJob || _data == null)
                return;

            List<string> lines = GetCurrentCarJobLines();

            if (lines == null)
            {
                _statusLabel.Text = FormMain.GetLocalizedText("bcCargoDlgNoJobNoChange", "No running transport job was found; nothing was changed.");
                _statusLabel.ForeColor = Color.Firebrick;
                return;
            }

            if (!RawSiiBlock.SetRawValue(lines, "cargo_damage", RawSiiBlock.FormatFloat(0)))
            {
                int close = lines.FindLastIndex(x => x != null && x.Trim() == "}");

                if (close < 0)
                    close = lines.Count;

                lines.Insert(close, " cargo_damage: " + RawSiiBlock.FormatFloat(0));
            }

            _damage = 0;
            LoadDamage();
            _statusLabel.Text = FormMain.GetLocalizedText("bcCargoDlgRepaired", "Cargo repaired, damage is zero. Click “Save savefile” on the main page.");
            _statusLabel.ForeColor = Color.FromArgb(46, 125, 50);

            DialogResult = DialogResult.OK;
        }

        /// <summary>
        /// </summary>
        private List<string> GetCurrentCarJobLines()
        {
            try
            {
                if (_data.Player == null)
                    return null;

                string jobRef = _data.Player.current_car_job;

                if (string.IsNullOrEmpty(jobRef) || jobRef == "null")
                    return null;

                return RawSiiBlock.GetLines(_data, jobRef);
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
