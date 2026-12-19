using System.Drawing;
using System.Windows.Forms;

namespace TS_SE_Tool.Utilities
{
    /// <summary>
    /// 递归将白名单内的默认 UI 字体统一为 Segoe UI，保留字号并清除 Bold；CJK 依赖系统回退。
    /// </summary>
    internal static class UiFonts
    {
        private const string UiFamily = "Segoe UI";

        internal static void Apply(Control root)
        {
            if (root == null)
                return;

            ApplyTo(root);

            foreach (Control child in root.Controls)
                Apply(child);
        }

        private static void ApplyTo(Control control)
        {
            Font current = control.Font;

            if (current == null || current.Size < 5f)
                return;

            string family = current.FontFamily.Name;

            // Chinese Windows uses SimSun as the default dialog font; older controls use
            // Microsoft Sans Serif. Both are replaced. Monospace/symbol families are kept.
            bool defaultUiFont = family == "Microsoft Sans Serif" || family == UiFamily ||
                                 family == "宋体" || family == "SimSun" ||
                                 family == "新宋体" || family == "NSimSun" ||
                                 family == "Tahoma" || family == "Arial";
            if (!defaultUiFont)
                return;

            FontStyle style = current.Style & ~FontStyle.Bold;
            Font uiFont = new Font(UiFamily, current.Size, style, GraphicsUnit.Point, 0);
            control.Font = uiFont;

            // DataGridView keeps separate style fonts for headers and cells.
            DataGridView grid = control as DataGridView;
            if (grid != null)
            {
                grid.DefaultCellStyle.Font = uiFont;
                grid.ColumnHeadersDefaultCellStyle.Font = uiFont;
                grid.RowHeadersDefaultCellStyle.Font = uiFont;
            }
        }
    }
}
