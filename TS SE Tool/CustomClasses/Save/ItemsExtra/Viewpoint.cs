/*
   Copyright 2016-2026 LIPtoH <liptoh.codebase@gmail.com>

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
using System.IO;
using System.Text;

using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    /// <summary>
    /// 观光点：游戏相册中的可发现地点。
    /// </summary>
    internal class Viewpoint
    {
        internal string Dlc { get; set; } = "";
        internal string Region { get; set; } = "";
        internal string RegionEn { get; set; } = "";
        internal string Country { get; set; } = "";
        internal string CountryEn { get; set; } = "";
        internal string Id { get; set; } = "";
        internal string Uid { get; set; } = "";
        internal string Name { get; set; } = "";
        internal string NameEn { get; set; } = "";
        internal bool Visited { get; set; } = false;

        internal SaveNumber SaveUid
        {
            get { return SaveNumber.Parse(Uid); }
        }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// 按游戏加载随程序分发的观光点目录。
    /// </summary>
    internal static class ViewpointCatalog
    {
        private const string Ets2FileName = "ets2_viewpoints_all.csv";
        private const string AtsFileName = "ats_viewpoints_all.csv";

        private static readonly Dictionary<string, List<Viewpoint>> Cache =
            new Dictionary<string, List<Viewpoint>>(StringComparer.OrdinalIgnoreCase);

        internal static List<Viewpoint> GetViewpoints(string gameType)
        {
            string key = gameType == "ATS" ? "ATS" : "ETS2";
            List<Viewpoint> cached;
            if (Cache.TryGetValue(key, out cached))
                return new List<Viewpoint>(cached);

            string fileName = key == "ATS" ? AtsFileName : Ets2FileName;
            string path = FindCatalogFile(fileName, key);
            List<Viewpoint> result = new List<Viewpoint>();

            if (path != null)
            {
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    foreach (string[] row in ParseCsv(stream))
                    {
                        if (row.Length < 7 || row[3].StartsWith("album.viewpoints.", StringComparison.OrdinalIgnoreCase) == false)
                            continue;

                        Viewpoint viewpoint = new Viewpoint
                        {
                            Dlc = CleanName(row[0]),
                            Region = CleanName(row[2]),
                            RegionEn = row.Length > 1 ? CleanName(row[1]) : "",
                            Country = row.Length > 9 ? CleanName(row[9]) : "",
                            CountryEn = row.Length > 10 ? CleanName(row[10]) : "",
                            Id = CleanName(row[3]),
                            Uid = CleanName(row[4]),
                            Name = CleanName(row[6]),
                            NameEn = row.Length > 7 ? CleanName(row[7]) : ""
                        };

                        if (string.IsNullOrEmpty(viewpoint.Uid) || string.IsNullOrEmpty(viewpoint.Name))
                            continue;

                        result.Add(viewpoint);
                    }
                }
            }

            Cache[key] = result;
            return new List<Viewpoint>(result);
        }

        private static string FindCatalogFile(string fileName, string gameKey)
        {
            string[] candidates = new string[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lang", "Default", gameKey, fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "lang", "Default", gameKey, fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "Resources", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName),
                Path.Combine(Directory.GetCurrentDirectory(), fileName)
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        private static string CleanName(string value)
        {
            if (value == null)
                return "";

            string result = value;
            int comment = result.IndexOf("#+", StringComparison.Ordinal);
            if (comment >= 0)
                result = result.Substring(0, comment);

            result = result.Replace("<br/>", " ").Replace("<br />", " ").Replace("<br>", " ");
            result = result.Trim().Trim('"', '\'', '\u201c', '\u201d', '\u2018', '\u2019');
            return result.Trim();
        }

        private static List<string[]> ParseCsv(Stream stream)
        {
            List<string[]> rows = new List<string[]>();
            List<string> fields = new List<string>();
            StringBuilder field = new StringBuilder();
            bool inQuotes = false;

            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true, 1024, true))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    fields.Clear();
                    field.Clear();
                    inQuotes = false;

                    for (int i = 0; i < line.Length; i++)
                    {
                        char c = line[i];

                        if (inQuotes)
                        {
                            if (c == '"')
                            {
                                if (i + 1 < line.Length && line[i + 1] == '"')
                                {
                                    field.Append('"');
                                    i++;
                                }
                                else
                                {
                                    inQuotes = false;
                                }
                            }
                            else
                            {
                                field.Append(c);
                            }
                        }
                        else if (c == '"')
                        {
                            inQuotes = true;
                        }
                        else if (c == ',')
                        {
                            fields.Add(field.ToString());
                            field.Clear();
                        }
                        else
                        {
                            field.Append(c);
                        }
                    }

                    fields.Add(field.ToString());
                    if (fields.Count > 1)
                        rows.Add(fields.ToArray());
                }
            }

            // Drop the header row.
            if (rows.Count > 0)
                rows.RemoveAt(0);

            return rows;
        }
    }
}
