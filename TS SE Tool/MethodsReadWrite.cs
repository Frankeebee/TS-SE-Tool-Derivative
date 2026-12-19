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
using System.IO;
using System.Globalization;
using System.Windows.Forms;
using System.Data.SqlServerCe;
using System.Threading;
using System.Drawing;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.ComponentModel;
using System.Reflection;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

using TS_SE_Tool.Utilities;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool
{
    public partial class FormMain : Form
    {
        private BackgroundWorker generalWorker;

        // 存档加载期间捕获到的异常；只在 RunWorkerCompleted 中读取并展示友好提示。
        private Exception LoadSaveLastError;

        private void CheckTssetFoldersExist()
        {
            TssetFoldersExist = true;

            string[] folderPaths = new string[] { "libs", "img", "lang" };

            foreach (string path in folderPaths)
            {
                if (!Directory.Exists(path))
                {
                    TssetFoldersExist = false;
                    break;
                }
            }
        }

        private void LoadExtCountries()
        {
            string[] inputFile;

            try
            {
                inputFile = File.ReadAllLines(Directory.GetCurrentDirectory() + @"\lang\CityToCountry.csv");

                for (int i = 0; i < inputFile.Length; i++)
                {
                    CountryDictionary.AddCountry(inputFile[i].Split(new char[] { ';' })[0], inputFile[i].Split(new char[] { ';' })[1]);
                }
            }
            catch
            {
                IO_Utilities.LogWriter("CityToCountry.csv file is missing in lang directory");
            }

            try
            {
                inputFile = File.ReadAllLines(Directory.GetCurrentDirectory() + @"\lang\CountryProperties.csv");

                for (int i = 0; i < inputFile.Length; i++)
                {
                    if (inputFile[i].StartsWith("#"))
                        continue;

                    string[] csvParts = inputFile[i].Split(new char[] { ';' });
                    CountriesDataList.Add(csvParts[0], new Country(csvParts[0], csvParts[1], csvParts[2].Replace('.',',')));
                }
            }
            catch
            {
                IO_Utilities.LogWriter("CountryProperties.csv file is missing in lang directory");
            }
        }

        private void LoadExtCargoes()
        {
            string[] strArray;

            try
            {
                strArray = File.ReadAllLines(Directory.GetCurrentDirectory() + @"\heavy_cargoes.csv");

                for (int i = 0; i < strArray.Length; i++)
                {
                    HeavyCargoList.Add(strArray[i]);
                }
            }
            catch
            {
                strArray = new string[] {
                    "asph_miller", "cable_reel", "concr_beams", "dozer", "locomotive", "metal_center", "mobile_crane", "transformat",
                    "case600", "cat627", "coil", "kalmar240", "kalmar240_s", "komatsu155", "terex3160", "transformer", "wirtgen250"
                    };

                File.WriteAllLines(Directory.GetCurrentDirectory() + @"\heavy_cargoes.csv", strArray);

                IO_Utilities.LogWriter("Default heavy_cargoes.csv created");

                for (int i = 0; i < strArray.Length; i++)
                {
                    HeavyCargoList.Add(strArray[i]);
                }
            }
        }
        
        private void LngFileLoader(string _sourcefile, Dictionary<string,string> _destDict, string _ci)
        {
            _destDict.Clear();
            bool defaultDuplicates = false;
            string defaultFile = Directory.GetCurrentDirectory() + @"\lang\Default\" + _sourcefile;

            try
            {
                string[] tempFile = File.ReadAllLines(defaultFile);

                for (int i = 0; i < tempFile.Length; i++)
                {
                    if (tempFile[i] != "" && !tempFile[i].StartsWith("["))
                    {
                        string[] tmp = new string[2];
                        try
                        {
                            tmp = tempFile[i].Split(new char[] { ';' }, 2);
                        }
                        catch
                        { }

                        if (tmp[0] != "")
                        {
                            if (!_destDict.ContainsKey(tmp[0]))
                                _destDict.Add(tmp[0], tmp[1]);
                            else
                                defaultDuplicates = true;
                        }
                    }
                }
            }
            catch
            {
                IO_Utilities.LogWriter(_sourcefile + " file is missing");
            }

            if (defaultDuplicates)
            {
                var txtToWrite = _destDict.Select(x => string.Join(";", new string[] { x.Key, x.Value })).ToList();
                txtToWrite.Insert(0, "[Default]");

                File.WriteAllLines(defaultFile, txtToWrite, Encoding.UTF8);
            }

            string languageFile = "";

            if (_ci != "Default")
                languageFile = _ci += "\\" + _sourcefile;

            if (!File.Exists(Directory.GetCurrentDirectory() + @"\lang\" + languageFile))
                return;

            try
            {
                string[] tempFile = File.ReadAllLines(Directory.GetCurrentDirectory() + @"\lang\" + languageFile);

                for (int i = 0; i < tempFile.Length; i++)
                {
                    if (tempFile[i] != "" && !tempFile[i].StartsWith("["))
                    {
                        string[] tmp = new string[2];
                        try
                        {
                            tmp = tempFile[i].Split(new char[] { ';' }, 2);
                        }
                        catch
                        { }

                        if (tmp[0] != null && tmp[0] != "")
                        {
                            if (_destDict.ContainsKey(tmp[0]))
                                _destDict[tmp[0]] = tmp[1];
                            else
                                _destDict.Add(tmp[0], tmp[1]);
                        }
                    }                        
                }
            }
            catch
            {
                IO_Utilities.LogWriter(_sourcefile + " file is missing");
            }
        }

        private void LoadTruckBrandsLng()
        {
            TruckBrandsLngDict.Clear();

            try
            {
                string[] tempFile = File.ReadAllLines(Directory.GetCurrentDirectory() + @"\lang\Default\truck_brands.txt");

                for (int i = 0; i < tempFile.Length; i++)
                {
                    if (tempFile[i].StartsWith("#"))
                        continue;

                    string[] tmp = tempFile[i].Split(new char[] { ';' });
                    TruckBrandsLngDict.Add(tmp[0], tmp[1]);
                }
            }
            catch
            {
                IO_Utilities.LogWriter("truck_brands.txt file is missing");
            }
}

        private void LoadDriverNamesLng()
        {
            DriverNames.Clear();

            try
            {
                // 基线在程序集内，lang 下的 CSV 只做覆盖/追加
                foreach (KeyValuePair<string, string> driverName in DriverNameTable.Build(GameType))
                    DriverNames.Add(driverName.Key, driverName.Value);
            }
            catch
            {
                IO_Utilities.LogWriter("driver_names table is missing");
            }
        }

        private void LoadExtImages()
        {
            string[] imgNames, imgPaths;

            // UI images

            imgNames = new string[] { "Language", "github", "SCS", "TMP", "PDF", "YouTube", 
                                        "ProgramSettings", "Settings", "Cross", "Info", "Download",
                                        "Question", "NetworkCloud", "Reload", "EditList",
                                        "Extract"};

            imgPaths = new string[] { @"img\UI\globe.png", @"img\UI\github.png", @"img\UI\SCS.png", @"img\UI\TMP.png", @"img\UI\PDF.png", @"img\UI\YouTube.png",
                                        @"img\UI\pSettings.png", @"img\UI\cogwheel.png", @"img\UI\quit.png", @"img\UI\info.png", @"img\UI\download.png",
                                        @"img\UI\question.png", @"img\UI\networkCloud.png", @"img\UI\reload.png", @"img\UI\edit.png",
                                        @"img\UI\extract.png"};

            Image[] tmpArray = Graphics_TSSET.ImgFromFileLoader(imgPaths);

            for (int i = 0; i < imgPaths.Length; i++)
                ProgUIImgsDict.Add(imgNames[i], tmpArray[i]);

            imgNames = new string[] { "plus", "minus" };
            imgPaths = new string[] { @"img\UI\add.dds", @"img\UI\remove.dds"};

            tmpArray = Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32).images;

            for (int i = 0; i < imgPaths.Length; i++)
                ProgUIImgsDict.Add(imgNames[i], tmpArray[i]);
            

            // Game Icons

            imgPaths = new string[] { @"img\ETS2\game_n.dds", @"img\ATS\game_n.dds" };
            GameIconeImg = Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32).images;

            // Main icons

            imgPaths = new string[] { @"img\UI\unknown.dds" };
            MainIcons = Graphics_TSSET.ddsImgLoader(imgPaths, 95, 95).images;

            // Tab page icons

            imgPaths = new string[] { @"img\UI\MainTabs\profiles.dds", @"img\UI\MainTabs\comp_man.dds", @"img\UI\MainTabs\truck_service.dds", @"img\UI\MainTabs\trailers.dds",
                                      @"img\UI\MainTabs\company_job.dds", @"img\UI\MainTabs\cargo_market.dds", @"img\UI\MainTabs\maps.dds" };
            TabpagesImages.Images.AddRange(Graphics_TSSET.ddsImgLoader(imgPaths, 64, 64, 64, 0).images);

            // Profile

            // skill icons
            imgPaths = new string[] { @"img\UI\Profile\skill_adr.dds", @"img\UI\Profile\skill_distance.dds", @"img\UI\Profile\skill_heavy.dds", @"img\UI\Profile\skill_fragile.dds",
                                      @"img\UI\Profile\skill_jit.dds", @"img\UI\Profile\skill_mechanical.dds" };
            SkillImgS = Graphics_TSSET.ddsImgLoader(imgPaths, 64, 64).images;

            // ADR icons
            imgPaths = new string[] { @"img\" + GameType + @"\adr_1.dds", @"img\" + GameType + @"\adr_2.dds", @"img\" + GameType + @"\adr_3.dds", 
                                      @"img\" + GameType + @"\adr_4.dds", @"img\" + GameType + @"\adr_6.dds", @"img\" + GameType + @"\adr_8.dds" };
            ADRImgS = Graphics_TSSET.ddsImgLoader(imgPaths, 46, 46, 9, 9, 32, 32).images;

            imgPaths = new string[] { @"img\" + GameType + @"\adr_1_grey.dds", @"img\" + GameType + @"\adr_2_grey.dds", @"img\" + GameType + @"\adr_3_grey.dds", 
                                      @"img\" + GameType + @"\adr_4_grey.dds", @"img\" + GameType + @"\adr_6_grey.dds", @"img\" + GameType + @"\adr_8_grey.dds" };
            ADRImgSGrey = Graphics_TSSET.ddsImgLoader(imgPaths, 46, 46, 9, 9, 32, 32).images;

            // skill level select
            imgPaths = new string[] { @"img\UI\Profile\skill_bar_s.dds", @"img\UI\Profile\skill_bar_s2.dds", @"img\UI\Profile\skill_bar1.dds", @"img\UI\Profile\skill_bar2.dds", @"img\UI\Profile\skill_bar3.dds" };

            int y = 9;
            for (int i = 0; i < imgPaths.Count(); i++)
            {
                if (i == 2) y = 8;

                SkillImgSBG[i] = Graphics_TSSET.ddsImgLoader(new[] { imgPaths[i] }, 46, 46, 9, y).images[0];
            }

            // Company

            // garages
            imgPaths = new string[] { @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\garage_small_ico.dds", @"img\UI\Company\Garages\garage_large_ico.dds",
                                      @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\garage_tiny_ico.dds" };
            GaragesImg = Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32).images;

            // hq
            imgPaths = new string[] { @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\hq_garage_ico_small_n.dds", @"img\UI\Company\Garages\hq_garage_ico_big_n.dds",
                                      @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\garage_free_ico.dds", @"img\UI\Company\Garages\hq_garage_ico_tiny_n.dds" };
            GaragesHQImg = Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32).images;

            // Truck & Trailer tab

            // truck parts
            imgPaths = new string[] { @"img\" + GameType + @"\engine.dds", @"img\" + GameType + @"\transmission.dds", @"img\" + GameType + @"\chassis.dds", 
                                      @"img\" + GameType + @"\cabin.dds", @"img\" + GameType + @"\tyres.dds" };
            TruckPartsImg = Graphics_TSSET.ddsImgLoader(imgPaths, 64, 64).images;

            // trailer parts
            imgPaths = new string[] { @"img\" + GameType + @"\cargo.dds", @"img\" + GameType + @"\trailer_body.dds", 
                                      @"img\" + GameType + @"\trailer_chassis.dds", @"img\" + GameType + @"\tyres.dds" };
            TrailerPartsImg = Graphics_TSSET.ddsImgLoader(imgPaths, 64, 64).images;

            // integrity progress bar

            imgPaths = new string[] { @"img\UI\wrench-pattern.png", @"img\UI\swap-pattern.png", @"img\UI\skull-pattern.png" };

            VehicleIntegrityPBImg = Graphics_TSSET.ImgFromFileLoader(imgPaths);

            // buttons
            imgPaths = new string[] { @"img\UI\Trucks&Trailers\service_ico.dds", @"img\UI\Trucks&Trailers\gas_ico.dds", @"img\UI\customize_p.dds" };

            Image[] imgArray = Graphics_TSSET.ddsImgLoader(imgPaths).images;

            RepairImg = imgArray[0];
            RefuelImg = imgArray[1];
            CustomizeImg = imgArray[2];

            // Freight market

            // urgency
            imgPaths = new string[] { @"img\UI\FreightMarket\JobUrgency\easy.dds", @"img\UI\FreightMarket\JobUrgency\normal.dds", @"img\UI\FreightMarket\JobUrgency\hard.dds" };
            UrgencyImg = Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32).images;

            // trailer type
            imgPaths = new string[] { @"img\UI\FreightMarket\CargoTypes\none_32.dds", @"img\UI\FreightMarket\CargoTypes\heavy.dds", @"img\UI\FreightMarket\CargoTypes\articulated.dds" };
            CargoTypeImg = Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32).images;

            // cargo type
            imgPaths = new string[] { @"img\UI\FreightMarket\CargoTypes\fragile.dds", @"img\UI\FreightMarket\CargoTypes\valuable.dds" };
            CargoType2Img = Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32).images;

            // Accessories icons
            List<Image> tmpIMGlist = new List<Image>();

            imgPaths = new string[] { @"img\UI\Trucks&Trailers\Accessories\truck_config.dds", @"img\UI\Trucks&Trailers\Accessories\upgrades.dds" };
            tmpIMGlist.AddRange(Graphics_TSSET.ddsImgLoader(imgPaths, 40, 40, 0, 0, 32, 32).images);

            imgPaths = new string[] { @"img\" + GameType + @"\tyres.dds" };
            tmpIMGlist.AddRange(Graphics_TSSET.ddsImgLoader(imgPaths, 42, 42, 5, 5, 32, 32).images);

            imgPaths = new string[] { @"img\UI\Trucks&Trailers\Accessories\use_preset.dds" };
            tmpIMGlist.AddRange(Graphics_TSSET.ddsImgLoader(imgPaths, 24, 24, 16, 16, 32, 32).images);

            imgPaths = new string[] { @"img\UI\Trucks&Trailers\Accessories\mute_checkbox_2.dds" };
            tmpIMGlist.AddRange(Graphics_TSSET.ddsImgLoader(imgPaths, 32, 32, 0, 0, 32, 32, 4).images);

            imgPaths = new string[] { @"img\UI\Trucks&Trailers\Accessories\plate_number.dds" };
            tmpIMGlist.AddRange(Graphics_TSSET.ddsImgLoader(imgPaths, 80, 54, 0, 0, 32, 32).images);

            AccessoriesImg = tmpIMGlist.ToArray();

        }

        //Save new language strings
        private void SaveCompaniesLng()
        {
            CompaniesList = CompaniesList.Distinct().OrderBy(x => x).ToList();

            List<string> newEntries = new List<string>();

            foreach (string tempitem in CompaniesList )
            {
                if (!CompaniesLngDict.TryGetValue(tempitem, out string value))
                {
                    newEntries.Add(tempitem);
                }
            }

            SaveLngFilesWriter(newEntries, "companies_translate");
        }

        private void SaveCitiesLng()
        {
            CitiesList = CitiesList.Distinct().OrderBy(x => x.CityName).ToList();

            List<string> newEntries = new List<string>();

            foreach (City tempitem in CitiesList)
            {
                if (!CitiesLngDict.TryGetValue(tempitem.CityName, out string value))
                {
                    newEntries.Add(tempitem.CityName);
                }
            }

            SaveLngFilesWriter(newEntries, "cities_translate");
        }

        private void SaveCargoLng()
        {
            CargoesList = CargoesList.Distinct().OrderBy(x => x.CargoName).ToList();

            List<string> newEntries = new List<string>();

            foreach (Cargo tempitem in CargoesList)
            {
                if (!CargoLngDict.TryGetValue(tempitem.CargoName, out string value))
                {
                    newEntries.Add(tempitem.CargoName);
                }
            }

            SaveLngFilesWriter(newEntries, "cargo_translate");
        }

        private void SaveLngFilesWriter(List<string> newEntries, string outputFile)
        {
            if (newEntries.Count > 0)
            {
                newEntries = newEntries.Distinct().ToList();

                try
                {
                    using (StreamWriter writer = new StreamWriter(Directory.GetCurrentDirectory() + @"\lang\Default\" + outputFile + ".txt", true))
                    {
                        foreach (string str in newEntries)
                        {
                            writer.WriteLine();
                            writer.Write(str + ";");
                        }
                    }
                }
                catch
                {
                    IO_Utilities.LogWriter(outputFile + ".txt file is missing");
                }
            }
}

        private void ExportFormControlstoLanguageFile()
        {
            string filename = Directory.GetCurrentDirectory() + @"\lang\base_lngfile.txt";

            if (!File.Exists(filename))
            {
                File.CreateText(filename);
            }

            try
            {
                using (StreamWriter writer = new StreamWriter(filename, false))
                {
                    foreach(ToolStripDropDownItem temp in menuStripMain.Items)
                    {
                        writer.WriteLine(temp.Name + "=" + temp.Text);

                        foreach (var temp2 in temp.DropDownItems)
                        {
                            if (temp2.GetType() == typeof(ToolStripMenuItem))
                            {
                                ToolStripDropDownItem temp3 = (ToolStripDropDownItem) temp2;
                                if(!temp3.Name.Contains("Translation"))
                                    writer.WriteLine(temp3.Name + "=" + temp3.Text);
                            }
                                
                        }
                    }

                    foreach (Control x in Controls)
                    {
                        if (x.Text != "" && (x is Label || x is CheckBox || x is Button || x is GroupBox))
                        {
                            if (x.Text.Any(z => char.IsLetter(z)))
                                writer.WriteLine(x.Name + "=" + x.Text);
                        }

                        if (x is GroupBox)
                        {
                            foreach (Control xc in x.Controls)
                            {
                                if (xc.Text != "" && (xc is Label || xc is CheckBox || xc is Button || xc is GroupBox))
                                {
                                    if (xc.Text.Any(z => char.IsLetter(z)))
                                        writer.WriteLine(xc.Name + "=" + xc.Text);
                                }
                            }
                        }

                        if (x is TabControl)
                        {
                            TabControl pages = x as TabControl;
                            
                            foreach (TabPage page in pages.TabPages)
                            {
                                writer.WriteLine(page.Name + "=" + page.Text);
                                
                                foreach (Control y in page.Controls)
                                {
                                    if (y.Text != "" && (y is Label || y is CheckBox || y is Button || y is GroupBox))
                                    {
                                        if (y.Text.Any(z => char.IsLetter(z)))
                                            writer.WriteLine(y.Name + "=" + y.Text);
                                    }

                                    if (y is GroupBox)
                                    {
                                        foreach (Control yc in y.Controls)
                                        {
                                            if (yc.Text != "" && (yc is Label || yc is CheckBox || yc is Button || yc is GroupBox))
                                            {
                                                if (yc.Text.Any(z => char.IsLetter(z)))
                                                    writer.WriteLine(yc.Name + "=" + yc.Text);
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        
                    }
               }
            }
            catch
            {
                IO_Utilities.LogWriter("base_lngfile file is missing");
            }
        }
        
        private byte[] LoadFileToMemory(string _filePath)
        {
            byte[] _buffer;
            try
            {
                _buffer = File.ReadAllBytes(_filePath);
            }
            catch
            {
                IO_Utilities.LogWriter("Could not find file in: " + _filePath);
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_could_not_find_file");

                FileDecoded = false;
                return null;
            }
            return _buffer;
        }

        /// <summary>
        /// 存档加载入口。捕获加载链路上的异常，转换为“取消本次加载”，
        /// 避免 BackgroundWorker 的异常直接进入全局报错弹窗。
        /// </summary>
        private void LoadSaveFile(object sender, DoWorkEventArgs e)
        {
            LoadSaveLastError = null;

            try
            {
                LoadSaveFileCore(sender, e);
            }
            catch (Exception ex)
            {
                // 详细日志与友好弹窗统一在 UI 线程处理。
                LoadSaveLastError = ex;
                e.Cancel = true;
            }
        }

        /// <summary>
        /// 司机模组防御的加载后提示。两种情形互斥，只在对应情形弹一次。
        /// </summary>
        private void ShowDriverModNoticeIfNeeded()
        {
            if (DriverModGuard.DriversTabLocked)
            {
                IO_Utilities.LogWriter("Driver mod guard | drivers tab locked | total=" + DriverModGuard.TotalDriverCount
                    + " | mods=" + String.Join("; ", DriverModGuard.DetectedModRefs));

                MessageBox.Show(
                    "检测到司机相关模组，且存档内的司机数量超过默认上限（" + DriverModGuard.VanillaDriverLimit + "），"
                    + "为避免损坏您的存档，司机标签页 已暂时禁用。",
                    "TS SE Tool",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            if (DriverModGuard.ForceRawDriverIds)
            {
                IO_Utilities.LogWriter("Driver mod guard | raw driver ids forced | total=" + DriverModGuard.TotalDriverCount
                    + " | mods=" + String.Join("; ", DriverModGuard.DetectedModRefs));

                MessageBox.Show(
                    "检测到司机相关模组。为避免错误写入司机名称，仅显示存档内的司机字段名称。"
                    + Environment.NewLine
                    + "写回存档仅写回字段，名字不变。",
                    "TS SE Tool",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

private bool DatabaseNoticeShown;

        /// <summary>
        /// 数据库组件不可用时的提示，每个会话只弹一次。
        /// 只说明受影响的功能，不让用户误以为是 Mod 或存档损坏。
        /// </summary>
        private void ShowDatabaseUnavailableNoticeIfNeeded()
        {
            if (HasDatabase || DatabaseNoticeShown)
                return;

            DatabaseNoticeShown = true;

            IO_Utilities.LogWriter("Database unavailable notice | " + SqlCeSupport.UnavailableReason);

            MessageBox.Show(
                "未检测到可用的 SQL Server Compact 数据库组件，本次已跳过数据库相关功能"
                + "（城市/公司参考数据、路径距离、游戏数据缓存）。"
                + Environment.NewLine + Environment.NewLine
                + "存档的读取与写回不受影响。",
                "TS SE Tool",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private string GetActiveModsSummary()
        {
            try
            {
                List<string> mods = MainSaveFileProfileData == null ? null : MainSaveFileProfileData.ActiveMods;

                if (mods == null || mods.Count == 0)
                    return "未检测到 Mod（或档案未记录 Mod 列表）";

                List<string> parts = new List<string>();

                foreach (string raw in mods)
                {
                    if (String.IsNullOrWhiteSpace(raw))
                        continue;

string modRef = raw.Trim().Trim('"');

                    if (modRef.Length == 0)
                        continue;

                    // 存档里的名称是 SCS 转义形式（\xNN 字节），直接显示会变成乱码。
                    string modDisplay = DecodeModDisplayText(modRef);

                    // 工坊引用自带名称（mod_workshop_package.<hex>|名称），直接用名称，
                    // 不再拼 modRef，否则同一段名字会出现两次。
                    int separator = modDisplay.IndexOf('|');

                    if (separator > 0 && separator < modDisplay.Length - 1)
                    {
                        string embedded = TrimForDialog(modDisplay.Substring(separator + 1));

                        if (!String.IsNullOrEmpty(embedded))
                        {
                            parts.Add(embedded);
                            continue;
                        }
                    }

                    // 解析工坊目录时用原始引用，显示时用解码后的文本。
                    string friendly = TryResolveWorkshopModName(modRef);
                    parts.Add(String.IsNullOrEmpty(friendly) ? modDisplay : modDisplay + " (" + friendly + ")");
                }

                return parts.Count == 0 ? "未检测到 Mod" : String.Join(", ", parts);
            }
            catch
            {
                return "未能读取 Mod 列表";
            }
        }

/// <summary>
        /// 把 SCS 转义形式（\\xNN 字节）的 Mod 名称还原为可读文本，仅用于界面显示。
        /// 解码失败或本来就不含转义序列时原样返回。
        /// </summary>
        private static string DecodeModDisplayText(string _text)
        {
            if (String.IsNullOrEmpty(_text) || _text.IndexOf("\\x", StringComparison.Ordinal) < 0)
                return _text;

            try
            {
                string decoded = Utilities.TextUtilities.FromUtfHexToString(_text);

                return String.IsNullOrEmpty(decoded) ? _text : decoded;
            }
            catch
            {
                return _text;
            }
        }

        /// <summary>
        /// 尽力把创意工坊引用解析为可读名称；失败时返回 null。
        /// 该方法绝不向外抛异常。
        /// </summary>
        private string TryResolveWorkshopModName(string _modRef)
        {
            try
            {
                // 存档里的工坊引用自带名称：mod_workshop_package.<hex>|名称。
                // 这一段最可靠，优先采用。
                int separator = _modRef.IndexOf('|');

                if (separator > 0 && separator < _modRef.Length - 1)
                {
                    string embedded = TrimForDialog(_modRef.Substring(separator + 1));

                    if (!String.IsNullOrEmpty(embedded))
                        return embedded;
                }

                string workshopId = ExtractWorkshopId(_modRef);

                if (String.IsNullOrEmpty(workshopId))
                    return null;

                string appId = GameType == "ATS" ? "270880" : "227300";

                string[] roots = new string[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
                };

                foreach (string root in roots)
                {
                    if (String.IsNullOrEmpty(root))
                        continue;

                    string modDir = Path.Combine(root, "Steam", "steamapps", "workshop", "content", appId, workshopId);

                    if (!Directory.Exists(modDir))
                        continue;

                    string manifestPath = FindModManifest(modDir);

                    if (manifestPath == null)
                        continue;

                    string manifest = File.ReadAllText(manifestPath);
                    Match nameMatch = Regex.Match(manifest, @"display_name\s*:\s*""([^""]+)""");

                    if (nameMatch.Success)
                        return TrimForDialog(nameMatch.Groups[1].Value);

                    string descPath = Path.Combine(Path.GetDirectoryName(manifestPath), "mod_description.txt");

                    if (File.Exists(descPath))
                    {
                        string desc = File.ReadAllText(descPath);
                        string[] lines = desc.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

                        if (lines.Length > 0)
                            return TrimForDialog(lines[0]);
                    }

                    return null;
                }
            }
            catch
            {
                // 解析 Mod 名称失败不影响保护机制本身。
            }

            return null;
        }

        /// <summary>
        /// 从存档的 mod 引用里取创意工坊 ID（十进制字符串）。
        /// 工坊包形如 mod_workshop_package.00000000C99469C6，十六进制段整体才是 ID；
        /// 这里不能用 \d{6,}，否则匹配到的是前导零而不是真正的 ID。
        /// 非工坊条目退回「取数字串」的老办法。
        /// </summary>
        private static string ExtractWorkshopId(string _modRef)
        {
            if (String.IsNullOrWhiteSpace(_modRef))
                return null;

            Match hexMatch = Regex.Match(_modRef, @"mod_workshop_package\.([0-9A-Fa-f]{8,16})");

            if (hexMatch.Success)
            {
                try
                {
                    return Convert.ToInt64(hexMatch.Groups[1].Value, 16).ToString();
                }
                catch
                {
                    return null;
                }
            }

            Match digitMatch = Regex.Match(_modRef, @"(\d{6,})");

            return digitMatch.Success ? digitMatch.Groups[1].Value : null;
        }

        /// <summary>
        /// 在模组目录下找 manifest.sii：可能直接放在根下，也可能挂在
        /// universal / drivers / latest / moredrivers 等一层子目录里。
        /// </summary>
        private static string FindModManifest(string _modDir)
        {
            try
            {
                string rootManifest = Path.Combine(_modDir, "manifest.sii");

                if (File.Exists(rootManifest))
                    return rootManifest;

                foreach (string sub in Directory.GetDirectories(_modDir))
                {
                    string manifest = Path.Combine(sub, "manifest.sii");

                    if (File.Exists(manifest))
                        return manifest;
                }
            }
            catch
            {
            }

            return null;
        }

        private static string TrimForDialog(string _text)
        {
            if (String.IsNullOrEmpty(_text))
                return null;

            _text = _text.Trim();

            return _text.Length <= 60 ? _text : _text.Substring(0, 60) + "...";
        }

/// <summary>存档是否记录了 Mod（用于决定失败提示里是否列出 Mod）。</summary>
        private bool HasActiveMods()
        {
            try
            {
                List<string> mods = MainSaveFileProfileData == null ? null : MainSaveFileProfileData.ActiveMods;

                if (mods == null)
                    return false;

                foreach (string raw in mods)
                {
                    if (!String.IsNullOrWhiteSpace(raw))
                        return true;
                }
            }
            catch
            {
            }

            return false;
        }

        /// <summary>
        /// 把加载失败的异常转换为一句可读原因。数据库组件问题单独说明，
        /// 其余情况直接给出异常信息，保证提示与真实原因一致。
        /// </summary>
        private static string DescribeLoadFailure(Exception _ex)
        {
            if (_ex == null)
                return GetLocalizedText("loadFailureDialogUnknownReason", "Unknown error");

            if (IsDatabaseFailure(_ex))
                return GetLocalizedText("loadFailureDialogDatabaseReason", "SQL Server Compact database components are not usable.");

            // 异常信息可能较长，保留足够长度以便定位问题，但不整段塞进对话框。
            string message = (_ex.Message ?? String.Empty).Trim();

            if (message.Length == 0)
                return GetLocalizedText("loadFailureDialogUnknownReason", "Unknown error");

            return message.Length <= 300 ? message : message.Substring(0, 300) + "...";
        }

        /// <summary>异常链里是否包含 SQL Server Compact 相关错误。</summary>
        private static bool IsDatabaseFailure(Exception _ex)
        {
            for (Exception current = _ex; current != null; current = current.InnerException)
            {
                if (current is SqlCeException)
                    return true;

                string message = current.Message ?? String.Empty;

                if (message.IndexOf("SQL Server Compact", StringComparison.OrdinalIgnoreCase) >= 0
                    || message.IndexOf("native components", StringComparison.OrdinalIgnoreCase) >= 0
                    || message.IndexOf("SqlServerCe", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 在 UI 线程显示友好提示并回滚本次加载，异常详情只写日志。
        /// </summary>
        private void ShowLoadFailureAndCancel(Exception _ex)
        {
            if (_ex != null)
            {
                IO_Utilities.ErrorLogWriter("Save load guarded failure: " + _ex.Message +
                    Environment.NewLine + _ex.StackTrace);
            }

UpdateStatusBarMessage.MainForm = this;

            // 失败原因按实际异常说明；只有在存档确实记录了 Mod 时才附带 Mod 列表，
            // 不再把所有加载失败都写成「使用了以下 Mod」。
            string reason = DescribeLoadFailure(_ex);

            string mods = HasActiveMods() ? GetActiveModsSummary() : null;

            string modsSection = String.IsNullOrEmpty(mods)
                ? String.Empty
                : Environment.NewLine + Environment.NewLine +
                  GetLocalizedText("loadFailureDialogModsLabel", "Save mods: ") + mods;

            string dialogText = String.Format(
                GetLocalizedText("loadFailureDialogText", "An error occurred while reading the save file. This save load has been cancelled.{0}{0}Error: {1}{2}"),
                Environment.NewLine,
                reason,
                modsSection);
            string dialogCaption = GetLocalizedText("loadFailureDialogCaption", "TS SE Tool - Load cancelled");

            UpdateStatusBarMessage.ShowMessageBox(
                this,
                dialogText,
                dialogCaption,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            SetDefaultValues(false);
            ClearFormControls(true);
            ClearJobData();
            toolStripProgressBarMain.Value = 0;

            ToggleMainControlsAccess(true);
            ToggleControlsAccess(false);

            LoadSaveLastError = null;

            IO_Utilities.LogWriter("Save load cancelled after guarded failure: " + Globals.SelectedSavePath);

            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        /// <summary>
        /// 打开（必要时创建）本次存档的 SQLCE 数据库。
        /// SQLCE 原生组件不可用时直接跳过：DBconnection 保持 null，
        /// 后续所有数据库步骤由 HasDatabase 拦下，存档读写不受影响。
        /// 组件缺失时绝不能去构造 SqlCeConnection——构造失败的对象会在终结器里
        /// 再次抛异常，终结器线程的异常会直接终止进程（0xe0434352 崩溃）。
        /// </summary>
        private void TryOpenDatabase()
        {
            DatabaseAvailable = false;
            DBconnection = null;

            if (!SqlCeSupport.IsAvailable)
            {
                IO_Utilities.LogWriter("Database disabled: " + SqlCeSupport.UnavailableReason);
                return;
            }

            try
            {
                string dbPath = "dbs/" + GameType + "." + Path.GetFileName(Globals.SelectedProfilePath) + ".sdf";
                DBconnection = new SqlCeConnection("Data Source = " + dbPath);
                DatabaseAvailable = true;

                CreateDatabase(dbPath);
            }
            catch (Exception ex)
            {
                DatabaseAvailable = false;
                DBconnection = null;

                IO_Utilities.LogWriter("Database initialization failed, continuing without database: " + ex.Message);
                IO_Utilities.ErrorLogWriter("Database initialization failed, continuing without database: " + ex.Message +
                    Environment.NewLine + ex.StackTrace);
            }
        }

        private void LoadSaveFileCore(object sender, DoWorkEventArgs e)
        {
            UpdateStatusBarMessage.MainForm = Application.OpenForms.OfType<FormMain>().Single();

            UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_decoding_save_file");
            IO_Utilities.LogWriter("Working on " + Globals.SelectedSavePath + " save file");

            string SiiProfilePath = Globals.SelectedProfilePath + @"\profile.sii";
            string SiiInfoPath = Globals.SelectedSavePath + @"\info.sii";
            string SiiSavePath = Globals.SelectedSavePath + @"\game.sii";

            (bool valid, string[] fileArray) resulCheck;

if (File.Exists(SiiSavePath))
            {
                TryOpenDatabase();
            }
            else
            {
                e.Cancel = true;

                DialogResult DR = UpdateStatusBarMessage.ShowMessageBox(this, "Save file does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }

            resulCheck = preProcessFile(SiiProfilePath, "Profile file");

            if (resulCheck.valid)
            {
                tempProfileFileInMemory = resulCheck.fileArray;

                MainSaveFileProfileData = new SaveFileProfileData();
                MainSaveFileProfileData.ProcessData(tempProfileFileInMemory);

                tempProfileFileInMemory = null;
            }
            else
            {
                e.Cancel = true;

                DialogResult DR = UpdateStatusBarMessage.ShowMessageBox(this, "Error occured during preprocessing Profile file." + Environment.NewLine +
                    "Probably New \\ Updated format.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }

            resulCheck = preProcessFile(SiiInfoPath, "Info file");

            if (resulCheck.valid)
            {
                tempInfoFileInMemory = resulCheck.fileArray;

                CheckSaveInfoData();
                tempInfoFileInMemory = null;
            }
            else
            {
                e.Cancel = true;

                DialogResult DR = UpdateStatusBarMessage.ShowMessageBox(this, "Error occured during preprocessing Info file." + Environment.NewLine +
                    "Probably New \\ Updated format.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }


            if (!InfoDepContinue)
            {
                e.Cancel = true;
                return;
            }

            resulCheck = preProcessFile(SiiSavePath, "Save file");

            if (resulCheck.valid)
            {
                tempSavefileInMemory = resulCheck.fileArray;

                LastModifiedTimestamp = File.GetLastWriteTime(SiiSavePath);

                NewPrepareData();
            }
            else
            {
                e.Cancel = true;

                DialogResult DR = UpdateStatusBarMessage.ShowMessageBox(this, "Error occured during preprocessing Save file." + Environment.NewLine +
                    "Probably New \\ Updated Save format.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }

            (bool valid, string[] fileArray) preProcessFile(string _filePath, string _type)
            {
                string[] _inputArray;

                if (!File.Exists(_filePath))
                {
                    IO_Utilities.LogWriter("File does not exist in " + _filePath);
                    UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_could_not_find_file");

                    return (false, null);
                }
                else
                {
                    FileDecoded = false;
                    _inputArray = decodeFile(_filePath);
                    bool checkResult = checkDecodedFile(_inputArray, _type);

                    return (checkResult, _inputArray);
                }
            }
            string[] decodeFile(string _filePath)
            {
                string[] fileArray = null;

                try
                {
                    int decodeAttempt = 0;

                    while (decodeAttempt < 5)
                    {
                        fileArray = NewDecodeFile(_filePath);

                        if (FileDecoded)
                        {
                            break;
                        }

                        decodeAttempt++;
                    }

                    if (decodeAttempt == 5)
                    {
                        IO_Utilities.LogWriter("Could not decrypt after 5 attempts");
                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_could_not_decode_file");
                    }
                }
                catch
                {
                    IO_Utilities.LogWriter("Could not read: " + _filePath);
                }

                return fileArray;
            }
            bool checkDecodedFile(string[] _input, string _type)
            {
                if (_input == null || _input[0] != "SiiNunit")
                {
                    IO_Utilities.LogWriter("Wrongly decoded " + _type + " or wrong file format");
                    UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_file_not_decoded");

                    _input = null;

                    return false;
                }
                else
                    return true;
            }
        }

        private void LoadProfileDataFile(string SiiProfilePath)
        {
            if (!File.Exists(SiiProfilePath))
            {
                IO_Utilities.LogWriter("File does not exist in " + SiiProfilePath);
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_could_not_find_file");
            }
            else
            {
                FileDecoded = false;
                try
                {
                    int decodeAttempt = 0;
                    while (decodeAttempt < 5)
                    {
                        tempProfileFileInMemory = NewDecodeFile(SiiProfilePath, false);

                        if (FileDecoded)
                        {
                            break;
                        }

                        decodeAttempt++;
                    }

                    if (decodeAttempt == 5)
{
                        IO_Utilities.LogWriter("Could not decrypt after 5 attempts");
                    }
                }
                catch
                {
                    IO_Utilities.LogWriter("Could not read: " + SiiProfilePath);
                }

                if ((tempProfileFileInMemory == null) || (tempProfileFileInMemory[0] != "SiiNunit"))
{
                    IO_Utilities.LogWriter("Wrongly decoded Profile file or wrong file format");

                    tempProfileFileInMemory = null;

                    SetDefaultValues(false);
                    ToggleMainControlsAccess(true);
                    ToggleControlsAccess(false);
                }
                else if (tempProfileFileInMemory != null)
{
                    MainSaveFileProfileData = new SaveFileProfileData();
                    MainSaveFileProfileData.ProcessData(tempProfileFileInMemory);
                }
            }

            tempProfileFileInMemory = null;
        }

        private void worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            toolStripProgressBarMain.Value = e.ProgressPercentage;
        }

        void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            Exception loadError = e.Error ?? LoadSaveLastError;

            if (loadError != null)
            {
                ShowLoadFailureAndCancel(loadError);
                return;
            }

            if (e.Cancelled == true)
            {
                SetDefaultValues(false);
                ToggleMainControlsAccess(true);
                ToggleControlsAccess(false);

                return;
            }

            try
            {
                // 未知块/属性按原文保留并在写回时合并；仅在 info.log 记录类型。
                if (SiiNunitData.UnidentifiedBlocks.Count > 0)
                {
                    string blockTypes = SiiNunitData.UnidentifiedBlockTags.Count > 0
                        ? string.Join(", ", SiiNunitData.UnidentifiedBlockTags)
                        : (SiiNunitData.UnidentifiedBlocks.Count + " block(s)");

                    IO_Utilities.InfoLogWriter("Save | " + SiiNunitData.UnidentifiedBlocks.Count + " unidentified block(s) preserved as-is: " + blockTypes);
                }

                SiiNunitData.NamelessControlList.Sort();
                SiiNunitData.NamelessIgnoreList.Sort();
                SiiNunitData.UnidentifiedBlocks.Sort();

                // 司机模组防御：先判定，UI 与写回据此收敛。
                DriverModGuard.Evaluate(SiiNunitData, MainSaveFileProfileData, GameType);

                toolStripProgressBarMain.Value = 0;

                ToggleMainControlsAccess(true);
                ToggleControlsAccess(true);

                PopulateFormControls();

ShowDriverModNoticeIfNeeded();
                ShowDatabaseUnavailableNoticeIfNeeded();

                IO_Utilities.LogWriter("Successfully completed work with " + Globals.SelectedSavePath + " save file");

                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
            catch (Exception ex)
            {
                ShowLoadFailureAndCancel(ex);
            }
        }

        void workerWrite_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Cancelled)
            {
                // 保存前发现相册文件变化等可恢复原因时，保留当前载入内容并重新启用界面。
                toolStripProgressBarMain.Value = 0;
                ToggleMainControlsAccess(true);
                ToggleControlsAccess(true);
                return;
            }

            if (e.Error != null)
            {
                ToggleMainControlsAccess(true);
                ToggleControlsAccess(true);

                IO_Utilities.ErrorLogWriter("Error during Writing save file" + Environment.NewLine + e.Error.Message +  Environment.NewLine + e.Error.StackTrace);

                // 低完整性进程无法写入存档所在的中完整性位置。
                if (e.Error is UnauthorizedAccessException && IO_Utilities.IsLowIntegrityProcess())
                    MessageBox.Show("当前程序所在文件夹无法写入文件，请把程序文件夹移动到其他文件夹再尝试使用。",
                        "无法写入文件", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                else
                    MessageBox.Show("Something went wrong during Writing Save file", "Error during Writing save file", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }

            toolStripProgressBarMain.Value = 0;

            ClearFormControls(false);

            ToggleMainControlsAccess(true);
ToggleControlsAccess(false);

            GC.Collect();
            GC.WaitForPendingFinalizers();

            IO_Utilities.LogWriter("Save game successfully writen in " + Globals.SelectedSavePath);
            MessageBox.Show("File saved", "Saving", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }


        private void PrintAddedJobs()
        {
            foreach (JobAdded tempJobData in AddedJobsList)
            {
                string SourceCityName = CitiesList.Find(x => x.CityName == tempJobData.SourceCity).CityNameTranslated;
                string SourceCompanyName = tempJobData.SourceCompany;
                CompaniesLngDict.TryGetValue(SourceCompanyName, out SourceCompanyName);

                string DestinationCityName = CitiesList.Find(x => x.CityName == tempJobData.DestinationCity).CityNameTranslated;
                string DestinationCompanyName = tempJobData.DestinationCompany;
                CompaniesLngDict.TryGetValue(DestinationCompanyName, out DestinationCompanyName);

                #region WriteLog
                string jobdata = "", tempStr = "";

                jobdata += "\r\nLoad of " + tempJobData.Cargo;
                jobdata += " of " + tempJobData.UnitsCount + " units";

                if (tempJobData.Type == 0)
                    tempStr = "Normal";
                else if (tempJobData.Type == 1)
                    tempStr = "Heavy";
                else if (tempJobData.Type == 2)
                    tempStr = "Double";

                jobdata += "\r\nIn " + tempStr + " trailer ";
                jobdata += tempJobData.TrailerDefinition;
                jobdata += " with " + tempJobData.TrailerVariant + " appearance";

                tempStr = tempJobData.Urgency.ToString();

                if (UrgencyLngDict.TryGetValue(tempStr, out string value))
                    if (value != null && value != "")
                        tempStr = value;

                jobdata += "\r\nUrgency - " + tempStr;
                jobdata += "\r\nMinimum travel distance of " + tempJobData.Distance + " km ";
                jobdata += "in " + tempJobData.CompanyTruck;
                jobdata += "\r\nJob valid for " + (tempJobData.ExpirationTime - SiiNunitData.Economy.game_time) + " minutes";

                if (tempJobData.Ferrytime > 0 || tempJobData.Ferryprice > 0)
                {
                    jobdata += "\r\nExtra time on ferry - " + tempJobData.Ferrytime;
                    jobdata += "and it will cost " + tempJobData.Ferryprice;
                }

                IO_Utilities.LogWriter("Job Added" + Environment.NewLine +
                    "From -> " + SourceCityName + " | " + SourceCompanyName + " -> To -> " + DestinationCityName + " | " + DestinationCompanyName +
                    "\r\n-----------" + jobdata + "\r\n-----------");

                #endregion
            }
        }

        private void NewWrireSaveFile(object sender, DoWorkEventArgs e)
        {
            string ProfileFolderPath = Globals.SelectedProfilePath + "\\profile.sii";
            string SiiInfoPath = Globals.SelectedSavePath + "\\info.sii";
            string SiiSavePath = Globals.SelectedSavePath + "\\game.sii";

            UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_saving_file");

            if (File.GetLastWriteTime(SiiSavePath) > LastModifiedTimestamp)
            {
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_file_was_modified");
                IO_Utilities.LogWriter("Save game was modified - reload file to prevent progress loss");
            }
            else
            {
                // 相册文件是 profile 级共享文件，游戏可能在我们保存前又拍了新照片。
                if (!ValidatePhotoPointAlbumBeforeWrite())
                {
                    UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_file_was_modified");
                    e.Cancel = true;
                    return;
                }

                PrepareEvents();

                // 司机模组防御：超上限时若车库容量调整会移走车辆，本次保存无法安全进行
                // ——司机不能跟着退回池（平行数组会错位），留着又会指向已移除的车辆。
                if (DriverModGuard.DriversTabLocked && HasGarageCapacityConflict())
                {
                    IO_Utilities.ErrorLogWriter("Driver mod guard | save aborted: garage capacity change would move vehicles while drivers are locked");

                    JR.Utils.GUI.Forms.FlexibleMessageBox.Show(
                        "当前存档装有司机相关模组，且司机数量超过默认上限（" + DriverModGuard.VanillaDriverLimit + "）。"
                        + Environment.NewLine + Environment.NewLine
                        + "本次保存检测到车库容量调整会移走车辆，而司机数据在模组环境下无法安全改写，"
                        + "继续保存可能让司机指向已不存在的车辆。"
                        + Environment.NewLine + Environment.NewLine
                        + "已中止保存，原文件未被修改。请先把车库容量改回原值，或卸载司机模组后重试。",
                        "保存已中止",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                PrepareGarages();

                PrepareGaragesWrite();
                PrepareCompaniesJobWrite();
                PrepareCargoMarketWrite();
                PrepareDriversTrucksWrite();
                PrepareVisitedCitiesWrite();
                PrepareDealerCitiesWrite();
                PrepareViewpointsWrite();
                PreparePhotoPointsWrite();

                PrepareUserColors();

                PrintAddedJobs();

                // 写文件前先序列化并校验块结构。
                string saveFileText = SiiNunitData.PrintOut(MainSaveFileInfoData.Version.ClampToUInt32());

                if (!IsStructurallyBalanced(saveFileText))
                {
                    IO_Utilities.LogWriter("Save aborted - block braces are unbalanced");

                    JR.Utils.GUI.Forms.FlexibleMessageBox.Show(
                        "存档写出前的结构校验未通过（块的大括号不配对）。" + Environment.NewLine
                        + "为防止写坏存档，本次保存已中止，原文件未被修改。",
                        "保存已中止",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    return;
                }

                string ProfileFolderPathBackup = Globals.SelectedProfilePath + "\\profile_backup.sii";
                string SiiInfoPathBackup = Globals.SelectedSavePath + "\\info_backup.sii";
                string SiiSavePathBackup = Globals.SelectedSavePath + "\\game_backup.sii";

                // 备份失败不影响主文件写入：重试后仍失败只记录警告。
                bool backupOk = true;
                backupOk &= TryBackupFile(ProfileFolderPath, ProfileFolderPathBackup);
                backupOk &= TryBackupFile(SiiInfoPath, SiiInfoPathBackup);
                backupOk &= TryBackupFile(SiiSavePath, SiiSavePathBackup);

                if (PhotoPointsWritePending && PhotoAlbum != null)
                {
                    string albumPath = PhotoAlbum.GetAlbumSiiPath(Globals.SelectedProfilePath);
                    string albumDir = Path.GetDirectoryName(albumPath);

                    if (!string.IsNullOrEmpty(albumDir) && File.Exists(albumPath))
                        backupOk &= TryBackupFile(albumPath, Path.Combine(albumDir, "landmarks_backup.sii"));
                }

                if (!backupOk)
                    IO_Utilities.ErrorLogWriter("Backup copy failed after retries; saving main file anyway.");

                if (PhotoPointsWritePending && PhotoAlbum != null)
                {
                    PhotoAlbum.Write(Globals.SelectedProfilePath);
                    MarkPhotoPointsSaved();
                    IO_Utilities.LogWriter("Photo landmark album written: " +
                        Globals.SelectedProfilePath + "\\album\\landmarks.sii");
                }

                if (MainSaveFileProfileData.isEdited)
                    using (StreamWriter writer = new StreamWriter(ProfileFolderPath, false))
                    {
                        writer.Write(MainSaveFileProfileData.PrintOut());
                    }

                if (MainSaveFileInfoData.isEdited)
                    using (StreamWriter writer = new StreamWriter(SiiInfoPath, false))
                    {
                        writer.Write(MainSaveFileInfoData.PrintOut());
                    }

                using (StreamWriter writer = new StreamWriter(SiiSavePath, false))
                {
                    writer.Write(saveFileText);
                }

                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_file_saved");                
            }
        }

        /// <summary>
        /// Copies a file over its backup, clearing the read-only attribute and
        /// retrying on transient locks. Returns false after all attempts fail.
        /// </summary>
        private static bool TryBackupFile(string _source, string _destination, int _attempts = 3, int _delayMs = 200)
        {
            for (int attempt = 1; attempt <= _attempts; attempt++)
            {
                try
                {
                    if (File.Exists(_destination))
                        File.SetAttributes(_destination, FileAttributes.Normal);

                    File.Copy(_source, _destination, true);
                    return true;
                }
                catch (Exception ex)
                {
                    IO_Utilities.LogWriter("Backup attempt " + attempt + "/" + _attempts + " failed for "
                        + _destination + ": " + ex.Message);

                    if (attempt < _attempts)
                        Thread.Sleep(_delayMs);
                }
            }

            return false;
        }

        /// <summary>
        /// 校验序列化存档的块括号数量：每个块及外层 SiiNunit 各一对，数量不等即结构无效。
        /// </summary>
        private static bool IsStructurallyBalanced(string _text)
        {
            if (string.IsNullOrEmpty(_text))
                return false;

            int depth = 0;

            foreach (char c in _text)
            {
                if (c == '{')
                    depth++;
                else if (c == '}')
                {
                    depth--;

                    if (depth < 0)
                        return false;
                }
            }

            return depth == 0;
        }

        private void GetTranslationFiles()
        {
            if (Directory.Exists(Directory.GetCurrentDirectory() + @"\lang"))
            {
                string[] langfolders = Directory.GetDirectories(Directory.GetCurrentDirectory() + @"\lang","??-??", SearchOption.TopDirectoryOnly);
                string langTag;

                string flagpath;

                ArrayList tempTS_AList = new ArrayList();

                foreach (string folder in langfolders)
                {
                    string lngfile = folder + @"\lngfile.txt";

                    if (File.Exists(lngfile))
                    {
                        langTag = File.ReadAllLines(lngfile, Encoding.UTF8)[0].Split(new char[] { '[', ']' })[1];

                        Regex rgx = new Regex(@"^[a-zA-Z]{2}-[a-zA-Z]{2}$");

                        if (!rgx.IsMatch(langTag))
                            continue;

                        CultureInfo ci = new CultureInfo(langTag, false);

                        char[] a = ci.NativeName.ToCharArray();
                        a[0] = char.ToUpper(a[0]);

                        string CorrectedNativeName = new string(a);

                        ToolStripItem TSitem = new ToolStripMenuItem();

                        TSitem.Name = langTag.Replace('-', '_') + "_ToolStripMenuItemTranslation";
                        TSitem.Text = CorrectedNativeName;
                        TSitem.Click += new EventHandler(toolstripChangeLanguage);

                        flagpath = folder + @"\flag.png";

                        if (File.Exists(flagpath))
                        {
                            TSitem.Image = new Bitmap(flagpath);
                            TSitem.ImageScaling = ToolStripItemImageScaling.None;
                        }

                        tempTS_AList.Add(TSitem);
                    }
                }

                IComparer myComparer = new TSSETtoolstripLanguage();
                tempTS_AList.Sort(myComparer);

                foreach (ToolStripItem TSitem in tempTS_AList)
                {
                    toolStripMenuItemLanguage.DropDownItems.Add(TSitem);
                }
            }
            else
            {
                Directory.CreateDirectory(Directory.GetCurrentDirectory() + @"\lang");
            }

            ToolStripItem TSitemBlank = new ToolStripMenuItem();

            TSitemBlank.Name = "toolStripMenuItemTranslationCreateBlankFolder";
            TSitemBlank.Text = "Make Blank translation for system language (" + CultureInfo.InstalledUICulture.NativeName + ")";
            TSitemBlank.Click += new EventHandler(makeToolStripMenuItem_Click);

            toolStripMenuItemLanguage.DropDownItems.Insert(0, TSitemBlank);

            toolStripMenuItemLanguage.DropDownItems.Insert(1, new ToolStripSeparator());
        }

        public class TSSETtoolstripLanguage : IComparer
        {
            int IComparer.Compare(Object x, Object y)
            {
                ToolStripItem oItem1 = x as ToolStripItem;
                ToolStripItem oItem2 = y as ToolStripItem;

                return ((new CaseInsensitiveComparer()).Compare(oItem1.Text, oItem2.Text));
            }
        }

        private void CacheGameData()
        {
            generalWorker = new BackgroundWorker();
            generalWorker.WorkerReportsProgress = false;
            generalWorker.DoWork += CacheExternalGameData;
            generalWorker.RunWorkerAsync();
        }

        private void CacheExternalGameData(object sender, DoWorkEventArgs e)
        {
            if (Directory.Exists(Directory.GetCurrentDirectory() + @"\gameref"))
            {
                string[] gameFolders = { "ETS2", "ATS" };

                foreach (string gamename in gameFolders)
                {
                    string gamefolder = Directory.GetCurrentDirectory() + @"\gameref\" + gamename;

                    if (Directory.Exists(gamefolder))
                    {
                        string[] dlcFolders = Directory.GetDirectories(gamefolder);

                        foreach (string dlcFolder in dlcFolders)
                        {
                            string dbfilepath = Directory.GetCurrentDirectory() + @"\gameref\cache\" + gamename + "\\" + new DirectoryInfo(dlcFolder).Name + ".sdf";

                            if (!File.Exists(dbfilepath) || (new FileInfo(dbfilepath).LastWriteTime < new FileInfo(dlcFolder).LastWriteTime))
                            {
                                string cargoFolder = dlcFolder + @"\def\cargo";
                                if (Directory.Exists(cargoFolder))
                                {
                                    if (!File.Exists(dbfilepath))
                                        ExtDataCreateDatabase(dbfilepath);

                                    string[] cargoFiles = Directory.GetFiles(cargoFolder, "*.sii");

                                    List<ExtCargo> tExtCargoList = new List<ExtCargo>();

                                    foreach (string cargo in cargoFiles)
                                    {
                                        ExtCargo tempExtCargo = null;
                                        string[] tempCargoFile = File.ReadAllLines(cargo);

                                        foreach (string line in tempCargoFile)
                                        {
                                            if (line.StartsWith("cargo_data:"))
                                            {
                                                tempExtCargo = new ExtCargo(line.Split(new char[] { '.' })[1]);
                                                continue;
                                            }
                                            if (line.StartsWith("	fragility:"))
                                            {
                                                tempExtCargo.Fragility = decimal.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty), CultureInfo.InvariantCulture);
                                                continue;
                                            }
                                            if (line.StartsWith("	adr_class:"))
                                            {
                                                tempExtCargo.ADRclass = SaveNumber.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty)).ClampToInt32();
                                                continue;
                                            }
                                            if (line.StartsWith("	mass:"))
                                            {
                                                tempExtCargo.Mass = decimal.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty), CultureInfo.InvariantCulture);
                                                continue;
                                            }
                                            if (line.StartsWith("	unit_reward_per_km:"))
                                            {
                                                tempExtCargo.UnitRewardpPerKM = decimal.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty), CultureInfo.InvariantCulture);
                                                continue;
                                            }
                                            if (line.StartsWith("	group[]:"))
                                            {
                                                tempExtCargo.Groups.Add(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty));
                                                continue;
                                            }
                                            if (line.StartsWith("	body_types[]:"))
                                            {
                                                tempExtCargo.BodyTypes.Add(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty));
                                                continue;
                                            }
                                            if (line.StartsWith("	maximum_distance:"))
                                            {
                                                tempExtCargo.MaxDistance = SaveNumber.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty)).ClampToInt32();
                                                continue;
                                            }
                                            if (line.StartsWith("	volume:"))
                                            {
                                                tempExtCargo.Volume = decimal.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty), CultureInfo.InvariantCulture);
                                                continue;
                                            }
                                            if (line.StartsWith("	valuable:"))
                                            {
                                                tempExtCargo.Valuable = bool.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty));
                                                continue;
                                            }
                                            if (line.StartsWith("	overweight:"))
                                            {
                                                tempExtCargo.Overweight = bool.Parse(line.Split(new char[] { ':' })[1].Replace(" ", String.Empty));
                                                continue;
                                            }
                                        }

                                        tExtCargoList.Add(tempExtCargo);
                                    }

                                    ExtDataInsertDataIntoDatabase(dbfilepath, "CargoesTable", tExtCargoList);
                                }


                                string gcompanyFolder = dlcFolder + @"\def\company";
                                if (Directory.Exists(gcompanyFolder))
                                {
                                    if (!File.Exists(dbfilepath))
                                        ExtDataCreateDatabase(dbfilepath);

                                    string[] companyFolders = Directory.GetDirectories(gcompanyFolder);
                                    
                                    List<ExtCompany> tempExternalCompanies = new List<ExtCompany>();

                                    companyFolders.AsParallel().ForAll(companyFolder =>
                                        {
                                            if (Directory.Exists(companyFolder + @"\out"))
                                            {
                                                string company = companyFolder.Split(new string[] { "\\" }, StringSplitOptions.None).Last();

                                                string[] cargoes = Directory.GetFiles(companyFolder + @"\out", "*.sii");
                                                List<string> tempOutCargo = new List<string>();

                                                foreach (string cargo in cargoes)
                                                {
                                                    string tempcargo = cargo.Split(new string[] { "\\" }, StringSplitOptions.None).Last().Split(new char[] { '.' })[0];

                                                    tempOutCargo.Add(tempcargo);
                                                }

                                                if (!tempExternalCompanies.Exists(x => x.CompanyName == company))
                                                {
                                                    tempExternalCompanies.Add(new ExtCompany(company));
                                                }

                                                tempExternalCompanies.Find(x => x.CompanyName == company).AddCargoOut(tempOutCargo);
                                            }

                                            if (Directory.Exists(companyFolder + @"\in"))
                                            {
                                                string company = companyFolder.Split(new string[] { "\\" }, StringSplitOptions.None).Last();

                                                string[] cargoes = Directory.GetFiles(companyFolder + @"\in", "*.sii");
                                                List<string> tempInCargo = new List<string>();

                                                foreach (string cargo in cargoes)
                                                {
                                                    string tempcargo = cargo.Split(new string[] { "\\" }, StringSplitOptions.None).Last().Split(new char[] { '.' })[0];

                                                    tempInCargo.Add(tempcargo);
                                                }

                                                if (!tempExternalCompanies.Exists(x => x.CompanyName == company))
                                                {
                                                    tempExternalCompanies.Add(new ExtCompany(company));
                                                }

                                                tempExternalCompanies.Find(x => x.CompanyName == company).AddCargoIn(tempInCargo);
                                            }
                                        }
                                        );

                                    ExtDataInsertDataIntoDatabase(dbfilepath, "CompaniesTable", tempExternalCompanies);
                                }

                            }
                        }
                    }
                }
            }
            else
            {
                Directory.CreateDirectory(Directory.GetCurrentDirectory() + @"\gameref");
            }
        }
        
    }
}
