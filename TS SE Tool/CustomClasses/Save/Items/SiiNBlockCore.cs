using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TS_SE_Tool.Save.Items
{
    internal class SiiNBlockCore
    {
        internal List<string> UnidentifiedLines = new List<string>();

        private readonly HashSet<string> RawPreservedTags = new HashSet<string>(StringComparer.Ordinal);

        internal bool IsRawPreserved(string tagLine)
        {
            return !string.IsNullOrEmpty(tagLine) && RawPreservedTags.Contains(tagLine);
        }

        internal void removeWritenBlock(string _input)
        {
            TSSET_Help.fmRemoveWritenBlock(_input);
        }

        /// <summary>
        /// Keeps the original line when a value cannot be represented by the tool's
        /// in-memory model. OriginalBlockMerge gives the final duplicate tag priority.
        /// </summary>
        /// <remarks>
        /// 块类用标记区分两种适配：
        /// <c>[fallback]</c> - 未知属性整行存入 <see cref="UnidentifiedLines"/>，PrintOut 原样写回。
        /// <c>[fix]</c> - 单个属性解析失败时保留其原始行，并继续处理后续字段。
        /// </remarks>
        internal void PreserveRawLine(string currentLine)
        {
            if (string.IsNullOrEmpty(currentLine)) return;

            int separator = currentLine.IndexOf(':');
            if (separator > 0)
            {
                RawPreservedTags.Add(currentLine.Substring(0, separator).Trim());
            }

            if (!UnidentifiedLines.Contains(currentLine))
            {
                UnidentifiedLines.Add(currentLine);
            }
        }

        internal string WriteUnidentifiedLines()
        {
            return String.Join(Environment.NewLine, UnidentifiedLines);
        }

        internal string WriteErrorMsg(string _message, string _tagLine, string _dataLine)
        {
            return _message + Environment.NewLine + this.GetType().Name.ToLower() + " | " + _tagLine + " = " + _dataLine;
        }

        internal string WriteErrorMsg( string _tagLine, string _dataLine)
        {
            return this.GetType().Name.ToLower() + " | " + _tagLine + " = " + _dataLine;
        }
    }
}
