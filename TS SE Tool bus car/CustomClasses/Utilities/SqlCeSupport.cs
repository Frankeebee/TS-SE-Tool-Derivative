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
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Data.SqlServerCe;

namespace TS_SE_Tool
{
    /// <summary>
    /// SQL Server Compact（以下简称 SQLCE）可用性判定。
    /// SQLCE 原生组件缺失或版本不匹配时，<c>new SqlCeConnection()</c> 会抛异常；
    /// 而该对象在终结器里会再次抛出同样的异常。终结器线程上的异常无法被捕获，
    /// 进程会被直接终止（表现为 0xe0434352 应用程序错误 + "Non-UI Error" 提示），
    /// 因此「先尝试、失败再回退」在这里不可行。
    /// 本类改为用子进程做一次真实的建库 + 读写探测：
    ///   - 子进程崩溃不影响主进程；
    ///   - 主进程只按子进程的退出码判定可用性，结果在会话内缓存。
    /// 判定不可用时，调用方跳过全部数据库步骤，存档读写照常进行。
    /// </summary>
    internal static class SqlCeSupport
    {
        internal const string ProbeArgument = "--sqlce-probe";

        private const int ProbeTimeoutMilliseconds = 20000;

        private static readonly object SyncRoot = new object();

        private static bool probed;
        private static bool available;
        private static string unavailableReason;

        internal static bool IsProbeRequested(string[] _args)
        {
            if (_args == null)
                return false;

            foreach (string arg in _args)
            {
                if (String.Equals(arg, ProbeArgument, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>数据库功能是否可用。首次访问时才真正探测，结果缓存。</summary>
        internal static bool IsAvailable
        {
            get
            {
                EnsureProbed();

                return available;
            }
        }

        /// <summary>不可用原因，仅用于日志与提示。</summary>
        internal static string UnavailableReason
        {
            get
            {
                EnsureProbed();

                return unavailableReason;
            }
        }

        /// <summary>
        /// 在探测子进程中执行：真实建库、打开连接并查询系统表；成功返回 0，捕获的失败返回 2。
        /// 成功返回 0，任何失败返回非 0（进程随即可退出，不影响主进程）。
        /// </summary>
        internal static int RunProbeProcess()
        {
            try
            {
                SuppressCrashDialogs();
            }
            catch
            {
            }

            // 探测进程同样补齐原生组件位置，保证 --sqlce-probe 可作为完整的自检入口。
            EnsureNativeLayout();

            string probeFile = Path.Combine(Path.GetTempPath(), "ts-se-tool-sqlce-probe-" + Guid.NewGuid().ToString("N") + ".sdf");

            try
            {
                using (SqlCeEngine engine = new SqlCeEngine("DataSource ='" + probeFile + "';"))
                {
                    engine.CreateDatabase();
                }

                using (SqlCeConnection connection = new SqlCeConnection("Data Source = " + probeFile + ";"))
                {
                    connection.Open();

                    using (SqlCeCommand command = connection.CreateCommand())
                    {
                        command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES;";
                        command.ExecuteScalar();
                    }

                    connection.Close();
                }

                return 0;
            }
            catch
            {
                return 2;
            }
            finally
            {
                try
                {
                    if (File.Exists(probeFile))
                        File.Delete(probeFile);
                }
                catch
                {
                }
            }
        }

        private static void EnsureProbed()
        {
            if (probed)
                return;

            lock (SyncRoot)
            {
                if (probed)
                    return;

                probed = true;
                available = false;
                unavailableReason = "SQL Server Compact 组件未通过探测";

                try
                {
                    EnsureNativeLayout();

                    string exePath = GetExecutablePath();

                    if (String.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                    {
                        unavailableReason = "无法定位程序文件，跳过数据库功能";
                        return;
                    }

                    ProcessStartInfo startInfo = new ProcessStartInfo(exePath, ProbeArgument);
                    startInfo.UseShellExecute = false;
                    startInfo.CreateNoWindow = true;
                    startInfo.WorkingDirectory = Path.GetDirectoryName(exePath);

                    using (Process process = Process.Start(startInfo))
                    {
                        if (process == null)
                        {
                            unavailableReason = "数据库探测进程未能启动";
                            return;
                        }

                        if (!process.WaitForExit(ProbeTimeoutMilliseconds))
                        {
                            try
                            {
                                process.Kill();
                            }
                            catch
                            {
                            }

                            unavailableReason = "数据库探测超时";
                            return;
                        }

                        if (process.ExitCode == 0)
                        {
                            available = true;
                            unavailableReason = null;
                        }
                        else
                        {
                            unavailableReason = "SQL Server Compact 原生组件无法加载（探测退出码 " + process.ExitCode + "）";
                        }
                    }
                }
                catch (Exception ex)
                {
                    unavailableReason = "数据库探测失败：" + ex.Message;
                }
            }
        }

        /// <summary>
        /// 把原生组件补到 SQLCE 提供程序实际搜索的位置。
        /// 提供程序只认 exe 同级的 amd64 / x86 子目录，而发布包一直把原生组件
        /// 放在 libs/amd64、libs/x86，导致「组件其实在，却加载不到」。
        /// 这里在探测前补齐一份到 amd64 / x86；写入失败（只读目录、低完整性进程）
        /// 时静默跳过，由探测本身判定为不可用。
        /// </summary>
        private static void EnsureNativeLayout()
        {
            try
            {
                string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                string[] architectures = Environment.Is64BitProcess
                    ? new string[] { "amd64", "x86" }
                    : new string[] { "x86", "amd64" };

                foreach (string architecture in architectures)
                {
                    string sourceDirectory = Path.Combine(baseDirectory, "libs", architecture);
                    string targetDirectory = Path.Combine(baseDirectory, architecture);

                    if (!Directory.Exists(sourceDirectory))
                        continue;

                    if (File.Exists(Path.Combine(targetDirectory, "sqlceme40.dll")))
                        continue;

                    CopyDirectory(sourceDirectory, targetDirectory);
                }
            }
            catch
            {
                // 补齐失败不影响后续判定：探测会给出不可用结论并降级。
            }
        }

        private static void CopyDirectory(string _source, string _target)
        {
            Directory.CreateDirectory(_target);

            foreach (string file in Directory.GetFiles(_source))
                File.Copy(file, Path.Combine(_target, Path.GetFileName(file)), true);

            foreach (string directory in Directory.GetDirectories(_source))
                CopyDirectory(directory, Path.Combine(_target, Path.GetFileName(directory)));
        }

        private static string GetExecutablePath()
        {
            try
            {
                Assembly entryAssembly = Assembly.GetEntryAssembly();

                if (entryAssembly != null)
                    return entryAssembly.Location;
            }
            catch
            {
            }

            try
            {
                return Process.GetCurrentProcess().MainModule.FileName;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>关闭当前进程的崩溃对话框，避免探测子进程崩溃时弹窗干扰用户。</summary>
        private static void SuppressCrashDialogs()
        {
            const uint SEM_FAILCRITICALERRORS = 0x0001;
            const uint SEM_NOGPFAULTERRORBOX = 0x0002;
            const uint SEM_NOOPENFILEERRORBOX = 0x8000;

            SetErrorMode(SEM_FAILCRITICALERRORS | SEM_NOGPFAULTERRORBOX | SEM_NOOPENFILEERRORBOX);
        }

        [DllImport("kernel32.dll")]
        private static extern uint SetErrorMode(uint _mode);
    }
}
