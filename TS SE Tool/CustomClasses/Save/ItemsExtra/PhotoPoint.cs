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

namespace TS_SE_Tool
{
    /// <summary>
    /// 拍照点：游戏相册（album）中的 landmark 条目。
    /// </summary>
    internal class PhotoPoint
    {
        internal string Dlc { get; set; } = "";
        internal string Region { get; set; } = "";
        internal string RegionEn { get; set; } = "";
        internal string Id { get; set; } = "";
        internal string Name { get; set; } = "";
        internal string NameEn { get; set; } = "";
        internal bool Hidden { get; set; } = false;

        internal bool Taken { get; set; } = false;
        internal bool TakenAtLoad { get; set; } = false;
        internal string BlockId { get; set; } = "";
        internal string ScreenshotFile { get; set; } = "";

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// 按游戏加载随程序分发的拍照点目录。
    /// 数据从游戏的 scs 包 + 完成全部纪念照（Photo Trophies）的拍照点档案目录中提取。
    /// </summary>
    internal static class PhotoPointCatalog
    {
        private const string Ets2FileName = "ets2_landmarks_all.csv";
        private const string AtsFileName = "ats_landmarks_all.csv";

        private static readonly Dictionary<string, List<PhotoPoint>> Cache =
            new Dictionary<string, List<PhotoPoint>>(StringComparer.OrdinalIgnoreCase);

        internal static List<PhotoPoint> GetPhotoPoints(string gameType)
        {
            string key = string.Equals(gameType, "ATS", StringComparison.OrdinalIgnoreCase) ? "ATS" : "ETS2";
            List<PhotoPoint> cached;

            if (Cache.TryGetValue(key, out cached))
                return Clone(cached);

            string fileName = key == "ATS" ? AtsFileName : Ets2FileName;
            string path = FindCatalogFile(fileName, key);
            List<PhotoPoint> result = new List<PhotoPoint>();

            if (path != null)
            {
                try
                {
                    using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        List<string[]> rows = ParseCsv(stream);

                        if (rows.Count > 1)
                        {
                            Dictionary<string, int> header = BuildHeader(rows[0]);
                            int idxRegion = FindHeader(header, "相册分组", "region");
                            int idxRegionEn = FindHeader(header, "地区英文", "地图/州(注释)", "region_en");
                            int idxId = FindHeader(header, "landmark_id", "id");
                            int idxName = FindHeader(header, "中文名", "name");
                            int idxNameEn = FindHeader(header, "英文名", "name_en");
                            int idxDlc = FindHeader(header, "dlc_id", "dlc");
                            int idxHidden = FindHeader(header, "隐藏", "hidden");

                            for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
                            {
                                string[] row = rows[rowIndex];
                                string id = CleanName(GetField(row, idxId));
                                string name = CleanName(GetField(row, idxName));

                                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name))
                                    continue;

                                string hiddenValue = CleanName(GetField(row, idxHidden));

                                PhotoPoint photoPoint = new PhotoPoint
                                {
                                    Region = CleanName(GetField(row, idxRegion)),
                                    RegionEn = CleanName(GetField(row, idxRegionEn)),
                                    Id = id,
                                    Name = name,
                                    NameEn = CleanName(GetField(row, idxNameEn)),
                                    Dlc = CleanName(GetField(row, idxDlc)),
                                    Hidden = hiddenValue == "1" ||
                                             string.Equals(hiddenValue, "true", StringComparison.OrdinalIgnoreCase) ||
                                             string.Equals(hiddenValue, "yes", StringComparison.OrdinalIgnoreCase)
                                };

                                result.Add(photoPoint);
                            }
                        }
                    }
                }
                catch
                {
                    // 目录文件损坏时按空目录处理；不猜测内容。
                    result.Clear();
                }
            }

            Cache[key] = result;
            return Clone(result);
        }

        private static List<PhotoPoint> Clone(List<PhotoPoint> source)
        {
            List<PhotoPoint> copy = new List<PhotoPoint>(source.Count);

            foreach (PhotoPoint photoPoint in source)
            {
                copy.Add(new PhotoPoint
                {
                    Dlc = photoPoint.Dlc,
                    Region = photoPoint.Region,
                    RegionEn = photoPoint.RegionEn,
                    Id = photoPoint.Id,
                    Name = photoPoint.Name,
                    NameEn = photoPoint.NameEn,
                    Hidden = photoPoint.Hidden
                });
            }

            return copy;
        }

        private static Dictionary<string, int> BuildHeader(string[] row)
        {
            Dictionary<string, int> header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < row.Length; i++)
            {
                string key = CleanName(row[i]).TrimStart('\uFEFF');

                if (!string.IsNullOrEmpty(key) && !header.ContainsKey(key))
                    header[key] = i;
            }

            return header;
        }

        private static int FindHeader(Dictionary<string, int> header, params string[] names)
        {
            foreach (string name in names)
            {
                int index;

                if (header.TryGetValue(name, out index))
                    return index;
            }

            return -1;
        }

        private static string GetField(string[] row, int index)
        {
            if (index < 0 || index >= row.Length)
                return "";

            return row[index];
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

            return rows;
        }
    }
}
