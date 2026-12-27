using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace TS_SE_Tool
{
    /// <summary>
    /// 空库位分配的二次确认窗口：司机当前槽位有卡车时，让玩家选择
    /// 只移动司机，还是把司机和这辆卡车一起移到目标库位。
    /// </summary>
    internal sealed class FormDriverEditorAssignModeDialog : Form
    {
        private readonly RadioButton radioDriverOnly;
        private readonly RadioButton radioWithTruck;

        internal FormDriverEditorAssignModeDialog(
            string driverName, string garageName, int slotNumber, string truckName)
        {
            Text = L("driverEditorAssignConfirmTitle", "Assign driver", "分配司机");
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(520, 276);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = SystemColors.Control;

            Label header = new Label
            {
                AutoSize = false,
                Location = new Point(16, 14),
                Size = new Size(488, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = String.Format(L("driverEditorAssignModeHeader",
                    "Assign {0} to {1}, slot {2}.", "将 {0} 分配到 {1} 的 {2} 号位。"),
                    driverName, garageName, slotNumber)
            };
            Controls.Add(header);

            Label truckLabel = new Label
            {
                AutoSize = false,
                Location = new Point(16, 46),
                Size = new Size(488, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.DimGray,
                Text = String.Format(L("driverEditorAssignCurrentTruck",
                    "Current truck: {0}", "当前卡车：{0}"), truckName)
            };
            Controls.Add(truckLabel);

            radioDriverOnly = new RadioButton
            {
                AutoSize = true,
                Location = new Point(22, 82),
                Checked = true,
                Text = L("driverEditorAssignDriverOnly", "Assign the driver only", "只分配驾驶员")
            };
            Controls.Add(radioDriverOnly);

            Label driverOnlyHint = new Label
            {
                AutoSize = false,
                Location = new Point(42, 108),
                Size = new Size(462, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.DimGray,
                Text = L("driverEditorAssignDriverOnlyHint",
                    "The truck in the old slot stays behind.", "旧库位的卡车留在原处。")
            };
            Controls.Add(driverOnlyHint);

            radioWithTruck = new RadioButton
            {
                AutoSize = true,
                Location = new Point(22, 150),
                Text = L("driverEditorAssignWithTruck",
                    "Assign the driver and truck together", "驾驶员和卡车一起分配")
            };
            Controls.Add(radioWithTruck);

            Label withTruckHint = new Label
            {
                AutoSize = false,
                Location = new Point(42, 176),
                Size = new Size(462, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.DimGray,
                Text = L("driverEditorAssignWithTruckHint",
                    "Move the current truck with the driver to the target slot; the old slot becomes empty.",
                    "把当前卡车和司机一起移到目标库位；原库位清空。")
            };
            Controls.Add(withTruckHint);

            Button buttonOK = new Button
            {
                Location = new Point(310, 228),
                Size = new Size(90, 30),
                Text = L("buttonOK", "OK", "确定"),
                DialogResult = DialogResult.OK
            };
            Controls.Add(buttonOK);

            Button buttonCancel = new Button
            {
                Location = new Point(410, 228),
                Size = new Size(90, 30),
                Text = L("buttonCancel", "Cancel", "取消"),
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(buttonCancel);

            AcceptButton = buttonOK;
            CancelButton = buttonCancel;
        }

        internal bool IncludeTruck
        {
            get { return radioWithTruck.Checked; }
        }

        private static string L(string key, string english, string chinese)
        {
            bool chineseUi = Thread.CurrentThread.CurrentUICulture.Name
                .StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            return FormMain.GetLocalizedText(key, chineseUi ? chinese : english);
        }
    }
}
