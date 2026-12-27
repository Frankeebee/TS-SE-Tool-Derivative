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
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.ComponentModel;
using System.Windows.Forms;
using System.Reflection;
using Microsoft.Win32;

using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    public partial class FormMain
    {
        //Menu controls
        private void programSettingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FormProgramSettings FormWindow = new FormProgramSettings();
            FormWindow.ShowDialog();
        }

        private void settingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FormSettings FormWindow = new FormSettings();
            FormWindow.ShowDialog();

            ApplySettings();
            ApplySettingsUI();
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        //Language
        private void toolstripChangeLanguage(object sender, EventArgs e)
        {
            ToolStripItem obj = sender as ToolStripItem;
            string _objname = obj.Name;

            string[] cult = _objname.ToString().Split('_');
            string ButtonCultureInfo = cult[0] + "-" + cult[1];

            ProgSettingsV.Language = ButtonCultureInfo;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(ButtonCultureInfo);

            ChangeLanguage();
        }

        private void ChangeLanguage()
        {
            if (ResourceManagerMain != null)
                ResourceManagerMain.Reload();
            Program.ResetErrorDialogTexts();

            string effectiveLanguage = ProgSettingsV.EffectiveLanguage;

            try
            {
                Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(
                    effectiveLanguage == "Default" ? "en-US" : effectiveLanguage);
            }
            catch
            {
                IO_Utilities.LogWriter("Wrong language setting format");
            }

            CultureInfo ci = Thread.CurrentThread.CurrentUICulture;

            // Keep the stages independent: one failing control must not stop the dictionaries
            // from being reloaded or the data lists from being refreshed.
            try
            {
                this.SuspendLayout();
                try
                {
                    HelpTranslateFormMethod(this, toolTipMain);
                    HelpTranslateMenuStripMethod(menuStripMain);

                    HelpTranslatContextMenuStripMethod(contextMenuStripMain);

                    ApplySkillTextMapping(this, false, toolTipMain);

                    ApplyPlayerLevelNameText();
                }
                finally
                {
                    this.ResumeLayout();
                }
            }
            catch
            { }

            try
            {
                LngFileLoader("countries_translate.txt", CountriesLngDict, effectiveLanguage);
                LngFileLoader("cities_translate.txt", CitiesLngDict, effectiveLanguage);
                LngFileLoader("companies_translate.txt", CompaniesLngDict, effectiveLanguage);
                LngFileLoader("cargo_translate.txt", CargoLngDict, effectiveLanguage);
                LngFileLoader("urgency_translate.txt", UrgencyLngDict, effectiveLanguage);

                LoadTruckBrandsLng();
                LoadDriverNamesLng();
            }
            catch
            { }

            try
            {
                AddTranslationToData();
            }
            catch
            { }

            try
            {
                TranslateComboBoxes();
            }
            catch
            { }

            try
            {
                CorrectControlsPositions();
            }
            catch
            { }

            // Force one immediate refresh of the Company page lists (viewpoints, visited
            // cities, garages) on every language switch. They are owner-drawn, so changing
            // the translated data alone does not repaint them.
            RefreshCompanyListsLocalization();

            // WS_EX_COMPOSITED 会让原生标签头继续保留语言切换前的缓冲帧；
            // 必须立即擦除并完整重绘，否则鼠标经过时只会局部更新，留下新旧文字残影。
            tabControlMain.Refresh();

            ApplyDriverTabBigButtons();
            panelDriverAgency.RefreshTexts();
        }

        //About
        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FormAboutBox aboutWindow = new FormAboutBox();
            aboutWindow.ShowDialog();
        }

        private void localPDFToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string pdf_path = Directory.GetCurrentDirectory() + @"\HowTo.pdf";

            if (File.Exists(pdf_path))
                Process.Start(pdf_path);
            else
                MessageBox.Show("Missing manual. Try to repair via update", "HowTo.pdf not found");
        }

        private void youTubeVideoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Process.Start(Utilities.Web_Utilities.External.linkYoutubeTutorial);
        }

        //Downloads
        // 下载入口未绑定事件；处理器为预留实现，启用需在 FormMain.Designer.cs 绑定。
        private void checkGitHubRelesesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Process.Start(Utilities.Web_Utilities.External.linkGithubReleases);
        }

        private void checkTMPForumToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Process.Start(Utilities.Web_Utilities.External.linkTMPforum);
        }

        private void checkSCSForumToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Process.Start(Utilities.Web_Utilities.External.linkSCSforum);
        }


        //Menu controls End

        //Form methods
        private void ToggleControlsAccess(bool _state)
        {
            //Main Save controls
            buttonMainWriteSave.Enabled = _state;
            buttonMainWriteSave.Visible = _state;

            buttonMainCloseSave.Visible = _state;

            //Main tabs
            foreach (TabPage tp in tabControlMain.TabPages)            
                tp.Enabled = _state;            

            for (int i = 0; i < 6; i++)
            {
                Control[] tmp = this.Controls.Find("profileSkillsPanel" + i.ToString(), true);

                if (tmp[0] != null)
                {
                    Bitmap bgimg = new Bitmap(SkillImgS[i], 64, 64);

                    if (_state)
                        tmp[0].BackgroundImage = bgimg;
                    else
                        tmp[0].BackgroundImage = Graphics_TSSET.ConvertBitmapToGrayscale(bgimg);
                }
            }
        }

        private void ToggleMainControlsAccess(bool _state)
        {
            radioButtonMainGameSwitchETS.Enabled = _state;
            radioButtonMainGameSwitchATS.Enabled = _state;

            checkBoxProfilesAndSavesProfileBackups.Enabled = _state;
            buttonProfilesAndSavesRefreshAll.Enabled = _state;
            buttonProfilesAndSavesEditProfile.Enabled = _state;
            buttonProfilesAndSavesRestoreBackup.Enabled = _state;

            comboBoxRootFolders.Enabled = _state;
            comboBoxProfiles.Enabled = _state;
            comboBoxSaves.Enabled = _state;

            buttonMainDecryptSave.Enabled = _state;
            buttonMainLoadSave.Enabled = _state;

            buttonMainWriteSave.Enabled = _state;

            if (_state)
                CheckSaveControls();
        }

        private void CheckSaveControls()
        {
            DataRowView drv = (DataRowView)comboBoxRootFolders.SelectedItem;

            Font loadButtonFont = buttonMainLoadSave.Font;

            // Change Load button properties based on Profile type
            if (drv["ProfileType"].ToString() == "steam")
            {
                buttonMainLoadSave.Enabled = false;
                buttonMainLoadSave.Text = ResourceManagerMain.GetString(buttonMainLoadSave.Name + "SteamCloud");

                buttonMainLoadSave.Font = new Font(loadButtonFont.FontFamily, 12f, FontStyle.Regular);

                labelHelpText.Visible = true;
                SteamSelectedToggler = false;
                SteamSelectedTimer.Start();
                SteamSelectedTimer.Enabled = true;
            }
            else
            {
                buttonMainLoadSave.Enabled = true;
                buttonMainLoadSave.Text = ResourceManagerMain.GetString(buttonMainLoadSave.Name);

                buttonMainLoadSave.Font = new Font(loadButtonFont.FontFamily, 18F, FontStyle.Regular);

                labelHelpText.Visible = false;
                SteamSelectedTimer.Stop();
                SteamSelectedTimer.Enabled = false;
            }

            drv = (DataRowView)comboBoxSaves.SelectedItem;

            string savePath = drv["savePath"].ToString() + @"\game.sii",
                   backupPath = drv["savePath"].ToString() + @"\game_backup.sii";


            if (File.Exists(backupPath))
                buttonProfilesAndSavesRestoreBackup.Enabled = true;
            else
                buttonProfilesAndSavesRestoreBackup.Enabled = false;

            sbyte saveFileFormat = GetSaveFileFormat(savePath).saveFileFormat;

            if (saveFileFormat == 2 || saveFileFormat == 4)
                buttonMainDecryptSave.Enabled = true;
            else
                buttonMainDecryptSave.Enabled = false;
        }

        //Main part controls
        
        //Game select
        public void ToggleGame_Click(object sender, EventArgs e)
        {
            if (radioButtonMainGameSwitchETS.Checked)
                ToggleGame("ETS2");
            else
                ToggleGame("ATS");

            FillRootFoldersPaths();
        }

        public void ToggleGame(string _game)
        {
            if (tempSavefileInMemory != null)
            {
                string switchText = HelpTranslateString("SwitchGameUnsavedText") ?? "Savefile not saved.{0}Do you want to discard changes and switch game type?";
                string switchCaption = HelpTranslateString("SwitchingGameCaption") ?? "Switching game";
                DialogResult result = MessageBox.Show(String.Format(switchText, Environment.NewLine), switchCaption,
                    MessageBoxButtons.YesNo);

                if (result == DialogResult.No)
                    return;
                else
                {
                    buttonMainDecryptSave.Enabled = true;

                    ToggleControlsAccess(false);
                    SetDefaultValues(false);
                    ClearFormControls(true);
                }
            }

            GameType = _game;

            // 切换游戏后重新套用技能文案（README 第 5 节：ETS2/ATS 玩家/司机用词不同）
            ApplySkillTextMapping(this, false, toolTipMain);

            // 介绍所目录按游戏区分；切游戏后列表若已清空，重载回当前游戏的条目。
            RefreshDriverAgencyViewIfVisible();
        }

        private void buttonMainAddCustomFolder_Click(object sender, EventArgs e)
        {
            FormAddCustomFolder FormWindow = new FormAddCustomFolder();
            FormWindow.ShowDialog();
        }
        
        //Profile list
        private void buttonRefreshAll_Click(object sender, EventArgs e)
        {
            FillRootFoldersPaths();
        }

        private void buttonProfilesAndSavesEditProfile_Click(object sender, EventArgs e)
        {
            FormProfileEditor FormWindow = new FormProfileEditor();
            FormWindow.ParentForm = this;

            DialogResult t = FormWindow.ShowDialog();

            if (t != DialogResult.Cancel)
            {
                FillRootFoldersPaths();
            }
        }
        
        private void buttonProfilesAndSavesRestoreBackup_Click(object sender, EventArgs e)
        {
            string SiiSavePath = Globals.SelectedSavePath + @"\game.sii", 
                   SiiSavePathBackup = Globals.SelectedSavePath + @"\game_backup.sii";

            if (File.Exists(SiiSavePathBackup))
            {
                string restoreText = HelpTranslateString("RestoreSaveBackupText") ?? "Restoring from backup file will overwrite existing save file.{0}Select: Yes - Overwrite | No - Swap files | Cancel - Abort restoring.";
                string restoreCaption = HelpTranslateString("RestoreSaveBackupCaption") ?? "Restoring Save file from Backup";
                DialogResult dr = MessageBox.Show(String.Format(restoreText, Environment.NewLine), restoreCaption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (dr == DialogResult.Cancel)
                    return;

                string SiiInfoPath = Globals.SelectedSavePath + @"\info.sii",
                       SiiInfoPathBackup = Globals.SelectedSavePath + @"\info_backup.sii";

                if (dr == DialogResult.No)
                {
                    SwapFiles(SiiSavePath, SiiSavePathBackup);

                    if (File.Exists(SiiInfoPathBackup))
                        SwapFiles(SiiInfoPath, SiiInfoPathBackup);
                }
                else
                {
                    File.Copy(SiiSavePathBackup, SiiSavePath, true);
                    File.Delete(SiiSavePathBackup);

                    if (File.Exists(SiiInfoPathBackup))
                    {
                        File.Copy(SiiInfoPathBackup, SiiInfoPath, true);
                        File.Delete(SiiInfoPathBackup);
                    }                        
                }

                void SwapFiles(string _firstFile, string _secondFile)
                {
                    string tmpFile = Directory.GetParent(_firstFile).FullName + "\\tmp";

                    File.Copy(_firstFile, tmpFile, true);
                    File.Copy(_secondFile, _firstFile, true);
                    File.Copy(tmpFile, _secondFile, true);

                    File.Delete(tmpFile);
                }
            }
        }

        private void buttonDecryptSave_Click(object sender, EventArgs e)
        {
            SetDefaultValues(false);
            ClearFormControls(true);

            ToggleMainControlsAccess(false);

            Globals.SelectedSavePath = Globals.SavesHex[comboBoxSaves.SelectedIndex];
            string SiiSavePath = Globals.SelectedSavePath + @"\game.sii";

            string[] file = NewDecodeFile(SiiSavePath);

            if (file != null)
            {
                IO_Utilities.LogWriter("Backing up file to: " + Globals.SelectedSavePath + @"\game_backup.sii");

                File.Copy(SiiSavePath, Globals.SelectedSavePath + @"\game_backup.sii", true);

                File.WriteAllLines(SiiSavePath, file);

                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Clear);
            }
            else
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_could_not_decode_file");

            ToggleMainControlsAccess(true);
            buttonMainDecryptSave.Enabled = false;

            ToggleGame(GameType);

            GC.Collect();
        }

        private void buttonOpenSaveFolder_Click(object sender, EventArgs e)
        {
            if (Directory.Exists(Globals.SavesHex[comboBoxSaves.SelectedIndex]))
                Process.Start(Globals.SavesHex[comboBoxSaves.SelectedIndex]);
        }

        internal static BackgroundWorker workerLoadSaveFile;
        private void LoadSaveFile_Click(object sender, EventArgs e)
        {
            ToggleMainControlsAccess(false);
            ToggleControlsAccess(false);
            ClearFormControls(true);

            SetDefaultValues(false);
            ClearJobData();

            Globals.SelectedSavePath = Globals.SavesHex[comboBoxSaves.SelectedIndex];
            Globals.SelectedSave = Globals.SelectedSavePath.Split(new string[] { "\\" }, StringSplitOptions.None).Last();
            Globals.SelectedSaveName = GetCustomSaveFilename(Globals.SelectedSavePath);

            Globals.SelectedProfilePath = Globals.ProfilesHex[comboBoxProfiles.SelectedIndex];
            Globals.SelectedProfile = Globals.SelectedProfilePath.Split(new string[] { "\\" }, StringSplitOptions.None).Last();
            Globals.SelectedProfileName = Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile);

            workerLoadSaveFile = new BackgroundWorker();
            workerLoadSaveFile.WorkerReportsProgress = true;

            workerLoadSaveFile.DoWork += LoadSaveFile;
            workerLoadSaveFile.ProgressChanged += worker_ProgressChanged;
            workerLoadSaveFile.RunWorkerCompleted += worker_RunWorkerCompleted;

            workerLoadSaveFile.RunWorkerAsync();
        }

        private void buttonMainCloseSave_Click(object sender, EventArgs e)
        {
            ToggleControlsAccess(false);

            SetDefaultValues(false);

            ClearFormControls(true);

            // 司机模组防御：卸载存档后恢复司机页，避免下次加载前保持停用。
            SetDriversTabEnabled(true);

            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        /// <summary>
        /// 保存前校验技能菜单：未解锁且等级大于 0 时执行一次解锁。
        /// </summary>
        internal void EnsureSkillMenuUnlockedBeforeSave()
        {
            if (SiiNunitData == null || SiiNunitData.Economy == null)
                return;

            int level = SiiNunitData.Economy.getPlayerLvl()[0];

            if (level <= 0)
                return;

            if (!SiiNunitData.Economy.IsSkillScreenAccessLocked())
                return;

            int removed = SiiNunitData.Economy.ClearSkillScreenAccess();

            if (removed > 0)
                IO_Utilities.LogWriter("技能菜单解锁：保存前清理了 " + removed + " 处 screen.skills 残留（等级 " + level + "）");
        }

        private void buttonWriteSave_Click(object sender, EventArgs e)
        {
            if (extraDrivers.Count() > 0 || extraVehicles.Count() > 0)
            {
                DialogResult res = MessageBox.Show("Do you want to save Drivers and Trucks from sold garages?", "Attention! Loosing content", MessageBoxButtons.YesNo);
                if (res == DialogResult.Yes)
                {
                    FormGaragesSoldContent testDialog = new FormGaragesSoldContent();
                    testDialog.ShowDialog(this);
                }
            }

            EnsureSkillMenuUnlockedBeforeSave();

            // 相册是 profile 级共享文件；保存前先在 UI 线程确认它没有在工具打开后被改动。
            if (!ValidatePhotoPointAlbumBeforeWrite())
                return;

            ToggleMainControlsAccess(false);
            ToggleControlsAccess(false);

            workerLoadSaveFile = new BackgroundWorker();
            workerLoadSaveFile.WorkerReportsProgress = true;

            workerLoadSaveFile.DoWork += NewWrireSaveFile;
            workerLoadSaveFile.ProgressChanged += worker_ProgressChanged;
            workerLoadSaveFile.RunWorkerCompleted += workerWrite_RunWorkerCompleted;

            workerLoadSaveFile.RunWorkerAsync();
        }

        //Profile and Saves groupbox
        private void checkBoxProfileBackups_CheckedChanged(object sender, EventArgs e)
        {
            comboBoxRootFolders.SelectedIndexChanged -= comboBoxRootFolders_SelectedIndexChanged;

            string sv = comboBoxRootFolders.SelectedValue.ToString();

            FillRootFoldersPaths(); // refresh list as backup entries was deleted\added

            int index = FindByValue(comboBoxRootFolders, sv);

            if (index > -1)
            {
                comboBoxRootFolders.SelectedValue = sv;
                comboBoxRootFolders.SelectedIndexChanged += comboBoxRootFolders_SelectedIndexChanged;
            }
            else
            {
                comboBoxRootFolders.SelectedIndexChanged += comboBoxRootFolders_SelectedIndexChanged;
                comboBoxRootFolders.SelectedIndex = 0;
            }
        }

        public void FillRootFoldersPaths()
        {
            try
            {
                string MyDocumentsPath = "",
                       RemoteUserdataDirectory = "",
                       SteamError = "", MyDocError = "";

                bool SteamFolderExist = false, MyDocFolderExist = true;

                try
                {
                    string SteamInstallPath = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath", null).ToString();

                    if (SteamInstallPath == null)
                    {
                        SteamError = "Can not detect Steam install folder.";
                    }
                    else
                    {
                        string SteamCloudPath = SteamInstallPath + @"\userdata";
                        if (!Directory.Exists(SteamCloudPath))
                        {
                            SteamError = "No userdata in Steam folder.";
                        }
                        else
                        {
                            string[] userdatadirectories = Directory.GetDirectories(SteamCloudPath);

                            if (userdatadirectories.Length == 0)
                            {
                                SteamError = "No user folders found in Steam folder.";
                            }
                            else
                            {

                                string[] CurrentUserDirs = Directory.GetDirectories(SteamCloudPath).OrderByDescending(f => new FileInfo(f).LastWriteTime).ToArray();
                                string CurrentUserDir = "";

                                foreach (string tmpDir in CurrentUserDirs)
                                {
                                    string tmp = Path.GetFileName(tmpDir);

                                    if (tmp.All(Char.IsDigit))
                                    {
                                        CurrentUserDir = tmpDir;
                                        break;
                                    }
                                }

                                string GameID = "";
                                if (GameType == "ETS2")
                                    GameID = @"\227300"; //ETS2
                                else
                                    GameID = @"\270880"; //ATS

                                if (!Directory.Exists(CurrentUserDir + GameID))
                                {
                                    SteamError = "Game folder for - " + GameType + "game in Steam folder does not exist.";
                                }
                                else
                                {
                                    RemoteUserdataDirectory = CurrentUserDir + GameID + @"\remote";
                                    SteamFolderExist = true;
                                }
                            }
                        }
                    }
                }
                catch
                { }

                if (!SteamFolderExist)
                    IO_Utilities.LogWriter(SteamError);

                MyDocumentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) + dictionaryProfiles[GameType];

                if (!Directory.Exists(MyDocumentsPath))
                {
                    MyDocError = string.Format(GetLocalizedText("ui_my_documents_folder_not_exist", "Folder in \"My documents\" for - {0} game does not exist."), GameType);
                    MyDocFolderExist = false;
                    IO_Utilities.LogWriter(MyDocError);
                }

                DataTable combDT = new DataTable();
                DataColumn dc = new DataColumn("ProfileID", typeof(string));
                combDT.Columns.Add(dc);

                dc = new DataColumn("ProfileName", typeof(string));
                combDT.Columns.Add(dc);

                dc = new DataColumn("ProfileType", typeof(string));
                combDT.Columns.Add(dc);

                //Collect Root folders
                List<string> tempList = new List<string>();

                if (MyDocFolderExist || SteamFolderExist)
                    if (checkBoxProfilesAndSavesProfileBackups.Checked)
                    {
                        //My docs Profiles
                        if (MyDocFolderExist)
                            foreach (string folder in Directory.GetDirectories(MyDocumentsPath))
                            {
                                if (Path.GetFileName(folder).StartsWith("profiles")) //Documents
                                {
                                    if (Directory.Exists(folder) && Directory.GetDirectories(folder).Count() > 0)
                                    {
                                        combDT.Rows.Add(folder, "[L] " + Path.GetFileName(folder), "local");
                                        tempList.Add(folder);
                                    }
                                }
                            }

                        //Steam Profiles
                        if (SteamFolderExist)
                            foreach (string folder in Directory.GetDirectories(RemoteUserdataDirectory))
                            {
                                if (Path.GetFileName(folder).StartsWith("profiles")) //Steam
                                {
                                    if (Directory.Exists(folder) && Directory.GetDirectories(folder).Count() > 0)
                                    {
                                        combDT.Rows.Add(folder, "[S] " + Path.GetFileName(folder), "steam");
                                        tempList.Add(folder);
                                    }
                                }
                            }
                    }
                    else
                    {
                        //Without backups
                        string folder = "";

                        //My docs Profiles
                        if (MyDocFolderExist)
                        {
                            folder = MyDocumentsPath + @"\profiles";

                            if (Directory.Exists(folder) && Directory.GetDirectories(folder).Count() > 0)
                            {
                                combDT.Rows.Add(folder, "[L] profiles", "local");
                                tempList.Add(folder);
                            }
                        }

                        //Steam Profiles
                        if (SteamFolderExist)
                        {
                            folder = RemoteUserdataDirectory + @"\profiles";

                            if (Directory.Exists(folder) && Directory.GetDirectories(folder).Count() > 0)
                            {
                                combDT.Rows.Add(folder, "[S] profiles", "steam");
                                tempList.Add(folder);
                            }
                        }
                    }
                
                // Custom folders
                int cpIndex = 0;
                if (ProgSettingsV.CustomPaths.Keys.Contains(GameType))
                    foreach (string CustPath in ProgSettingsV.CustomPaths[GameType])
                    {
                        cpIndex++;
                        if (Directory.Exists(CustPath))
                        {
                            if (Directory.Exists(CustPath + @"\profiles"))
                            {
                                combDT.Rows.Add(CustPath + @"\profiles", "[C] Custom path " + cpIndex.ToString(), "custom");
                                tempList.Add(CustPath + @"\profiles");
                            }
                            else
                            {
                                combDT.Rows.Add(CustPath, "[C] Custom path " + cpIndex.ToString(), "custom");
                                tempList.Add(CustPath);
                            }
                        }
                    }

                if (!MyDocFolderExist && !SteamFolderExist)
                {
                    IO_Utilities.LogWriter("Standart Save folders does not exist for this game - " + GameType + "." + Environment.NewLine + MyDocError + " " + SteamError + Environment.NewLine +
                        "Check installation. Start game first (Steam).");
                }

                Globals.ProfilesPaths = tempList.ToArray();

                comboBoxRootFolders.ValueMember = "ProfileID";
                comboBoxRootFolders.DisplayMember = "ProfileName";

                comboBoxRootFolders.DataSource = combDT;

                if (comboBoxRootFolders.Items.Count > 0)
                {
                    comboBoxRootFolders.Enabled = true;
                }
                else
                {
                    comboBoxRootFolders.SelectedIndex = -1;
                    comboBoxRootFolders.Enabled = false;

                    comboBoxProfiles.Enabled = false;
                    comboBoxSaves.Enabled = false;

                    MessageBox.Show(string.Format(GetLocalizedText("ui_standart_save_folders_not_exist", "Standart Save folders does not exist for this game - {0}."), GameType) + Environment.NewLine +
                                    MyDocError + Environment.NewLine + SteamError + Environment.NewLine +
                                    GetLocalizedText("ui_check_game_installation_hint", "Check game installation, Start game and Refresh profiles list or Add Custom paths."));
                }
            }
            catch
            {
                IO_Utilities.ErrorLogWriter("Populating Root Profiles failed");
            }
        }

        private void comboBoxRootFolders_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!Directory.Exists(Globals.ProfilesPaths[comboBoxRootFolders.SelectedIndex]))
                return;

            // Disable save\profile control buttons
            buttonProfilesAndSavesEditProfile.Enabled = false;
            buttonMainDecryptSave.Enabled = false;
            buttonProfilesAndSavesOpenSaveFolder.Enabled = false;
            buttonMainLoadSave.Enabled = false;

            FillProfiles();

        }

        private void comboBoxRootFolders_DropDown(object sender, EventArgs e)
        {
            comboBoxRootFolders.SelectedIndexChanged -= comboBoxRootFolders_SelectedIndexChanged;

            string sv = comboBoxRootFolders.SelectedValue.ToString();

            FillRootFoldersPaths(); // refresh list in case entries was deleted\added

            int index = FindByValue(comboBoxRootFolders, sv);

            if (index > -1)
            {
                comboBoxRootFolders.SelectedValue = sv;
                comboBoxRootFolders.SelectedIndexChanged += comboBoxRootFolders_SelectedIndexChanged;
            }
            else
            {
                comboBoxRootFolders.SelectedIndexChanged += comboBoxRootFolders_SelectedIndexChanged;
                comboBoxRootFolders.SelectedIndex = 0;
            }
        }

        public void FillProfiles()
        {
            try
            {
                if (!Directory.Exists(Globals.ProfilesPaths[comboBoxRootFolders.SelectedIndex]))
                {
                    FillRootFoldersPaths();
                    return;
                }

                string ProfileName = "", 
                       SelectedFolder = comboBoxRootFolders.SelectedValue.ToString();                

                DataTable combDT = new DataTable();
                DataColumn dc = new DataColumn("ProfilePath", typeof(string));
                combDT.Columns.Add(dc);

                dc = new DataColumn("ProfileName", typeof(string));
                combDT.Columns.Add(dc);

                DataColumn dcDisplay = new DataColumn("DisplayMember");
                string notFoundText = GetLocalizedText("ui_not_found_placeholder", "-- not found --").Replace("'", "''");
                dcDisplay.Expression = string.Format("IIF(ProfilePath <> 'null', {1}, '{2}')", "ProfilePath", "ProfileName", notFoundText);
                combDT.Columns.Add(dcDisplay);

                //Filter Profile folders
                Globals.ProfilesHex = Directory.GetDirectories(SelectedFolder).OrderByDescending(f => new FileInfo(f).LastWriteTime).ToList();

                if (Globals.ProfilesHex.Count > 0)
                {
                    List<string> NewProfileHex = new List<string>();

                    foreach (string profilePath in Globals.ProfilesHex)
                    {
                        string profileFolder = profilePath.Substring(profilePath.LastIndexOf(@"\") + 1);

                        if (!profileFolder.Contains(" ") && Directory.Exists(profilePath + @"\save"))
                        {
                            ProfileName = Utilities.TextUtilities.FromHexToString(Path.GetFileName(profilePath));

                            if (ProfileName != null)
                            {
                                combDT.Rows.Add(profilePath, ProfileName);
                                NewProfileHex.Add(profilePath);
                            }
                        }
                    }

                    Globals.ProfilesHex = NewProfileHex;

                    if (combDT.Rows.Count > 0)
                    {
                        comboBoxProfiles.Enabled = true;

                        buttonProfilesAndSavesEditProfile.Enabled = true;

                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Clear);
                    }
                    else
                    {
                        combDT.Rows.Add("null");

                        comboBoxProfiles.Enabled = false;
                        comboBoxSaves.Enabled = false;

                        buttonProfilesAndSavesEditProfile.Enabled = false;

                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_No valid Saves was found");
                    }

                    comboBoxProfiles.ValueMember = "ProfilePath";
                    comboBoxProfiles.DisplayMember = "DisplayMember";

                    comboBoxProfiles.DataSource = combDT;
                }
                else
                {
                    comboBoxProfiles.Enabled = false;
                    comboBoxSaves.Enabled = false;

                    buttonProfilesAndSavesOpenSaveFolder.Enabled = false;
                    buttonMainDecryptSave.Enabled = false;

                    MessageBox.Show("Please select another folder", "No valid profiles found");
                }
            }
            catch
            {
                IO_Utilities.ErrorLogWriter("Populating Profiles list failed");
            }
        }

        private void comboBoxProfiles_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (Globals.ProfilesHex.Count != 0)
            {
                try
                {
                    string AvatarPath = Globals.ProfilesHex[comboBoxProfiles.SelectedIndex] + @"\avatar.png";

                    if (File.Exists(AvatarPath))
                    {
                        Bitmap SourceImg = new Bitmap(AvatarPath);
                        Rectangle AvatarArea = new Rectangle(0, 0, 95, 95);
                        Bitmap CroppedImg = SourceImg.Clone(AvatarArea, SourceImg.PixelFormat);

                        pictureBoxProfileAvatar.Image = CroppedImg;
                    }
                    else
                    // The Game is not logged into "worldoftrucks" or no avatar is set, fallback to placeholder (default) avatar.
                    {
                        pictureBoxProfileAvatar.Image = MainIcons[0];
                    }
                }
                catch
                {
                    pictureBoxProfileAvatar.Image = MainIcons[0];
                }

                try
                {
                    LoadProfileDataFile(Globals.ProfilesHex[comboBoxProfiles.SelectedIndex] + @"\profile.sii");

                    toolTipMain.SetToolTip(pictureBoxProfileAvatar, MainSaveFileProfileData.getProfileSummary(PlayerLevelNames));
                }
                catch
                { }
            }
            else
            {
                pictureBoxProfileAvatar.Image = null; 
                toolTipMain.SetToolTip(pictureBoxProfileAvatar, "");
            }

            if (comboBoxProfiles.SelectedIndex > -1)
                FillProfileSaves(); // Populate Save folders list
        }

        private void comboBoxProfiles_DropDown(object sender, EventArgs e)
        {
            comboBoxProfiles.SelectedIndexChanged -= comboBoxProfiles_SelectedIndexChanged; // remove event to prevent unnecessary refreshing

            string sv = comboBoxProfiles.SelectedValue.ToString();

            FillProfiles(); // refresh list in case entries was deleted\added

            int index = FindByValue(comboBoxProfiles, sv);

            if (index > -1)
            {
                comboBoxProfiles.SelectedValue = sv;
                comboBoxProfiles.SelectedIndexChanged += comboBoxProfiles_SelectedIndexChanged;
            }    
            else
            {
                comboBoxProfiles.SelectedIndexChanged += comboBoxProfiles_SelectedIndexChanged;
                comboBoxProfiles.SelectedIndex = 0;
            }
        }

        public void FillProfileSaves()
        {
            try
            {
                if (Globals.ProfilesHex.Count != 0 && !Directory.Exists(Globals.ProfilesHex[comboBoxProfiles.SelectedIndex]))
                {
                    FillProfiles();
                    return;
                }

                Globals.SavesHex = new string[0];

                if (Globals.ProfilesHex.Count != 0)
                {
                    string SelectedSaveFolder = Globals.ProfilesHex[comboBoxProfiles.SelectedIndex] + @"\save";

                    if (Directory.Exists(SelectedSaveFolder))                    
                        Globals.SavesHex = Directory.GetDirectories(SelectedSaveFolder).OrderByDescending(f => new FileInfo(f).LastWriteTime).ToArray();                    
                    else                    
                        Globals.SavesHex = new string[0];                    
                }

                DataTable combDT = new DataTable();
                DataColumn dc = new DataColumn("savePath", typeof(string));
                combDT.Columns.Add(dc);

                dc = new DataColumn("saveName", typeof(string));
                combDT.Columns.Add(dc);

                DataColumn dcDisplay = new DataColumn("DisplayMember");
                string notFoundText = GetLocalizedText("ui_not_found_placeholder", "-- not found --").Replace("'", "''");
                dcDisplay.Expression = string.Format("IIF(savePath <> 'null', {1}, '{2}')", "savePath", "saveName", notFoundText);
                combDT.Columns.Add(dcDisplay);

                if (Globals.SavesHex.Length > 0)
                {
                    bool NotANumber = false;

                    //Check if any of the initial folders is a valid save folder
                    foreach (string saveFolder in Globals.SavesHex)
                    {
                        if (!File.Exists(saveFolder + @"\game.sii") || !File.Exists(saveFolder + @"\info.sii"))
                            continue; //if folder does not contains essential files - skip it

                        string[] folders = saveFolder.Split(new string[] { "\\" }, StringSplitOptions.None);

                        if (folders.Last().Contains(' '))
                        {
                            string tmpName = GetCustomSaveFilename(saveFolder);

                            if (tmpName != "")
                                combDT.Rows.Add(saveFolder, tmpName);
                            else
                                combDT.Rows.Add(saveFolder, "NoName ( " + folders.Last() + " )");
                        }
                        else
                        {
                            foreach (char c in folders.Last())
                            {
                                if (c < '0' || c > '9')
                                {
                                    NotANumber = true;
                                    break;
                                }
                            }

                            if (NotANumber)
                            {
                                string[] namearr = folders.Last().Split(new char[] { '_' });
                                string ProfileName = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(namearr[0]);

                                for (int i = 1; i < namearr.Length; i++)
                                {
                                    ProfileName += " " + namearr[i];
                                }

                                combDT.Rows.Add(saveFolder, "- " + ProfileName + " -");
                            }
                            else
                            {
                                string tmpName = GetCustomSaveFilename(saveFolder);

                                if (tmpName != "")
                                    combDT.Rows.Add(saveFolder, tmpName);
                                else
                                    combDT.Rows.Add(saveFolder, "NoName ( " + folders.Last() + " )");
                            }

                            NotANumber = false;
                        }

                    }

                    //Check if save folders was found
                    if (combDT.Rows.Count > 0)
                    {
                        comboBoxSaves.Enabled = true;
                        buttonProfilesAndSavesOpenSaveFolder.Enabled = true;
                        buttonMainDecryptSave.Enabled = true;

                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Clear);
                    }
                    else
                    {
                        combDT.Rows.Add("null"); //Add fake item to indicate zero saves found

                        comboBoxSaves.Enabled = false;
                        buttonProfilesAndSavesOpenSaveFolder.Enabled = false;
                        buttonMainDecryptSave.Enabled = false;
                        buttonMainLoadSave.Enabled = false;

                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_No valid Saves was found");
                    }

                    comboBoxSaves.ValueMember = "savePath";
                    comboBoxSaves.DisplayMember = "DisplayMember";

                    comboBoxSaves.DataSource = combDT;
                }
                else //if zero folders found in "save" folder
                {                    
                    combDT.Rows.Add("null"); //Add fake item to indicate zero saves found

                    comboBoxSaves.ValueMember = "savePath";
                    comboBoxSaves.DisplayMember = "DisplayMember";

                    comboBoxSaves.DataSource = combDT;

                    comboBoxSaves.Enabled = false;
                    buttonProfilesAndSavesOpenSaveFolder.Enabled = false;
                    buttonMainDecryptSave.Enabled = false;
                    buttonMainLoadSave.Enabled = false;

                    UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_No Save file folders found");
                }
            }
            catch
            {
                IO_Utilities.ErrorLogWriter("Populating Saves list failed");
            }
        }

        private void comboBoxSaves_SelectedIndexChanged(object sender, EventArgs e)
        {
            Globals.SelectedSavePath = Globals.SavesHex[comboBoxSaves.SelectedIndex];
            Globals.SelectedSave = Globals.SelectedSavePath.Split(new string[] { "\\" }, StringSplitOptions.None).Last();
            Globals.SelectedSaveName = GetCustomSaveFilename(Globals.SelectedSavePath);

            Globals.SelectedProfilePath = Globals.ProfilesHex[comboBoxProfiles.SelectedIndex];
            Globals.SelectedProfile = Globals.SelectedProfilePath.Split(new string[] { "\\" }, StringSplitOptions.None).Last();
            Globals.SelectedProfileName = Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile);

            CheckSaveControls();
        }

        private void comboBoxSaves_DropDown(object sender, EventArgs e)
        {
            comboBoxSaves.SelectedIndexChanged -= new EventHandler(comboBoxSaves_SelectedIndexChanged);

            string sv = comboBoxSaves.SelectedValue.ToString();

            FillProfileSaves(); // refresh list in case entries was deleted\added

            int index = FindByValue(comboBoxSaves, sv);

            if (index > -1)
            {
                comboBoxSaves.SelectedValue = sv;
                comboBoxSaves.SelectedIndexChanged += new EventHandler(comboBoxSaves_SelectedIndexChanged);
            }
            else
            {
                comboBoxSaves.SelectedIndexChanged += new EventHandler(comboBoxSaves_SelectedIndexChanged);
                comboBoxSaves.SelectedIndex = 0;
            }
        }
        //end Profile and Saves groupbox
        //end Main part controls
    }
}
