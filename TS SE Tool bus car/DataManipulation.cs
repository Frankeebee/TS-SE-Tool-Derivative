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
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Data;
using System.Data.SqlServerCe;
using System.Collections.Generic;
using System.Threading;
using System.Drawing;
using System.Globalization;
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Text.RegularExpressions;

using ErikEJ.SqlCe;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    public partial class FormMain : Form
    {
        private void NewPrepareData()
        {
            IO_Utilities.LogWriter("Prepare started");
            UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_preparing_data");

            SiiNunitData = new SiiNunit(tempSavefileInMemory);

            ExtraPrepareStuff();

            UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_operation_finished");
            IO_Utilities.LogWriter("Prepare ended");
        }

        private void ExtraPrepareStuff()
        {
            workerLoadSaveFile.ReportProgress(80);


            PreparePlayerDictionariesInitial();
            PrepareCitiesInitial();
            PrepareGaragesInitial();
            PrepareVisitedCitiesInitial();
            PrepareGPSInitial();
            PrepareCargoTrailerDefsVariantsLists();


            //Exclude company from city if no jobs assigned by game
            foreach (City city in CitiesList)
            {
                city.ExcludeCompany();
                if (VisitedCities.Exists(x => x.Name == city.CityName))
                    city.Visited = true;
            }

            CompaniesList = CompaniesList.Distinct().ToList();
            CargoesList = CargoesList.Distinct().ToList();

            CompanyTruckComparer companyTruckComparer = new CompanyTruckComparer();

            CompanyTruckList = CompanyTruckList.Distinct(companyTruckComparer).ToList();
            HeavyCargoList = HeavyCargoList.Distinct().ToList();

            foreach (City tempcity in CitiesList)
            {
                string country = CountryDictionary.GetCountry(tempcity.CityName);
                tempcity.Country = country;

                if ((country != null) && (country != ""))
                {
                    CountriesList.Add(country);
                }
            }

            CountriesList = CountriesList.Distinct().ToList();

            CountryDictionary.SaveDictionaryFile();

            foreach (City tempcity in from x in CitiesList where !x.Disabled select x)
            {
                Garages tmpgrg = GaragesList.Find(x => x.GarageName == tempcity.CityName);
                if (tmpgrg != null)
                    tmpgrg.IgnoreStatus = false;
            }

            GaragesList = GaragesList.Distinct().OrderBy(x => x.GarageName).ToList();

            PrepareDBdata();

            SaveCompaniesLng();
            SaveCitiesLng();
            SaveCargoLng();

            workerLoadSaveFile.ReportProgress(90);

            GetAllDistancesFromDB();

            workerLoadSaveFile.ReportProgress(100);
        }

        private void CheckSaveInfoData()
        {
            MainSaveFileInfoData.ProcessData(tempInfoFileInMemory);

            if (MainSaveFileInfoData.Version > 0)
            {
                if (MainSaveFileInfoData.Version > SupportedSavefileVersionETS2[1])
                {
                    //Newer savefile versions pass this check without a warning popup.
                    //Unknown data is preserved by OriginalBlockMerge when writing.
                    //Exception: FormMain.worker_RunWorkerCompleted still shows an
                    //"Unidentified blocks in save file" prompt when such a save also
                    //contains blocks this parser does not know.
                    IO_Utilities.LogWriter("Savefile version " + MainSaveFileInfoData.Version.ToString() + " is newer than tested " + SupportedSavefileVersionETS2[1].ToString() + " - continuing without prompt");
                }

                if (MainSaveFileInfoData.Version < SupportedSavefileVersionETS2[0])
                {
                    string dialogCaption = "", dialogText = "";
                    string[] returnValues = HelpTranslateDialog("NoBackwardCompatibility");
                    dialogText = Regex.Unescape(String.Format(returnValues[1], MainSaveFileInfoData.Version));
                    DialogResult DR = UpdateStatusBarMessage.ShowMessageBox(this, dialogText, returnValues[0], MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    if (DR == DialogResult.OK)
                    {
                        InfoDepContinue = false;
                        return;
                    }
                }
            }
            else if (MainSaveFileInfoData.Version == 0)
            {
                DialogResult result = UpdateStatusBarMessage.ShowMessageBox(this, "Savefile version was not recognised." + Environment.NewLine + "Do you want to continue?", "Version not recognised", MessageBoxButtons.YesNo);

                if (result == DialogResult.No)
                {
                    InfoDepContinue = false;
                    return;
                }
            }

            string sql = "UPDATE [DatabaseDetails] SET SaveVersion = " + MainSaveFileInfoData.Version + " WHERE ID_DBline = 1;";
            UpdateDatabase(sql);

            GetDataFromDatabase("Dependencies");

            if (DBDependencies.Count == 0)
            {
                InsertDataIntoDatabase("Dependencies");
                InfoDepContinue = true;
            }
            else
            {
                List<string> tmpSFdep = MainSaveFileInfoData.Dependencies.Where(x => x.RawDepType != "rdlc").Select(x => x.Raw.Value).ToList();

                List<string> dbdep = DBDependencies.Except(tmpSFdep).ToList();
                List<string> sfdep = tmpSFdep.Except(DBDependencies).ToList();

                if (dbdep.Count > 0 || sfdep.Count > 0)
                {
                    string dbdepstr = "", sfdepstr = "";

                    if (dbdep.Count > 0)
                    {
                        string dbdepHeader = HelpTranslateString("DependenciesOnlyInDatabase") ?? "Dependencies only in Database ({0}) will be Deleted:";
                        dbdepstr += "\r\n" + String.Format(dbdepHeader, dbdep.Count) + "\r\n";
                        int i = 0;
                        foreach (string temp in dbdep)
                        {
                            i++;
                            dbdepstr += i.ToString() + ") " + temp + "\r\n";
                        }
                    }

                    if (sfdep.Count > 0)
                    {
                        string sfdepHeader = HelpTranslateString("DependenciesOnlyInSaveFile") ?? "Dependencies only in Save file ({0}) will be Added:";
                        sfdepstr += "\r\n" + String.Format(sfdepHeader, sfdep.Count) + "\r\n";
                        int i = 0;
                        foreach (string temp in sfdep)
                        {
                            i++;
                            sfdepstr += i.ToString() + ") " + temp + "\r\n"; ;
                        }
                    }

                    string[] depDialog = HelpTranslateDialog("DependenciesConflict");
                    string depCaption = String.IsNullOrEmpty(depDialog[0]) ? "Dependencies conflict" : depDialog[0];
                    string depTextTemplate = String.IsNullOrEmpty(depDialog[1]) ? "Save file and Database has different Dependencies due to installed\\deleted mods\\dlc's.{0}This may result in wrong path and cargo data.{0}{0}Do you want to Proceed and Update Dependencies?{0}{0}{1}{0}{2}" : depDialog[1];
                    string depText = String.Format(depTextTemplate, Environment.NewLine, dbdepstr, sfdepstr);

                    DialogResult r = UpdateStatusBarMessage.ShowMessageBox(this, depText, depCaption,
                        MessageBoxButtons.YesNo);

                    if (r == DialogResult.Yes)
                    {
                        InsertDataIntoDatabase("Dependencies");
                        InfoDepContinue = true;
                    }
                    else
                    {
                        InfoDepContinue = false;
                    }
                }
                else
                {
                    InfoDepContinue = true;
                }
            }

            if (!InfoDepContinue)
                return;

            LoadCachedExternalCargoData("def");

            if (MainSaveFileInfoData.Dependencies.Count > 0)
                foreach (Dependency tDepend in MainSaveFileInfoData.Dependencies)
                {
                    LoadCachedExternalCargoData(tDepend.DepLoadID);
                }

            if (MainSaveFileInfoData.Version == 0)
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_save_version_not_detected");
        }

        public string GetCustomSaveFilename(string _tempSaveFilePath)
        {
            string chunkOfline;

            string tempSiiInfoPath = _tempSaveFilePath + @"\info.sii";
            string[] tempFile = null;

            if (!File.Exists(tempSiiInfoPath))
            {
                IO_Utilities.LogWriter("File does not exist in " + tempSiiInfoPath);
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
                        tempFile = NewDecodeFile(tempSiiInfoPath, false);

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
                    IO_Utilities.LogWriter("Could not read: " + tempSiiInfoPath);
                }

                if ((tempFile == null) || (tempFile[0] != "SiiNunit"))
                {
                    IO_Utilities.LogWriter("Wrongly decoded Info file or wrong file format");
                    UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_file_not_decoded");
                }
                else if (tempFile != null)
                {
                    for (int line = 0; line < tempFile.Length; line++)
                    {
                        if (tempFile[line].StartsWith(" name:"))
                        {
                            chunkOfline = tempFile[line];
                            string CustomName = chunkOfline.Split(new char[] { ' ' }, 3)[2];

                            if (CustomName.StartsWith("\""))
                            {
                                CustomName = CustomName.Substring(1, CustomName.Length - 2);
                            }

                            return CustomName;
                        }
                    }
                }
            }
            return "<!>Error<!>";
        }

        private void PrepareUserColors()
        {
            if (MainSaveFileInfoData.Version < 49)
                return;

            int setcount = SiiNunitData.Economy.user_colors.Count() / 4;

            for (int i = 0; i < setcount; i++)
            {
                if (SiiNunitData.Economy.user_colors[4 * i].color.A == 0)
                {
                    for (int j = 1; j < 4; j++)
                    {
                        SiiNunitData.Economy.user_colors[4 * i + j] = new Save.DataFormat.SCS_Color(0, 0, 0, 0);
                    }
                    continue;
                }
            }

            RemoveUserColorUnused4slot();
        }

        private void PrepareCitiesInitial()
        {
            string[] chunks;

            foreach (string company in SiiNunitData.Economy.companies)
            {
                chunks = company.Split(new char[] { '.' });

                string cityname = chunks[3], companyname = chunks[2];

                if (cityname == null)
                    continue;

                // x_village 是卡车世界圣诞节活动地图的城市，不属于常驻城市列表。
                // 只跳过 CitiesList 登记；对应公司仍会加入 CompaniesList。
                // 这里不修改存档中的 economy.companies 原始记录。
                if (IsEventMapCity(cityname))
                {
                    CompaniesList.Add(companyname);
                    continue;
                }

                if (CitiesList.Where(x => x.CityName == cityname).Count() == 0)
                {
                    CitiesList.Add(new City(cityname));
                }

                CompaniesList.Add(companyname);

                foreach (City tempcity in CitiesList.FindAll(x => x.CityName == cityname))
                {
                    tempcity.AddCompany(companyname);

                    Save.Items.Company tempcompany = (Save.Items.Company)SiiNunitData.SiiNitems[company];

                    tempcity.UpdateCompanyJobOffersCount(companyname, tempcompany.job_offer.Count);

                    tempcity.UpdateCompanyCargoSeeds(companyname, tempcompany.cargo_offer_seeds.ToArray());
                }
            }
        }

        private void PrepareGaragesInitial()
        {
            foreach (string garage in SiiNunitData.Economy.garages)
            {
                string garageName = garage.Split(new char[] { '.' })[1];

                Save.Items.Garage tmpSiiNGarage = SiiNunitData.SiiNitems[garage];

                GaragesList.Add(new Garages(garageName, tmpSiiNGarage.status));

                Garages tempGarage = GaragesList.Find(x => x.GarageName == garageName);

                tempGarage.Vehicles.AddRange(tmpSiiNGarage.vehicles);
                tempGarage.Drivers.AddRange(tmpSiiNGarage.drivers);
                tempGarage.Trailers.AddRange(tmpSiiNGarage.trailers);
            }
        }

        /// <summary>
        /// 城市列表排除活动地图城市（x_village）：按内部 ID 判断，只影响工具列表，不改写存档记录。
        /// </summary>
        private static readonly HashSet<string> EventMapCities = new HashSet<string>(StringComparer.Ordinal)
        {
            "x_village" // 卡车世界圣诞节活动地图城市，不属于常驻地图。
        };

        private static bool IsEventMapCity(string cityName)
        {
            return !string.IsNullOrEmpty(cityName) && EventMapCities.Contains(cityName);
        }

        private void PrepareVisitedCitiesInitial()
        {
            int cityid = 0;
            foreach (string city in SiiNunitData.Economy.visited_cities)
            {
                // 不把活动地图城市载入可编辑的已访问城市列表。
                // 仍递增 cityid，以保持其他城市与 visited_cities_count 的对应关系。
                // SiiNunitData 中的原始城市及访问次数均不在这里修改。
                if (IsEventMapCity(city))
                {
                    cityid++;
                    continue;
                }

                VisitedCities.Add(new VisitedCity(city, SiiNunitData.Economy.visited_cities_count[cityid], true));
                cityid++;
            }
        }

        private void PreparePlayerDictionariesInitial()
        {
            foreach (string trck in SiiNunitData.Player.trucks)
            {
                UserTruckDictionary.Add(trck, new UserCompanyTruckData());

                UserTruckDictionary[trck].TruckMainData = SiiNunitData.SiiNitems[trck];
            }

            // 客车模式：已拥有车辆在 player.buses 中，无车库和司机分配，仍写入同一车辆字典。
            foreach (string bus in SiiNunitData.Player.buses)
            {
                if (string.IsNullOrEmpty(bus) || bus == "null" || UserTruckDictionary.ContainsKey(bus))
                    continue;

                Vehicle busVehicle = null;

                try
                {
                    busVehicle = SiiNunitData.SiiNitems[bus] as Vehicle;
                }
                catch
                {
                    busVehicle = null;
                }

                if (busVehicle == null)
                    continue;

                UserTruckDictionary.Add(bus, new UserCompanyTruckData());
                UserTruckDictionary[bus].TruckMainData = busVehicle;
            }

            // Quick job bus ([快]): belongs to the running job, not to the player.
            if (IsBusSave())
            {
                string jobBus = GetCurrentBusJobVehicleRef();

                if (IsRealRef(jobBus) && !UserTruckDictionary.ContainsKey(jobBus))
                {
                    Vehicle jobBusVehicle = null;

                    try
                    {
                        jobBusVehicle = SiiNunitData.SiiNitems[jobBus] as Vehicle;
                    }
                    catch
                    {
                        jobBusVehicle = null;
                    }

                    if (jobBusVehicle != null)
                    {
                        UserTruckDictionary.Add(jobBus, new UserCompanyTruckData());
                        UserTruckDictionary[jobBus].TruckMainData = jobBusVehicle;
                        UserTruckDictionary[jobBus].Users = false;
                    }
                }
            }

            // 小车模式：列出已拥有小车和当前任务借车。
            if (IsCarMode)
            {
                try
                {
                    if (SiiNunitData.Player.cars != null)
                        foreach (string car in SiiNunitData.Player.cars)
                        {
                            if (!IsRealRef(car) || UserTruckDictionary.ContainsKey(car))
                                continue;

                            Vehicle carVehicle = SiiNunitData.SiiNitems[car] as Vehicle;

                            if (carVehicle == null)
                                continue;

                            UserTruckDictionary.Add(car, new UserCompanyTruckData());
                            UserTruckDictionary[car].TruckMainData = carVehicle;
                        }
                }
                catch
                { }

                string jobCar = GetCurrentCarJobVehicleRef();

                if (IsRealRef(jobCar) && !UserTruckDictionary.ContainsKey(jobCar))
                {
                    Vehicle jobCarVehicle = null;

                    try
                    {
                        jobCarVehicle = SiiNunitData.SiiNitems[jobCar] as Vehicle;
                    }
                    catch
                    {
                        jobCarVehicle = null;
                    }

                    if (jobCarVehicle != null)
                    {
                        UserTruckDictionary.Add(jobCar, new UserCompanyTruckData());
                        UserTruckDictionary[jobCar].TruckMainData = jobCarVehicle;
                        UserTruckDictionary[jobCar].Users = false;
                    }
                }
            }

            foreach (string trlr in SiiNunitData.Player.trailers)
            {
                UserTrailerDictionary.Add(trlr, new UserCompanyTrailerData());
                UserTrailerDictionary[trlr].TrailerMainData = SiiNunitData.SiiNitems[trlr];
            }

            foreach (string trlrDef in SiiNunitData.Player.trailer_defs)
            {
                UserTrailerDefDictionary.Add(trlrDef, SiiNunitData.SiiNitems[trlrDef]);
            }

            if (SiiNunitData.Player_Job != null)
            {
                string jobtrck = SiiNunitData.Player_Job.company_truck;
                if (jobtrck != "null")
                {
                    UserTruckDictionary.Add(jobtrck, new UserCompanyTruckData());
                    UserTruckDictionary[jobtrck].TruckMainData = SiiNunitData.SiiNitems[jobtrck];
                    UserTruckDictionary[jobtrck].Users = false;
                }

                string jobtrlr = SiiNunitData.Player_Job.company_trailer;
                if (jobtrlr != "null")
                {
                    UserTrailerDictionary.Add(jobtrlr, new UserCompanyTrailerData());
                    UserTrailerDictionary[jobtrlr].TrailerMainData = SiiNunitData.SiiNitems[jobtrlr];
                    UserTrailerDictionary[jobtrlr].Users = false;
                }
            }

            for(int i = 0; i < SiiNunitData.Player.drivers.Count; i++)
            {
                UserCompanyDriverData DrData = new UserCompanyDriverData();
                string drvr = SiiNunitData.Player.drivers[i];

                if (i == 0)
                {
                    Save.Items.Player dr = (Save.Items.Player)SiiNunitData.Player;

                    DrData.AssignedTruck = dr.assigned_truck;
                    DrData.AssignedTrailer = dr.assigned_trailer;
                }
                else
                {
                    Save.Items.Driver_AI dr = (Save.Items.Driver_AI)SiiNunitData.SiiNitems[drvr];

                    DrData.AssignedTruck = dr.assigned_truck;
                    DrData.AssignedTrailer = dr.assigned_trailer;
                }

                UserDriverDictionary.Add(drvr, DrData);
            }
        }

        private void PrepareGPSInitial()
        {
            foreach (string entry in SiiNunitData.Economy.stored_online_gps_behind_waypoints)
            {
                GPSbehindOnline.Add(entry, new List<string>());
            }

            foreach (string entry in SiiNunitData.Economy.stored_online_gps_ahead_waypoints)
            {
                GPSaheadOnline.Add(entry, new List<string>());
            }

            foreach (string entry in SiiNunitData.Economy.stored_gps_behind_waypoints)
            {
                GPSbehind.Add(entry, new List<string>());
            }

            foreach (string entry in SiiNunitData.Economy.stored_gps_ahead_waypoints)
            {
                GPSahead.Add(entry, new List<string>());
            }
            foreach (string entry in SiiNunitData.Economy.stored_gps_avoid_waypoints)
            {
                GPSAvoid.Add(entry, new List<string>());
            }
        }

        private void PrepareVisitedCitiesWrite()
        {
            foreach (City city in CitiesList)
            {
                // 不根据工具中的城市列表创建或更新活动城市的访问记录。
                // 存档中是否已有该城市，由游戏存档自身决定。
                if (IsEventMapCity(city.CityName))
                    continue;

                VisitedCity temp = VisitedCities.Find(x => x.Name == city.CityName);

                if (temp != null)
                {
                    if (!city.Visited)
                        VisitedCities[VisitedCities.IndexOf(temp)].VisitCount = 0;
                }
                else
                {
                    if (city.Visited)
                        VisitedCities.Add(new VisitedCity(city.CityName, 1, true));
                    else
                        VisitedCities.Add(new VisitedCity(city.CityName, 0, false));
                }
            }

            foreach (VisitedCity vc in VisitedCities)
            {
                // 即使活动城市出现在中间列表，也不对其存档条目执行增删操作。
                // 本规则不修改该城市在存档中的访问次数。
                if (IsEventMapCity(vc.Name))
                    continue;

                if (vc.Visited)
                {
                    if (!SiiNunitData.Economy.visited_cities.Contains(vc.Name))
                    {
                        SiiNunitData.Economy.visited_cities.Add(vc.Name);
                        SiiNunitData.Economy.visited_cities_count.Add(vc.VisitCount);
                    }
                }
                else
                {
                    if (SiiNunitData.Economy.visited_cities.Contains(vc.Name))
                    {
                        int idx = SiiNunitData.Economy.visited_cities.IndexOf(vc.Name);

                        SiiNunitData.Economy.visited_cities.RemoveAt(idx);
                        SiiNunitData.Economy.visited_cities_count.RemoveAt(idx);
                    }
                }
            }

        }

        private void PrepareCargoTrailerDefsVariantsLists()
        {
            foreach (string company in SiiNunitData.Economy.companies)
            {
                Save.Items.Company tmpCompany = SiiNunitData.SiiNitems[company];

                int cargotype = 0; SaveNumber units_count = 0;
                string cargo = "", trailervariant = "", trailerdefinition = "", company_truck = "";

                foreach (string job_offer in tmpCompany.job_offer)
                {
                    Save.Items.Job_offer_Data tmpJob_offer_Data = SiiNunitData.SiiNitems[job_offer];

                    if (tmpJob_offer_Data.cargo == "null")
                        continue;

                    company_truck = tmpJob_offer_Data.company_truck;

                    cargo = tmpJob_offer_Data.cargo.Split(new char[] { '.' })[1];
                    trailervariant = tmpJob_offer_Data.trailer_variant;
                    trailerdefinition = tmpJob_offer_Data.trailer_definition;

                    units_count = tmpJob_offer_Data.units_count;


                    cargotype = 0;


                    if (company_truck.Contains("\"heavy"))
                    {
                        cargotype = 1;
                    }
                    else if (company_truck.Contains("\"double"))
                    {
                        cargotype = 2;
                    }


                    CompanyTruckList.Add(new CompanyTruck(company_truck, cargotype));


                    if (!TrailerVariants.Contains(trailervariant))
                        TrailerVariants.Add(trailervariant);



                    Cargo tempCargo = CargoesList.Find(x => x.CargoName == cargo);

                    if (tempCargo == null)
                    {
                        CargoesList.Add(new Cargo(cargo, cargotype, trailerdefinition, units_count));
                    }
                    else
                    {
                        List<TrailerDefinition> tmpTDlist = tempCargo.TrailerDefList;

                        if (!tmpTDlist.Exists(x => x.DefName == trailerdefinition && x.CargoType == cargotype))
                        {
                            tmpTDlist.Add(new TrailerDefinition(trailerdefinition, cargotype, units_count));
                        }
                        else
                        {
                            TrailerDefinition tmpTDitem = tmpTDlist.Find(x => x.DefName == trailerdefinition && x.CargoType == cargotype);

                            if (!tmpTDitem.CargoLoadVariants.Exists(x => x.UnitsCount == units_count)) 
                            {
                                tmpTDitem.CargoLoadVariants.Add(new CargoLoadVariants(units_count));
                            }
                        }
                    }

                    if (!TrailerDefinitionVariants.ContainsKey(trailerdefinition))
                    {
                        List<string> tmp = new List<string> { trailervariant };
                        TrailerDefinitionVariants.Add(trailerdefinition, tmp);
                    }
                    else
                    {
                        if (!TrailerDefinitionVariants[trailerdefinition].Contains(trailervariant))
                        {
                            TrailerDefinitionVariants[trailerdefinition].Add(trailervariant);
                        }
                    }
                }
            }
        }

        private void PrepareDBdata()
        {
            // 数据库不可用时整段跳过：参考数据（城市/公司/货物/车辆）退回「仅存档内数据」。
            if (!HasDatabase)
                return;

            GetDataFromDatabase("CargoesTable");
            GetDataFromDatabase("CitysTable");
            GetDataFromDatabase("CompaniesTable");
            GetDataFromDatabase("TrucksTable");

            InsertDataIntoDatabase("CitysTable");
            InsertDataIntoDatabase("CompaniesTable");
            InsertDataIntoDatabase("TrucksTable");
            InsertDataIntoDatabase("TrailerTables");
            
            InsertDataIntoDatabase("CargoesTable");

            InsertDataIntoDatabase("DistancesTable");

            SqlCeEngine DBengine = new SqlCeEngine(DBconnection.ConnectionString);
            DBengine.Shrink();
        }

        private void PrepareGarages()
        {
            List<string> extraTrailers = new List<string>();

            if (extraVehicles == null) extraVehicles = new List<string>();
            if (extraDrivers == null) extraDrivers = new List<string>();

            foreach (Garages tempGarage in GaragesList)
            {
                int capacity = 0;

                switch (tempGarage.GarageStatus.ClampToInt32())
                {
                    case 2:
                        {
                            capacity = 3;
                            break;
                        }
                    case 3:
                        {
                            capacity = 5;
                            break;
                        }
                    case 6:
                        {
                            capacity = 1;
                            break;
                        }
                }

                if (capacity == 0)
                {
                    extraVehicles.AddRange(tempGarage.Vehicles);
                    extraDrivers.AddRange(tempGarage.Drivers);
                    extraTrailers.AddRange(tempGarage.Trailers);

                    tempGarage.Vehicles.Clear();
                    tempGarage.Drivers.Clear();
                    tempGarage.Trailers.Clear();
                }
                else
                {
                    int cur = tempGarage.Vehicles.Count;
                    int driversToMove = tempGarage.Drivers.Count > capacity ? tempGarage.Drivers.Count - capacity : 0;

                    if (capacity < cur)
                    {
                        extraVehicles.AddRange(tempGarage.Vehicles.GetRange(capacity, cur - capacity));
                        tempGarage.Vehicles.RemoveRange(capacity, cur - capacity);

                        if (driversToMove > 0)
                        {
                            extraDrivers.AddRange(tempGarage.Drivers.GetRange(capacity, driversToMove));
                            tempGarage.Drivers.RemoveRange(capacity, driversToMove);
                        }
                    }
                    else
                    {
                        if (capacity > cur)
                        {
                            string rstr = null;
                            tempGarage.Vehicles.AddRange(Enumerable.Repeat(rstr, capacity - cur));
                        }

                        if (driversToMove > 0)
                        {
                            extraDrivers.AddRange(tempGarage.Drivers.GetRange(capacity, driversToMove));
                            tempGarage.Drivers.RemoveRange(capacity, driversToMove);
                        }
                        else if (capacity > tempGarage.Drivers.Count)
                        {
                            string rstr = null;
                            tempGarage.Drivers.AddRange(Enumerable.Repeat(rstr, capacity - tempGarage.Drivers.Count));
                        }
                    }
                }
            }

            if (extraTrailers.Count > 0)
            {
                int hqIndex = GaragesList.FindIndex(x => x.GarageName == SiiNunitData.Player.hq_city);
                if (hqIndex >= 0)
                    GaragesList[hqIndex].Trailers.AddRange(extraTrailers);
                extraTrailers.Clear();
            }

            //Remove paired empty records; limit to the shorter list because
            //vehicle and driver counts can differ.
            int iV = Math.Min(extraVehicles.Count, extraDrivers.Count);

            for (int i = iV - 1; i >= 0; i--)
            {
                if (extraVehicles[i] == extraDrivers[i])
                {
                    extraVehicles.RemoveAt(i);
                    extraDrivers.RemoveAt(i);
                }
            }

            if (extraDrivers.Count > 0 &&
                SiiNunitData.Player.drivers != null &&
                SiiNunitData.Player.drivers.Count > 0)
            {
                string unallocatedDriver = SiiNunitData.Player.drivers[0];

                if (extraDrivers.Contains(unallocatedDriver))
                {
                    Garages tmpG = new Garages(SiiNunitData.Player.hq_city);

                    int hqIdx = GaragesList.IndexOf(tmpG);
                    if (hqIdx < 0)
                        hqIdx = GaragesList.FindIndex(x => x.GarageName == SiiNunitData.Player.hq_city);
                    if (hqIdx < 0)
                        return;

                    int sIdx = 0;

                    int DrvIdx, VhcIdx;

                    while (true)
                    {
                        DrvIdx = GaragesList[hqIdx].Drivers.FindIndex(sIdx, x => x == null);
                        VhcIdx = GaragesList[hqIdx].Vehicles.FindIndex(sIdx, x => x == null);

                        if (DrvIdx > -1 && VhcIdx > -1)
                        {
                            if (DrvIdx == VhcIdx)
                            {
                                break;
                            }
                            else
                            {
                                if (DrvIdx > VhcIdx)
                                    sIdx = DrvIdx;
                                else
                                    sIdx = VhcIdx;
                            }
                        }
                        else
                        {
                            DrvIdx = 0;
                            break;
                        }
                    }

                    if (DrvIdx >= 0 &&
                        DrvIdx < GaragesList[hqIdx].Drivers.Count &&
                        DrvIdx < GaragesList[hqIdx].Vehicles.Count)
                    {
                        extraDrivers.Add(GaragesList[hqIdx].Drivers[DrvIdx]);
                        extraVehicles.Add(GaragesList[hqIdx].Vehicles[DrvIdx]);

                        int tmpIdx = extraDrivers.IndexOf(unallocatedDriver);

                        if (tmpIdx >= 0)
                        {
                            GaragesList[hqIdx].Drivers[DrvIdx] = extraDrivers[tmpIdx];
                            GaragesList[hqIdx].Vehicles[DrvIdx] = tmpIdx < extraVehicles.Count ? extraVehicles[tmpIdx] : null;

                            extraDrivers.RemoveAt(tmpIdx);
                            if (tmpIdx < extraVehicles.Count)
                                extraVehicles.RemoveAt(tmpIdx);
                        }
                    }
                }
            }
        }

        private void PrepareGaragesWrite()
        {
            foreach (string grg in SiiNunitData.Economy.garages)
            {
                Save.Items.Garage siiGarage = SiiNunitData.SiiNitems[grg];
                Garages prgrGarage = GaragesList.Find(x => x.GarageName == grg.Split(new char[] { '.' })[1]);

                siiGarage.drivers = prgrGarage.Drivers;
                siiGarage.vehicles = prgrGarage.Vehicles;
                siiGarage.trailers = prgrGarage.Trailers;
                siiGarage.status = prgrGarage.GarageStatus;
            }
        }

        private void PrepareCompaniesJobWrite()
        {
            if (AddedJobsDictionary == null || AddedJobsDictionary.Count == 0)
                return;

            Save.Jobs.TruckJobService truckJobs = new Save.Jobs.TruckJobService(SiiNunitData);

            foreach (KeyValuePair<string, List<JobAdded>> cmp in AddedJobsDictionary)
            {
                Save.Items.Company siiCompany = SiiNunitData.SiiNitems[cmp.Key];

                for (int i = 0; i < cmp.Value.Count; i++)
                {
                    JobAdded job = cmp.Value.ElementAt(i);

                    // company.job_offer can have fewer slots than planned jobs (1.62 saves hold companies
                    // with 0 or 1 slot), so grow the list instead of indexing blindly.
                    string jobId = null;

                    if (i < siiCompany.job_offer.Count)
                    {
                        string existing = siiCompany.job_offer[i];

                        if (!string.IsNullOrEmpty(existing) && existing != "null" &&
                            SiiNunitData.SiiNitems.ContainsKey(existing))
                            jobId = existing;
                    }

                    if (jobId == null)
                    {
                        bool created;
                        jobId = truckJobs.EnsureSlot(cmp.Key, out created);

                        if (string.IsNullOrEmpty(jobId))
                        {
                            IO_Utilities.ErrorLogWriter("Freight market | no free slot for " + cmp.Key +
                                                        " - job " + (i + 1) + " of " + cmp.Value.Count + " skipped");
                            continue;
                        }

                        if (created)
                            IO_Utilities.LogWriter("Freight market | new job_offer_data block " + jobId +
                                                   " added to " + cmp.Key);
                    }

                    Save.Items.Job_offer_Data siiJob = SiiNunitData.SiiNitems[jobId] as Save.Items.Job_offer_Data;

                    if (siiJob == null)
                    {
                        IO_Utilities.ErrorLogWriter("Freight market | slot " + jobId + " of " + cmp.Key +
                                                    " is not a job_offer_data block - job skipped");
                        continue;
                    }

                    siiJob.target = "\"" + job.DestinationCompany + "." + job.DestinationCity + "\"";
                    siiJob.expiration_time = job.ExpirationTime;
                    siiJob.urgency = job.Urgency;
                    siiJob.shortest_distance_km = job.Distance;
                    siiJob.ferry_time = job.Ferrytime;
                    siiJob.ferry_price = job.Ferryprice;
                    siiJob.cargo = "cargo." + job.Cargo;
                    siiJob.company_truck = job.CompanyTruck;
                    siiJob.trailer_variant = job.TrailerVariant;
                    siiJob.trailer_definition = job.TrailerDefinition;
                    siiJob.units_count = job.UnitsCount;
                }
            }
        }

        private void PrepareDriversTrucksWrite()
        {
            extraDrivers.RemoveAll(x => x == null);

            foreach (string tmp in extraDrivers)
            {
                if (tmp != null)
                {
                    int idx = 0;

                    idx = SiiNunitData.Player.drivers.IndexOf(tmp);

                    SiiNunitData.Economy.driver_pool.Add(tmp);

                    SiiNunitData.Player.drivers.RemoveAt(idx);
                    SiiNunitData.Player.driver_readiness_timer.RemoveAt(idx);
                    SiiNunitData.Player.driver_quit_warned.RemoveAt(idx);

                    ((Save.Items.Driver_AI)SiiNunitData.SiiNitems[tmp]).SetForDriverPool();
                }
            }

            extraVehicles.RemoveAll(x => x == null);

            foreach (string tmp in extraVehicles)
            {
                int idx = 0;

                idx = SiiNunitData.Player.trucks.IndexOf(tmp);

                SiiNunitData.NamelessIgnoreList.Add(tmp);
                SiiNunitData.Player.trucks.RemoveAt(idx);

                SiiNunitData.NamelessIgnoreList.Add(SiiNunitData.Player.truck_profit_logs[idx]);
                SiiNunitData.Player.truck_profit_logs.RemoveAt(idx);

            }

            //Check hired drivers
            foreach (string grgNameless in SiiNunitData.Economy.garages)
            {
                Save.Items.Garage grg = SiiNunitData.SiiNitems[grgNameless];

                foreach (string drvrNameless in grg.drivers)
                {
                    if (drvrNameless != null && drvrNameless != SiiNunitData.Player.drivers[0])
                    {
                        string grgName = grgNameless.Split('.')[1];
                        Driver_AI drvr = SiiNunitData.SiiNitems[drvrNameless];

                        if (String.IsNullOrEmpty(drvr.hometown.Value))
                        {
                            drvr.hometown = grgName;
                            drvr.current_city = grgName;
                            drvr.training_policy = 1;

                            Economy_event ecEvent = new Economy_event(SiiNunitData.Economy.game_time, drvrNameless, 3);

                            string spareNameless = GetSpareNameless();

                            SiiNunitData.Economy_event_Queue.data.Add(spareNameless);
                            SiiNunitData.SiiNitems.Add(spareNameless, ecEvent);
                        }
                        else
                        {
                            drvr.hometown = grgName;
                        }
                    }
                }
            }
        }

        //Sort events by time
        private void PrepareEvents()
        {
            Dictionary<string, Economy_event> timeList = new Dictionary<string, Economy_event>();

            foreach (string ecEventLink in SiiNunitData.Economy_event_Queue.data)
            {
                Economy_event ecEvent = ((Economy_event)SiiNunitData.SiiNitems[ecEventLink]);
                string cmpLink = ecEvent.unit_link;

                if (AddedJobsDictionary.ContainsKey(cmpLink))
                {
                    if (ecEvent.param < AddedJobsDictionary[cmpLink].Count)
                    {
                        ecEvent.time = AddedJobsDictionary[cmpLink].ElementAt(ecEvent.param.ClampToInt32()).ExpirationTime;
                    }
                }

                timeList.Add(ecEventLink, ecEvent);
            }

            //Sort by time
            var sortedDict = from entry in timeList orderby entry.Value.time ascending select entry;

            List<string> newQueue = new List<string>();
            newQueue.AddRange(sortedDict.Select(x => x.Key));

            SiiNunitData.Economy_event_Queue.data = newQueue;
            
        }

        //Create DB
        private void CreateDatabase(string fileName)
        {
            if (!HasDatabase)
                return;

            string connectionString;

            if(!Directory.Exists("dbs"))
            {
                Directory.CreateDirectory("dbs");
            }

            if (!File.Exists(fileName))
            {
                //Create
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "message_database_missing_creating_db");

                connectionString = string.Format("DataSource ='{0}';", fileName);

                SqlCeEngine Engine = new SqlCeEngine(connectionString);

                Engine.CreateDatabase();

                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_database_created");

                CreateDatabaseStructure();
            }
            else
            {
                //Update
                UpdateDatabaseVersion();
            }
        }
        //Create DB structure
        private void CreateDatabaseStructure()
        {
            if (!HasDatabase)
                return;

            UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "message_database_missing_creating_db_structure");

            string sql = "", DBVersion = "";

            DBVersion = "0.3.6.0";

            string[] splitDBver = DBVersion.Split(new char[] { '.' });

            sql += "CREATE TABLE DatabaseDetails (ID_DBline INT IDENTITY(1,1) PRIMARY KEY, GameName NVARCHAR(8) NOT NULL, SaveVersion INT NOT NULL, ProfileName NVARCHAR(128) NOT NULL, " +
                "V1 numeric(4,0) NOT NULL, V2 numeric(4,0) NOT NULL, V3 numeric(4,0) NOT NULL, V4 numeric(4,0) NOT NULL, ReadableName NVARCHAR(30) NOT NULL);";
            sql += "INSERT INTO [DatabaseDetails] (GameName, SaveVersion, ProfileName, V1, V2, V3, V4, ReadableName) VALUES ('" + GameType + "', 0, '" + Globals.SelectedProfile + "','" +
                splitDBver[0] + "','" + splitDBver[1] + "','" + splitDBver[2] + "','" + splitDBver[3] + "','" + Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile) + "');";
            sql += "CREATE TABLE Dependencies (ID_dep INT IDENTITY(1,1) PRIMARY KEY, Dependency NVARCHAR(256) NOT NULL);";
            sql += "CREATE TABLE CitysTable (ID_city INT IDENTITY(1,1) PRIMARY KEY, CityName NVARCHAR(32) NOT NULL);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [CitysTable] ([CityName]);";
            sql += "CREATE TABLE CompaniesTable (ID_company INT IDENTITY(1,1) PRIMARY KEY, CompanyName NVARCHAR(32) NOT NULL);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [CompaniesTable] ([CompanyName]);";
            sql += "CREATE TABLE CargoesTable (ID_cargo INT IDENTITY(1,1) PRIMARY KEY, CargoName NVARCHAR(32) NOT NULL);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [CargoesTable] ([CargoName]);";
            sql += "CREATE TABLE TrailerDefinitionTable (ID_trailerD INT IDENTITY(1,1) PRIMARY KEY, TrailerDefinitionName NVARCHAR(64) NOT NULL);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [TrailerDefinitionTable] ([TrailerDefinitionName]);";
            sql += "CREATE TABLE CargoesToTrailerDefinitionTable (ID_trailerCtD INT IDENTITY(1,1) PRIMARY KEY, CargoID INT NOT NULL, TrailerDefinitionID INT NOT NULL, CargoType INT NOT NULL);";
            sql += "ALTER TABLE CargoesToTrailerDefinitionTable ADD FOREIGN KEY(CargoID) REFERENCES CargoesTable(ID_cargo);";
            sql += "ALTER TABLE CargoesToTrailerDefinitionTable ADD FOREIGN KEY(TrailerDefinitionID) REFERENCES TrailerDefinitionTable(ID_trailerD);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [CargoesToTrailerDefinitionTable] ([CargoID],[TrailerDefinitionID],[CargoType]);";

            sql += "CREATE TABLE tempBulkCargoesToTrailerDefinitionTable (ID INT IDENTITY(1,1) PRIMARY KEY, CargoName NVARCHAR(32) NOT NULL, TrailerDefinitionName NVARCHAR(64) NOT NULL, CargoType INT NOT NULL);";

            sql += "CREATE TABLE tempCargoesToTrailerDefinitionTable (ID INT IDENTITY(1,1) PRIMARY KEY, CargoID INT NOT NULL, TrailerDefinitionID INT NOT NULL, CargoType INT NOT NULL);";
            sql += "CREATE TABLE TrailerVariantTable (ID_trailerV INT IDENTITY(1,1) PRIMARY KEY, TrailerVariantName NVARCHAR(64) NOT NULL);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [TrailerVariantTable] ([TrailerVariantName]);";
            sql += "CREATE TABLE TrailerDefinitionToTrailerVariantTable (ID_trailerDtV INT IDENTITY(1,1) PRIMARY KEY, TrailerDefinitionID INT NOT NULL, TrailerVariantID INT NOT NULL);";
            sql += "ALTER TABLE TrailerDefinitionToTrailerVariantTable ADD FOREIGN KEY(TrailerDefinitionID) REFERENCES TrailerDefinitionTable(ID_trailerD);";
            sql += "ALTER TABLE TrailerDefinitionToTrailerVariantTable ADD FOREIGN KEY(TrailerVariantID) REFERENCES TrailerVariantTable(ID_trailerV);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [TrailerDefinitionToTrailerVariantTable] ([TrailerDefinitionID],[TrailerVariantID]);";

            sql += "CREATE TABLE tempBulkTrailerDefinitionVariants (ID_trailerDtV INT IDENTITY(1,1) PRIMARY KEY, TrailerDefinitionName NVARCHAR(64) NOT NULL, TrailerVariantName NVARCHAR(32) NOT NULL);";

            sql += "CREATE TABLE tempTrailerDefinitionVariants (ID_trailerDtV INT IDENTITY(1,1) PRIMARY KEY, TrailerDefinitionID INT NOT NULL, TrailerVariantID INT NOT NULL);";

            sql += "CREATE TABLE TrucksTable (ID_truck INT IDENTITY(1,1) PRIMARY KEY, TruckName NVARCHAR(64) NOT NULL, TruckType TINYINT NOT NULL);";
            sql += "CREATE TABLE CompaniesInCitysTable (ID_CmpnToCt INT IDENTITY(1,1) PRIMARY KEY, CityID INT NOT NULL, CompanyID INT NOT NULL);";
            sql += "ALTER TABLE CompaniesInCitysTable ADD FOREIGN KEY(CityID) REFERENCES CitysTable(ID_city) ON DELETE CASCADE;";
            sql += "ALTER TABLE CompaniesInCitysTable ADD FOREIGN KEY(CompanyID) REFERENCES CompaniesTable(ID_company) ON DELETE CASCADE;";
            sql += "CREATE TABLE CompaniesCargoTable (ID_CmpnCrg INT IDENTITY(1,1) PRIMARY KEY, CompanyID INT NOT NULL, CargoID INT NOT NULL);";
            sql += "ALTER TABLE CompaniesCargoTable ADD FOREIGN KEY(CompanyID) REFERENCES CompaniesTable(ID_company) ON DELETE CASCADE;";
            sql += "ALTER TABLE CompaniesCargoTable ADD FOREIGN KEY(CargoID) REFERENCES CargoesTable(ID_cargo) ON DELETE CASCADE;";
            sql += "CREATE TABLE DistancesTable (ID_Distance INT IDENTITY(1,1) PRIMARY KEY, SourceCityID INT NOT NULL, SourceCompanyID INT NOT NULL, " +
                "DestinationCityID INT NOT NULL, DestinationCompanyID INT NOT NULL, Distance INT NOT NULL, FerryTime INT NOT NULL, FerryPrice INT NOT NULL);";
            sql += "ALTER TABLE DistancesTable ADD FOREIGN KEY(SourceCityID) REFERENCES CitysTable(ID_city);";
            sql += "ALTER TABLE DistancesTable ADD FOREIGN KEY(SourceCompanyID) REFERENCES CompaniesTable(ID_company);";
            sql += "ALTER TABLE DistancesTable ADD FOREIGN KEY(DestinationCityID) REFERENCES CitysTable(ID_city);";
            sql += "ALTER TABLE DistancesTable ADD FOREIGN KEY(DestinationCompanyID) REFERENCES CompaniesTable(ID_company);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq_path] ON [DistancesTable] ([SourceCityID],[SourceCompanyID],[DestinationCityID],[DestinationCompanyID]);";

            sql += "CREATE TABLE tempBulkDistancesTable (ID_Distance INT IDENTITY(1,1) PRIMARY KEY, SourceCity NVARCHAR(32) NOT NULL, SourceCompany NVARCHAR(32) NOT NULL, " +
                "DestinationCity NVARCHAR(32) NOT NULL, DestinationCompany NVARCHAR(32) NOT NULL, Distance INT NOT NULL, FerryTime INT NOT NULL, FerryPrice INT NOT NULL);";

            sql += "CREATE TABLE tempDistancesTable (ID_Distance INT IDENTITY(1,1) PRIMARY KEY, SourceCityID INT NOT NULL, SourceCompanyID INT NOT NULL, " +
                "DestinationCityID INT NOT NULL, DestinationCompanyID INT NOT NULL, Distance INT NOT NULL, FerryTime INT NOT NULL, FerryPrice INT NOT NULL);";


            UpdateDatabase( sql.Split(';') );
        }

        //Update DB version
        private void UpdateDatabaseVersion()
        {
            if (!HasDatabase)
                return;

            string DBVersion = "", commandText = "";
            string DBVersionNew = "", sql = "";

            DBVersionNew = "0.3.6.0";

            //Get DB version
            SqlCeDataReader reader = null;

            if (DBconnection.State == ConnectionState.Closed)
                DBconnection.Open();

            bool oldDBversion = false;

            try
            {
                commandText = "SELECT column_name FROM Information_SCHEMA.columns WHERE table_name = 'DatabaseDetails' AND column_name = 'DBVersion';";
                reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                while (reader.Read())
                {
                    if (reader[0].ToString() == "DBVersion")
                        oldDBversion = true;
                }
            }
            catch { }

            if (oldDBversion)
            {
                try
                {
                    commandText = "SELECT DBVersion FROM [DatabaseDetails];";
                    reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                    while (reader.Read())
                        DBVersion = reader["DBVersion"].ToString();

                }
                catch { }
            }
            else
            {
                try
                {
                    commandText = "SELECT V1, V2, V3, V4 FROM [DatabaseDetails];";
                    reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                    while (reader.Read())
                        DBVersion = reader["V1"].ToString() + "." + reader["V2"].ToString() + "." + reader["V3"].ToString() + "." + reader["V4"].ToString();
                }
                catch { }
            }

            DBconnection.Close();

            switch (DBVersion)
            {
                case "0.1.6":
                    {
                        goto label016;
                    }
                case "0.2.0":
                    {
                        goto label020;
                    }
                case "0.2.6":
                    {
                        goto label026;
                    }
                case "0.2.6.2":
                    {
                        goto label0266;
                    }
                case "0.2.6.6":
                    {
                        goto label0360;
                    }
                case "0.3.6.0":
                    {
                        goto labelskip;
                    }
                default:
                    {
                        return;
                    }
            }

            label016:

            sql = "ALTER TABLE [Dependencies] ALTER COLUMN Dependency NVARCHAR(256) NOT NULL;";
            UpdateDatabase(sql);

            label020:

            sql = "ALTER TABLE [DatabaseDetails] ALTER COLUMN ProfileName NVARCHAR(128) NOT NULL;";
            UpdateDatabase(sql);

            sql = "UPDATE [DatabaseDetails] SET ProfileName = '" + Globals.SelectedProfile + "' " + "WHERE ID_DBline = 1;";
            UpdateDatabase(sql);

            label026:

            UpdateDatabase("DELETE FROM DatabaseDetails WHERE ID_DBline > 1;");

            label0266:

            sql = "ALTER TABLE DatabaseDetails DROP COLUMN DBVersion;";
            UpdateDatabase(sql);

            sql = "ALTER TABLE DatabaseDetails ADD V1 numeric(4,0) NULL, V2 numeric(4,0) NULL, V3 numeric(4,0) NULL, V4 numeric(4,0) NULL, ReadableName NVARCHAR(30) NULL;";
            UpdateDatabase(sql);

            sql = "UPDATE [DatabaseDetails] SET V1 = '0', V2 = '0', V3 = '0', V4 = '0', ReadableName = '" + Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile) + "' WHERE ID_DBline = 1;";
            UpdateDatabase(sql);

            sql = "ALTER TABLE [DatabaseDetails] ALTER COLUMN [V1] numeric(4,0) NOT NULL;";
            sql += "ALTER TABLE [DatabaseDetails] ALTER COLUMN [V2] numeric(4,0) NOT NULL;";
            sql += "ALTER TABLE [DatabaseDetails] ALTER COLUMN [V3] numeric(4,0) NOT NULL;";
            sql += "ALTER TABLE [DatabaseDetails] ALTER COLUMN [V4] numeric(4,0) NOT NULL;";
            sql += "ALTER TABLE [DatabaseDetails] ALTER COLUMN [ReadableName] NVARCHAR(30) NOT NULL;";

            UpdateDatabase(sql.Split(';'));

            label0360:
            sql = "";

            sql += "CREATE TABLE tempBulkCargoesToTrailerDefinitionTable (ID INT IDENTITY(1,1) PRIMARY KEY, CargoName NVARCHAR(32) NOT NULL, TrailerDefinitionName NVARCHAR(64) NOT NULL, CargoType INT NOT NULL);";
            sql += "CREATE TABLE tempCargoesToTrailerDefinitionTable (ID INT IDENTITY(1,1) PRIMARY KEY, CargoID INT NOT NULL, TrailerDefinitionID INT NOT NULL, CargoType INT NOT NULL);";

            sql += "CREATE TABLE tempBulkTrailerDefinitionVariants (ID_trailerDtV INT IDENTITY(1,1) PRIMARY KEY, TrailerDefinitionName NVARCHAR(64) NOT NULL, TrailerVariantName NVARCHAR(32) NOT NULL);";
            sql += "CREATE TABLE tempTrailerDefinitionVariants (ID_trailerDtV INT IDENTITY(1,1) PRIMARY KEY, TrailerDefinitionID INT NOT NULL, TrailerVariantID INT NOT NULL);";
            
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [CitysTable] ([CityName]);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [CompaniesTable] ([CompanyName]);";
            sql += "CREATE UNIQUE INDEX [Idx_Uniq] ON [CargoesTable] ([CargoName]);";
            UpdateDatabase(sql.Split(';'));

            //Set new version
            string[] splitDBver = DBVersionNew.Split(new char[] { '.' });

            sql = "UPDATE [DatabaseDetails] SET V1 = '" + splitDBver[0] + "', V2 = '" + splitDBver[1] + "', V3 = '" + splitDBver[2] + "', V4 = '" + splitDBver[3] + "' WHERE ID_DBline = 1;";
            UpdateDatabase(sql);

            labelskip:;

        }

        //Help function for DB update
        private void UpdateDatabase(string _sql_string)
        {
            if (!HasDatabase)
                return;

            if (DBconnection.State == ConnectionState.Closed)
                DBconnection.Open();
            try
            {
                SqlCeCommand command = DBconnection.CreateCommand();
                command.CommandText = _sql_string;
                command.ExecuteNonQuery();
            }
            catch (SqlCeException sqlexception)
            {
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_sql_exception");
                MessageBox.Show(sqlexception.Message + "\r\n" + _sql_string, "SQL Exception. Update DB", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_exception");
                MessageBox.Show(ex.Message, "Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                DBconnection.Close();
            }
        }

        private void UpdateDatabase(string[] _sql_strings)
        {
            if (!HasDatabase)
                return;

            if (DBconnection.State == ConnectionState.Closed)
                DBconnection.Open();

            SqlCeCommand cmd;

            foreach (string sqlline in _sql_strings)
            {
                if (sqlline != "")
                {
                    cmd = new SqlCeCommand(sqlline, DBconnection);

                    try
                    {
                        cmd.ExecuteNonQuery();
                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_database_created");
                    }
                    catch (SqlCeException sqlexception)
                    {
                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_sql_exception");
                        MessageBox.Show(sqlexception.Message, "SQL Exception. Create DB", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch (Exception ex)
                    {
                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_exception");
                        MessageBox.Show(ex.Message, "Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            DBconnection.Close();
        }
        
        //Load distances from database
        private void GetAllDistancesFromDB()
        {
            RouteList.ClearList(); //Clears existing list in program

            // 数据库不可用时没有可读取的路径数据，保持空列表即可。
            if (!HasDatabase)
                return;

            try
            {

                DBconnection.Open();

                string commandText = "SELECT SourceCity.CityName AS SourceCityName, SourceCompany.CompanyName AS SourceCompanyName, DestinationCity.CityName AS DestinationCityName, " +
                    "DestinationCompany.CompanyName AS DestinationCompanyName, Distance, FerryTime, FerryPrice " +
                    "FROM DistancesTable " +
                    "INNER JOIN CompaniesTable AS DestinationCompany ON DistancesTable.DestinationCompanyID = DestinationCompany.ID_company " +
                    "INNER JOIN CitysTable AS DestinationCity ON DistancesTable.DestinationCityID = DestinationCity.ID_city " +
                    "INNER JOIN CompaniesTable AS SourceCompany ON DistancesTable.SourceCompanyID = SourceCompany.ID_company " +
                    "INNER JOIN CitysTable AS SourceCity ON DistancesTable.SourceCityID = SourceCity.ID_city;";

                SqlCeDataReader reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                while (reader.Read())
                {
                    RouteList.AddRoute(reader["SourceCityName"].ToString(), reader["SourceCompanyName"].ToString(), reader["DestinationCityName"].ToString(), reader["DestinationCompanyName"].ToString(),
                        reader["Distance"].ToString(), reader["FerryTime"].ToString(), reader["FerryPrice"].ToString());
                }

                DBconnection.Close();
            }
            catch (SqlCeException sqlexception)
            {
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_sql_exception");
                MessageBox.Show(sqlexception.Message, "SQL Exception. Load all Distances", MessageBoxButtons.OK, MessageBoxIcon.Error);

                IO_Utilities.LogWriter("Getting Data went wrong");
            }
            catch (Exception ex)
            {
                UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_exception");
                MessageBox.Show(ex.Message, "Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);

                IO_Utilities.LogWriter("Getting Data went wrong");
            }

            IO_Utilities.LogWriter("Loaded " + RouteList.CountItems() + " routes from DataBase");
        }

        //Upload to DB
        private void InsertDataIntoDatabase(string _targetTable)
        {
            if (!HasDatabase)
                return;

            switch (_targetTable)
            {
                case "Dependencies":
                    {
                        if (MainSaveFileInfoData.Dependencies != null && MainSaveFileInfoData.Dependencies.Count() > 0)
                        {
                            string SQLCommandCMD = "";
                            bool first = true;

                            List<string> gameplayDependencies = MainSaveFileInfoData.Dependencies.Where(x => x.RawDepType != "rdlc").Select(x => x.Raw.Value).ToList();

                            List<string> uniqueDependencies = DBDependencies.Except(gameplayDependencies).ToList();

                            if (uniqueDependencies != null && uniqueDependencies.Count() > 0)
                            {
                                SQLCommandCMD += "DELETE FROM [Dependencies] WHERE Dependency IN (";

                                foreach (string tempitem in uniqueDependencies)
                                {
                                    if (!first)
                                    {
                                        SQLCommandCMD += " , ";
                                    }
                                    else
                                    {
                                        first = false;
                                    }

                                    string sqlstr = tempitem;
                                    int apoIndex = 0;

                                    while (true)
                                    {
                                        apoIndex = sqlstr.IndexOf("'", apoIndex);

                                        if (apoIndex > -1)
                                            sqlstr = sqlstr.Insert(apoIndex, "'");
                                        else
                                            break;

                                        apoIndex += 2;
                                    }

                                    SQLCommandCMD += "'" + sqlstr + "'";
                                }
                                SQLCommandCMD += ")";

                                UpdateDatabase(SQLCommandCMD);
                            }

                            uniqueDependencies = gameplayDependencies.Except(DBDependencies).ToList();

                            if (uniqueDependencies != null && uniqueDependencies.Count() > 0)
                            {
                                SQLCommandCMD = "INSERT INTO [Dependencies] (Dependency) ";
                                first = true;

                                foreach (string tempitem in uniqueDependencies)
                                {
                                    if (!first)
                                    {
                                        SQLCommandCMD += " UNION ALL ";
                                    }
                                    else
                                    {
                                        first = false;
                                    }

                                    string sqlstr = tempitem;
                                    int apoIndex = 0;

                                    while (true)
                                    {
                                        apoIndex = sqlstr.IndexOf("'", apoIndex);

                                        if (apoIndex > -1)
                                            sqlstr = sqlstr.Insert(apoIndex, "'");
                                        else
                                            break;

                                        apoIndex += 2;
                                    }

                                    SQLCommandCMD += "SELECT '" + sqlstr + "'";
                                }
                                UpdateDatabase(SQLCommandCMD);
                            }
                        }

                        break;
                    }

                case "TrailerTables":
                    {
                        string SQLCommandCMD = "";
                        bool first = true;

                        SqlCeCommand command = DBconnection.CreateCommand();

                        #region DEFENITION
                        //Get db defs and comapre
                        TrailerDefinitionListDB.Clear();
                        GetDataFromDatabase("TrailerDefinition");

                        List<string> TrailerDefinitionListDiff = new List<string>();

                        List<string> tmpLST = TrailerDefinitionVariants.Select(x => x.Key).ToList();

                        if (TrailerDefinitionListDB.Count() > 0)
                        {
                            TrailerDefinitionListDiff = tmpLST.Except(TrailerDefinitionListDB).ToList();
                            TrailerDefinitionListDB.AddRange(TrailerDefinitionListDiff);
                        }
                        else
                        {
                            TrailerDefinitionListDB.AddRange(tmpLST);
                            TrailerDefinitionListDiff = TrailerDefinitionListDB;
                        }

                        if (TrailerDefinitionListDiff != null && TrailerDefinitionListDiff.Count() > 0)
                        {
                            SQLCommandCMD = "INSERT INTO [TrailerDefinitionTable] (TrailerDefinitionName) ";
                            first = true;

                            foreach (string tempDefVar in TrailerDefinitionListDiff)
                            {
                                if (!first)
                                {
                                    SQLCommandCMD += " UNION ALL ";
                                }
                                else
                                {
                                    first = false;
                                }

                                SQLCommandCMD += "SELECT '" + tempDefVar + "'";
                            }

                            UpdateDatabase(SQLCommandCMD);
                        }
                        #endregion

                        #region VARIANT
                        //Get db vars and comapre

                        TrailerVariantsListDB.Clear();
                        GetDataFromDatabase("TrailerVariants");

                        List<string> TrailerVariantsListDiff = new List<string>();

                        if (TrailerVariantsListDB.Count() > 0)
                        {
                            TrailerVariantsListDiff = TrailerVariants.Except(TrailerVariantsListDB).ToList();
                            TrailerVariantsListDB.AddRange(TrailerVariantsListDiff);
                        }
                        else
                        {
                            TrailerVariantsListDB.AddRange(TrailerVariants);
                            TrailerVariantsListDiff = TrailerVariantsListDB;
                        }


                        if (TrailerVariantsListDiff != null && TrailerVariantsListDiff.Count() > 0)
                        {
                            SQLCommandCMD = "INSERT INTO [TrailerVariantTable] (TrailerVariantName) ";
                            first = true;

                            foreach (string tempVar in TrailerVariantsListDiff)
                            {
                                if (!first)
                                {
                                    SQLCommandCMD += " UNION ALL ";
                                }
                                else
                                {
                                    first = false;
                                }

                                SQLCommandCMD += "SELECT '" + tempVar + "'";
                            }

                            UpdateDatabase(SQLCommandCMD);
                        }
                        #endregion

                        #region DEFENITION to VARIANT

                        // Create tmpTable
                        DataTable tmpTable = new DataTable();

                        tmpTable.Columns.Add("TrailerDefinitionName", typeof(string));
                        tmpTable.Columns.Add("TrailerVariantName", typeof(string));


                        GetDataFromDatabase("TrailerDefinitionVariants");

                        // Populate
                        foreach (KeyValuePair<string, List<string>> tempDefVar in TrailerDefinitionVariants)
                        {
                            string _definition = tempDefVar.Key;

                            List<string> newVariants = new List<string>();

                            if (TrailerDefinitionVariantsDB.ContainsKey(_definition))
                            {
                                newVariants = TrailerDefinitionVariants[_definition].Except(TrailerDefinitionVariantsDB[_definition]).ToList();
                            }
                            else
                            {
                                newVariants = TrailerDefinitionVariants[_definition];
                            }

                            if (newVariants.Count() > 0)
                            {
                                for (int i = 0; i < newVariants.Count(); i++)
                                    tmpTable.Rows.Add(_definition, newVariants[i]);
                            }
                        }

                        // Bulk upload

                        using (SqlCeBulkCopy bc = new SqlCeBulkCopy(DBconnection))
                        {
                            bc.DestinationTableName = "tempBulkTrailerDefinitionVariants";
                            bc.WriteToServer(tmpTable);
                        }

                        DBconnection.Close();
                        tmpTable.Clear();

                        // Select distinct records

                        UpdateDatabase("INSERT INTO tempTrailerDefinitionVariants (TrailerDefinitionID, TrailerVariantID) " +
                                        "SELECT DISTINCT TrailerDefinitionTable.ID_trailerD AS TrailerDefinitionID, TrailerVariantTable.ID_trailerV AS TrailerVariantID " +
                                        "FROM tempBulkTrailerDefinitionVariants " +
                                        "INNER JOIN TrailerDefinitionTable ON tempBulkTrailerDefinitionVariants.TrailerDefinitionName = TrailerDefinitionTable.TrailerDefinitionName " +
                                        "INNER JOIN TrailerVariantTable ON tempBulkTrailerDefinitionVariants.TrailerVariantName = TrailerVariantTable.TrailerVariantName");

                        // Insert New records

                        UpdateDatabase("INSERT INTO TrailerDefinitionToTrailerVariantTable (TrailerDefinitionID, TrailerVariantID) " +
                                        "SELECT t1.TrailerDefinitionID, t1.TrailerVariantID " +
                                        "FROM tempTrailerDefinitionVariants t1 " +
                                        "LEFT JOIN TrailerDefinitionToTrailerVariantTable t2 " +
                                        "ON t2.TrailerDefinitionID = t1.TrailerDefinitionID and t2.TrailerVariantID = t1.TrailerVariantID " +
                                        "WHERE t2.TrailerDefinitionID IS NULL");

                        // Clear tables

                        UpdateDatabase("DELETE FROM [tempBulkTrailerDefinitionVariants]");
                        UpdateDatabase("DELETE FROM [tempTrailerDefinitionVariants]");                        

                        #endregion

                        break;
                    }

                case "CargoesTable":
                    {
                        string updatecommandText = "";
                        bool first = true;

                        // Bulk Upload for Cargoes To Trailer Definition
                        DataTable BulkDatatabler = new DataTable();

                        BulkDatatabler.Columns.Add("CargoName", typeof(string));
                        BulkDatatabler.Columns.Add("TrailerDefinitionName", typeof(string));
                        BulkDatatabler.Columns.Add("CargoType", typeof(int));

                        SqlCeCommand command = DBconnection.CreateCommand();

                        // Cargo

                        List<Cargo> CargoDefVarDiffList = new List<Cargo>();
                        List<Cargo> tmpCargoList = new List<Cargo>();

                        List<string> CargoesListDiff = new List<string>();

                        if (CargoesListDB.Count() > 0)
                        {
                            CargoComparer _cargoComparer = new CargoComparer();

                            foreach(Cargo val in CargoesList.Except(CargoesListDB, _cargoComparer))
                            {
                                CargoDefVarDiffList.Add((Cargo)val.Clone());
                            }

                            Predicate<Cargo> tempCargoPred = null;

                            foreach (Cargo tempCargo in CargoDefVarDiffList)
                            {
                                tempCargoPred = x => x.CargoName == tempCargo.CargoName;

                                int listDBindex = CargoesListDB.FindIndex(tempCargoPred);
                                int listDIFFindex = CargoDefVarDiffList.FindIndex(tempCargoPred);

                                if (listDBindex != -1)
                                {
                                    CargoesListDB[listDBindex].TrailerDefList.AddRange(tempCargo.TrailerDefList);

                                    CargoesListDB[listDBindex].TrailerDefList = CargoesListDB[listDBindex].TrailerDefList.Distinct().ToList();

                                    CargoDefVarDiffList[listDIFFindex].TrailerDefList = CargoDefVarDiffList[listDIFFindex].TrailerDefList.Except(CargoesListDB[listDBindex].TrailerDefList).ToList();
                                }
                                else
                                {
                                    CargoesListDB.Add(new Cargo(tempCargo.CargoName, tempCargo.TrailerDefList));
                                }
                            }
                        }
                        else
                        {
                            CargoesListDB = CargoesList;
                            CargoDefVarDiffList = CargoesList;
                        }

                        foreach (Cargo cargo in CargoDefVarDiffList)
                        {
                            if (cargo.TrailerDefList.Count != 0)
                            {
                                tmpCargoList.Add(cargo);
                            }
                        }

                        CargoDefVarDiffList = tmpCargoList;

                        CargoesListDiff = CargoesList.Select(x => x.CargoName).ToList().Except(CargoesListDB.Select(x => x.CargoName)).ToList();

                        // CARGO
                        if (CargoesListDiff != null && CargoesListDiff.Count() > 0)
                        {
                            // Add Cargo to Database
                            updatecommandText = "INSERT INTO [CargoesTable] (CargoName) ";
                            first = true;

                            foreach (string cargoItem in CargoesListDiff)
                            {
                                if (!first)
                                    updatecommandText += " UNION ALL ";
                                else
                                    first = false;

                                updatecommandText += "SELECT '" + cargoItem + "'";
                            }

                            UpdateDatabase(updatecommandText);
                        }


                        if (CargoDefVarDiffList != null && CargoDefVarDiffList.Count() > 0)
                        {
                            foreach (Cargo cargoItem in CargoDefVarDiffList)
                            {
                                // Bulk DataTable populate
                                foreach (TrailerDefinition tempDefVar in cargoItem.TrailerDefList)
                                    BulkDatatabler.Rows.Add(cargoItem.CargoName, tempDefVar.DefName, tempDefVar.CargoType);
                            }

                            // Bulk Add
                            using (SqlCeBulkCopy bc = new SqlCeBulkCopy(DBconnection))
                            {
                                bc.DestinationTableName = "tempBulkCargoesToTrailerDefinitionTable";
                                bc.WriteToServer(BulkDatatabler);
                            }

                            DBconnection.Close();
                            BulkDatatabler.Clear();

                            // Copy Distinct records

                            UpdateDatabase("INSERT INTO tempCargoesToTrailerDefinitionTable (CargoID, TrailerDefinitionID, CargoType) " +
                                            "SELECT DISTINCT CargoesTable.ID_cargo AS CargoID, TrailerDefinitionTable.ID_trailerD AS TrailerDefinitionID, CargoType " +
                                            "FROM tempBulkCargoesToTrailerDefinitionTable " +
                                            "INNER JOIN CargoesTable ON tempBulkCargoesToTrailerDefinitionTable.CargoName = CargoesTable.CargoName " +
                                            "INNER JOIN TrailerDefinitionTable ON tempBulkCargoesToTrailerDefinitionTable.TrailerDefinitionName = TrailerDefinitionTable.TrailerDefinitionName ");

                            // Insert New records

                            UpdateDatabase("INSERT INTO [CargoesToTrailerDefinitionTable] (CargoID, TrailerDefinitionID, CargoType) " +
                                            "SELECT t1.CargoID, t1.TrailerDefinitionID, t1.CargoType " +
                                            "FROM tempCargoesToTrailerDefinitionTable t1 " +
                                            "LEFT JOIN CargoesToTrailerDefinitionTable t2 " +
                                            "ON t2.CargoID = t1.CargoID and t2.TrailerDefinitionID = t1.TrailerDefinitionID and t2.CargoType = t1.CargoType " +
                                            "WHERE t2.CargoID IS NULL");

                            // Clear tables

                            UpdateDatabase("DELETE FROM [tempBulkCargoesToTrailerDefinitionTable]");
                            UpdateDatabase("DELETE FROM [tempCargoesToTrailerDefinitionTable]");

                        }
                        break;
                    }

                case "CitysTable":
                    {
                        List<string> CitiesListDiff = new List<string>();

                        if (CitiesListDB.Count() > 0)
                        {
                            foreach (string tempCity in CitiesListDB)
                            {
                                if (CitiesList.Where(x => x.CityName == tempCity) == null)
                                    CitiesListDiff.Add(tempCity);
                            }

                            if (CitiesListDiff != null)
                                CitiesListDB.AddRange(CitiesListDiff);
                        }
                        else
                        {
                            CitiesListDB.AddRange(CitiesList.Select(x => x.CityName));
                            CitiesListDiff = CitiesListDB;
                        }

                        if (CitiesListDiff != null && CitiesListDiff.Count() > 0)
                        {
                            string SQLCommandCMD = "";
                            SQLCommandCMD += "INSERT INTO [CitysTable] (CityName) ";

                            bool first = true;

                            foreach (string tempcity in CitiesListDiff)
                            {
                                if (!first)
                                {
                                    SQLCommandCMD += " UNION ALL ";
                                }
                                else
                                {
                                    first = false;
                                }

                                SQLCommandCMD += "SELECT '" + tempcity + "'";
                            }

                            UpdateDatabase(SQLCommandCMD);
                        }

                        break;
                    }

                case "CompaniesTable":
                    {
                        List<string> CompaniesListDiff = new List<string>();

                        if (CompaniesListDB.Count() > 0)
                        {
                            foreach (string tempCompany in CompaniesListDB)
                            {
                                if (CompaniesList.Where(x => x == tempCompany) == null)
                                    CompaniesListDiff.Add(tempCompany);
                            }

                            CompaniesListDB.AddRange(CompaniesListDiff);
                        }
                        else
                        {
                            CompaniesListDB = CompaniesList;
                            CompaniesListDiff = CompaniesList;
                        }

                        if (CompaniesListDiff != null && CompaniesListDiff.Count() > 0)
                        {
                            string SQLCommandCMD = "";
                            SQLCommandCMD += "INSERT INTO [CompaniesTable] (CompanyName) ";

                            bool first = true;

                            foreach (string tempitem in CompaniesListDiff)
                            {
                                if (!first)
                                {
                                    SQLCommandCMD += " UNION ALL ";
                                }
                                else
                                {
                                    first = false;
                                }

                                SQLCommandCMD += "SELECT '" + tempitem + "'";
                            }
                            UpdateDatabase(SQLCommandCMD);
                        }

                        break;
                    }

                case "TrucksTable":
                    {
                        List<CompanyTruck> CompanyTruckListDiff = new List<CompanyTruck>();

                        if (CompanyTruckListDB.Count() > 0)
                        {
                            CompanyTruckListDiff = CompanyTruckList.Except(CompanyTruckListDB, new CompanyTruckComparer()).ToList();

                            CompanyTruckListDB.AddRange(CompanyTruckListDiff);
                        }
                        else
                        {
                            CompanyTruckListDB = CompanyTruckList;
                            CompanyTruckListDiff = CompanyTruckList;
                        }

                        if (CompanyTruckListDiff != null && CompanyTruckListDiff.Count() > 0)
                        {
                            string SQLCommandCMD = "";
                            SQLCommandCMD += "INSERT INTO [TrucksTable] (TruckName, TruckType) ";

                            bool first = true;

                            foreach (CompanyTruck tempitem in CompanyTruckListDiff)
                            {
                                if (!first)
                                {
                                    SQLCommandCMD += " UNION ALL ";
                                }
                                else
                                {
                                    first = false;
                                }

                                SQLCommandCMD += "SELECT '" + tempitem.TruckName + "', " + tempitem.Type;
                            }
                            UpdateDatabase(SQLCommandCMD);
                        }

                        break;
                    }

                case "DistancesTable":
                    { 
                        // Create tmpTable
                        DataTable tmpTable = new DataTable();

                        tmpTable.Columns.Add("SourceCity", typeof(string));
                        tmpTable.Columns.Add("SourceCompany", typeof(string));
                        tmpTable.Columns.Add("DestinationCity", typeof(string));
                        tmpTable.Columns.Add("DestinationCompany", typeof(string));
                        tmpTable.Columns.Add("Distance", typeof(int));
                        tmpTable.Columns.Add("FerryTime", typeof(int));
                        tmpTable.Columns.Add("FerryPrice", typeof(int));

                        // Populate

                        foreach (string companyNameless in SiiNunitData.Economy.companies)
                        {
                            foreach (string jobofferNameless in ((Save.Items.Company)SiiNunitData.SiiNitems[companyNameless]).job_offer)
                            {
                                Save.Items.Job_offer_Data joData = ((Save.Items.Job_offer_Data)SiiNunitData.SiiNitems[jobofferNameless]);

                                if (string.IsNullOrEmpty(joData.target.Value))
                                    continue;

                                string sourcecity = companyNameless.Split(new char[] { '.' })[3];
                                string sourcecompany = companyNameless.Split(new char[] { '.' })[2];

                                string destinationcity = joData.target.Value.Split(new char[] { '.' })[1];
                                string destinationcompany = joData.target.Value.Split(new char[] { '.' })[0];

                                // SaveNumber 不能直接写入 Int32 列，DataTable 会抛 InvalidCastException；
                                // 距离/渡轮时长/渡轮费用在库里是 INT 列，这里先收敛为 int。
                                tmpTable.Rows.Add(sourcecity, sourcecompany, destinationcity, destinationcompany,
                                    joData.shortest_distance_km.ClampToInt32(),
                                    joData.ferry_time.ClampToInt32(),
                                    joData.ferry_price.ClampToInt32());
                            }
                        }

                        // Bulk upload

                        using (SqlCeBulkCopy bc = new SqlCeBulkCopy(DBconnection))
                        {
                            bc.DestinationTableName = "tempBulkDistancesTable";
                            bc.WriteToServer(tmpTable);
                        }

                        DBconnection.Close();
                        tmpTable.Clear();

                        // Select distinct records

                        UpdateDatabase("INSERT INTO tempDistancesTable (SourceCityID, SourceCompanyID, DestinationCityID, DestinationCompanyID, Distance, FerryTime, FerryPrice) " +
                            "SELECT DISTINCT SourceCity.ID_city AS SourceCityID, SourceCompany.ID_company AS SourceCompanyID, DestinationCity.ID_city AS DestinationCityID, DestinationCompany.ID_company AS DestinationCompanyID, Distance, FerryTime, FerryPrice " +
                            "FROM tempBulkDistancesTable " +
                            "INNER JOIN CompaniesTable AS DestinationCompany ON tempBulkDistancesTable.DestinationCompany = DestinationCompany.CompanyName " +
                            "INNER JOIN CitysTable AS DestinationCity ON tempBulkDistancesTable.DestinationCity = DestinationCity.CityName " +
                            "INNER JOIN CompaniesTable AS SourceCompany ON tempBulkDistancesTable.SourceCompany = SourceCompany.CompanyName " +
                            "INNER JOIN CitysTable AS SourceCity ON tempBulkDistancesTable.SourceCity = SourceCity.CityName ");

                        string commandText = "SELECT * FROM tempDistancesTable";

                        DBconnection.Open();
                        SqlCeDataReader sqlreader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                        int rowsUpdate = 0;

                        while (sqlreader.Read())
                        {
                            string updatecommandText = "UPDATE [DistancesTable] SET Distance = '" + sqlreader["Distance"].ToString() + "', " +
                                "FerryTime = '" + sqlreader["FerryTime"].ToString() + "', " +
                                "FerryPrice = '" + sqlreader["FerryPrice"].ToString() + "' " +
                                "WHERE SourceCityID = '" + sqlreader["SourceCityID"].ToString() + "' " +
                                "AND SourceCompanyID = '" + sqlreader["SourceCompanyID"].ToString() + "' " +
                                "AND DestinationCityID = '" + sqlreader["DestinationCityID"].ToString() + "' " +
                                "AND DestinationCompanyID = '" + sqlreader["DestinationCompanyID"].ToString() + "'";

                            int _rowsupdated = -1;

                            try
                            {
                                SqlCeCommand command = DBconnection.CreateCommand();
                                command.CommandText = updatecommandText;
                                _rowsupdated = command.ExecuteNonQuery();
                            }
                            catch (SqlCeException sqlexception)
                            {
                                MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }

                            if (_rowsupdated == 0)
                            {
                                updatecommandText = "INSERT INTO [DistancesTable] (SourceCityID, SourceCompanyID, DestinationCityID, DestinationCompanyID, Distance, FerryTime, FerryPrice) " +
                                    "VALUES('" +
                                    sqlreader["SourceCityID"].ToString() + "', '" +
                                    sqlreader["SourceCompanyID"].ToString() + "', '" +
                                    sqlreader["DestinationCityID"].ToString() + "', '" +
                                    sqlreader["DestinationCompanyID"].ToString() + "', '" +
                                    sqlreader["Distance"].ToString() + "', '" +
                                    sqlreader["FerryTime"].ToString() + "', '" +
                                    sqlreader["FerryPrice"].ToString() + "');";

                                SqlCeCommand command = DBconnection.CreateCommand();
                                command.CommandText = updatecommandText;
                                command.ExecuteNonQuery();
                            }

                            rowsUpdate++;
                        }

                        IO_Utilities.LogWriter("Paths checked " + rowsUpdate.ToString());
                        DBconnection.Close();

                        UpdateDatabase("DELETE FROM [tempBulkDistancesTable]");
                        UpdateDatabase("DELETE FROM [tempDistancesTable]");

                        break;
                    }
            }

        }
        //Load from DB
        private void GetDataFromDatabase(string _targetTable)
        {
            if (!HasDatabase)
                return;

            SqlCeDataReader reader = null;

            try
            {
                if (DBconnection.State == ConnectionState.Closed)
                    DBconnection.Open();

                int totalrecord = 0;

                switch (_targetTable)
                {
                    case "Dependencies":
                        {
                            DBDependencies.Clear();

                            string commandText = "SELECT Dependency FROM [Dependencies];";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                DBDependencies.Add(reader["Dependency"].ToString());
                            }

                            totalrecord = DBDependencies.Count();

                            break;
                        }

                    case "CargoesTable":
                        {
                            CargoesListDB.Clear();
                            
                            string commandText = "SELECT ID_cargo, CargoName FROM [CargoesTable];";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                List<TrailerDefinition> tempDefVars = new List<TrailerDefinition>();

                                commandText = "SELECT TrailerDefinitionID, CargoType FROM [CargoesToTrailerDefinitionTable] WHERE CargoID = '" + reader["ID_cargo"].ToString() + "';";

                                try
                                {
                                    SqlCeDataReader reader2 = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                                    Dictionary<string, int> tempVar = new Dictionary<string, int>();

                                    while (reader2.Read())
                                    {
                                        commandText = "SELECT TrailerDefinitionName FROM [TrailerDefinitionTable] WHERE ID_trailerD = '" + reader2["TrailerDefinitionID"].ToString() + "';";
                                        
                                        SqlCeDataReader reader3 = new SqlCeCommand(commandText, DBconnection).ExecuteReader();
                                        while (reader3.Read())
                                        {
                                            tempDefVars.Add(new TrailerDefinition(reader3["TrailerDefinitionName"].ToString(), SaveNumber.Parse(reader2["CargoType"].ToString()).ClampToInt32(), "1"));
                                        }
                                    }
                                }
                                catch (SqlCeException ex)
                                {
                                    string avsd = ex.Message;
                                }
                                catch (Exception ex)
                                {
                                    string avsd = ex.Message;
                                }

                                CargoesListDB.Add(new Cargo(reader["CargoName"].ToString(), tempDefVars));
                            }

                            totalrecord = CargoesListDB.Count();

                            break;
                        }

                    case "CitysTable":
                        {
                            CitiesListDB.Clear();

                            string commandText = "SELECT CityName FROM [CitysTable];";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                CitiesListDB.Add(reader["CityName"].ToString());
                            }

                            totalrecord = CitiesListDB.Count();

                            break;
                        }

                    case "CompaniesTable":
                        {
                            CompaniesListDB.Clear();

                            string commandText = "SELECT CompanyName FROM [CompaniesTable];";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                CompaniesListDB.Add(reader["CompanyName"].ToString());
                            }

                            totalrecord = CompaniesListDB.Count();

                            break;
                        }

                    case "TrucksTable":
                        {
                            CompanyTruckListDB.Clear();

                            string commandText = "SELECT TruckName, TruckType FROM [TrucksTable];";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                CompanyTruckListDB.Add(new CompanyTruck(reader["TruckName"].ToString(), SaveNumber.Parse(reader["TruckType"].ToString()).ClampToInt32()));
                            }

                            totalrecord = CompanyTruckListDB.Count();

                            break;
                        }

                    case "TrailerDefinition":
                        {
                            TrailerDefinitionListDB.Clear();

                            string commandText = "SELECT TrailerDefinitionName FROM [TrailerDefinitionTable];";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                TrailerDefinitionListDB.Add(reader["TrailerDefinitionName"].ToString());
                            }

                            totalrecord = TrailerDefinitionListDB.Count();

                            break;
                        }

                    case "TrailerVariants":
                        {
                            TrailerVariantsListDB.Clear();

                            string commandText = "SELECT TrailerVariantName FROM [TrailerVariantTable];";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                TrailerVariantsListDB.Add(reader["TrailerVariantName"].ToString());
                            }

                            totalrecord = TrailerVariantsListDB.Count();

                            break;
                        }

                    case "TrailerDefinitionVariants":
                        {
                            TrailerDefinitionVariantsDB.Clear();

                            string commandText = "SELECT TrailerDefinitionTable.TrailerDefinitionName, TrailerVariantTable.TrailerVariantName " +
                                "FROM TrailerDefinitionToTrailerVariantTable " +
                                "INNER JOIN TrailerDefinitionTable ON TrailerDefinitionToTrailerVariantTable.TrailerDefinitionID = TrailerDefinitionTable.ID_trailerD " +
                                "INNER JOIN TrailerVariantTable ON TrailerDefinitionToTrailerVariantTable.TrailerVariantID = TrailerVariantTable.ID_trailerV;";

                            reader = new SqlCeCommand(commandText, DBconnection).ExecuteReader();

                            while (reader.Read())
                            {
                                string DefinitionName = reader["TrailerDefinitionName"].ToString();

                                if (!TrailerDefinitionVariantsDB.ContainsKey(DefinitionName))
                                {
                                    TrailerDefinitionVariantsDB.Add(DefinitionName, new List<string>());
                                }

                                TrailerDefinitionVariantsDB[DefinitionName].Add(reader["TrailerVariantName"].ToString());
                            }

                            totalrecord = TrailerDefinitionVariantsDB.Count();

                            break;
                        }
                }

                IO_Utilities.LogWriter("Loaded " + totalrecord + " entries from " + _targetTable + " table.");
            }
            catch
            {
                IO_Utilities.LogWriter("Missing " + DBconnection.DataSource + " file");
            }
            finally
            {
                if (reader != null)
                    reader.Close();

                DBconnection.Close();
            }

        }

        //External Data

        private void ExtDataCreateDatabase(string _dbname)
        {
            if (!HasDatabase)
                return;

            string connectionString;

            string fileName = _dbname;

            int index = _dbname.LastIndexOf("\\");
            string first = _dbname.Substring(0, index);
            string second = _dbname.Substring(index + 1);

            if (!Directory.Exists(first))
            {
                Directory.CreateDirectory(first);
            }

            if (File.Exists(fileName))
            {
                File.Delete(fileName);
            }

            connectionString = string.Format("DataSource ='{0}';", fileName);

            SqlCeEngine Engine = new SqlCeEngine(connectionString);
            Engine.CreateDatabase();

            ExtDataCreateDatabaseStructure(fileName);
        }

        private void ExtDataCreateDatabaseStructure(string _fileName)
        {
            if (!HasDatabase)
                return;

            SqlCeConnection tDBconnection;
            tDBconnection = new SqlCeConnection("Data Source = " + _fileName + ";");

            if (tDBconnection.State == ConnectionState.Closed)
            {
                tDBconnection.Open();
            }
            
            SqlCeCommand cmd;

            string sql = "";

            sql += "CREATE TABLE BodyTypesTable (ID_bodytype INT IDENTITY(1,1) PRIMARY KEY, BodyTypeName NVARCHAR(32) NOT NULL);";

            sql += "CREATE TABLE CargoesTable (ID_cargo INT IDENTITY(1,1) PRIMARY KEY, CargoName NVARCHAR(32) NOT NULL, ADRclass INT NOT NULL, Fragility DECIMAL(4,3) NOT NULL, Mass DECIMAL(10,3) NOT NULL, UnitRewardpPerKM DECIMAL(12,5) NOT NULL, Valuable BIT NOT NULL, Overweight BIT NOT NULL);";

            sql += "CREATE TABLE BodyTypesToCargoTable (ID_BodyToCrg INT IDENTITY(1,1) PRIMARY KEY, CargoID INT NOT NULL, BodyTypeID INT NOT NULL);";
            sql += "ALTER TABLE BodyTypesToCargoTable ADD FOREIGN KEY(CargoID) REFERENCES CargoesTable(ID_cargo);";
            sql += "ALTER TABLE BodyTypesToCargoTable ADD FOREIGN KEY(BodyTypeID) REFERENCES BodyTypesTable(ID_bodytype) ON DELETE CASCADE;";

            sql += "CREATE TABLE CompaniesTable (ID_company INT IDENTITY(1,1) PRIMARY KEY, CompanyName NVARCHAR(32) NOT NULL);";

            sql += "CREATE TABLE AllCargoesTable (ID_cargo INT IDENTITY(1,1) PRIMARY KEY, CargoName NVARCHAR(32) NOT NULL);";

            sql += "CREATE TABLE CompaniesCargoesInTable (ID_CargoIn INT IDENTITY(1,1) PRIMARY KEY, CompanyID INT NOT NULL, CargoID INT NOT NULL);";
            sql += "ALTER TABLE CompaniesCargoesInTable ADD FOREIGN KEY(CompanyID) REFERENCES CompaniesTable(ID_company) ON DELETE CASCADE;";
            sql += "ALTER TABLE CompaniesCargoesInTable ADD FOREIGN KEY(CargoID) REFERENCES AllCargoesTable(ID_cargo) ON DELETE CASCADE;";

            sql += "CREATE TABLE CompaniesCargoesOutTable (ID_CargoOut INT IDENTITY(1,1) PRIMARY KEY, CompanyID INT NOT NULL, CargoID INT NOT NULL);";
            sql += "ALTER TABLE CompaniesCargoesOutTable ADD FOREIGN KEY(CompanyID) REFERENCES CompaniesTable(ID_company) ON DELETE CASCADE;";
            sql += "ALTER TABLE CompaniesCargoesOutTable ADD FOREIGN KEY(CargoID) REFERENCES AllCargoesTable(ID_cargo) ON DELETE CASCADE;";

            string[] linesArray = sql.Split(';');

            foreach (string sqlline in linesArray)
            {
                if (sqlline != "")
                {
                    cmd = new SqlCeCommand(sqlline, tDBconnection);

                    try
                    {
                        cmd.ExecuteNonQuery();
                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Info, "message_database_created");
                    }
                    catch (SqlCeException sqlexception)
                    {
                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_sql_exception");
                        MessageBox.Show(sqlexception.Message, "SQL Exception. Ext Data", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch (Exception ex)
                    {
                        UpdateStatusBarMessage.ShowStatusMessage(SMStatus.Error, "error_exception");
                        MessageBox.Show(ex.Message, "Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            tDBconnection.Close();
        }

        private void ExtDataInsertDataIntoDatabase(string _dbname, string _targetTable, object _data)
        {
            if (!HasDatabase)
                return;

            switch (_targetTable)
            {
                case "CargoesTable":
                    {
                        List<ExtCargo> extCargolist = _data as List<ExtCargo>;

                        SqlCeConnection tDBconnection;
                        string _fileName = _dbname;
                        tDBconnection = new SqlCeConnection("Data Source = " + _fileName + ";");

                        if (tDBconnection.State == ConnectionState.Closed)
                        {
                            tDBconnection.Open();
                        }

                        SqlCeCommand command = tDBconnection.CreateCommand();
                        string updatecommandText = "";

                        List<string> tempBodyTypes = new List<string>();

                        foreach (ExtCargo tempcargo in extCargolist)
                        {
                            tempBodyTypes.AddRange(tempcargo.BodyTypes);
                        }

                        tempBodyTypes = tempBodyTypes.Distinct().ToList();

                        foreach (string tempBody in tempBodyTypes)
                        {
                            updatecommandText = "INSERT INTO [BodyTypesTable] (BodyTypeName) " +
                                                "VALUES('" +
                                                tempBody + "');";

                            try
                            {
                                command.CommandText = updatecommandText;
                                command.ExecuteNonQuery();
                            }
                            catch (SqlCeException sqlexception)
                            {
                                MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }

                        int CargoID = 1;

                        foreach (ExtCargo tempcargo in extCargolist)
                        {
                            byte valuable = 0, overweight = 0;
                            if (tempcargo.Valuable)
                                valuable = 1;

                            if (tempcargo.Overweight)
                                overweight = 1;

                            updatecommandText = "INSERT INTO [CargoesTable] (CargoName, ADRclass, Fragility, Mass, UnitRewardpPerKM, Valuable, Overweight) " +
                                                "VALUES('" +
                                                tempcargo.CargoName + "', " +
                                                tempcargo.ADRclass + ", " +
                                                tempcargo.Fragility.ToString(CultureInfo.InvariantCulture) + ", " +
                                                tempcargo.Mass.ToString(CultureInfo.InvariantCulture) + ", " +
                                                tempcargo.UnitRewardpPerKM.ToString(CultureInfo.InvariantCulture) + ", " +
                                                valuable + ", " +
                                                overweight + ");";

                            try
                            {
                                command.CommandText = updatecommandText;
                                command.ExecuteNonQuery();
                            }
                            catch (SqlCeException sqlexception)
                            {
                                MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }

                            foreach (string body_types in tempcargo.BodyTypes)
                            {
                                updatecommandText = "SELECT ID_bodytype FROM [BodyTypesTable] WHERE BodyTypeName = '" + body_types + "' ";
                                command.CommandText = updatecommandText;

                                SqlCeDataReader readerDef = command.ExecuteReader();

                                int BodyTypeID = -1;

                                while (readerDef.Read())
                                {
                                    BodyTypeID = SaveNumber.Parse(readerDef["ID_bodytype"].ToString()).ClampToInt32();
                                }

                                updatecommandText = "INSERT INTO [BodyTypesToCargoTable] (CargoID, BodyTypeID) " +
                                                "VALUES(" +
                                                CargoID + ", " +
                                                BodyTypeID + ");";

                                try
                                {
                                    command.CommandText = updatecommandText;
                                    command.ExecuteNonQuery();
                                }
                                catch (SqlCeException sqlexception)
                                {
                                    MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }

                            CargoID++;
                        }

                        tDBconnection.Close();

                        break;
                    }

                case "CompaniesTable":
                    {
                        List<ExtCompany> extCompanylist = _data as List<ExtCompany>;

                        SqlCeConnection tDBconnection;
                        string _fileName = _dbname;
                        tDBconnection = new SqlCeConnection("Data Source = " + _fileName + ";");

                        if (tDBconnection.State == ConnectionState.Closed)
                        {
                            tDBconnection.Open();
                        }

                        SqlCeCommand command = tDBconnection.CreateCommand();
                        string updatecommandText = "";

                        List<string> tempCompanies = new List<string>();


                        foreach (ExtCompany tempCompany in extCompanylist)
                        {
                            tempCompanies.AddRange(tempCompany.inCargo);
                            tempCompanies.AddRange(tempCompany.outCargo);
                        }

                        tempCompanies = tempCompanies.Distinct().ToList();

                        updatecommandText = "INSERT INTO [AllCargoesTable] (CargoName) VALUES(@inputText)";
                        command.CommandText = updatecommandText;
                        command.Parameters.Add("@inputText", SqlDbType.NVarChar);

                        foreach (string tempCompany in tempCompanies)
                        {
                            try
                            {
                                command.Parameters[0].Value = tempCompany;
                                command.ExecuteNonQuery();
                            }
                            catch (SqlCeException sqlexception)
                            {
                                MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }

                        foreach (ExtCompany tempCompany in extCompanylist)
                        {
                            updatecommandText = "INSERT INTO [CompaniesTable] (CompanyName) " +
                                                "VALUES('" +
                                                tempCompany.CompanyName + "');";

                            try
                            {
                                command.CommandText = updatecommandText;
                                command.ExecuteNonQuery();
                            }
                            catch (SqlCeException sqlexception)
                            {
                                MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }

                            updatecommandText = "SELECT ID_company FROM [CompaniesTable] WHERE CompanyName = '" + tempCompany.CompanyName + "' ";
                            command.CommandText = updatecommandText;

                            SqlCeDataReader readerDef = command.ExecuteReader();

                            int CompanyID = -1;

                            while (readerDef.Read())
                            {
                                CompanyID = SaveNumber.Parse(readerDef["ID_company"].ToString()).ClampToInt32();
                            }

                            foreach (string tempcargo in tempCompany.inCargo)
                            {
                                updatecommandText = "SELECT ID_cargo FROM [AllCargoesTable] WHERE CargoName = '" + tempcargo + "' ";
                                command.CommandText = updatecommandText;

                                int CargoID = -1;
                                try
                                {
                                    SqlCeDataReader readerCargo = command.ExecuteReader();

                                    while (readerCargo.Read())
                                    {
                                        CargoID = SaveNumber.Parse(readerCargo["ID_cargo"].ToString()).ClampToInt32();
                                    }
                                    if (CargoID != -1)
                                    {
                                        updatecommandText = "INSERT INTO [CompaniesCargoesInTable] (CompanyID, CargoID) " +
                                                            "VALUES(" +
                                                            CompanyID + ", " +
                                                            CargoID + ");";
                                        try
                                        {
                                            command.CommandText = updatecommandText;
                                            command.ExecuteNonQuery();
                                        }
                                        catch (SqlCeException sqlexception)
                                        {
                                            MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        }
                                    }

                                }
                                catch (SqlCeException sqlexception)
                                {
                                    MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }


                            }

                            foreach (string tempcargo in tempCompany.outCargo)
                            {
                                updatecommandText = "SELECT ID_cargo FROM [AllCargoesTable] WHERE CargoName = '" + tempcargo + "' ";
                                command.CommandText = updatecommandText;

                                int CargoID = -1;
                                try
                                {
                                    SqlCeDataReader readerCargo = command.ExecuteReader();

                                    while (readerCargo.Read())
                                    {
                                        CargoID = SaveNumber.Parse(readerCargo["ID_cargo"].ToString()).ClampToInt32();
                                    }
                                    if (CargoID != -1)
                                    {
                                        updatecommandText = "INSERT INTO [CompaniesCargoesOutTable] (CompanyID, CargoID) " +
                                                            "VALUES(" +
                                                            CompanyID + ", " +
                                                            CargoID + ");";
                                        try
                                        {
                                            command.CommandText = updatecommandText;
                                            command.ExecuteNonQuery();
                                        }
                                        catch (SqlCeException sqlexception)
                                        {
                                            MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                        }
                                    }

                                }
                                catch (SqlCeException sqlexception)
                                {
                                    MessageBox.Show(sqlexception.Message + " | " + sqlexception.ErrorCode, "SQL Exception.", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }


                            }

                        }

                        tDBconnection.Close();

                        break;
                    }
            }
        }

        private void LoadCachedExternalCargoData(string _dbname)
        {
            if (!HasDatabase)
                return;

            SqlCeDataReader reader = null, reader2 = null;

            try
            {
                SqlCeConnection tDBconnection;
                string _fileName = Directory.GetCurrentDirectory() + @"\gameref\cache\" + GameType + "\\" + _dbname + ".sdf";

                if (!File.Exists(_fileName))
                    return;

                tDBconnection = new SqlCeConnection("Data Source = " + _fileName + ";");

                if (tDBconnection.State == ConnectionState.Closed)
                {
                    tDBconnection.Open();
                }

                string commandText = "SELECT ID_cargo, CargoName, ADRclass, Fragility, Mass, UnitRewardpPerKM, Valuable, Overweight FROM [CargoesTable]";

                reader = new SqlCeCommand(commandText, tDBconnection).ExecuteReader();

                while (reader.Read())
                {
                    ExtCargo tempExtCargo = new ExtCargo(reader["CargoName"].ToString());

                    tempExtCargo.Fragility = decimal.Parse(reader["Fragility"].ToString());

                    tempExtCargo.ADRclass = SaveNumber.Parse(reader["ADRclass"].ToString()).ClampToInt32();

                    tempExtCargo.Mass = decimal.Parse(reader["Mass"].ToString());

                    tempExtCargo.UnitRewardpPerKM = decimal.Parse(reader["UnitRewardpPerKM"].ToString());




                    tempExtCargo.Valuable = bool.Parse(reader["Valuable"].ToString());

                    tempExtCargo.Overweight = bool.Parse(reader["Overweight"].ToString());

                    commandText = "SELECT BodyTypesTable.BodyTypeName FROM [BodyTypesToCargoTable] INNER JOIN [BodyTypesTable] ON BodyTypesTable.ID_bodytype = BodyTypesToCargoTable.BodyTypeID WHERE BodyTypesToCargoTable.CargoID = '" + reader["ID_cargo"].ToString() + "';";

                    reader2 = new SqlCeCommand(commandText, tDBconnection).ExecuteReader();

                    while (reader2.Read())
                    {
                        tempExtCargo.BodyTypes.Add(reader2["BodyTypeName"].ToString());
                    }

                    ExtCargoList.Add(tempExtCargo);
                }

                commandText = "SELECT ID_company, CompanyName FROM [CompaniesTable]";

                reader = new SqlCeCommand(commandText, tDBconnection).ExecuteReader();

                while (reader.Read())
                {
                    int compindex = ExternalCompanies.FindIndex(x => x.CompanyName == reader["CompanyName"].ToString());

                    if (compindex == -1)
                    {
                        ExtCompany tempExtCompany = new ExtCompany(reader["CompanyName"].ToString());

                        commandText = "SELECT AllCargoesTable.CargoName FROM [CompaniesCargoesOutTable] INNER JOIN [AllCargoesTable] ON AllCargoesTable.ID_cargo = CompaniesCargoesOutTable.CargoID WHERE CompaniesCargoesOutTable.CompanyID = '" + reader["ID_company"].ToString() + "';";

                        reader2 = new SqlCeCommand(commandText, tDBconnection).ExecuteReader();

                        while (reader2.Read())
                        {
                            tempExtCompany.outCargo.Add(reader2["CargoName"].ToString());
                        }

                        ExternalCompanies.Add(tempExtCompany);
                    }
                    else
                    {
                        commandText = "SELECT AllCargoesTable.CargoName FROM [CompaniesCargoesOutTable] INNER JOIN [AllCargoesTable] ON AllCargoesTable.ID_cargo = CompaniesCargoesOutTable.CargoID WHERE CompaniesCargoesOutTable.CompanyID = '" + reader["ID_company"].ToString() + "';";

                        reader2 = new SqlCeCommand(commandText, tDBconnection).ExecuteReader();

                        while (reader2.Read())
                        {
                            ExternalCompanies[compindex].outCargo.Add(reader2["CargoName"].ToString());
                        }
                    }
                }

                tDBconnection.Close();
            }
            catch
            { }
        }
    }
}
