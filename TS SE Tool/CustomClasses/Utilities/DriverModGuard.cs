/*
   Copyright 2016-2022 LIPtoH <liptoh.codebase@gmail.com>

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
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace TS_SE_Tool
{
    /// <summary>
    /// 司机相关模组的防御性判定。
    /// 司机模组会把存档的司机编号空间撑到远超原版，而工具的名字表只覆盖
    /// driver.0 ~ driver.354，也不读取模组自带的名字表。由此产生两类风险：
    ///   1) 司机总数超过原版上限时，保存会按车库容量裁剪司机并退回司机池
    ///      （PrepareGarages / PrepareDriversTrucksWrite）。该路径假定
    ///      driver_readiness_timer / driver_quit_warned 与 drivers 等长，
    ///      同时漏删 driver_flags / driver_undrivable_truck_timers，
    ///      可能让存档里的司机数据整体错位。
    ///   2) 模组改写 0~354 区间的姓名时，工具显示的名字与游戏内不一致，
    ///      用户无法按游戏里看到的姓名定位司机。
    /// 本类只做判定并给出 UI 与写回该采取的收敛方式，不修改任何存档数据。
    /// </summary>
    internal static class DriverModGuard
    {
        /// <summary>原版司机总数：名字表覆盖 driver.0 ~ driver.354，合计 355。</summary>
        internal const int VanillaDriverLimit = 355;

        /// <summary>已知司机模组的创意工坊 ID，命中时无需再嗅探目录。</summary>
        private static readonly HashSet<string> KnownDriverModIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "2529569272", "3829299357", "3839577867", "3755351912", "3064710509",
            "2806346999", "3215615301", "3496816987", "1482490245", "2158123482",
            "3224403794", "3689911087", "3394342680", "3824894378", "3854942190",
            "2649239665", "647046709", "1607109450", "3560991863", "668698544"
        };

        /// <summary>目录嗅探结果缓存，避免同一模组在一次会话里被反复扫描。</summary>
        private static readonly Dictionary<string, bool> sniffCache = new Dictionary<string, bool>(StringComparer.Ordinal);

        internal static bool DriverModDetected { get; private set; }

        internal static bool DriverCountExceeded { get; private set; }

        /// <summary>存档内的司机总数（已雇佣 + 已解雇 + 司机池）。</summary>
        internal static int TotalDriverCount { get; private set; }

        internal static bool ForceRawDriverIds { get; private set; }

        /// <summary>是否停用司机标签页。</summary>
        internal static bool DriversTabLocked { get; private set; }

        /// <summary>命中的模组引用，仅用于提示与日志。</summary>
        internal static List<string> DetectedModRefs { get; private set; }

        static DriverModGuard()
        {
            Reset();
        }

        internal static void Reset()
        {
            DriverModDetected = false;
            DriverCountExceeded = false;
            TotalDriverCount = 0;
            ForceRawDriverIds = false;
            DriversTabLocked = false;
            DetectedModRefs = new List<string>();
        }

        /// <summary>
        /// 每次存档加载后调用；重置并重新评估检测状态，不修改存档。
        /// </summary>
        internal static void Evaluate(Save.Items.SiiNunit _sii, SaveFileProfileData _profile, string _gameType)
        {
            Reset();

            TotalDriverCount = CountDrivers(_sii);
            DriverCountExceeded = TotalDriverCount > VanillaDriverLimit;

            DetectedModRefs = FindDriverMods(_profile, _gameType);
            DriverModDetected = DetectedModRefs.Count > 0;

            // 超过原版上限：司机页整页停用，写回也不得触碰司机数据。
            DriversTabLocked = DriverCountExceeded;

            // 有司机模组但未超上限：姓名可能已被模组改写，只暴露存档字段名。
            ForceRawDriverIds = DriverModDetected && !DriverCountExceeded;
        }

        /// <summary>
        /// 司机总数 = 已雇佣（含玩家）+ 已解雇 + 司机池。原版三者之和为 355。
        /// </summary>
        private static int CountDrivers(Save.Items.SiiNunit _sii)
        {
            if (_sii == null)
                return 0;

            // Player 依赖 Economy.player，Economy 缺失时无法取到司机列表。
            if (_sii.Economy == null)
                return 0;

            int count = 0;

            try
            {
                Save.Items.Player player = _sii.Player;

                if (player != null)
                {
                    if (player.drivers != null)
                        count += player.drivers.Count;

                    if (player.dismissed_drivers != null)
                        count += player.dismissed_drivers.Count;
                }

                if (_sii.Economy.driver_pool != null)
                    count += _sii.Economy.driver_pool.Count;
            }
            catch
            {
                // 计数异常按 0 处理：宁可漏报，也不把正常存档锁死。
                return 0;
            }

            return count;
        }

        /// <summary>
        /// 从 profile 的 active_mods 里挑出司机模组。
        /// 存档记录形如 mod_workshop_package.00000000C99469C6|显示名，
        /// 其中十六进制段就是创意工坊 ID。
        /// </summary>
        private static List<string> FindDriverMods(SaveFileProfileData _profile, string _gameType)
        {
            List<string> found = new List<string>();

            if (_profile == null || _profile.ActiveMods == null)
                return found;

            foreach (string raw in _profile.ActiveMods)
            {
                if (String.IsNullOrWhiteSpace(raw))
                    continue;

                string modRef = raw.Trim().Trim('"');
                string modId = ParseWorkshopId(modRef);

                if (modId == null)
                    continue;

                if (KnownDriverModIds.Contains(modId) || LooksLikeDriverMod(modId, _gameType))
                    found.Add(modRef);
            }

            return found;
        }

        /// <summary>
        /// 取创意工坊 ID（十进制）。非创意工坊条目返回 null。
        /// </summary>
        private static string ParseWorkshopId(string _modRef)
        {
            Match m = Regex.Match(_modRef, @"mod_workshop_package\.([0-9A-Fa-f]{8,16})");

            if (!m.Success)
                return null;

            try
            {
                return Convert.ToInt64(m.Groups[1].Value, 16).ToString();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 目录嗅探：模组是否自带司机头像或司机名字表（含打包进 zip 的情形）。
        /// 结果按 游戏+模组 缓存，一次会话只扫描一次。
        /// </summary>
        private static bool LooksLikeDriverMod(string _modId, string _gameType)
        {
            string cacheKey = _gameType + "|" + _modId;

            bool cached;

            if (sniffCache.TryGetValue(cacheKey, out cached))
                return cached;

            bool result = SniffDriverAssets(_modId, _gameType);

            sniffCache[cacheKey] = result;

            return result;
        }

        private static bool SniffDriverAssets(string _modId, string _gameType)
        {
            try
            {
                string appId = String.Equals(_gameType, "ATS", StringComparison.OrdinalIgnoreCase) ? "270880" : "227300";

                foreach (string steamRoot in SteamRoots())
                {
                    string modDir = Path.Combine(steamRoot, "Steam", "steamapps", "workshop", "content", appId, _modId);

                    if (!Directory.Exists(modDir))
                        continue;

                    if (HasDriverAssets(modDir))
                        return true;

                    // 模组内容通常挂在一层子目录下（universal / drivers / latest / moredrivers ...）。
                    foreach (string sub in Directory.GetDirectories(modDir))
                        if (HasDriverAssets(sub))
                            return true;

                    // 打包进 zip 的模组（genshin_drivers_gr.zip、drivers.zip ...）。
                    foreach (string zip in Directory.GetFiles(modDir, "*.zip"))
                        if (ZipHasDriverAssets(zip))
                            return true;
                }
            }
            catch
            {
                // 嗅探失败视为「不是司机模组」，不阻断加载。
            }

            return false;
        }

        /// <summary>目录内是否存在司机头像目录或司机名字表。</summary>
        private static bool HasDriverAssets(string _dir)
        {
            try
            {
                if (Directory.Exists(Path.Combine(_dir, "material", "ui", "driver")))
                    return true;

                string localeDir = Path.Combine(_dir, "locale");

                if (Directory.Exists(localeDir))
                {
                    // 少数模组把 driver_names.sii 直接放在 locale 下。
                    if (File.Exists(Path.Combine(localeDir, "driver_names.sii")))
                        return true;

                    foreach (string langDir in Directory.GetDirectories(localeDir))
                        if (File.Exists(Path.Combine(langDir, "driver_names.sii")))
                            return true;
                }
            }
            catch
            {
            }

            return false;
        }

        /// <summary>zip 内是否含司机头像或司机名字表。只读中央目录，不解压。</summary>
        private static bool ZipHasDriverAssets(string _zipPath)
        {
            try
            {
                using (ZipArchive archive = ZipFile.OpenRead(_zipPath))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string name = entry.FullName.Replace('\\', '/');

                        if (name.IndexOf("material/ui/driver/", StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;

                        if (name.EndsWith("/driver_names.sii", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        private static List<string> SteamRoots()
        {
            List<string> roots = new List<string>();

            string x86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string x64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

            if (!String.IsNullOrEmpty(x86))
                roots.Add(x86);

            if (!String.IsNullOrEmpty(x64) && !roots.Contains(x64))
                roots.Add(x64);

            return roots;
        }
    }
}
