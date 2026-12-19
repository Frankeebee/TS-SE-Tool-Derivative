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
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;

namespace TS_SE_Tool
{
    /// <summary>卡车经销商：城市、国家/州与售卖品牌（def/city/*.sui）。</summary>
    internal class DealerCity
    {
        internal string Token { get; set; } = "";
        internal string CityName { get; set; } = "";
        internal string CityNameTranslated { get; set; } = "";
        internal string Country { get; set; } = "";
        internal string CountryCode { get; set; } = "";
        internal string Brand { get; set; } = "";
        internal string BrandName { get; set; } = "";
        internal bool Unlocked { get; set; } = false;

        internal DealerCity Clone()
        {
            return new DealerCity
            {
                Token = Token,
                CityName = CityName,
                CityNameTranslated = CityNameTranslated,
                Country = Country,
                CountryCode = CountryCode,
                Brand = Brand,
                BrandName = BrandName,
                Unlocked = Unlocked
            };
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(CityNameTranslated) ? CityName : CityNameTranslated;
        }
    }

    /// <summary>按游戏加载经销商目录与品牌 LOGO。</summary>
    internal static class DealerCatalog
    {
        private const string Ets2FileName = "ets2_dealers.csv";
        private const string AtsFileName = "ats_dealers.csv";

        private static readonly Dictionary<string, List<DealerCity>> Cache =
            new Dictionary<string, List<DealerCity>>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> LogoFiles =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "daf", "daf.png" },
                { "iveco", "ivecco.png" },
                { "man", "man.png" },
                { "mercedes", "mercedes_benz.png" },
                { "renault", "renault_trucks.png" },
                { "scania", "scania.png" },
                { "volvo", "volvo.png" },
                { "kenworth", "kenworth.png" },
                { "peterbilt", "peterbilt.png" },
                { "freightliner", "freightliner.png" },
                { "westernstar", "western_star.png" },
                { "mack", "mack.png" }
            };

        internal static List<DealerCity> GetDealerCities(string gameType)
        {
            string key = gameType == "ATS" ? "ATS" : "ETS2";
            List<DealerCity> cached;
            if (!Cache.TryGetValue(key, out cached))
            {
                string fileName = key == "ATS" ? AtsFileName : Ets2FileName;
                cached = new List<DealerCity>();

                try
                {
                    using (Stream stream = OpenResourceStream(fileName))
                    {
                        if (stream != null)
                        {
                            List<string[]> rows = ParseCsv(stream);
                            foreach (string[] row in rows)
                            {
                                if (row.Length < 5)
                                    continue;

                                string token = Clean(row[0]);
                                if (string.IsNullOrEmpty(token))
                                    continue;

                                DealerCity city = new DealerCity
                                {
                                    Token = token,
                                    CityName = Clean(row[1]),
                                    Country = Clean(row[2]),
                                    CountryCode = Clean(row[3]),
                                    Brand = Clean(row[4]).ToLowerInvariant(),
                                    BrandName = row.Length > 5 ? Clean(row[5]) : Clean(row[4])
                                };

                                if (string.IsNullOrEmpty(city.CityName))
                                    city.CityName = token;
                                if (string.IsNullOrEmpty(city.BrandName))
                                    city.BrandName = city.Brand;

                                cached.Add(city);
                            }
                        }
                    }
                }
                catch
                {
                    cached.Clear();
                }

                Cache[key] = cached;
            }

            List<DealerCity> result = new List<DealerCity>(cached.Count);
            foreach (DealerCity city in cached)
                result.Add(city.Clone());
            return result;
        }

        internal static Dictionary<string, Image> LoadBrandLogos()
        {
            Dictionary<string, Image> result = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

            foreach (KeyValuePair<string, string> pair in LogoFiles)
            {
                string relativePath = Path.Combine("DealerLogos", pair.Value);

                try
                {
                    using (Stream stream = OpenResourceStream(relativePath))
                    {
                        if (stream == null)
                            continue;

                        using (Image image = Image.FromStream(stream))
                        {
                            result[pair.Key] = CreateDisplayLogo(image);
                        }
                    }
                }
                catch
                { }
            }

            return result;
        }

        // 88x36 容器内边距 3px 后的 LOGO 显示区。
        private const int LogoDisplayWidth = 82;
        private const int LogoDisplayHeight = 30;

        /// <summary>预裁剪并按 82x30 高质量缩放，列表按 1:1 贴图，避免实时 Bilinear 发虚。</summary>
        private static Bitmap CreateDisplayLogo(Image source)
        {
            Color background = GetBackgroundColor(source);
            Rectangle content = FindContentBounds(source, background);

            float scale = Math.Min((float)LogoDisplayWidth / content.Width, (float)LogoDisplayHeight / content.Height);
            int width = Math.Max(1, Math.Min(LogoDisplayWidth, (int)Math.Round(content.Width * scale)));
            int height = Math.Max(1, Math.Min(LogoDisplayHeight, (int)Math.Round(content.Height * scale)));
            int destX = (LogoDisplayWidth - width) / 2;
            int destY = (LogoDisplayHeight - height) / 2;

            Bitmap result = new Bitmap(LogoDisplayWidth, LogoDisplayHeight, PixelFormat.Format24bppRgb);
            result.SetResolution(96f, 96f);

            using (Graphics graphics = Graphics.FromImage(result))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                graphics.Clear(background);
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.CompositingQuality = CompositingQuality.HighQuality;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.SmoothingMode = SmoothingMode.HighQuality;

                attributes.SetWrapMode(WrapMode.TileFlipXY);
                graphics.DrawImage(
                    source,
                    new Rectangle(destX, destY, width, height),
                    content.X, content.Y, content.Width, content.Height,
                    GraphicsUnit.Pixel,
                    attributes);
            }

            return result;
        }

        private static Color GetBackgroundColor(Image source)
        {
            Color c1 = ((Bitmap)source).GetPixel(0, 0);
            Color c2 = ((Bitmap)source).GetPixel(source.Width - 1, 0);
            Color c3 = ((Bitmap)source).GetPixel(0, source.Height - 1);
            Color c4 = ((Bitmap)source).GetPixel(source.Width - 1, source.Height - 1);

            return Color.FromArgb(
                (c1.R + c2.R + c3.R + c4.R) / 4,
                (c1.G + c2.G + c3.G + c4.G) / 4,
                (c1.B + c2.B + c3.B + c4.B) / 4);
        }

        private static Rectangle FindContentBounds(Image source, Color background)
        {
            const int colorThreshold = 140;
            const int padding = 4;

            Bitmap bitmap = (Bitmap)source;
            int minX = bitmap.Width;
            int minY = bitmap.Height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    int diff = Math.Abs(pixel.R - background.R)
                             + Math.Abs(pixel.G - background.G)
                             + Math.Abs(pixel.B - background.B);

                    if (diff <= colorThreshold)
                        continue;

                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < minX || maxY < minY)
                return new Rectangle(0, 0, bitmap.Width, bitmap.Height);

            int left = Math.Max(0, minX - padding);
            int top = Math.Max(0, minY - padding);
            int right = Math.Min(bitmap.Width - 1, maxX + padding);
            int bottom = Math.Min(bitmap.Height - 1, maxY + padding);

            return new Rectangle(left, top, right - left + 1, bottom - top + 1);
        }

        internal static string NormalizeToken(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "";

            string value = raw.Trim();
            if (value.Length >= 2 &&
                ((value[0] == '"' && value[value.Length - 1] == '"') ||
                 (value[0] == '\'' && value[value.Length - 1] == '\'')))
            {
                value = value.Substring(1, value.Length - 2).Trim();
            }

            return value;
        }

        private static Stream OpenResourceStream(string relativePath)
        {
            string path = FindResourceFile(relativePath);
            if (path != null)
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

            string logicalName = "TS_SE_Tool.Resources." + relativePath.Replace('\\', '.');
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(logicalName);
        }

        private static string FindResourceFile(string relativePath)
        {
            string[] roots = new string[]
            {
                AppDomain.CurrentDomain.BaseDirectory,
                Directory.GetCurrentDirectory()
            };

            foreach (string root in roots)
            {
                string candidate = Path.Combine(root, "Resources", relativePath);
                if (File.Exists(candidate))
                    return candidate;
            }

            foreach (string root in roots)
            {
                string candidate = Path.Combine(root, relativePath);
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        private static string Clean(string value)
        {
            return value == null ? "" : value.Trim();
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
                    if (line.Length == 0)
                        continue;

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

            // 跳过表头。
            if (rows.Count > 0)
                rows.RemoveAt(0);

            return rows;
        }
    }
}
