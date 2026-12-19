using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace TS_SE_Tool.Save.Items
{
    /// <summary>
    /// 编辑以原文保留的块（Unidentified）；只改目标属性，其余原文不变。
    /// </summary>
    internal static class RawSiiBlock
    {
        internal static List<string> GetLines(SiiNunit _data, string _nameless)
        {
            if (_data == null || string.IsNullOrEmpty(_nameless) || _nameless == "null")
                return null;

            object block;

            if (!_data.SiiNitems.TryGetValue(_nameless, out block) || block == null)
                return null;

            Unidentified raw = block as Unidentified;

            if (raw == null)
                return null;

            return raw.lines;
        }

        internal static string GetRawValue(IList<string> _lines, string _field)
        {
            if (_lines == null || string.IsNullOrEmpty(_field))
                return null;

            for (int i = 0; i < _lines.Count; i++)
            {
                string line = _lines[i];
                if (line == null)
                    continue;

                int separator = line.IndexOf(':');

                if (separator <= 0)
                    continue;

                if (!string.Equals(line.Substring(0, separator).Trim(), _field, StringComparison.Ordinal))
                    continue;

                return line.Substring(separator + 1).Trim();
            }

            return null;
        }

        internal static bool SetRawValue(IList<string> _lines, string _field, string _value)
        {
            if (_lines == null || string.IsNullOrEmpty(_field))
                return false;

            for (int i = 0; i < _lines.Count; i++)
            {
                string line = _lines[i];
                if (line == null)
                    continue;

                int separator = line.IndexOf(':');

                if (separator <= 0)
                    continue;

                if (!string.Equals(line.Substring(0, separator).Trim(), _field, StringComparison.Ordinal))
                    continue;

                string indent = line.Substring(0, line.Length - line.TrimStart().Length);
                _lines[i] = indent + _field + ": " + _value;
                return true;
            }

            return false;
        }

        internal static int GetInt(IList<string> _lines, string _field, int _default)
        {
            string raw = GetRawValue(_lines, _field);

            if (raw == null)
                return _default;

            int value;

            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                return value;

            return _default;
        }

        internal static double GetDouble(IList<string> _lines, string _field, double _default)
        {
            double value;

            if (TryParseFloat(GetRawValue(_lines, _field), out value))
                return value;

            return _default;
        }

        internal static List<string> GetList(IList<string> _lines, string _field)
        {
            List<string> result = new List<string>();

            if (_lines == null)
                return result;

            for (int i = 0; i < _lines.Count; i++)
            {
                string line = _lines[i];
                if (line == null)
                    continue;

                int separator = line.IndexOf(':');

                if (separator <= 0)
                    continue;

                string tag = line.Substring(0, separator).Trim();

                if (tag.Length < _field.Length + 2)
                    continue;

                if (!tag.StartsWith(_field + "[", StringComparison.Ordinal))
                    continue;

                result.Add(line.Substring(separator + 1).Trim());
            }

            return result;
        }

        /// <summary>
        /// Reads "0.6394", "&3f23aeae" or "-1" into a double.
        /// </summary>
        internal static bool TryParseFloat(string _raw, out double _value)
        {
            _value = 0;

            if (string.IsNullOrEmpty(_raw))
                return false;

            if (_raw.StartsWith("&", StringComparison.Ordinal))
            {
                try
                {
                    DataFormat.SCS_Float parsed = _raw;
                    _value = parsed;
                    return true;
                }
                catch
                {
                    return false;
                }
            }

            return double.TryParse(_raw, NumberStyles.Float, CultureInfo.InvariantCulture, out _value);
        }

        /// <summary>
        /// 将值转换为 IEEE754 单精度，并以大端位序输出 "&xxxxxxxx"；示例 "&3f7fb3d7"。
        /// </summary>
        internal static string FormatFloat(double _value)
        {
            float f = (float)_value;
            byte[] bytes = BitConverter.GetBytes(f);

            if (BitConverter.IsLittleEndian)
                Array.Reverse(bytes);

            StringBuilder sb = new StringBuilder("&", 9);

            foreach (byte b in bytes)
                sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));

            return sb.ToString();
        }

        /// <summary>
        /// Sets an integer attribute and, when an older save does not have the field yet,
        /// inserts it right before the closing brace of the block.
        /// </summary>
        internal static void SetInt(IList<string> _lines, string _field, int _value)
        {
            if (_lines == null)
                return;

            string text = _value.ToString(CultureInfo.InvariantCulture);

            if (SetRawValue(_lines, _field, text))
                return;

            int close = -1;

            for (int i = _lines.Count - 1; i >= 0; i--)
                if (_lines[i] != null && _lines[i].Trim() == "}")
                {
                    close = i;
                    break;
                }

            if (close < 0)
                close = _lines.Count;

            _lines.Insert(close, " " + _field + ": " + text);
        }

        /// <summary>
        /// Splits block text typed into a text box back into save lines. Both CRLF and LF are
        /// accepted and trailing blank lines are dropped, so a text box that ends with a
        /// newline does not add an empty line to the block.
        /// </summary>
        internal static List<string> SplitLines(string _text)
        {
            List<string> lines = new List<string>();

            if (string.IsNullOrEmpty(_text))
                return lines;

            string[] split = _text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            for (int i = 0; i < split.Length; i++)
                lines.Add(split[i]);

            while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0)
                lines.RemoveAt(lines.Count - 1);

            return lines;
        }

        /// <summary>
        /// 校验 car_job_log_entry 前缀、记录名、首尾花括号和花括号平衡；失败时返回原因。
        /// </summary>
        internal static string ValidateEntryLines(IList<string> _lines, string _expectedName)
        {
            string minimum = FormMain.GetLocalizedText("bcRawMinimum", "The raw data must contain at least the block header line and the closing \"}\".");

            if (_lines == null || _lines.Count < 2)
                return minimum;

            int first = 0;

            while (first < _lines.Count && (_lines[first] == null || _lines[first].Trim().Length == 0))
                first++;

            int last = _lines.Count - 1;

            while (last > first && (_lines[last] == null || _lines[last].Trim().Length == 0))
                last--;

            if (first >= last)
                return minimum;

            string header = _lines[first].Trim();

            if (!header.StartsWith("car_job_log_entry", StringComparison.Ordinal))
                return FormMain.GetLocalizedText("bcRawHeaderPrefix", "The header line must start with \"car_job_log_entry : <name> {\".");

            if (!header.EndsWith("{", StringComparison.Ordinal))
                return FormMain.GetLocalizedText("bcRawHeaderEndsWith", "The header line must end with \"{\".");

            int separator = header.IndexOf(':');

            if (separator < 0)
                return FormMain.GetLocalizedText("bcRawHeaderMissingName", "The header line is missing \": <name>\".");

            string name = header.Substring(separator + 1);
            int brace = name.IndexOf('{');

            if (brace >= 0)
                name = name.Substring(0, brace);

            name = name.Trim();

            if (!string.IsNullOrEmpty(_expectedName)
                && !string.Equals(name, _expectedName, StringComparison.Ordinal))
                return string.Format(FormMain.GetLocalizedText("bcRawNameMustStay", "The header record name must stay {0} (it is {1})."), _expectedName, name);

            if (!string.Equals(_lines[last].Trim(), "}", StringComparison.Ordinal))
                return FormMain.GetLocalizedText("bcRawLastLine", "The last line must be \"}\".");

            int depth = 0;
            bool inQuotes = false;

            for (int i = first; i <= last; i++)
            {
                string line = _lines[i] ?? "";

                for (int c = 0; c < line.Length; c++)
                {
                    char ch = line[c];

                    if (ch == '"')
                    {
                        inQuotes = !inQuotes;
                        continue;
                    }

                    if (inQuotes)
                        continue;

                    if (ch == '{')
                    {
                        depth++;
                    }
                    else if (ch == '}')
                    {
                        depth--;

                        if (depth < 0)
                            return FormMain.GetLocalizedText("bcRawExtraBrace", "Unbalanced braces: an extra \"}\".");
                    }
                }

                inQuotes = false;
            }

            if (depth != 0)
                return string.Format(FormMain.GetLocalizedText("bcRawMissingBraces", "Unbalanced braces: {0} closing \"}\" missing."), depth);

            return null;
        }

        /// <summary>
        /// 替换块的完整原文，并登记为原始正文，避免写回时合并回已删除的属性。
        /// </summary>
        internal static bool ReplaceLines(SiiNunit _data, string _nameless, IList<string> _newLines)
        {
            if (_data == null || string.IsNullOrEmpty(_nameless) || _newLines == null)
                return false;

            List<string> lines = GetLines(_data, _nameless);

            if (lines == null)
                return false;

            lines.Clear();

            for (int i = 0; i < _newLines.Count; i++)
                lines.Add(_newLines[i]);

            int first = 0;

            while (first < _newLines.Count && (_newLines[first] ?? "").Trim().Length == 0)
                first++;

            int last = _newLines.Count - 1;

            while (last > first && (_newLines[last] ?? "").Trim().Length == 0)
                last--;

            if (last - first >= 2)
                _data.OriginalBlockBodies[_nameless] = _newLines.Skip(first + 1).Take(last - first - 1).ToList();
            else
                _data.OriginalBlockBodies.Remove(_nameless);

            return true;
        }
    }
}
