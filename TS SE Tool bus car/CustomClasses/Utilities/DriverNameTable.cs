using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace TS_SE_Tool
{
/// <summary>
    /// driver.NNN -> 姓名（driver_names.sii 的 name[NNN]）。
    /// 基线编在程序集内；运行目录有 lang\Default\{游戏}\driver_names.csv 时用它覆盖/追加。
    /// </summary>
    internal static class DriverNameTable
    {
        // 与 csproj 里 EmbeddedResource 的 LogicalName 对应
        private const string EmbeddedResourcePrefix = "TS_SE_Tool.driver_names_";

        /// <summary>
        /// 取指定游戏的姓名表：内嵌基线 + 外部 CSV（外部覆盖同名键，可只写要改的条目）。
        /// </summary>
        internal static Dictionary<string, string> Build(string _gameType)
        {
            Dictionary<string, string> table = new Dictionary<string, string>();

            AddEntries(table, ReadEmbedded(_gameType), false);
            AddEntries(table, ReadExternal(_gameType), true);

            return table;
        }

        private static void AddEntries(Dictionary<string, string> _destination, List<KeyValuePair<string, string>> _entries, bool _replaceExisting)
        {
            if (_entries == null)
                return;

            foreach (KeyValuePair<string, string> entry in _entries)
            {
                if (_destination.ContainsKey(entry.Key))
                {
                    if (_replaceExisting)
                        _destination[entry.Key] = entry.Value;
                }
                else
                {
                    _destination.Add(entry.Key, entry.Value);
                }
            }
        }

        private static string ResourceSuffix(string _gameType)
        {
            if (string.IsNullOrEmpty(_gameType))
                return null;

            switch (_gameType.Trim().ToUpperInvariant())
            {
                case "ETS2":
                    return "ets2";

                case "ATS":
                    return "ats";

                default:
                    return null;
            }
        }

        /// <summary>
        /// 读内嵌基线；取不到时返回空表。
        /// </summary>
        private static List<KeyValuePair<string, string>> ReadEmbedded(string _gameType)
        {
            string suffix = ResourceSuffix(_gameType);

            if (suffix == null)
                return new List<KeyValuePair<string, string>>();

            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();

                using (Stream stream = assembly.GetManifestResourceStream(EmbeddedResourcePrefix + suffix + ".csv"))
                {
                    if (stream == null)
                        return new List<KeyValuePair<string, string>>();

                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
                        return Parse(reader.ReadToEnd());
                }
            }
            catch
            {
                return new List<KeyValuePair<string, string>>();
            }
        }

        /// <summary>
        /// 读运行目录的 lang\Default\{游戏}\driver_names.csv；找不到时返回空表。
        /// </summary>
        private static List<KeyValuePair<string, string>> ReadExternal(string _gameType)
        {
            if (string.IsNullOrEmpty(_gameType))
                return new List<KeyValuePair<string, string>>();

            string[] folders = new string[]
            {
                AppDomain.CurrentDomain.BaseDirectory,
                GetAssemblyFolder(),
                Directory.GetCurrentDirectory()
            };

            foreach (string folder in folders)
            {
                if (string.IsNullOrEmpty(folder))
                    continue;

                try
                {
                    string path = Path.Combine(folder, "lang", "Default", _gameType, "driver_names.csv");

                    if (!File.Exists(path))
                        continue;

                    string text;

                    using (StreamReader reader = new StreamReader(path, Encoding.UTF8, true))
                        text = reader.ReadToEnd();

                    return Parse(text);
                }
                catch
                {
                    // 这个目录读不了就换下一个
                }
            }

            return new List<KeyValuePair<string, string>>();
        }

        private static string GetAssemblyFolder()
        {
            try
            {
                string location = Assembly.GetExecutingAssembly().Location;

                if (string.IsNullOrEmpty(location))
                    return null;

                return Path.GetDirectoryName(location);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 解析 "driver.NNN;姓名"：跳过空行与 # 注释，姓名保留 '+' 前缀。
        /// </summary>
        private static List<KeyValuePair<string, string>> Parse(string _text)
        {
            List<KeyValuePair<string, string>> entries = new List<KeyValuePair<string, string>>();

            if (string.IsNullOrEmpty(_text))
                return entries;

            string[] lines = _text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            foreach (string line in lines)
            {
                string tmp = line.Trim();

                if (tmp.Length == 0 || tmp[0] == '#')
                    continue;

                int separator = tmp.IndexOf(';');

                if (separator <= 0)
                    continue;

                string key = tmp.Substring(0, separator).Trim();
                string value = tmp.Substring(separator + 1).Trim();

                if (key.Length == 0 || value.Length == 0)
                    continue;

                entries.Add(new KeyValuePair<string, string>(key, value));
            }

            return entries;
        }
    }
}