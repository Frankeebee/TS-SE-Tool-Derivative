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
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    /// <summary>
    /// 崩溃/异常问题反馈表单：填写后生成可复制的反馈文本。支持中文与英文。
    /// </summary>
    internal sealed class FormErrorFeedback : Form
    {
        private const string FeedbackMail = "FrankeebeeWolf@outlook.com";

        private const int ClientWidth = 660;
        private const int MarginH = 20;
        private const int PanelWidth = ClientWidth - MarginH * 2;
        private const int LanguageComboWidth = 100;

        private static readonly Color HintBackColor = Color.FromArgb(239, 245, 252);
        private static readonly Color HintForeColor = Color.FromArgb(31, 66, 104);
        private static readonly Color MutedForeColor = Color.FromArgb(110, 110, 110);

        private readonly string toolName;
        private bool isEnglish;
        private string displayCulture = "en-US";
        private readonly Dictionary<string, string> langTexts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private Label labelTitle;
        private Label labelSubtitle;
        private ComboBox comboLanguage;

        private Panel panelForm;
        private Panel panelResult;

        private Label labelTool;
        private TextBox textTool;
        private Label labelGame;
        private ComboBox comboGame;
        private Label labelGameVersion;
        private Label labelGameVersionHint;
        private TextBox textGameVersion;

        private GroupBox groupSave;
        private RadioButton radioSaveYes;
        private RadioButton radioSaveNo;
        private GroupBox groupMods;
        private RadioButton radioModsYes;
        private RadioButton radioModsNo;
        private Panel panelModsInput;

        private GroupBox groupSdk;
        private RadioButton radioSdkYes;
        private RadioButton radioSdkNo;
        private Panel panelSdkInput;
        private Label labelSdkHint;
        private TextBox textSdk;
        private Label labelModsHint;
        private TextBox textMods;

        private Panel panelHint;
        private Label labelHint;

        private Label labelSteps;
        private TextBox textSteps;

        private Button buttonNext;
        private Button buttonClose;

        private Label labelResultTitle;
        private Button buttonCopy;
        private Button buttonBack;
        private TextBox textResult;
        private Label labelFixedAttachments;
        private LinkLabel linkSubmit;
        private Button buttonCopyMail;
        private Label labelResultNote;

        private Timer copyButtonResetTimer;
        private Timer mailCopyResetTimer;

        private FormErrorFeedback(string _toolName)
        {
            toolName = String.IsNullOrWhiteSpace(_toolName) ? "TS SE Tool" : _toolName.Trim();

            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = true;
            TopMost = true;
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.None;

            try
            {
                Icon = Properties.Resources.MainIco;
            }
            catch
            {
                Icon = SystemIcons.Application;
            }

            BuildControls();

            // 游戏名称默认「请选择」；是否提供存档默认两项都不选中。
            comboGame.SelectedIndex = 0;

            // 默认按系统（或主程序）语言显示；仅支持中文与英文，其余语言回退英文。
            displayCulture = ResolveDisplayCulture();
            isEnglish = String.Equals(displayCulture, "en-US", StringComparison.OrdinalIgnoreCase);
            LoadLangTexts(displayCulture);
            comboLanguage.SelectedIndex = isEnglish ? 1 : 0;

            RefreshConditionalState();
            ShowFormView();
        }

        /// <summary>
        /// 以模态方式显示反馈表单；所有异常都在内部吞掉并写日志，错误弹窗路径不得抛出。
        /// </summary>
        internal static void ShowDialogSafe(IWin32Window _owner, string _toolName)
        {
            try
            {
                using (FormErrorFeedback form = new FormErrorFeedback(_toolName))
                {
                    if (_owner != null)
                        form.ShowDialog(_owner);
                    else
                        form.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                try
                {
                    IO_Utilities.ErrorLogWriter("Error feedback form failed: " + ex.Message + Environment.NewLine + ex.StackTrace);
                }
                catch
                {
                }
            }
        }

        /// <summary>
        /// 解析默认显示语言：优先跟随主程序的界面语言设置，否则使用系统语言。
        /// 仅支持中文与英文；其余语言使用 en-US 和英文回退文案。
        /// </summary>
        private static string ResolveDisplayCulture()
        {
            try
            {
                string lang = null;

                FormMain main = null;
                foreach (Form form in Application.OpenForms)
                {
                    main = form as FormMain;
                    if (main != null)
                        break;
                }

                if (main != null && main.ProgSettingsV != null)
                {
                    try
                    {
                        lang = main.ProgSettingsV.EffectiveLanguage;
                    }
                    catch
                    {
                        lang = null;
                    }
                }

                if (String.IsNullOrEmpty(lang) || String.Equals(lang, "Default", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        lang = CultureInfo.InstalledUICulture != null ? CultureInfo.InstalledUICulture.Name : "en-US";
                    }
                    catch
                    {
                        lang = "en-US";
                    }
                }

                return IsChineseCulture(lang) ? "zh-CN" : "en-US";
            }
            catch
            {
                return "en-US";
            }
        }

        private static bool IsChineseCulture(string _name)
        {
            return !String.IsNullOrEmpty(_name)
                && _name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 加载语言文案：先读 Default（英文基础包），再用目标语言的非空值覆盖。
        /// 目标语言文件里的空值不会覆盖，从而自动回退英文。
        /// </summary>
        private void LoadLangTexts(string _culture)
        {
            langTexts.Clear();

            LoadLangFile("Default", true);

            if (!String.IsNullOrEmpty(_culture)
                && !String.Equals(_culture, "Default", StringComparison.OrdinalIgnoreCase))
            {
                LoadLangFile(_culture, false);
            }
        }

        private void LoadLangFile(string _culture, bool _isBase)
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
                        {
                            langTexts[chunk[0]] = chunk[1];
                        }
                        else if (chunk[1] != "" && langTexts.ContainsKey(chunk[0]))
                        {
                            langTexts[chunk[0]] = chunk[1];
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private string T(string _key, string _chinese, string _english)
        {
            string value;
            if (!String.IsNullOrEmpty(_key)
                && langTexts.TryGetValue(_key, out value)
                && !String.IsNullOrEmpty(value))
            {
                return value.Replace("\\r\\n", Environment.NewLine);
            }

            return isEnglish ? _english : _chinese;
        }

        private string Tf(string _key, string _chinese, string _english, params object[] _args)
        {
            string format = T(_key, _chinese, _english);
            try
            {
                return String.Format(format, _args);
            }
            catch
            {
                return format;
            }
        }

        private static Label CreateFieldLabel(string _text)
        {
            Label label = new Label();
            label.Text = _text;
            label.AutoSize = true;
            return label;
        }

        private static Label CreateMutedLabel(string _text)
        {
            Label label = new Label();
            label.Text = _text;
            label.AutoSize = true;
            label.ForeColor = MutedForeColor;
            return label;
        }

        private static Button CreateDialogButton(string _text)
        {
            Button button = new Button();
            button.Text = _text;
            button.Size = new Size(88, 28);
            button.UseVisualStyleBackColor = true;
            return button;
        }

        private void BuildControls()
        {
            labelTitle = new Label();
            labelTitle.AutoSize = true;
            labelTitle.Font = new Font(Font.FontFamily, 12F, FontStyle.Bold);

            labelSubtitle = CreateMutedLabel(String.Empty);

            comboLanguage = new ComboBox();
            comboLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            comboLanguage.Items.Add("中文");
            comboLanguage.Items.Add("English");
            comboLanguage.Width = LanguageComboWidth;
            comboLanguage.Location = new Point(ClientWidth - MarginH - LanguageComboWidth, 14);
            comboLanguage.SelectedIndexChanged += delegate
            {
                isEnglish = comboLanguage.SelectedIndex == 1;
                displayCulture = isEnglish ? "en-US" : "zh-CN";
                LoadLangTexts(displayCulture);
                ApplyLanguage();

                if (panelResult.Visible)
                    textResult.Text = BuildReport();
            };

            panelForm = new Panel();
            panelForm.Size = new Size(PanelWidth, 10);

            labelTool = CreateFieldLabel(String.Empty);
            textTool = new TextBox();
            textTool.ReadOnly = true;
            textTool.BackColor = SystemColors.Control;
            textTool.TabStop = false;
            textTool.Text = toolName;

            labelGame = CreateFieldLabel(String.Empty);
            comboGame = new ComboBox();
            comboGame.DropDownStyle = ComboBoxStyle.DropDownList;
            comboGame.Items.Add(String.Empty);
            comboGame.Items.Add("ETS2");
            comboGame.Items.Add("ATS");

            labelGameVersion = CreateFieldLabel(String.Empty);
            labelGameVersionHint = CreateMutedLabel(String.Empty);
            textGameVersion = new TextBox();

            groupSave = new GroupBox();

            radioSaveYes = new RadioButton();
            radioSaveYes.AutoSize = true;
            radioSaveYes.CheckedChanged += delegate { OnConditionChanged(); };

            radioSaveNo = new RadioButton();
            radioSaveNo.AutoSize = true;

            groupMods = new GroupBox();

            radioModsYes = new RadioButton();
            radioModsYes.AutoSize = true;
            radioModsYes.CheckedChanged += delegate { OnConditionChanged(); };

            radioModsNo = new RadioButton();
            radioModsNo.AutoSize = true;

            panelModsInput = new Panel();
            labelModsHint = new Label();
            labelModsHint.AutoSize = true;
            labelModsHint.MaximumSize = new Size(PanelWidth - 48, 0);
            textMods = new TextBox();
            textMods.Multiline = true;
            textMods.ScrollBars = ScrollBars.Vertical;
            textMods.Height = 64;

            panelModsInput.Controls.Add(labelModsHint);
            panelModsInput.Controls.Add(textMods);

            groupMods.Controls.Add(radioModsYes);
            groupMods.Controls.Add(radioModsNo);
            groupMods.Controls.Add(panelModsInput);

            groupSave.Controls.Add(radioSaveYes);
            groupSave.Controls.Add(radioSaveNo);
            groupSave.Controls.Add(groupMods);

            // SDK 询问独立于存档意愿，始终显示。
            groupSdk = new GroupBox();

            radioSdkYes = new RadioButton();
            radioSdkYes.AutoSize = true;
            radioSdkYes.CheckedChanged += delegate { OnConditionChanged(); };

            radioSdkNo = new RadioButton();
            radioSdkNo.AutoSize = true;

            panelSdkInput = new Panel();
            labelSdkHint = new Label();
            labelSdkHint.AutoSize = true;
            labelSdkHint.MaximumSize = new Size(PanelWidth - 48, 0);
            textSdk = new TextBox();
            textSdk.Multiline = true;
            textSdk.ScrollBars = ScrollBars.Vertical;
            textSdk.Height = 64;

            panelSdkInput.Controls.Add(labelSdkHint);
            panelSdkInput.Controls.Add(textSdk);

            groupSdk.Controls.Add(radioSdkYes);
            groupSdk.Controls.Add(radioSdkNo);
            groupSdk.Controls.Add(panelSdkInput);

            panelHint = new Panel();
            panelHint.BackColor = HintBackColor;
            labelHint = new Label();
            labelHint.AutoSize = true;
            labelHint.BackColor = Color.Transparent;
            labelHint.ForeColor = HintForeColor;
            labelHint.MaximumSize = new Size(PanelWidth - 20, 0);
            panelHint.Controls.Add(labelHint);

            labelSteps = CreateFieldLabel(String.Empty);
            textSteps = new TextBox();
            textSteps.Multiline = true;
            textSteps.ScrollBars = ScrollBars.Vertical;
            textSteps.Height = 84;

            buttonNext = CreateDialogButton(String.Empty);
            buttonNext.Click += delegate
            {
                if (ValidateForm())
                    ShowResultView();
            };

            buttonClose = CreateDialogButton(String.Empty);
            buttonClose.DialogResult = DialogResult.Cancel;
            CancelButton = buttonClose;

            panelForm.Controls.Add(labelTool);
            panelForm.Controls.Add(textTool);
            panelForm.Controls.Add(labelGame);
            panelForm.Controls.Add(comboGame);
            panelForm.Controls.Add(labelGameVersion);
            panelForm.Controls.Add(labelGameVersionHint);
            panelForm.Controls.Add(textGameVersion);
            panelForm.Controls.Add(groupSave);
            panelForm.Controls.Add(groupSdk);
            panelForm.Controls.Add(panelHint);
            panelForm.Controls.Add(labelSteps);
            panelForm.Controls.Add(textSteps);
            panelForm.Controls.Add(buttonNext);
            panelForm.Controls.Add(buttonClose);

            panelResult = new Panel();
            panelResult.Visible = false;
            panelResult.Size = new Size(PanelWidth, 10);

            labelResultTitle = new Label();
            labelResultTitle.AutoSize = true;
            labelResultTitle.Font = new Font(Font.FontFamily, 10F, FontStyle.Bold);

            buttonCopy = CreateDialogButton(String.Empty);
            buttonCopy.Click += delegate { CopyResultText(); };

            buttonBack = CreateDialogButton(String.Empty);
            buttonBack.Click += delegate { ShowFormView(); };

            textResult = new TextBox();
            textResult.Multiline = true;
            textResult.ReadOnly = true;
            textResult.ScrollBars = ScrollBars.Vertical;
            textResult.Font = new Font("Consolas", 9.5F);
            textResult.BackColor = SystemColors.Window;

            labelFixedAttachments = new Label();
            labelFixedAttachments.AutoSize = true;
            labelFixedAttachments.ForeColor = HintForeColor;
            labelFixedAttachments.MaximumSize = new Size(PanelWidth, 0);

            linkSubmit = new LinkLabel();
            linkSubmit.AutoSize = true;
            linkSubmit.MaximumSize = new Size(PanelWidth - 96, 0);
            linkSubmit.LinkColor = Color.FromArgb(0, 102, 204);
            linkSubmit.LinkClicked += delegate
            {
                try
                {
                    Process.Start(Utilities.Web_Utilities.External.linkGithubIssues);
                }
                catch
                {
                }
            };

            buttonCopyMail = CreateDialogButton(String.Empty);
            buttonCopyMail.Size = new Size(88, 28);
            buttonCopyMail.Click += delegate { CopyMailAddress(); };

            labelResultNote = new Label();
            labelResultNote.AutoSize = true;
            labelResultNote.ForeColor = MutedForeColor;
            labelResultNote.MaximumSize = new Size(PanelWidth, 0);

            panelResult.Controls.Add(labelResultTitle);
            panelResult.Controls.Add(buttonCopy);
            panelResult.Controls.Add(buttonBack);
            panelResult.Controls.Add(textResult);
            panelResult.Controls.Add(labelFixedAttachments);
            panelResult.Controls.Add(linkSubmit);
            panelResult.Controls.Add(buttonCopyMail);
            panelResult.Controls.Add(labelResultNote);

            Controls.Add(labelTitle);
            Controls.Add(labelSubtitle);
            Controls.Add(comboLanguage);
            Controls.Add(panelForm);
            Controls.Add(panelResult);
        }

        /// <summary>
        /// 应用当前语言到全部控件。系统非中文（或语言检测失败）时回退英文。
        /// </summary>
        private void ApplyLanguage()
        {
            Text = T("feedbackWindowTitle", "崩溃/异常问题反馈预填内容单", "Crash / Exception Feedback Form");
            labelTitle.Text = T("feedbackTitle", "崩溃/异常问题反馈预填内容单", "Crash / Exception Issue Form");
            labelSubtitle.Text = T("feedbackSubtitle", "填写后点击「下一步」生成可复制的反馈文本", "Complete the fields below, then select Next to generate a copy-ready report.");

            labelTool.Text = T("feedbackToolLabel", "崩溃的工具", "Affected tool");
            labelGame.Text = T("feedbackGameLabel", "游戏名称", "Game title");
            labelGameVersion.Text = T("feedbackGameVersionLabel", "游戏版本", "Game version");
            labelGameVersionHint.Text = T("feedbackGameVersionHint", "例如 1.62.3.2s", "e.g. 1.62.3.2s");

            int gameIndex = comboGame.SelectedIndex;
            comboGame.Items.Clear();
            comboGame.Items.Add(T("feedbackGameSelect", "请选择", "Please select"));
            comboGame.Items.Add("ETS2");
            comboGame.Items.Add("ATS");
            comboGame.SelectedIndex = gameIndex >= 0 && gameIndex < comboGame.Items.Count ? gameIndex : 0;

            groupSave.Text = T("feedbackSaveGroup", "是否愿意提供发生问题的存档，用于提交问题？", "Are you willing to provide the affected save file for issue investigation?");
            radioSaveYes.Text = T("feedbackYes", "是", "Yes");
            radioSaveNo.Text = T("feedbackNo", "否", "No");

            groupMods.Text = T("feedbackModsGroup", "您的存档是否包含模组？（包括但不限于本地模组和 Steam 创意工坊）", "Does the save file contain mods? (including local mods and Steam Workshop items)");
            radioModsYes.Text = T("feedbackYes", "是", "Yes");
            radioModsNo.Text = T("feedbackNo", "否", "No");
            labelModsHint.Text = T("feedbackModsHint", "请提供您的模组的详情页和名字。多个请使用序号标注清晰", "Provide the mod page URL and display name. Number each entry when listing multiple mods.");

            groupSdk.Text = T("feedbackSdkGroup", "您的游戏目录是否包含 非官方的高阶SDK插件？", "Does your game directory contain unofficial advanced SDK plugins?");
            radioSdkYes.Text = T("feedbackYes", "是", "Yes");
            radioSdkNo.Text = T("feedbackNo", "否", "No");
            labelSdkHint.Text = T("feedbackSdkHint", "请提供SDK插件的名称、来源地址（如Github仓库地址、下载渠道）、插件用途是什么", "Provide the SDK plugin name, source address (e.g. GitHub repository URL or download channel), and its purpose.");

            labelSteps.Text = T("feedbackStepsLabel", "描述您的复现该问题的步骤", "Steps to reproduce the issue");
            buttonNext.Text = T("feedbackNext", "下一步", "Next");
            buttonClose.Text = T("feedbackClose", "关闭", "Close");

            labelResultTitle.Text = T("feedbackResultTitle", "可复制的完整反馈内容", "Copy-ready issue report");
            buttonCopy.Text = T("feedbackCopy", "复制内容", "Copy");
            buttonBack.Text = T("feedbackEdit", "返回修改", "Edit");
            labelFixedAttachments.Text = T("feedbackAttachmentsHint", "本次崩溃已记录错误日志（errorlog.log）请在反馈时候上传附件：1. 您的错误日志 2. 发生问题的存档 （如果您愿意提供的话）", "The crash was recorded in errorlog.log. When submitting, attach: 1. your error log 2. the affected save file (if you are willing to provide it).");

            string submitPrefix = T("feedbackSubmitPrefix", "提交方式：", "Submit via: ");
            string submitLinkText = T("feedbackGithubIssue", "GitHub issue", "GitHub issue");
            string submitSuffix = Tf("feedbackSubmitSuffix",
                "（{0}）" + Environment.NewLine + "或 电子邮件 {1}",
                " ({0})" + Environment.NewLine + "or email {1}",
                Utilities.Web_Utilities.External.linkGithubIssues, FeedbackMail);
            linkSubmit.Text = submitPrefix + submitLinkText + submitSuffix;
            linkSubmit.LinkArea = new LinkArea(submitPrefix.Length, submitLinkText.Length);
            buttonCopyMail.Text = T("feedbackCopyMail", "复制邮箱地址", "Copy email address");

            labelResultNote.Text = Tf("feedbackResultNote",
                "复制后可直接粘贴到 GitHub issue，或作为电子邮件正文发送至 {0}。",
                "Paste the report into a GitHub issue, or use it as the message body for {0}.",
                FeedbackMail);

            RefreshConditionalState();
            LayoutViews();
        }

        private void OnConditionChanged()
        {
            try
            {
                RefreshConditionalState();
                LayoutViews();
            }
            catch
            {
            }
        }

        private void RefreshConditionalState()
        {
            bool provideSave = radioSaveYes.Checked;
            groupMods.Visible = provideSave;
            panelModsInput.Visible = provideSave && radioModsYes.Checked;
            panelSdkInput.Visible = radioSdkYes.Checked;
            labelHint.Text = provideSave
                ? Tf("feedbackHintWithSave",
                    "别忘了请您在提交 issue 或通过电子邮件（{0}）反馈问题时，带上附件：本次崩溃日志，以及您的存档文件 game.sii 和 info.sii。",
                    "When submitting through GitHub Issues or email ({0}), attach the crash log together with game.sii and info.sii from the affected save.",
                    FeedbackMail)
                : Tf("feedbackHintNoSave",
                    "别忘了请您在提交 issue 或通过电子邮件（{0}）反馈问题时，带上附件（本次崩溃日志）。",
                    "When submitting through GitHub Issues or email ({0}), attach the crash log (errorlog.log).",
                    FeedbackMail);
        }

        private void ShowFormView()
        {
            panelResult.Visible = false;
            panelForm.Visible = true;
            AcceptButton = buttonNext;
            LayoutViews();
        }

        /// <summary>
        /// 提交前的必填校验；未通过时提示并定位到对应控件。
        /// </summary>
        private bool ValidateForm()
        {
            if (comboGame.SelectedIndex <= 0)
            {
                ShowFieldWarning(T("feedbackWarnGame", "请选择游戏名称。", "Please select the game title."), comboGame);
                return false;
            }

            if (String.IsNullOrWhiteSpace(textGameVersion.Text))
            {
                ShowFieldWarning(T("feedbackWarnGameVersion", "请填写发生问题的游戏版本。", "Please enter the game version in which the issue occurred."), textGameVersion);
                return false;
            }

            if (!radioSdkYes.Checked && !radioSdkNo.Checked)
            {
                ShowFieldWarning(T("feedbackWarnSdk", "请选择您的游戏目录是否包含非官方的高阶SDK插件。", "Please specify whether your game directory contains unofficial advanced SDK plugins."), radioSdkYes);
                return false;
            }

            if (radioSdkYes.Checked && String.IsNullOrWhiteSpace(textSdk.Text))
            {
                ShowFieldWarning(T("feedbackWarnSdkDetail", "请提供SDK插件的名称、来源地址和用途。", "Please provide the SDK plugin name, source address and purpose."), textSdk);
                return false;
            }

            if (!radioSaveYes.Checked && !radioSaveNo.Checked)
            {
                ShowFieldWarning(T("feedbackWarnSave", "请选择是否愿意提供发生问题的存档。", "Please specify whether you can provide the affected save file."), radioSaveYes);
                return false;
            }

            if (radioSaveYes.Checked)
            {
                if (!radioModsYes.Checked && !radioModsNo.Checked)
                {
                    ShowFieldWarning(T("feedbackWarnMods", "请选择您的存档是否包含模组。", "Please specify whether the save file contains mods."), radioModsYes);
                    return false;
                }

                if (radioModsYes.Checked && String.IsNullOrWhiteSpace(textMods.Text))
                {
                    ShowFieldWarning(T("feedbackWarnModsDetail", "请提供您的模组的详情页和名字。", "Please provide the mod page URL(s) and name(s)."), textMods);
                    return false;
                }
            }

            if (String.IsNullOrWhiteSpace(textSteps.Text))
            {
                ShowFieldWarning(T("feedbackWarnSteps", "请描述您的复现该问题的步骤。", "Please describe the steps to reproduce the issue."), textSteps);
                return false;
            }

            return true;
        }

        private void ShowFieldWarning(string _message, Control _control)
        {
            try
            {
                MessageBox.Show(this, _message, T("feedbackWarnTitle", "请完善信息", "Required information"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch
            {
            }

            try
            {
                // 不能把焦点交给 RadioButton：WinForms 会在获得焦点时自动勾选，
                // 这与「不选择时保持两项均为空」的要求冲突。改为聚焦其父容器。
                if (_control is RadioButton)
                {
                    Control parent = _control.Parent;
                    if (parent != null && parent.CanFocus)
                        parent.Focus();
                    return;
                }

                _control.Focus();
                if (_control is TextBox)
                    ((TextBox)_control).Select();
            }
            catch
            {
            }
        }

        private void ShowResultView()
        {
            textResult.Text = BuildReport();
            textResult.SelectionStart = 0;
            textResult.SelectionLength = 0;
            panelForm.Visible = false;
            panelResult.Visible = true;
            AcceptButton = buttonCopy;
            LayoutViews();
            ActiveControl = buttonCopy;
        }

        private void LayoutViews()
        {
            int x = MarginH;
            int y = 16;

            labelTitle.Location = new Point(x, y);
            y += Math.Max(labelTitle.Height, comboLanguage.Height) + 2;
            labelSubtitle.Location = new Point(x, y);
            y += labelSubtitle.Height + 10;

            panelForm.Location = new Point(x, y);
            panelResult.Location = new Point(x, y);

            ArrangeFormContent();
            ArrangeResultContent();

            Panel visiblePanel = panelResult.Visible ? panelResult : panelForm;
            int height = y + visiblePanel.Height + 16;
            ApplyClientSize(height);
        }

        private void ApplyClientSize(int _height)
        {
            bool wasVisible = Visible;
            ClientSize = new Size(ClientWidth, Math.Max(_height, 200));

            if (wasVisible)
            {
                // 视图切换会改变窗体高度，重新居中到父窗体或屏幕。
                try
                {
                    if (Owner != null)
                    {
                        Left = Owner.Left + (Owner.Width - Width) / 2;
                        Top = Owner.Top + (Owner.Height - Height) / 2;
                    }
                    else
                    {
                        Rectangle area = Screen.FromControl(this).WorkingArea;
                        Left = area.Left + (area.Width - Width) / 2;
                        Top = area.Top + (area.Height - Height) / 2;
                    }

                    Rectangle screen = Screen.FromControl(this).WorkingArea;
                    if (Top < screen.Top)
                        Top = screen.Top;
                }
                catch
                {
                }
            }
        }

        private void ArrangeFormContent()
        {
            int w = PanelWidth;
            int y = 0;
            int labelH = labelTool.Height;
            int padX = 12;
            int groupTop = 22;

            int colGap = 16;
            int colW = (w - colGap) / 2;

            labelTool.Location = new Point(0, y);
            labelGame.Location = new Point(colW + colGap, y);
            int toolsInputY = y + labelH + 4;
            textTool.Location = new Point(0, toolsInputY);
            textTool.Width = colW;
            comboGame.Location = new Point(colW + colGap, toolsInputY);
            comboGame.Width = colW;
            y = Math.Max(textTool.Bottom, comboGame.Bottom) + 10;

            labelGameVersion.Location = new Point(0, y);
            labelGameVersionHint.Location = new Point(labelGameVersion.Right + 8, y + 2);
            int versionInputY = y + labelGameVersion.Height + 4;
            textGameVersion.Location = new Point(0, versionInputY);
            textGameVersion.Width = w;
            y = textGameVersion.Bottom + 10;

            groupSave.Location = new Point(0, y);
            groupSave.Width = w;

            radioSaveYes.Location = new Point(padX, groupTop);
            radioSaveNo.Location = new Point(radioSaveYes.Right + 24, groupTop);
            int saveRowBottom = radioSaveYes.Bottom;

            groupMods.Location = new Point(padX, saveRowBottom + 6);
            groupMods.Width = w - padX * 2;

            radioModsYes.Location = new Point(padX, groupTop);
            radioModsNo.Location = new Point(radioModsYes.Right + 24, groupTop);
            int modsRowBottom = radioModsYes.Bottom;

            panelModsInput.Location = new Point(padX, modsRowBottom + 4);
            panelModsInput.Width = groupMods.Width - padX * 2;

            labelModsHint.MaximumSize = new Size(panelModsInput.Width, 0);
            labelModsHint.Location = new Point(0, 0);
            textMods.Location = new Point(0, labelModsHint.Bottom + 4);
            textMods.Width = panelModsInput.Width;
            panelModsInput.Height = textMods.Bottom;

            groupMods.Height = (panelModsInput.Visible ? panelModsInput.Bottom : modsRowBottom) + 10;
            groupSave.Height = (groupMods.Visible ? groupMods.Bottom : saveRowBottom) + 10;

            y = groupSave.Bottom + 10;

            groupSdk.Location = new Point(0, y);
            groupSdk.Width = w;
            radioSdkYes.Location = new Point(padX, groupTop);
            radioSdkNo.Location = new Point(radioSdkYes.Right + 24, groupTop);
            int sdkRowBottom = radioSdkYes.Bottom;

            panelSdkInput.Location = new Point(padX, sdkRowBottom + 4);
            panelSdkInput.Width = groupSdk.Width - padX * 2;

            labelSdkHint.MaximumSize = new Size(panelSdkInput.Width, 0);
            labelSdkHint.Location = new Point(0, 0);
            textSdk.Location = new Point(0, labelSdkHint.Bottom + 4);
            textSdk.Width = panelSdkInput.Width;
            panelSdkInput.Height = textSdk.Bottom;

            groupSdk.Height = (panelSdkInput.Visible ? panelSdkInput.Bottom : sdkRowBottom) + 10;

            y = groupSdk.Bottom + 10;

            panelHint.Location = new Point(0, y);
            panelHint.Width = w;
            int hintPadX = 10;
            int hintPadY = 8;
            labelHint.MaximumSize = new Size(w - hintPadX * 2, 0);
            labelHint.Location = new Point(hintPadX, hintPadY);
            panelHint.Height = labelHint.Height + hintPadY * 2;
            y = panelHint.Bottom + 10;

            labelSteps.Location = new Point(0, y);
            int stepsInputY = y + labelSteps.Height + 4;
            textSteps.Location = new Point(0, stepsInputY);
            textSteps.Width = w;
            y = textSteps.Bottom + 12;

            buttonClose.Location = new Point(w - buttonClose.Width, y);
            buttonNext.Location = new Point(buttonClose.Left - buttonNext.Width - 8, y);
            y += buttonNext.Height + 2;

            panelForm.Height = y;
        }

        private void ArrangeResultContent()
        {
            int w = PanelWidth;

            labelResultTitle.Location = new Point(0, 4);
            buttonBack.Location = new Point(w - buttonBack.Width, 0);
            buttonCopy.Location = new Point(buttonBack.Left - buttonCopy.Width - 8, 0);

            int headerH = Math.Max(labelResultTitle.Height, buttonCopy.Height) + 6;

            textResult.Location = new Point(0, headerH);
            textResult.Width = w;
            textResult.Height = 240;

            labelFixedAttachments.MaximumSize = new Size(w, 0);
            labelFixedAttachments.Location = new Point(0, textResult.Bottom + 6);

            linkSubmit.MaximumSize = new Size(w - buttonCopyMail.Width - 8, 0);
            linkSubmit.Location = new Point(0, labelFixedAttachments.Bottom + 8);
            buttonCopyMail.Location = new Point(w - buttonCopyMail.Width, labelFixedAttachments.Bottom + 4);

            labelResultNote.MaximumSize = new Size(w, 0);
            labelResultNote.Location = new Point(0, Math.Max(linkSubmit.Bottom, buttonCopyMail.Bottom) + 6);

            panelResult.Height = labelResultNote.Bottom + 2;
        }

        private string BuildReport()
        {
            bool provideSave = radioSaveYes.Checked;
            bool hasMods = provideSave && radioModsYes.Checked;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(T("feedbackReportTitle", "### 崩溃/异常问题反馈", "### Crash / Exception Issue Report"));
            sb.AppendLine();
            sb.AppendLine(T("feedbackReportTool", "- 崩溃的工具：", "- Affected tool: ") + ValueOr(textTool.Text, T("feedbackUnknown", "（未知）", "(unknown)")));
            sb.AppendLine(T("feedbackReportGame", "- 游戏名称：", "- Game title: ") + ValueOr(comboGame.Text, T("feedbackNotSelected", "（未选择）", "(not selected)")));
            sb.AppendLine(T("feedbackReportGameVersion", "- 游戏版本：", "- Game version: ") + ValueOr(textGameVersion.Text, T("feedbackNotProvided", "（未填写）", "(not provided)")));
            sb.AppendLine(T("feedbackReportSdk", "- 游戏目录含非官方高阶SDK插件：", "- Unofficial advanced SDK plugins in game directory: ")
                + YesNoUnspecified(radioSdkYes.Checked, radioSdkNo.Checked));

            if (radioSdkYes.Checked)
            {
                sb.AppendLine(T("feedbackReportSdkDetail", "- SDK插件名称、来源地址与用途：", "- SDK plugin name, source address and purpose: "));
                sb.AppendLine(ValueOr(textSdk.Text, T("feedbackNotProvided", "（未填写）", "(not provided)")));
            }

            sb.AppendLine(T("feedbackReportSave", "- 是否愿意提供存档：", "- Save file provided: ") + YesNo(provideSave));

            if (provideSave)
            {
                sb.AppendLine(T("feedbackReportMods", "- 存档是否包含模组：", "- Save contains mods: ") + YesNo(hasMods));

                if (hasMods)
                {
                    sb.AppendLine(T("feedbackReportModsDetail", "- 模组详情页和名称：", "- Mod pages and names: "));
                    sb.AppendLine(ValueOr(textMods.Text, T("feedbackNotProvided", "（未填写）", "(not provided)")));
                }
            }

            sb.AppendLine(T("feedbackReportSteps", "- 复现步骤：", "- Steps to reproduce: "));
            sb.AppendLine(ValueOr(textSteps.Text, T("feedbackNotProvided", "（未填写）", "(not provided)")));
            sb.AppendLine();
            sb.AppendLine(T("feedbackReportErrorLog", "错误日志完整路径：", "Error log full path: ") + GetErrorLogPath());

            return sb.ToString();
        }

        private string YesNo(bool _value)
        {
            return _value ? T("feedbackYes", "是", "Yes") : T("feedbackNo", "否", "No");
        }

        private string YesNoUnspecified(bool _yes, bool _no)
        {
            if (_yes)
                return T("feedbackYes", "是", "Yes");
            if (_no)
                return T("feedbackNo", "否", "No");
            return T("feedbackNotSpecified", "未选择", "Not specified");
        }

        private static string GetErrorLogPath()
        {
            try
            {
                return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "errorlog.log"));
            }
            catch
            {
                return "errorlog.log";
            }
        }

        private static string ValueOr(string _value, string _fallback)
        {
            string trimmed = _value == null ? String.Empty : _value.Trim();
            return trimmed.Length == 0 ? _fallback : trimmed;
        }

        private void CopyResultText()
        {
            try
            {
                if (String.IsNullOrEmpty(textResult.Text))
                    return;

                try
                {
                    Clipboard.SetText(textResult.Text);
                }
                catch
                {
                    textResult.Focus();
                    textResult.SelectAll();
                    textResult.Copy();
                }

                if (buttonCopy.Text == T("feedbackCopied", "已复制", "Copied"))
                    return;

                buttonCopy.Text = T("feedbackCopied", "已复制", "Copied");

                if (copyButtonResetTimer == null)
                {
                    copyButtonResetTimer = new Timer();
                    copyButtonResetTimer.Interval = 1200;
                    copyButtonResetTimer.Tick += delegate
                    {
                        copyButtonResetTimer.Stop();
                        buttonCopy.Text = T("feedbackCopy", "复制内容", "Copy");
                    };
                }

                copyButtonResetTimer.Stop();
                copyButtonResetTimer.Start();
            }
            catch
            {
            }
        }

        private void CopyMailAddress()
        {
            try
            {
                Clipboard.SetText(FeedbackMail);
            }
            catch
            {
                try
                {
                    Clipboard.Clear();
                    Clipboard.SetText(FeedbackMail);
                }
                catch
                {
                }
            }

            try
            {
                if (buttonCopyMail.Text == T("feedbackCopied", "已复制", "Copied"))
                    return;

                buttonCopyMail.Text = T("feedbackCopied", "已复制", "Copied");

                if (mailCopyResetTimer == null)
                {
                    mailCopyResetTimer = new Timer();
                    mailCopyResetTimer.Interval = 1200;
                    mailCopyResetTimer.Tick += delegate
                    {
                        mailCopyResetTimer.Stop();
                        buttonCopyMail.Text = T("feedbackCopyMail", "复制邮箱地址", "Copy email address");
                    };
                }

                mailCopyResetTimer.Stop();
                mailCopyResetTimer.Start();
            }
            catch
            {
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            try
            {
                LayoutViews();
                BringToFront();
                Activate();
            }
            catch
            {
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            try
            {
                if (copyButtonResetTimer != null)
                {
                    copyButtonResetTimer.Stop();
                    copyButtonResetTimer.Dispose();
                    copyButtonResetTimer = null;
                }

                if (mailCopyResetTimer != null)
                {
                    mailCopyResetTimer.Stop();
                    mailCopyResetTimer.Dispose();
                    mailCopyResetTimer = null;
                }
            }
            catch
            {
            }
        }
    }
}
