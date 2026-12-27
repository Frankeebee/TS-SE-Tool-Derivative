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
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Globalization;
using System.IO;
using System.Text;
using System.Diagnostics;
using TS_SE_Tool.Utilities;
using System.Configuration;

namespace TS_SE_Tool
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // 数据库探测子进程：只判定 SQLCE 是否可用，随后立即退出，
            // 不初始化界面，也不参与主进程的任何加载流程。
            if (SqlCeSupport.IsProbeRequested(args))
            {
                // 直接用 Environment.Exit 结束：不等待终结器，避免探测失败时
                // SqlCeConnection 的终结器异常把子进程也变成崩溃退出。
                Environment.Exit(SqlCeSupport.RunProbeProcess());
                return;
            }

            Application.ThreadException += new ThreadExceptionEventHandler(UIThreadException);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);

            IO_Utilities.LogWriter("--- START ---");
            IO_Utilities.LogWriter(AssemblyData.AssemblyProduct + " - " + AssemblyData.AssemblyVersion);
            DetectEnviroment.DetectOS();
            DetectEnviroment.Get45PlusFromRegistry();

            string unwritableDir = IO_Utilities.FirstUnwritableDirectory(IO_Utilities.GetWriteTargetDirectories());

            if (unwritableDir != null || IO_Utilities.IsLowIntegrityProcess())
            {
                int level = IO_Utilities.GetProcessIntegrityLevel();
                IO_Utilities.LogWriter("Write check failed. Integrity=0x" + level.ToString("X") +
                    " unwritable=" + (unwritableDir ?? "none"));
                IO_Utilities.ErrorLogWriter("Process cannot write to the save location (integrity 0x" + level.ToString("X") +
                    ", dir=" + (unwritableDir ?? "n/a") + ").");

                MessageBox.Show(
                    "当前程序所在文件夹无法写入文件，请把程序文件夹移动到其他文件夹再尝试使用。",
                    "无法写入文件",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                IO_Utilities.LogWriter("--- END (aborted: not writable) ---");
                Environment.Exit(1);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new FormMain());
            IO_Utilities.LogWriter("--- END ---");
        }

        private static readonly object errorDialogTextsLock = new object();
        private static Dictionary<string, string> errorDialogTexts;

        /// <summary>
        /// 错误对话框文本：直接读取 lang 文件（Default 英文基础包 + 目标语言非空值覆盖），
        /// 不依赖主窗体与线程区域设置，UI / 非 UI 线程异常时都能按语言显示。
        /// 只支持中文与英文：中文环境用 zh-CN，其余语言一律回退英文。
        /// </summary>
        private static string GetErrorDialogText(string _key, string _englishText)
        {
            try
            {
                EnsureErrorDialogTexts();

                string value;

                if (!String.IsNullOrEmpty(_key)
                    && errorDialogTexts.TryGetValue(_key, out value)
                    && !String.IsNullOrEmpty(value))
                {
                    return value.Replace("\\r\\n", Environment.NewLine).Replace("{0}", Environment.NewLine);
                }

                return _englishText.Replace("{0}", Environment.NewLine);
            }
            catch
            {
                return _englishText.Replace("{0}", Environment.NewLine);
            }
        }

        /// <summary>
        /// 错误对话框使用的语言：优先 config.cfg 里的界面语言，未指定时用系统界面语言；
        /// 中文记作 zh-CN，其它语言一律 en-US（对应 lang 键留空，回退英文）。
        /// </summary>
        private static string ResolveErrorDialogCulture()
        {
            try
            {
                string configuredLanguage = ReadConfiguredLanguage();

                if (!String.IsNullOrEmpty(configuredLanguage)
                    && !String.Equals(configuredLanguage, "Default", StringComparison.OrdinalIgnoreCase))
                {
                    return IsChineseLanguage(configuredLanguage) ? "zh-CN" : "en-US";
                }
            }
            catch
            {
            }

            string systemLanguage = "";

            try
            {
                if (CultureInfo.InstalledUICulture != null)
                    systemLanguage = CultureInfo.InstalledUICulture.Name;
            }
            catch
            {
                systemLanguage = "";
            }

            return IsChineseLanguage(systemLanguage) ? "zh-CN" : "en-US";
        }

        private static bool IsChineseLanguage(string _name)
        {
            return !String.IsNullOrEmpty(_name)
                && _name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 读取 config.cfg 里的 Language；文件缺失或读取失败时返回空串。
        /// </summary>
        private static string ReadConfiguredLanguage()
        {
            try
            {
                string path = Path.Combine(Directory.GetCurrentDirectory(), "config.cfg");

                if (!File.Exists(path))
                    return "";

                foreach (string line in File.ReadAllLines(path))
                {
                    string trimmedLine = (line ?? "").Trim();

                    if (trimmedLine.Length == 0 || trimmedLine.StartsWith("#"))
                        continue;

                    int separator = trimmedLine.IndexOf('=');

                    if (separator <= 0)
                        continue;

                    if (!String.Equals(trimmedLine.Substring(0, separator).Trim(), "Language", StringComparison.OrdinalIgnoreCase))
                        continue;

                    return trimmedLine.Substring(separator + 1).Trim();
                }
            }
            catch
            {
            }

            return "";
        }

        internal static void ResetErrorDialogTexts()
        {
            lock (errorDialogTextsLock)
            {
                errorDialogTexts = null;
            }
        }

        /// <summary>
        /// 只加载一次 lang 文案；加载失败时字典为空，取文本自动回退英文。
        /// </summary>
        private static void EnsureErrorDialogTexts()
        {
            if (errorDialogTexts != null)
                return;

            lock (errorDialogTextsLock)
            {
                if (errorDialogTexts != null)
                    return;

                Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                LoadErrorDialogLangFile(texts, "Default", true);

                string culture = ResolveErrorDialogCulture();

                if (!String.Equals(culture, "Default", StringComparison.OrdinalIgnoreCase))
                    LoadErrorDialogLangFile(texts, culture, false);

                errorDialogTexts = texts;
            }
        }

        /// <summary>
        /// 读一份 lngfile.txt：基础包直接覆盖写入，目标语言仅在值非空且键已存在时覆盖，
        /// 空值因此自动回退英文。任何失败都只影响本次取值，不抛异常。
        /// </summary>
        private static void LoadErrorDialogLangFile(Dictionary<string, string> _texts, string _culture, bool _isBase)
        {
            try
            {
                string path = Path.Combine(Directory.GetCurrentDirectory(), "lang", _culture, "lngfile.txt");

                if (!File.Exists(path))
                    return;

                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Length == 0 || line.StartsWith("[") || line.StartsWith("#"))
                            continue;

                        string[] chunk = line.Split(new char[] { ';' }, 2);

                        if (chunk.Length < 2)
                            continue;

                        if (_isBase)
                            _texts[chunk[0]] = chunk[1];
                        else if (chunk[1] != "" && _texts.ContainsKey(chunk[0]))
                            _texts[chunk[0]] = chunk[1];
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// 错误对话框：GitHub issues 链接或 Feedback 按钮打开反馈预填表单后关闭本窗，Close 退出程序。
        /// 弹窗全部文案来自 lang，缺失时回退英文。
        /// </summary>
        private static DialogResult ShowErrorDialog(string _captionKey, string _captionFallback, MessageBoxIcon _icon)
        {
            string prefix = GetErrorDialogText("errorDialogMessage",
                "An application error occurred. Please report it at {0}");
            string linkText = GetErrorDialogText("errorDialogGithubIssues", "GitHub issues");
            string suffix = GetErrorDialogText("errorDialogDetails",
                " or Email{0}Information can be found in \" Errorlog \" file.");
            string hintText = GetErrorDialogText("errorDialogFeedbackHint",
                "Click the Feedback button to open the issue feedback pre-fill window.");

            using (Form dialog = new Form())
            {
                dialog.Text = GetErrorDialogText(_captionKey, _captionFallback);
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterScreen;
                dialog.MinimizeBox = false;
                dialog.MaximizeBox = false;
                dialog.ShowInTaskbar = false;
                dialog.Font = SystemFonts.MessageBoxFont;

                PictureBox icon = new PictureBox();
                icon.Image = (_icon == MessageBoxIcon.Stop) ? SystemIcons.Error.ToBitmap() : SystemIcons.Information.ToBitmap();
                icon.SizeMode = PictureBoxSizeMode.AutoSize;
                icon.Location = new Point(16, 18);
                dialog.Controls.Add(icon);

                LinkLabel link = new LinkLabel();
                link.Text = prefix + linkText + suffix;
                link.AutoSize = true;
                link.MaximumSize = new Size(392, 0);
                link.LinkArea = new LinkArea(prefix.Length, linkText.Length);
                link.LinkColor = Color.FromArgb(0, 102, 204);
                link.Location = new Point(58, 18);
                dialog.Controls.Add(link);

                Label hint = new Label();
                hint.Text = hintText;
                hint.AutoSize = true;
                hint.MaximumSize = new Size(392, 0);
                hint.Location = new Point(58, link.Bottom + 8);
                dialog.Controls.Add(hint);

                Button buttonFeedback = new Button();
                buttonFeedback.Text = GetErrorDialogText("errorDialogFeedback", "Feedback");
                buttonFeedback.Size = new Size(84, 26);

                Button buttonClose = new Button();
                buttonClose.Text = GetErrorDialogText("errorDialogClose", "Close");
                buttonClose.Size = new Size(84, 26);
                buttonClose.DialogResult = DialogResult.Abort;

                // 弹窗自身不得抛出异常。
                System.Windows.Forms.MethodInvoker openFeedback = delegate
                {
                    try
                    {
                        FormErrorFeedback.ShowDialogSafe(dialog, AssemblyData.AssemblyProduct);
                    }
                    catch
                    {
                    }

                    try
                    {
                        dialog.DialogResult = DialogResult.OK;
                    }
                    catch
                    {
                    }
                };

                link.LinkClicked += delegate { openFeedback(); };
                buttonFeedback.Click += delegate { openFeedback(); };

                int buttonsTop = hint.Bottom + 20;
                buttonClose.Location = new Point(434 - buttonClose.Width, buttonsTop);
                buttonFeedback.Location = new Point(buttonClose.Left - 8 - buttonFeedback.Width, buttonsTop);
                dialog.Controls.Add(buttonFeedback);
                dialog.Controls.Add(buttonClose);
                dialog.AcceptButton = buttonFeedback;

                dialog.ClientSize = new Size(450, buttonsTop + 48);

                return dialog.ShowDialog();
            }
        }

        // UI 线程异常：写日志并显示错误弹窗。
        private static void UIThreadException(object sender, ThreadExceptionEventArgs t)
        {
            DialogResult result = DialogResult.Cancel;
            try
            {
                Exception ex = t.Exception;

                IO_Utilities.ErrorLogWriter(ex.Message + "\n\nStack Trace:\n" + ex.StackTrace);

                result = ShowErrorDialog("errorDialogCaptionUI", "Windows Forms Error", MessageBoxIcon.Stop);
            }
            catch
            {
                try
                {
                    MessageBox.Show("Fatal Windows Forms Error", "Fatal Windows Forms Error", MessageBoxButtons.AbortRetryIgnore, MessageBoxIcon.Stop);
                }
                finally
                {
                    SafeApplicationExit();
                }
            }

            // Close 按钮返回 Abort，退出程序。
            if (result == DialogResult.Abort)
                SafeApplicationExit();
        }

        /// <summary>
        /// 关闭当前打开的窗体快照并退出进程，避免枚举 OpenForms 时集合被修改。
        /// </summary>
        private static void SafeApplicationExit()
        {
            try
            {
                Form[] openForms = Application.OpenForms.Cast<Form>().ToArray();
                foreach (Form form in openForms)
                {
                    if (form == null) continue;
                    try { form.Close(); }
                    catch { }
                }
            }
            catch { }
            finally
            {
                Environment.Exit(0);
            }
        }

        // 非 UI 线程异常：进程即将终止，仅记录日志并提示，无法阻止退出。
        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            try
            {
                Exception ex = (Exception)e.ExceptionObject;

                ShowErrorDialog("errorDialogCaptionNonUI", "Non-UI Error", MessageBoxIcon.Exclamation);

                IO_Utilities.ErrorLogWriter(ex.Message + "\n\nStack Trace:\n" + ex.StackTrace);
            }
            catch (Exception exc)
            {
                try
                {
                    MessageBox.Show("Fatal Non-UI Error. Could not write the error to the event log.\r\nReason: " 
                        + exc.Message, "Fatal Non-UI Error", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                }
                finally
                {
                    SafeApplicationExit();
                }
            }
        }
    }
}
