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
using System.ComponentModel;
using System.Data;
using System.Data.SqlServerCe;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Deployment.Application;
using System.Threading;

using TS_SE_Tool.Utilities;
using JR.Utils.GUI.Forms;

namespace TS_SE_Tool
{
    public partial class FormMain : Form
    {
        private const int WS_EX_COMPOSITED = 0x02000000;

        // 原生 ListBox 不走 Control.DoubleBuffered；用 WS_EX_COMPOSITED 消除滚动闪烁。
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_COMPOSITED;
                return cp;
            }
        }

        #region  Accesslevels

        internal int[] SupportedSavefileVersionETS2;
        internal string SupportedGameVersionETS2;
        internal int[] SupportedSavefileVersionATS;
        internal string SupportedGameVersionATS;

        private int JobsAmountAdded;

        private int[] UrgencyArray;

        public bool FileDecoded;

        internal string GameType;

        private string LoopStartCity;
        private string LoopStartCompany;
        private string unCertainRouteLength;

        private bool InfoDepContinue;

        private string ProfileETS2;
        private string ProfileATS;

        private string[] tempProfileFileInMemory;
        private string[] tempInfoFileInMemory;
        private string[] tempSavefileInMemory;
        private Dictionary<string, List<JobAdded>> AddedJobsDictionary;
        private List<JobAdded> AddedJobsList;
        private JobAdded FreightMarketJob;

        // 用户是否改过货物市场种子；仅置位后才由 PrepareCargoMarketWrite 写回存档。
        private bool CargoMarketEdited;

        public List<LevelNames> PlayerLevelNames;

        private List<City> CitiesList;
        private List<string> CitiesListDB;

        private List<Cargo> CargoesList;
        private List<Cargo> CargoesListDB;

        private Dictionary<string, List<string>> TrailerDefinitionVariants;
        private List<string> TrailerVariants;

        private Dictionary<string, List<string>> TrailerDefinitionVariantsDB;
        private List<string> TrailerDefinitionListDB;
        private List<string> TrailerVariantsListDB;

        private List<string> HeavyCargoList;

        private List<string> CompaniesList;
        private List<string> CompaniesListDB;

        private List<string> CountriesList;

        private List<string> DBDependencies;

        public List<Garages> GaragesList;
        public List<string> extraVehicles;
        public List<string> extraDrivers;

        private List<VisitedCity> VisitedCities;
        private List<DealerCity> DealerCitiesList;
        private Dictionary<string, Image> DealerBrandImg;
        private List<Viewpoint> ViewpointsList;
        private List<PhotoPoint> PhotoPointsList;
        private AlbumLandmarks PhotoAlbum;
        private bool PhotoPointsWritePending;

        private List<CompanyTruck> CompanyTruckList;
        private List<CompanyTruck> CompanyTruckListDB;

        private List<ExtCompany> ExternalCompanies;
        private List<ExtCargo> ExtCargoList;
        private SqlCeConnection DBconnection;

        // SQLCE 不可用时数据库功能整体降级：DBconnection 保持 null，所有数据库步骤直接跳过。
        private bool DatabaseAvailable;

        private bool HasDatabase
        {
            get { return DatabaseAvailable && DBconnection != null; }
        }

        private DateTime LastModifiedTimestamp;

        internal Save.Items.SiiNunit SiiNunitData;

        internal SaveFileProfileData MainSaveFileProfileData;
        internal SaveFileInfoData MainSaveFileInfoData;

        internal ProgSettings ProgSettingsV;

        private Random RandomValue;

        private CountryDictionary CountryDictionary;
        private Dictionary<string,Country> CountriesDataList;

        private Routes RouteList;

        public PlainTXTResourceManager ResourceManagerMain;

        internal Dictionary<string, string> dictionaryProfiles;
        public Dictionary<string, string> CompaniesLngDict, CargoLngDict, TruckBrandsLngDict, CountriesLngDict, UrgencyLngDict, DriverNames;

        public static Dictionary<string, string> CitiesLngDict;//, CustomStringsDict;
        public Dictionary<string, UserCompanyTruckData> UserTruckDictionary;

        public Dictionary<string, UserCompanyDriverData> UserDriverDictionary;
        private Dictionary<string, UserCompanyTrailerData> UserTrailerDictionary;
        private Dictionary<string, Save.Items.Trailer_Def> UserTrailerDefDictionary;

        private string namelessLast;

        private Dictionary<string, List<string>> GPSbehind, GPSahead, GPSAvoid, GPSbehindOnline, GPSaheadOnline;

        internal Dictionary<string, double> DistanceMultipliers;
        internal Dictionary<string, double> WeightMultipliers;

        private Image RepairImg, RefuelImg, CustomizeImg;

        internal Image[] MainIcons, ADRImgS, ADRImgSGrey, SkillImgSBG, SkillImgS, GaragesImg, GaragesHQImg, UrgencyImg, CargoTypeImg, CargoType2Img, 
            TruckPartsImg, TrailerPartsImg, VehicleIntegrityPBImg, GameIconeImg, AccessoriesImg;

        internal Dictionary<string, Image> ProgUIImgsDict;

        private ImageList TabpagesImages;

        private CheckBox[,] SkillButtonArray;
        private CheckBox[] ADRbuttonArray;

        internal double DistanceMultiplier = 1;
        const double km_to_mile = 0.621371;

        internal double WeightMultiplier = 1;
        const double kg_to_lb = 2.20462262185;

        public Dictionary<string, List<string>> CurrencyDictFormat;
        public Dictionary<string, double> CurrencyDictConversion;

        public Dictionary<string, List<string>> CurrencyDictFormatETS2 = new Dictionary<string, List<string>>();
        public Dictionary<string, double> CurrencyDictConversionETS2 = new Dictionary<string, double>();

        public Dictionary<string, List<string>> CurrencyDictFormatATS = new Dictionary<string, List<string>>();
        public Dictionary<string, double> CurrencyDictConversionATS = new Dictionary<string, double>();

        internal Dictionary<string, Dictionary<UInt16, SCS.SCSFontLetter>> GlobalFontMap;
        internal Dictionary<string, byte> LicensePlateWidth;

        internal bool TssetFoldersExist = false;
        internal bool ForseExit = false;

        #endregion

        public FormMain()
        {
            IO_Utilities.LogWriter("Initializing form...");
            InitializeComponent();
            EnableDoubleBuffered(tabControlMain);
            IO_Utilities.LogWriter("Form initialized.");

            SteamSelectedTimer.Tick += SteamSelectedTimer_Tick;
            SteamSelectedTimer.Interval = 800;

            UpdateStatusBarMessage.OnNewStatusMessage += UpdateStatusBarMessage_OnNewStatusMessage;
            UpdateStatusBarMessage.OnNewMessageBox += ShowMessageBox_OnNewMessageBox;
            this.Icon = Properties.Resources.MainIco;
            this.Text += " [ " + AssemblyData.AssemblyVersion + " ]";

            SetDefaultValues(true);
            IO_Utilities.LogWriter("Loading config...");
            ProgSettingsV.LoadConfigFromFile();
            CheckTssetFoldersExist();
            ApplySettings();
            IO_Utilities.LogWriter("Config loaded.");

            IO_Utilities.LogWriter("Loading resources...");
            LoadExtCountries();
            LoadExtImages();
            DealerBrandImg = DealerCatalog.LoadBrandLogos();
            IO_Utilities.LogWriter("Resources loaded.");
            AddImagesToControls();

            IO_Utilities.LogWriter("Creating form elements...");
            CreateProfilePanelControls();
            tabPageProfile.SizeChanged += ProfilePage_SizeChanged;
            CreateCompanyPanelControls();
            Graphics_TSSET.CreateProgressBarBitmap();
            CreateTruckPanelControls();
            CreateTrailerPanelControls();
            CreateCargoMarketPanelControls();
            IO_Utilities.LogWriter("Done.");

            IO_Utilities.LogWriter("Prepare form...");
            ClearFormControls(true);

            ToggleControlsAccess(false);
            IO_Utilities.LogWriter("Done.");

            IO_Utilities.LogWriter("Loading translation...");
            GetTranslationFiles();
            InitDriverAgencyPanel();
            ChangeLanguage();
            IO_Utilities.LogWriter("Done.");

            IO_Utilities.LogWriter("Caching game data...");
            CacheGameData();
            IO_Utilities.LogWriter("Caching finished.");

            // 启动时刷新一次本地化列表，避免沿用旧语言文本。
            RefreshCompanyListsLocalization();
        }

        private void FormMain_Shown(object sender, EventArgs e)
        {
            IO_Utilities.LogWriter("Opening form...");
            try
            {
                IO_Utilities.LogWriter("Done.");

                if (Properties.Settings.Default.ShowSplashOnStartup || Properties.Settings.Default.CheckUpdatesOnStartup)
                    OpenSplashScreen();                
            }
            catch
            {
                IO_Utilities.LogWriter("Done. Settings error.");

                OpenSplashScreen();
            }

            DetectGame();

            void OpenSplashScreen()
            {
                FormSplash WindowSplash = new FormSplash();
                WindowSplash.ShowDialog();
            }
        }

        private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            DialogResult exitDR;

            if (this.ForseExit)            
                return;

            string closeUnsavedText = HelpTranslateString("CloseApplicationUnsavedText") ?? "You have unsaved changes.{0}Do you really want to close down application?";
            string closeUnsavedCaption = HelpTranslateString("CloseApplicationUnsavedCaption") ?? "Close Application without saving changes";
            string closeText = HelpTranslateString("CloseApplicationText") ?? "Do you really want to close down application?";
            string closeCaption = HelpTranslateString("CloseApplicationCaption") ?? "Close Application";

            if ((AddedJobsDictionary != null && AddedJobsDictionary.Count > 0) || CargoMarketEdited)
                exitDR = FlexibleMessageBox.Show(this, String.Format(closeUnsavedText, Environment.NewLine), closeUnsavedCaption, MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation, MessageBoxDefaultButton.Button2);
            else
                exitDR = FlexibleMessageBox.Show(this, closeText, closeCaption, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

            if (exitDR == DialogResult.Yes)
            {
                ProgSettingsV.WriteConfigToFile();
            }
            else
            {
                e.Cancel = true;
                Activate();
            }
        }

        private void makeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string sysCI = CultureInfo.InstalledUICulture.Name;

            string folderPath = Directory.GetCurrentDirectory() + @"\lang\" + sysCI;

            if(!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            Process.Start(folderPath);


        }
    }

    public class Globals
    {
        public static string[] ProfilesPaths = new string[0];
        public static List<string> ProfilesHex = new List<string>();
        public static string SelectedProfile = "";
        public static string SelectedProfilePath = "";
        public static string SelectedProfileName = "";
        public static string[] SavesHex = new string[0];
        public static string SelectedSave = "";
        public static string SelectedSavePath = "";
        public static string SelectedSaveName = "";
        public static int[] PlayerLevelUps = new int[0];
        public static string CurrencyName = "";
    }

}
