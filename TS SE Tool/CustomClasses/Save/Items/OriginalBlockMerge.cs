using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool.Save.Items
{

    internal static class OriginalBlockMerge
    {
        private static readonly Regex BlockHeader = new Regex("^(?<tag>[A-Za-z_][A-Za-z_0-9]*)\\s*:\\s*(?<name>\\S+)\\s*\\{\\s*$", RegexOptions.Compiled);

        private static readonly Regex ArrayIndex = new Regex("\\[\\d+\\]$", RegexOptions.Compiled);

        private static string TagOf(string _line)
        {
            int num = _line.IndexOf(':');
            if (num <= 0)
            {
                return null;
            }
            string text = _line.Substring(0, num).Trim();
            if (text.Length != 0)
            {
                return text;
            }
            return null;
        }

        private static string BaseTagOf(string _tag)
        {
            return ArrayIndex.Replace(_tag, "");
        }

        private static bool ShouldDropElement(string _elementTag, Dictionary<string, string> _generatedBody)
        {
            if (!ArrayIndex.IsMatch(_elementTag))
            {
                return false;
            }
            string text = BaseTagOf(_elementTag);
            if (text.Length == 0 || !_generatedBody.TryGetValue(text, out var value))
            {
                return false;
            }
            int num = value.IndexOf(':');
            if (num < 0)
            {
                return false;
            }
            System.Numerics.BigInteger count;
            if (!SaveNumber.TryParseInteger(value.Substring(num + 1).Trim(), out count))
            {
                return false;
            }
            System.Numerics.BigInteger index;
            if (!SaveNumber.TryParseInteger(ArrayIndex.Match(_elementTag).Value.Trim('[', ']'), out index))
            {
                return false;
            }
            return index >= count;
        }

        internal static string Apply(string _generated, Dictionary<string, List<string>> _originalBodies)
        {
            if (_originalBodies == null || _originalBodies.Count == 0 || string.IsNullOrEmpty(_generated))
            {
                return _generated;
            }
            string[] array = _generated.Split(new string[2] { "\r\n", "\n" }, StringSplitOptions.None);
            StringBuilder stringBuilder = new StringBuilder();
            List<string> list = new List<string>();
            int num = 0;
            for (int i = 0; i < array.Length; i++)
            {
                Match match = BlockHeader.Match(array[i].Trim());
                if (!match.Success)
                {
                    stringBuilder.AppendLine(array[i]);
                    continue;
                }
                List<string> list2 = new List<string>();
                int j;
                for (j = i + 1; j < array.Length && array[j].Trim() != "}"; j++)
                {
                    list2.Add(array[j]);
                }
                bool flag = j < array.Length;
                string value = match.Groups["name"].Value;
                stringBuilder.AppendLine(array[i]);
                if (_originalBodies.TryGetValue(value, out var value2))
                {
                    num++;
                    foreach (string item in MergeBody(match.Groups["tag"].Value, value2, list2, list))
                    {
                        stringBuilder.AppendLine(item);
                    }
                }
                else
                {
                    foreach (string item2 in list2)
                    {
                        stringBuilder.AppendLine(item2);
                    }
                }
                if (flag)
                {
                    stringBuilder.AppendLine(array[j]);
                }
                i = (flag ? j : array.Length);
            }
            if (list.Count > 0)
            {
                IO_Utilities.InfoLogWriter("Save write | attributes not present in the loaded save were dropped (" + list.Count + "):" + Environment.NewLine + string.Join(Environment.NewLine, from x in list.Distinct()
                    orderby x
                    select x));
            }
            IO_Utilities.LogWriter("Save write | original-content merge applied to " + num + " blocks");
            string text = stringBuilder.ToString();
            if (text.EndsWith(Environment.NewLine))
            {
                text = text.Substring(0, text.Length - Environment.NewLine.Length);
            }
            return text;
        }

        private static List<string> MergeBody(string _blockTag, List<string> _originalBody, List<string> _generatedBody, List<string> _droppedTags)
        {
            Dictionary<string, string> dictionary = new Dictionary<string, string>();
            List<string> list = new List<string>();
            foreach (string item in _generatedBody)
            {
                string text = TagOf(item);
                if (text == null) continue;

                // 后出现的重复标签通常是写回时追加的原始行；让其覆盖模型默认值，避免丢失原始数据。
                if (!dictionary.ContainsKey(text))
                {
                    dictionary.Add(text, item);
                    list.Add(text);
                }
                else
                {
                    dictionary[text] = item;
                }
            }
            HashSet<string> hashSet = new HashSet<string>();
            HashSet<string> hashSet2 = new HashSet<string>();
            foreach (string item2 in _originalBody)
            {
                string text2 = TagOf(item2);
                if (text2 != null)
                {
                    hashSet.Add(text2);
                    hashSet2.Add(BaseTagOf(text2));
                }
            }
            List<string> list2 = new List<string>();
            HashSet<string> hashSet3 = new HashSet<string>();
            foreach (string item3 in _originalBody)
            {
                string text3 = TagOf(item3);
                if (text3 != null && dictionary.ContainsKey(text3))
                {
                    list2.Add(dictionary[text3]);
                    hashSet3.Add(text3);
                }
                else if ((text3 == null || !ShouldDropElement(text3, dictionary)) && (text3 != null || item3.Trim().Length > 0))
                {
                    list2.Add(item3);
                }
            }
            foreach (string item4 in list)
            {
                if (!hashSet3.Contains(item4))
                {
                    if (hashSet2.Contains(BaseTagOf(item4)))
                    {
                        list2.Add(dictionary[item4]);
                    }
                    else
                    {
                        _droppedTags.Add(_blockTag + " | " + item4);
                    }
                }
            }
            return list2;
        }
    }
}
