/*
   TS SE Tool Bus Car / ATS car mode

   Row editor for one car_job_log_entry. It exposes two ways to touch the same block:

     - the four fields that make up the transport rating (star rating + three
       satisfaction values) as counters,
     - the whole raw text of the record exactly as the savefile holds it (block header,
       every attribute, closing brace).

   Both stay in sync: a counter rewrites its own attribute in the text, and editing the
   text moves the counters. The dialog always returns the raw text; the caller validates
   and replaces the stored lines, so unknown attributes are edited, not dropped.
*/
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    public class FormCarRecordEditor : Form
    {
        private readonly NumericUpDown numericRating;
        private readonly NumericUpDown numericCargo;
        private readonly NumericUpDown numericTime;
        private readonly NumericUpDown numericCar;
        private readonly TextBox textBoxRaw;
        private readonly string originalRawText;
        private readonly string entryName;

        private bool syncingRawText;

        internal int RatingValue { get { return (int)numericRating.Value; } }
        internal int CargoSatisfactionValue { get { return (int)numericCargo.Value; } }
        internal int TimeSatisfactionValue { get { return (int)numericTime.Value; } }
        internal int CarSatisfactionValue { get { return (int)numericCar.Value; } }

        /// <summary>
        /// </summary>
        internal string RawText
        {
            get { return textBoxRaw == null ? originalRawText : textBoxRaw.Text; }
        }

        internal bool RawTextChanged
        {
            get
            {
                return !string.Equals(NormalizeRawText(RawText), NormalizeRawText(originalRawText),
                    StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// </summary>
        internal FormCarRecordEditor(string _cargo, string _source, string _destination,
                                     int _rating, int _cargoSatisfaction, int _timeSatisfaction, int _carSatisfaction)
            : this(_cargo, _source, _destination, _rating, _cargoSatisfaction, _timeSatisfaction,
                   _carSatisfaction, null)
        { }

        internal FormCarRecordEditor(string _cargo, string _source, string _destination,
                                     int _rating, int _cargoSatisfaction, int _timeSatisfaction,
                                     int _carSatisfaction, string _rawText)
        {
            originalRawText = _rawText ?? "";
            entryName = ParseEntryName(originalRawText);

            Text = FormMain.GetLocalizedText("bcRecEdTitle", "Edit transport record");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(640, 600);
            Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Regular);

            Label header = new Label();
            header.Name = "labelCarEditorHeader";
            header.Text = string.IsNullOrEmpty(_cargo)
                ? FormMain.GetLocalizedText("bcRecEdHeader", "Transport record")
                : _cargo;
            header.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            header.Location = new Point(16, 14);
            header.Size = new Size(608, 22);
            header.AutoEllipsis = true;

            Label route = new Label();
            route.Name = "labelCarEditorRoute";
            route.Text = BuildRouteText(_source, _destination);
            route.Location = new Point(16, 38);
            route.Size = new Size(608, 20);
            route.AutoEllipsis = true;
            route.ForeColor = Color.FromKnownColor(KnownColor.GrayText);

            Label fields = new Label();
            fields.Name = "labelCarEditorFields";
            fields.Text = FormMain.GetLocalizedText("bcRecEdFields", "Quick fields (written to the matching lines of the raw data below)");
            fields.Location = new Point(16, 60);
            fields.Size = new Size(608, 18);
            fields.Font = new Font("Microsoft Sans Serif", 7.5F, FontStyle.Regular);
            fields.ForeColor = Color.FromKnownColor(KnownColor.GrayText);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Name = "tableLayoutPanelCarEditorGrid";
            grid.Location = new Point(16, 82);
            grid.Size = new Size(608, 120);
            grid.ColumnCount = 2;
            grid.RowCount = 4;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));

            numericRating = CreateCounter("numericCarEditorRating", _rating, 0, 5);
            numericCargo = CreateCounter("numericCarEditorCargoSatisfaction", _cargoSatisfaction, 0, 2);
            numericTime = CreateCounter("numericCarEditorTimeSatisfaction", _timeSatisfaction, 0, 2);
            numericCar = CreateCounter("numericCarEditorCarSatisfaction", _carSatisfaction, 0, 2);

            grid.Controls.Add(CreateLabel(FormMain.GetLocalizedText("bcRecEdRating", "Rating (0-5)")), 0, 0);
            grid.Controls.Add(numericRating, 1, 0);
            grid.Controls.Add(CreateLabel(FormMain.GetLocalizedText("bcRecEdCargoSat", "Cargo damage satisfaction (0-2)")), 0, 1);
            grid.Controls.Add(numericCargo, 1, 1);
            grid.Controls.Add(CreateLabel(FormMain.GetLocalizedText("bcRecEdTimeSat", "Time satisfaction (0-2)")), 0, 2);
            grid.Controls.Add(numericTime, 1, 2);
            grid.Controls.Add(CreateLabel(FormMain.GetLocalizedText("bcRecEdCarSat", "Vehicle condition satisfaction (0-2)")), 0, 3);
            grid.Controls.Add(numericCar, 1, 3);

            List<string> rawLines = RawSiiBlock.SplitLines(originalRawText);

            Label rawCaption = new Label();
            rawCaption.Name = "labelCarEditorRawCaption";
            rawCaption.Text = string.Format(FormMain.GetLocalizedText("bcRecEdRawCaption",
                "Raw data (the complete text of this record in the save, {0} lines)"),
                rawLines.Count.ToString(CultureInfo.InvariantCulture));
            rawCaption.Location = new Point(16, 212);
            rawCaption.Size = new Size(608, 18);
            rawCaption.Font = new Font("Microsoft Sans Serif", 7.5F, FontStyle.Regular);
            rawCaption.ForeColor = Color.FromKnownColor(KnownColor.GrayText);

            textBoxRaw = new TextBox();
            textBoxRaw.Name = "textBoxCarEditorRaw";
            textBoxRaw.Location = new Point(16, 232);
            textBoxRaw.Size = new Size(608, 256);
            textBoxRaw.Multiline = true;
            textBoxRaw.WordWrap = false;
            textBoxRaw.ScrollBars = ScrollBars.Both;
            textBoxRaw.AcceptsReturn = true;
            textBoxRaw.AcceptsTab = false;
            textBoxRaw.Font = new Font("Consolas", 9F, FontStyle.Regular);
            textBoxRaw.Text = NormalizeRawText(originalRawText);

            if (rawLines.Count == 0)
                textBoxRaw.Enabled = false;

            Label warning = new Label();
            warning.Name = "labelCarEditorWarning";
            warning.Text = FormMain.GetLocalizedText("bcRecEdWarning1",
                "The raw data replaces the whole record: field names, indentation and quotes are written back in the save format.")
                + "\r\n"
                + FormMain.GetLocalizedText("bcRecEdWarning2",
                "The game does not validate it and a wrong edit can make the save unloadable; afterwards click “Save savefile” on the main page.");
            warning.Location = new Point(16, 496);
            warning.Size = new Size(608, 44);
            warning.ForeColor = Color.FromArgb(183, 28, 28);

            Button ok = new Button();
            ok.Name = "buttonCarEditorOk";
            ok.Text = FormMain.GetLocalizedText("bcRecEdApply", "Apply");
            ok.Location = new Point(446, 552);
            ok.Size = new Size(88, 28);
            ok.Click += buttonOk_Click;

            Button cancel = new Button();
            cancel.Name = "buttonCarEditorCancel";
            cancel.Text = FormMain.GetLocalizedText("bcRecEdCancel", "Cancel");
            cancel.Location = new Point(540, 552);
            cancel.Size = new Size(88, 28);
            cancel.DialogResult = DialogResult.Cancel;

            AcceptButton = ok;
            CancelButton = cancel;

            Controls.Add(header);
            Controls.Add(route);
            Controls.Add(fields);
            Controls.Add(grid);
            Controls.Add(rawCaption);
            Controls.Add(textBoxRaw);
            Controls.Add(warning);
            Controls.Add(ok);
            Controls.Add(cancel);

            numericRating.ValueChanged += NumericCounter_ValueChanged;
            numericCargo.ValueChanged += NumericCounter_ValueChanged;
            numericTime.ValueChanged += NumericCounter_ValueChanged;
            numericCar.ValueChanged += NumericCounter_ValueChanged;

            textBoxRaw.TextChanged += textBoxRaw_TextChanged;

            Utilities.UiFonts.Apply(this);
        }

        /// <summary>
        /// A counter writes its attribute into the raw text, so the text box is always the exact
        /// payload that is returned to the caller.
        /// </summary>
        private void NumericCounter_ValueChanged(object sender, EventArgs e)
        {
            if (syncingRawText || textBoxRaw == null)
                return;

            List<string> lines = RawSiiBlock.SplitLines(textBoxRaw.Text);

            if (lines.Count == 0)
                return;

            RawSiiBlock.SetInt(lines, "rating_lvl", RatingValue);
            RawSiiBlock.SetInt(lines, "cargo_satisfaction", CargoSatisfactionValue);
            RawSiiBlock.SetInt(lines, "time_satisfaction", TimeSatisfactionValue);
            RawSiiBlock.SetInt(lines, "car_satisfaction", CarSatisfactionValue);

            ReplaceRawText(string.Join("\r\n", lines.ToArray()));
        }

        /// <summary>
        /// Editing the text moves the counters, so the four fields always show the values that
        /// are about to be written.
        /// </summary>
        private void textBoxRaw_TextChanged(object sender, EventArgs e)
        {
            if (syncingRawText || textBoxRaw == null)
                return;

            List<string> lines = RawSiiBlock.SplitLines(textBoxRaw.Text);

            if (lines.Count == 0)
                return;

            int value;

            syncingRawText = true;

            try
            {
                if (TryReadInt(lines, "rating_lvl", out value))
                    numericRating.Value = Clamp(numericRating, value);

                if (TryReadInt(lines, "cargo_satisfaction", out value))
                    numericCargo.Value = Clamp(numericCargo, value);

                if (TryReadInt(lines, "time_satisfaction", out value))
                    numericTime.Value = Clamp(numericTime, value);

                if (TryReadInt(lines, "car_satisfaction", out value))
                    numericCar.Value = Clamp(numericCar, value);
            }
            finally
            {
                syncingRawText = false;
            }
        }

        private void ReplaceRawText(string _text)
        {
            if (textBoxRaw == null)
                return;

            int caret = textBoxRaw.SelectionStart;

            syncingRawText = true;

            try
            {
                textBoxRaw.Text = _text;
                textBoxRaw.SelectionStart = Math.Min(caret, textBoxRaw.TextLength);
            }
            finally
            {
                syncingRawText = false;
            }
        }

        /// <summary>
        /// 文本无效时拒绝关闭：块头保留记录名且括号配对。
        /// </summary>
        private void buttonOk_Click(object sender, EventArgs e)
        {
            if (textBoxRaw != null && textBoxRaw.Text.Trim().Length > 0)
            {
                List<string> lines = RawSiiBlock.SplitLines(textBoxRaw.Text);
                string error = RawSiiBlock.ValidateEntryLines(lines, entryName);

                if (error != null)
                {
                    MessageBox.Show(this, error, FormMain.GetLocalizedText("bcRecEdRawInvalid", "Invalid raw data"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else if (originalRawText.Length > 0)
            {
                MessageBox.Show(this, FormMain.GetLocalizedText("bcRecEdRawEmpty", "The raw data cannot be empty."),
                    FormMain.GetLocalizedText("bcRecEdRawInvalid", "Invalid raw data"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
        }

        private static Label CreateLabel(string _text)
        {
            Label label = new Label();
            label.Text = _text;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.AutoSize = false;
            return label;
        }

        private static NumericUpDown CreateCounter(string _name, int _value, int _minimum, int _maximum)
        {
            NumericUpDown counter = new NumericUpDown();
            counter.Name = _name;
            counter.Minimum = _minimum;
            counter.Maximum = _maximum;
            counter.Value = Math.Max(_minimum, Math.Min(_maximum, _value));
            counter.Dock = DockStyle.Fill;
            counter.TextAlign = HorizontalAlignment.Center;
            counter.Margin = new Padding(4, 3, 4, 3);
            return counter;
        }

        private static decimal Clamp(NumericUpDown _counter, int _value)
        {
            if (_value < _counter.Minimum)
                return _counter.Minimum;

            if (_value > _counter.Maximum)
                return _counter.Maximum;

            return _value;
        }

        private static bool TryReadInt(IList<string> _lines, string _field, out int _value)
        {
            _value = 0;

            string raw = RawSiiBlock.GetRawValue(_lines, _field);

            if (string.IsNullOrEmpty(raw))
                return false;

            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out _value);
        }

        /// <summary>
        /// "car_job_log_entry : _nameless.22a.c282.2978 {" -> "_nameless.22a.c282.2978"
        /// </summary>
        private static string ParseEntryName(string _rawText)
        {
            List<string> lines = RawSiiBlock.SplitLines(_rawText ?? "");

            if (lines.Count == 0)
                return "";

            string header = lines[0].Trim();
            int separator = header.IndexOf(':');

            if (separator < 0)
                return "";

            string name = header.Substring(separator + 1);
            int brace = name.IndexOf('{');

            if (brace >= 0)
                name = name.Substring(0, brace);

            return name.Trim();
        }

        private static string NormalizeRawText(string _rawText)
        {
            return string.Join("\r\n", RawSiiBlock.SplitLines(_rawText ?? "").ToArray());
        }

        private static string BuildRouteText(string _source, string _destination)
        {
            string source = _source ?? "";
            string destination = _destination ?? "";

            if (source.StartsWith("company.", StringComparison.OrdinalIgnoreCase))
                source = source.Substring("company.".Length);

            if (destination.StartsWith("company.", StringComparison.OrdinalIgnoreCase))
                destination = destination.Substring("company.".Length);

            return Shorten(source) + "  →  " + Shorten(destination);
        }

        private static string Shorten(string _ref)
        {
            string[] parts = _ref.Split(new char[] { '.' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 2)
                return parts[parts.Length - 2] + " · " + parts[parts.Length - 1];

            return _ref;
        }
    }
}
