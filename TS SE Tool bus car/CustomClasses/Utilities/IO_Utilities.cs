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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace TS_SE_Tool.Utilities
{
    class IO_Utilities
    {
        internal static void DirectoryCopy(string _sourceDirName, string _destDirName, bool _copySubDirs)
        {
            DirectoryCopy(_sourceDirName, _destDirName, _copySubDirs, null);
        }

        internal static void DirectoryCopy(string _sourceDirName, string _destDirName, bool _copySubDirs, string[] _fileList)
        {
            DirectoryInfo dirInfo = new DirectoryInfo(_sourceDirName);

            if (!dirInfo.Exists)
            {
                throw new DirectoryNotFoundException("Source directory does not exist or could not be found: " + _sourceDirName);
            }
            if (!Directory.Exists(_destDirName))
            {
                Directory.CreateDirectory(_destDirName);
            }

            FileInfo[] files = dirInfo.GetFiles();
            string tempPath = "";

            foreach (FileInfo file in files)
            {
                if ( _fileList != null )
                    if ( !_fileList.Contains(file.Name) )
                        continue;

                tempPath = Path.Combine(_destDirName, file.Name);

                file.CopyTo(tempPath, false);
            }

            if (_copySubDirs)
            {
                DirectoryInfo[] dirInfoArray = dirInfo.GetDirectories();

                foreach (DirectoryInfo subdir in dirInfoArray)
                {
                    tempPath = Path.Combine(_destDirName, subdir.Name);
                    DirectoryCopy(subdir.FullName, tempPath, _copySubDirs, _fileList);
                }
            }
        }

        internal static void LogWriter(string _error)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(Directory.GetCurrentDirectory() + @"\log.log", true))
                {
                    writer.WriteLine(DateTime.Now + " " + _error);
                }
            }
            catch
            { }
        }

        internal static void ErrorLogWriter(string _error)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(Directory.GetCurrentDirectory() + @"\errorlog.log", true))
                {
                    writer.WriteLine(DateTime.Now + " | " + AssemblyData.AssemblyProduct + " - " + AssemblyData.AssemblyVersion + " | " + 
                                    Globals.SelectedProfileName + " [ " + Globals.SelectedProfile + " ] >> " + 
                                    Globals.SelectedSaveName + " [ " + Globals.SelectedSave + " ] ");
                    writer.WriteLine(_error + Environment.NewLine);
                }
            }
            catch
            { }
        }

        // 非错误诊断写入 info.log，errorlog.log 只保留异常。
        internal static void InfoLogWriter(string _message)
        {
            try
            {
                using (StreamWriter writer = new StreamWriter(Directory.GetCurrentDirectory() + @"\info.log", true))
                {
                    writer.WriteLine(DateTime.Now + " | " + AssemblyData.AssemblyProduct + " - " + AssemblyData.AssemblyVersion + " | " +
                                    Globals.SelectedProfileName + " [ " + Globals.SelectedProfile + " ] >> " +
                                    Globals.SelectedSaveName + " [ " + Globals.SelectedSave + " ] ");
                    writer.WriteLine(_message + Environment.NewLine);
                }
            }
            catch
            { }
        }

        internal static void WritePreviewTOBJ(string _path, string _name, string _pathToTGA)
        {
            WritePreviewTOBJ(_path + "\\" + _name + ".tobj", _pathToTGA);
        }

        private const uint TOKEN_QUERY = 0x0008;
        private const int TokenIntegrityLevel = 25;

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr ProcessHandle, uint DesiredAccess, out IntPtr TokenHandle);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetTokenInformation(IntPtr TokenHandle, int TokenInformationClass,
            IntPtr TokenInformation, int TokenInformationLength, out int ReturnLength);

        [DllImport("advapi32.dll")]
        private static extern IntPtr GetSidSubAuthorityCount(IntPtr pSid);

        [DllImport("advapi32.dll")]
        private static extern IntPtr GetSidSubAuthority(IntPtr pSid, uint nSubAuthority);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        internal static int GetProcessIntegrityLevel()
        {
            IntPtr token = IntPtr.Zero;
            IntPtr buffer = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(System.Diagnostics.Process.GetCurrentProcess().Handle, TOKEN_QUERY, out token))
                    return -1;

                int size = 0;
                GetTokenInformation(token, TokenIntegrityLevel, IntPtr.Zero, 0, out size);
                if (size <= 0)
                    return -1;

                buffer = Marshal.AllocHGlobal(size);
                if (!GetTokenInformation(token, TokenIntegrityLevel, buffer, size, out size))
                    return -1;

                // TOKEN_MANDATORY_LABEL 的首个字段是 SID_AND_ATTRIBUTES.Sid
                IntPtr sid = Marshal.ReadIntPtr(buffer);
                if (sid == IntPtr.Zero)
                    return -1;

                IntPtr countPtr = GetSidSubAuthorityCount(sid);
                if (countPtr == IntPtr.Zero)
                    return -1;

                byte count = Marshal.ReadByte(countPtr);
                if (count == 0)
                    return -1;

                IntPtr ridPtr = GetSidSubAuthority(sid, (uint)(count - 1));
                if (ridPtr == IntPtr.Zero)
                    return -1;

                return Marshal.ReadInt32(ridPtr);
            }
            catch
            {
                return -1;
            }
            finally
            {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
                if (token != IntPtr.Zero) CloseHandle(token);
            }
        }

        internal static bool IsLowIntegrityProcess()
        {
            int level = GetProcessIntegrityLevel();
            return level >= 0 && level < 0x2000;
        }

        internal static bool CanWriteToDirectory(string _dir)
        {
            if (string.IsNullOrEmpty(_dir) || !Directory.Exists(_dir))
                return false;

            string probe = Path.Combine(_dir, ".writeprobe_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            bool writable = false;
            try
            {
                using (FileStream stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.WriteByte(0);
                }
                writable = true;
            }
            catch
            {
                writable = false;
            }
            finally
            {
                try { if (File.Exists(probe)) File.Delete(probe); }
                catch { }
            }

            return writable;
        }

        /// <summary>
        /// 返回第一个存在但写入探测失败的目录；空路径和不存在目录跳过，无此类目录返回 null。
        /// </summary>
        internal static string FirstUnwritableDirectory(string[] _dirs)
        {
            if (_dirs == null)
                return null;

            foreach (string dir in _dirs)
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                    continue;

                if (!CanWriteToDirectory(dir))
                    return dir;
            }

            return null;
        }


        internal static string[] GetWriteTargetDirectories()
        {
            List<string> targets = new List<string>();

            targets.Add(AppDomain.CurrentDomain.BaseDirectory);

            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            bool anyGameDir = false;

            foreach (string name in new string[] { "\\Euro Truck Simulator 2", "\\American Truck Simulator" })
            {
                string dir = documents + name;
                if (Directory.Exists(dir))
                {
                    targets.Add(dir);
                    anyGameDir = true;
                }
            }

            if (!anyGameDir)
                targets.Add(documents);

            return targets.ToArray();
        }

        internal static void WritePreviewTOBJ(string _pathToTOBJ, string _pathToTGA)
        {
            using (BinaryWriter binWriter = new BinaryWriter(File.Open(_pathToTOBJ, FileMode.Create)))
            {
                byte[] preview_tobj = new byte[] { 1, 10, 177, 112, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 2, 0, 3, 3, 2, 0, 2, 2, 2, 1, 0, 0, 0, 1, 0, 0 };

                binWriter.Write(preview_tobj);

                byte filePathLength = (byte)_pathToTGA.Length;
                binWriter.Write(filePathLength);

                binWriter.Write(new byte[] { 0, 0, 0, 0, 0, 0, 0 });

                binWriter.Write(Encoding.UTF8.GetBytes(_pathToTGA));
            }
        }
    }
}
