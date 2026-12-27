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
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace TS_SE_Tool
{
    /// <summary>
    /// profile 级相册文件 album\landmarks.sii 中的一条 album_landmarks_data。
    /// </summary>
    internal sealed class AlbumLandmarkEntry
    {
        internal string BlockId { get; set; } = "";
        internal string LandmarkId { get; set; } = "";
        internal string ScreenshotFile { get; set; } = "";
    }

    /// <summary>
    /// profile 级拍照点记录。只读写 landmarks.sii，不创建、覆盖或删除图片。
    /// </summary>
    internal sealed class AlbumLandmarks
    {
        private const string InfoBlockType = "album_landmarks_info";
        private const string DataBlockType = "album_landmarks_data";

        // 占位图阈值：PNG 看边长，非 PNG 看字节数。
        private const int MinimumImageSide = 2;
        private const long MinimumImageBytes = 1024;

        private static readonly Random IdRandom = new Random();
        private static readonly object IdRandomLock = new object();

        internal string InfoId { get; set; } = "";
        internal List<AlbumLandmarkEntry> Entries { get; private set; } = new List<AlbumLandmarkEntry>();
        internal bool FileExisted { get; private set; } = false;
        internal DateTime FileLastWriteTimeUtc { get; private set; } = DateTime.MinValue;
        internal string LoadError { get; private set; } = null;
        internal bool Editable { get { return LoadError == null; } }

        internal static string GetAlbumDirectory(string profileDir)
        {
            if (string.IsNullOrEmpty(profileDir))
                return "";

            return Path.Combine(profileDir, "album");
        }

        internal static string GetGameRoot(string profileDir)
        {
            if (string.IsNullOrEmpty(profileDir))
                return "";

            try
            {
                DirectoryInfo profile = new DirectoryInfo(profileDir);

                if (profile.Parent != null && profile.Parent.Parent != null)
                    return profile.Parent.Parent.FullName;
            }
            catch
            { }

            return "";
        }

        internal static string GetScreenshotDirectory(string profileDir)
        {
            string gameRoot = GetGameRoot(profileDir);

            if (string.IsNullOrEmpty(gameRoot))
                return "";

            return Path.Combine(gameRoot, "screenshot");
        }

        internal string GetAlbumSiiPath(string profileDir)
        {
            string albumDir = GetAlbumDirectory(profileDir);

            if (string.IsNullOrEmpty(albumDir))
                return "";

            return Path.Combine(albumDir, "landmarks.sii");
        }

        internal static AlbumLandmarks Load(string profileDir, Func<string, string[]> readFile)
        {
            AlbumLandmarks album = new AlbumLandmarks();
            string path = album.GetAlbumSiiPath(profileDir);

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return album;

            album.FileExisted = true;

            try
            {
                album.FileLastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
            }
            catch
            { }

            string[] lines;

            try
            {
                lines = readFile(path);
            }
            catch (Exception ex)
            {
                album.LoadError = ex.Message;
                return album;
            }

            if (lines == null || lines.Length == 0 || !IsSiiFile(lines))
            {
                album.LoadError = "Not a valid SII file";
                return album;
            }

            try
            {
                album.Parse(lines);
            }
            catch (Exception ex)
            {
                album.LoadError = ex.Message;
                album.Entries.Clear();
            }

            return album;
        }

        internal AlbumLandmarkEntry FindEntry(string landmarkId)
        {
            if (string.IsNullOrEmpty(landmarkId))
                return null;

            foreach (AlbumLandmarkEntry entry in Entries)
            {
                if (string.Equals(entry.LandmarkId, landmarkId, StringComparison.OrdinalIgnoreCase))
                    return entry;
            }

            return null;
        }

        internal bool HasPhotoImage(string profileDir, string landmarkId, string screenshotFile)
        {
            if (string.IsNullOrEmpty(landmarkId))
                return false;

            string albumDir = GetAlbumDirectory(profileDir);
            string thumbnail = Path.Combine(albumDir, "landmarks." + landmarkId + ".png");

            if (IsUsableImage(thumbnail))
                return true;

            if (!string.IsNullOrEmpty(screenshotFile))
            {
                string screenshotDir = GetScreenshotDirectory(profileDir);

                if (!string.IsNullOrEmpty(screenshotDir) && IsUsableImage(Path.Combine(screenshotDir, screenshotFile)))
                    return true;
            }

            return false;
        }

        // 图片存在且不是占位图：1x1 之类的极小图按“无图”处理。
        internal static bool IsUsableImage(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;

            int width;
            int height;

            if (TryGetPngSize(path, out width, out height))
                return width >= MinimumImageSide && height >= MinimumImageSide;

            // 非 PNG（jpg 截图）退化为体积判断。
            try
            {
                return new FileInfo(path).Length >= MinimumImageBytes;
            }
            catch
            {
                return false;
            }
        }

        // 只读前 24 字节的 IHDR 取宽高，不解码像素；非 PNG 返回 false。
        internal static bool TryGetPngSize(string path, out int width, out int height)
        {
            width = 0;
            height = 0;

            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    byte[] header = new byte[24];

                    int read = 0;

                    while (read < header.Length)
                    {
                        int chunk = stream.Read(header, read, header.Length - read);

                        if (chunk <= 0)
                            return false;

                        read += chunk;
                    }

                    if (header[0] != 0x89 || header[1] != 0x50 || header[2] != 0x4E || header[3] != 0x47 ||
                        header[4] != 0x0D || header[5] != 0x0A || header[6] != 0x1A || header[7] != 0x0A)
                        return false;

                    if (header[12] != (byte)'I' || header[13] != (byte)'H' || header[14] != (byte)'D' || header[15] != (byte)'R')
                        return false;

                    width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                    height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];

                    return width > 0 && height > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 只计算记录，不写图片，也不落盘。
        /// </summary>
        internal void SyncWithPhotoPoints(List<PhotoPoint> photoPoints, string gameType, string profileDir)
        {
            if (photoPoints == null)
                return;

            Dictionary<string, PhotoPoint> catalog = new Dictionary<string, PhotoPoint>(StringComparer.OrdinalIgnoreCase);

            foreach (PhotoPoint photoPoint in photoPoints)
            {
                if (!string.IsNullOrEmpty(photoPoint.Id) && !catalog.ContainsKey(photoPoint.Id))
                    catalog.Add(photoPoint.Id, photoPoint);
            }

            HashSet<string> usedScreenshots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AlbumLandmarkEntry entry in Entries)
            {
                if (!string.IsNullOrEmpty(entry.ScreenshotFile))
                    usedScreenshots.Add(entry.ScreenshotFile);
            }

            List<AlbumLandmarkEntry> keptEntries = new List<AlbumLandmarkEntry>();
            HashSet<string> seenCatalogIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (AlbumLandmarkEntry entry in Entries)
            {
                PhotoPoint photoPoint;

                if (catalog.TryGetValue(entry.LandmarkId, out photoPoint))
                {
                    if (!photoPoint.Taken)
                        continue;

                    if (!seenCatalogIds.Add(entry.LandmarkId))
                        continue;

                    photoPoint.BlockId = entry.BlockId;
                    photoPoint.ScreenshotFile = entry.ScreenshotFile;
                    keptEntries.Add(entry);
                }
                else
                {
                    // 目录里没有的条目（模组或未来版本）原样保留。
                    keptEntries.Add(entry);
                }
            }

            Entries.Clear();
            Entries.AddRange(keptEntries);

            int newEntryCount = 0;

            foreach (PhotoPoint photoPoint in photoPoints)
            {
                if (!photoPoint.Taken || seenCatalogIds.Contains(photoPoint.Id))
                    continue;

                AlbumLandmarkEntry entry = new AlbumLandmarkEntry
                {
                    LandmarkId = photoPoint.Id,
                    ScreenshotFile = ResolveScreenshotFile(profileDir, gameType, photoPoint.Id, Entries.Count + newEntryCount, usedScreenshots)
                };

                Entries.Add(entry);
                seenCatalogIds.Add(photoPoint.Id);
                newEntryCount++;
                photoPoint.ScreenshotFile = entry.ScreenshotFile;
            }

            EnsureUniqueBlockIds();
            EnsureInfoId();

            foreach (PhotoPoint photoPoint in photoPoints)
            {
                AlbumLandmarkEntry entry = FindEntry(photoPoint.Id);

                if (entry != null)
                    photoPoint.BlockId = entry.BlockId;
            }
        }

        internal void Write(string profileDir)
        {
            if (!Editable)
                throw new InvalidOperationException(LoadError ?? "Photo album is not editable.");

            string albumDir = GetAlbumDirectory(profileDir);

            if (string.IsNullOrEmpty(albumDir))
                throw new InvalidOperationException("Photo album directory is unknown.");

            EnsureInfoId();
            EnsureUniqueBlockIds();

            Directory.CreateDirectory(albumDir);

            string path = Path.Combine(albumDir, "landmarks.sii");
            File.WriteAllText(path, BuildText(), new UTF8Encoding(false));

            FileExisted = true;
            FileLastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
        }

        private void EnsureInfoId()
        {
            HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (AlbumLandmarkEntry entry in Entries)
            {
                if (!string.IsNullOrEmpty(entry.BlockId))
                    used.Add(entry.BlockId);
            }

            if (string.IsNullOrEmpty(InfoId) || used.Contains(InfoId))
                InfoId = NewBlockId(used);
        }

        private void EnsureUniqueBlockIds()
        {
            HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(InfoId))
                used.Add(InfoId);

            foreach (AlbumLandmarkEntry entry in Entries)
            {
                if (string.IsNullOrEmpty(entry.BlockId) || !used.Add(entry.BlockId))
                {
                    entry.BlockId = NewBlockId(used);
                }
            }
        }

        private static string NewBlockId(HashSet<string> used)
        {
            lock (IdRandomLock)
            {
                for (;;)
                {
                    int part0 = IdRandom.Next(1, 0x1000);
                    int part1 = IdRandom.Next(0, 0x10000);
                    int part2 = IdRandom.Next(0, 0x10000);
                    string id = string.Format(CultureInfo.InvariantCulture,
                        "_nameless.{0:x}.{1:x4}.{2:x4}", part0, part1, part2);

                    if (used.Add(id))
                        return id;
                }
            }
        }

        private static string ResolveScreenshotFile(string profileDir, string gameType, string landmarkId,
            int entryIndex, HashSet<string> usedScreenshots)
        {
            string albumDir = GetAlbumDirectory(profileDir);
            string thumbnail = Path.Combine(albumDir, "landmarks." + landmarkId + ".png");

            if (File.Exists(thumbnail))
            {
                string fromMetadata = PngITxtReader.ReadText(thumbnail, "Screenshot");

                if (!string.IsNullOrEmpty(fromMetadata) && !usedScreenshots.Contains(fromMetadata))
                {
                    usedScreenshots.Add(fromMetadata);
                    return fromMetadata;
                }
            }

            string prefix = string.Equals(gameType, "ATS", StringComparison.OrdinalIgnoreCase) ? "ats" : "ets2";
            string screenshotDir = GetScreenshotDirectory(profileDir);
            DateTime now = DateTime.Now;

            for (int attempt = 0; ; attempt++)
            {
                string suffix = attempt == 0 ? "" : "_" + attempt.ToString(CultureInfo.InvariantCulture);
                string name = string.Format(CultureInfo.InvariantCulture,
                    "{0}_{1:yyyyMMdd_HHmmss}_{2:00}{3}.png", prefix, now, entryIndex, suffix);

                if (usedScreenshots.Contains(name))
                    continue;

                if (!string.IsNullOrEmpty(screenshotDir) && File.Exists(Path.Combine(screenshotDir, name)))
                    continue;

                usedScreenshots.Add(name);
                return name;
            }
        }

        private string BuildText()
        {
            StringBuilder builder = new StringBuilder();

            builder.Append("SiiNunit\r\n{\r\n");
            builder.Append("album_landmarks_info : ").Append(InfoId).Append(" {\r\n");
            builder.Append(" landmarks: ").Append(Entries.Count.ToString(CultureInfo.InvariantCulture)).Append("\r\n");

            for (int i = 0; i < Entries.Count; i++)
            {
                builder.Append(" landmarks[").Append(i.ToString(CultureInfo.InvariantCulture))
                    .Append("]: ").Append(Entries[i].BlockId).Append("\r\n");
            }

            builder.Append("}\r\n\r\n");

            foreach (AlbumLandmarkEntry entry in Entries)
            {
                builder.Append("album_landmarks_data : ").Append(entry.BlockId).Append(" {\r\n");
                builder.Append(" landmark_id: ").Append(entry.LandmarkId).Append("\r\n");
                builder.Append(" screenshot_file: \"").Append(Escape(entry.ScreenshotFile)).Append("\"\r\n");
                builder.Append("}\r\n\r\n");
            }

            builder.Append("}\r\n");
            return builder.ToString();
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string Unquote(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            string result = value.Trim();

            if (result.Length >= 2 && result[0] == '"' && result[result.Length - 1] == '"')
                result = result.Substring(1, result.Length - 2);

            return result.Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private void Parse(string[] lines)
        {
            List<SiiBlock> blocks = ParseBlocks(lines);
            SiiBlock infoBlock = null;
            Dictionary<string, SiiBlock> dataById = new Dictionary<string, SiiBlock>(StringComparer.OrdinalIgnoreCase);
            List<SiiBlock> dataBlocks = new List<SiiBlock>();

            foreach (SiiBlock block in blocks)
            {
                if (block.Type == InfoBlockType && infoBlock == null)
                {
                    infoBlock = block;
                }
                else if (block.Type == DataBlockType)
                {
                    dataBlocks.Add(block);

                    if (!string.IsNullOrEmpty(block.Id) && !dataById.ContainsKey(block.Id))
                        dataById.Add(block.Id, block);
                }
            }

            InfoId = infoBlock == null ? "" : infoBlock.Id;

            List<AlbumLandmarkEntry> entries = new List<AlbumLandmarkEntry>();

            if (infoBlock != null)
            {
                int declaredCount = -1;
                SortedDictionary<int, string> references = new SortedDictionary<int, string>();

                foreach (string line in infoBlock.Lines)
                {
                    string key;
                    string value;

                    if (!TryParseScalar(line, out key, out value))
                        continue;

                    if (key == "landmarks")
                    {
                        int parsed;
                        if (int.TryParse(value.Trim('"'), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                            declaredCount = parsed;
                    }
                    else if (key.StartsWith("landmarks[", StringComparison.Ordinal) && key.EndsWith("]", StringComparison.Ordinal))
                    {
                        int index;
                        string indexText = key.Substring("landmarks[".Length, key.Length - "landmarks[".Length - 1);
                        string reference = Unquote(value);

                        if (int.TryParse(indexText, NumberStyles.Integer, CultureInfo.InvariantCulture, out index) &&
                            !string.IsNullOrEmpty(reference))
                            references[index] = reference;
                    }
                }

                if (references.Count == 0 && declaredCount > 0 && dataBlocks.Count > 0)
                {
                    // info 的引用数组损坏时，至少保留已有 data 块，避免写回时把记录全部丢掉。
                    foreach (SiiBlock block in dataBlocks)
                    {
                        AlbumLandmarkEntry entry = ParseDataBlock(block);

                        if (entry != null && !string.IsNullOrEmpty(entry.LandmarkId))
                            entries.Add(entry);
                    }
                }
                else
                {
                    foreach (string reference in references.Values)
                    {
                        SiiBlock block;

                        if (dataById.TryGetValue(reference, out block))
                        {
                            AlbumLandmarkEntry entry = ParseDataBlock(block);

                            if (entry != null && !string.IsNullOrEmpty(entry.LandmarkId))
                                entries.Add(entry);
                        }
                    }
                }
            }
            else if (dataBlocks.Count > 0)
            {
                // info 块缺失时，用已经存在的 data 块恢复记录。
                foreach (SiiBlock block in dataBlocks)
                {
                    AlbumLandmarkEntry entry = ParseDataBlock(block);

                    if (entry != null && !string.IsNullOrEmpty(entry.LandmarkId))
                        entries.Add(entry);
                }
            }

            Entries.Clear();
            Entries.AddRange(entries);
        }

        private static List<SiiBlock> ParseBlocks(string[] lines)
        {
            List<SiiBlock> blocks = new List<SiiBlock>();

            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].Trim();

                if (trimmed.Length == 0 || trimmed == "{" || trimmed == "}")
                    continue;

                string type;
                string id;

                if (!TryParseBlockHeader(trimmed, out type, out id))
                    continue;

                if (type != InfoBlockType && type != DataBlockType)
                    continue;

                bool opened = trimmed.IndexOf('{') >= 0;
                List<string> body = new List<string>();
                int j = i + 1;

                for (; j < lines.Length; j++)
                {
                    string bodyLine = lines[j];
                    string bodyTrimmed = bodyLine.Trim();

                    if (!opened)
                    {
                        if (bodyTrimmed.IndexOf('{') >= 0)
                            opened = true;

                        continue;
                    }

                    if (bodyTrimmed == "}")
                    {
                        j++;
                        break;
                    }

                    body.Add(bodyLine);
                }

                blocks.Add(new SiiBlock { Type = type, Id = id, Lines = body });
                i = j - 1;
            }

            return blocks;
        }

        private static bool TryParseBlockHeader(string line, out string type, out string id)
        {
            type = "";
            id = "";

            int colon = line.IndexOf(':');

            if (colon <= 0)
                return false;

            type = line.Substring(0, colon).Trim();

            if (type.Length == 0)
                return false;

            string rest = line.Substring(colon + 1).Trim();
            int brace = rest.IndexOf('{');

            if (brace >= 0)
                rest = rest.Substring(0, brace).Trim();

            id = rest;
            return id.Length > 0;
        }

        private static AlbumLandmarkEntry ParseDataBlock(SiiBlock block)
        {
            AlbumLandmarkEntry entry = new AlbumLandmarkEntry { BlockId = block.Id };

            foreach (string line in block.Lines)
            {
                string key;
                string value;

                if (!TryParseScalar(line, out key, out value))
                    continue;

                if (key == "landmark_id")
                    entry.LandmarkId = Unquote(value);
                else if (key == "screenshot_file")
                    entry.ScreenshotFile = Unquote(value);
            }

            return entry;
        }

        private static bool TryParseScalar(string line, out string key, out string value)
        {
            key = "";
            value = "";

            string trimmed = line.Trim();

            if (trimmed.Length == 0 || trimmed.StartsWith("#", StringComparison.Ordinal))
                return false;

            int colon = trimmed.IndexOf(':');

            if (colon <= 0)
                return false;

            key = trimmed.Substring(0, colon).Trim();
            value = trimmed.Substring(colon + 1).Trim();
            return key.Length > 0;
        }

        private static bool IsSiiFile(string[] lines)
        {
            foreach (string line in lines)
            {
                string trimmed = line.TrimStart('\uFEFF').Trim();

                if (trimmed.Length == 0)
                    continue;

                return trimmed == "SiiNunit";
            }

            return false;
        }

        private sealed class SiiBlock
        {
            internal string Type { get; set; } = "";
            internal string Id { get; set; } = "";
            internal List<string> Lines { get; set; } = new List<string>();
        }
    }

    /// <summary>
    /// 读取 PNG iTXt 文本块。相册缩略图把原截图文件名放在 Screenshot 关键字中。
    /// </summary>
    internal static class PngITxtReader
    {
        internal static string ReadText(string path, string keyword)
        {
            try
            {
                byte[] data = File.ReadAllBytes(path);

                if (data.Length < 8 || data[0] != 0x89 || data[1] != 0x50 || data[2] != 0x4E || data[3] != 0x47)
                    return "";

                int offset = 8;

                while (offset + 12 <= data.Length)
                {
                    uint length = ((uint)data[offset] << 24) | ((uint)data[offset + 1] << 16) |
                                  ((uint)data[offset + 2] << 8) | data[offset + 3];
                    string type = Encoding.ASCII.GetString(data, offset + 4, 4);
                    long totalLength = 12L + length;

                    if (offset + totalLength > data.Length)
                        return "";

                    if (type == "iTXt" && length > 3)
                    {
                        int chunkStart = offset + 8;
                        int chunkEnd = chunkStart + (int)length;
                        string text;

                        if (TryReadITxtChunk(data, chunkStart, chunkEnd, keyword, out text))
                            return text;
                    }

                    offset += (int)totalLength;

                    if (type == "IEND")
                        break;
                }
            }
            catch
            { }

            return "";
        }

        private static bool TryReadITxtChunk(byte[] data, int start, int end, string keyword, out string text)
        {
            text = "";

            int zero = FindZero(data, start, end);

            if (zero < 0)
                return false;

            string chunkKeyword = Encoding.ASCII.GetString(data, start, zero - start);

            if (!string.Equals(chunkKeyword, keyword, StringComparison.Ordinal))
                return false;

            int position = zero + 1;

            if (position + 2 > end)
                return false;

            byte compressionFlag = data[position];
            position += 2; // compression flag + compression method

            zero = FindZero(data, position, end);
            if (zero < 0)
                return false;

            position = zero + 1; // language tag

            zero = FindZero(data, position, end);
            if (zero < 0)
                return false;

            position = zero + 1; // translated keyword

            if (position > end)
                return false;

            int textLength = end - position;
            byte[] textBytes = new byte[textLength];
            Buffer.BlockCopy(data, position, textBytes, 0, textLength);

            if (compressionFlag == 1)
            {
                if (textBytes.Length <= 2)
                    return false;

                using (MemoryStream input = new MemoryStream(textBytes, 2, textBytes.Length - 2))
                using (DeflateStream deflate = new DeflateStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[4096];
                    int read;
                    const int maximumSize = 8 * 1024 * 1024;

                    while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);

                        if (output.Length > maximumSize)
                            break;
                    }

                    text = Encoding.UTF8.GetString(output.ToArray()).TrimEnd('\0');
                    return true;
                }
            }

            text = Encoding.UTF8.GetString(textBytes).TrimEnd('\0');
            return true;
        }

        private static int FindZero(byte[] data, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                if (data[i] == 0)
                    return i;
            }

            return -1;
        }
    }
}
