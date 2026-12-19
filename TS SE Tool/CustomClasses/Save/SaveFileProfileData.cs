/*
   Copyright 2016-2020 LIPtoH <liptoh.codebase@gmail.com>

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
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;
using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    class SaveFileProfileData : SiiNBlockCore
    {
        internal string  UserProfileNameless    { get; set; } = "";

        internal bool   GenderMale         { get; set; } = false;
        internal SaveNumber Face                { get; set; } = 0;
        internal string Brand               { get; set; } = "";

        internal string Logo                { get; set; } = "";

        internal SCS_String CompanyName         { get; set; } = "";

        internal string MapPath             { get; set; } = "";

        internal SaveNumber   CachedExperiencePoints  { get; set; } = 0;
        internal SaveNumber   CachedDistance          { get; set; } = 0;

        #region UserData

        internal SaveNumber       UserDataSize            { get; set; } = 0;

        internal SaveNumber?  ud0_WoTTime             { get; set; } = null;   //0 WoT profile connection date
        internal string     ud1_WoTLicensePlate     { get; set; } = "";
        internal string     ud2_SomeCheckSum        { get; set; } = "";
        internal SaveNumber?  ud3_WoTConnected        { get; set; } = null;
        internal decimal      ud4_RoadsExplored       { get; set; } = 0.0M;
        internal SaveNumber   ud5_DeliveriesFinished  { get; set; } = 0;
        internal SaveNumber   ud6_OwnedTrucks         { get; set; } = 0;
        internal SaveNumber   ud7_OwnedGaradesSmall   { get; set; } = 0;
        internal SaveNumber   ud8_OwnedGaradesLarge   { get; set; } = 0;
        internal SaveNumber   ud9_GameTimeSpent       { get; set; } = 0;
        internal SaveNumber   ud10_RealTimeSpent      { get; set; } = 0;
        internal string ud11_CurrentTruck { get; set; } = "";                 //11 Current truck //brand.model
        // user_data[11] 的值取决于 ud15_SomeUserData：为空写 ""，非空写当前车辆。

        internal List<string> ud12_OwnedTruckList = new List<string>();       //12 Owned trucks //brand.model:count,brand.model:count,...;
        internal string     ud13_SomeUserData       { get; set; } = "";
        internal SaveNumber?  ud14_SomeUserData       { get; set; } = null;
        internal string     ud15_SomeUserData       { get; set; } = "";
        internal SaveNumber   ud16_OwnedTrailers      { get; set; } = 0;

        #region user data backend

        private string[] user_data_array;

        private string user_data_0
        {
            get {
                return ((ud0_WoTTime != null) ? ud0_WoTTime.ToString() : "\"\"");
            }
            set {
                ud0_WoTTime = (value != "\"\"") ? SaveNumber.Parse(value.Trim(charsToTrim)) : (SaveNumber?)null;
            }
        }

        private string user_data_1
        {
            get {
                return (!string.IsNullOrEmpty(ud1_WoTLicensePlate) ? "\"" + ud1_WoTLicensePlate + "\"" : "\"\"");
            }
            set {
                ud1_WoTLicensePlate = (value != "\"\"") ? value.Trim(charsToTrim) : "";
            }
        }

        private string user_data_2
        {
            get { return (!string.IsNullOrEmpty(ud2_SomeCheckSum) ? ud2_SomeCheckSum : "\"\""); }
            set
            {
                ud2_SomeCheckSum = (value != "\"\"") ? value.Trim(charsToTrim) : "";
            }
        }

        private string user_data_3
        {
            get { return ((ud3_WoTConnected != null) ? ud3_WoTConnected.ToString() : "\"\""); }
            set
            {
                ud3_WoTConnected = (value != "\"\"") ? SaveNumber.Parse(value.Trim(charsToTrim)) : (SaveNumber?)null;
            }
        }

        private string user_data_4
        {
            get { return "\"" + ud4_RoadsExplored.ToString(NumberFormatInfo.InvariantInfo) + "\""; }
            set
            {
                ud4_RoadsExplored = decimal.Parse (value.Trim(charsToTrim), CultureInfo.InvariantCulture);
            }
        }

        private string user_data_5
        {
            get { return ud5_DeliveriesFinished.ToString(); }
            set
            {
                ud5_DeliveriesFinished = SaveNumber.Parse(value);
            }
        }

        private string user_data_6
        {
            get { return ud6_OwnedTrucks.ToString(); }
            set
            {
                ud6_OwnedTrucks = SaveNumber.Parse(value);
            }
        }

        private string user_data_7
        {
            get { return ud7_OwnedGaradesSmall.ToString(); }
            set
            {
                ud7_OwnedGaradesSmall = SaveNumber.Parse(value);
            }
        }

        private string user_data_8
        {
            get { return ud8_OwnedGaradesLarge.ToString(); }
            set
            {
                ud8_OwnedGaradesLarge = SaveNumber.Parse(value);
            }
        }

        private string user_data_9
        {
            get { return ud9_GameTimeSpent.ToString(); }
            set
            {
                ud9_GameTimeSpent = SaveNumber.Parse(value);
            }
        }

        private string user_data_10
        {
            get { return ud10_RealTimeSpent.ToString(); }
            set
            {
                ud10_RealTimeSpent = SaveNumber.Parse(value);
            }
        }

        private string user_data_11
        {
            // ud15_SomeUserData 为空时输出 ""，非空时输出 ud11_CurrentTruck。
            get
            {
                return (!string.IsNullOrEmpty(ud15_SomeUserData) ? "\"" + ud11_CurrentTruck + "\"" : "\"\"");
            }
            set
            {
                ud11_CurrentTruck = (value != "\"\"") ? value.Trim(charsToTrim) : "";
            }
        }

        private string user_data_12
        {
            get { return ((ud12_OwnedTruckList.Count > 0) ? "\"" + String.Join(",", ud12_OwnedTruckList) + "\"" : "\"\""); }
            set
            {
                ud12_OwnedTruckList = value.Trim(charsToTrim).Replace(" ", "").Split(new char[] { ',' }).ToList();
            }
        }

        private string user_data_13
        {
            get
            {
                return (!string.IsNullOrEmpty(ud13_SomeUserData) ? ud13_SomeUserData : "\"\"");
            }
            set
            {
                ud13_SomeUserData = value.Trim(charsToTrim);
            }
        }

        private string user_data_14
        {
            get {
                return ((ud14_SomeUserData != null) ? ud14_SomeUserData.ToString() : "\"\""); }
            set
            {
                ud14_SomeUserData = (value != "\"\"") ? SaveNumber.Parse(value.Trim(charsToTrim)) : (SaveNumber?)null;
            }
        }

        private string user_data_15
        {
            get {
                return (!string.IsNullOrEmpty(ud15_SomeUserData) ? ud15_SomeUserData : "\"\""); }
            set
            {
                ud15_SomeUserData = value.Trim(charsToTrim);
            }
        }

        private string user_data_16
        {
            get { return ud16_OwnedTrailers.ToString(); }
            set
            {
                ud16_OwnedTrailers = SaveNumber.Parse(value);
            }
        }

        #endregion

        #endregion

        internal SaveNumber   Customization   { get; set; } = 0;      //in bit flag format

        internal List<string>   ActiveMods;

        internal List<SaveNumber>   CachedStats;

        internal List<SaveNumber>   CachedDiscovery;

        internal SaveNumber   Version         { get; set; } = 0;

        internal SCS_String OnlineUserName  { get; set; } = "";

        internal SCS_String OnlinePassword  { get; set; } = "";

        internal SCS_String ProfileName     { get; set; } = "";

        internal SaveNumber   CreationTime    { get; set; } = 0;
        internal SaveNumber   SaveTime        { get; set; } = 0;


        internal bool isEdited { get; set; } = false;

        int unsortedOrder = 0;

        Dictionary<int, List<string>> unsortedDataDict = new Dictionary<int, List<string>>();

        private char[] charsToTrim = new char[] { '"' };

        public object this[string propertyName]
        {
            get { return this.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(this, null); }
            set { this.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(this, value, null); }
        }

        /// <summary>
        /// 解析一行 user_data 为索引和值；无前缀的行按当前槽的值处理。
        /// </summary>
        private static bool TryParseUserDataLine(string line, out string udNumber, out string udValue)
        {
            udNumber = "";
            udValue = "";

            string text = (line ?? "").Trim();
            string[] parts = text.Split(new char[] { ':' }, 2);

            if (parts.Length == 2)
            {
                string[] tagParts = parts[0].Split(new char[] { '[', ']' }, 3);
                if (tagParts.Length != 3 ||
                    !string.Equals(tagParts[0].Trim(), "user_data", StringComparison.Ordinal) ||
                    !string.IsNullOrWhiteSpace(tagParts[2]))
                {
                    // Belongs to the next tag; let the outer loop handle it.
                    return false;
                }

                udNumber = tagParts[1].Trim();
                udValue = parts[1].Trim();
                return true;
            }

            // Bare legacy value, e.g. "" or 0.
            udValue = text;
            return true;
        }

        public void ProcessData(string[] _fileLines)
        {
            string[] lineParts;
            string currentLine = "";
            string tagLine = "", dataLine = "";

            for (int lineNumber = 0; lineNumber < _fileLines.Length; lineNumber++)
            {
                currentLine = _fileLines[lineNumber].Trim();

                if (currentLine.Contains(':'))
                {
                    string[] splittedLine = currentLine.Split(new char[] { ':' }, 2);

                    tagLine = splittedLine[0].Trim();
                    dataLine = splittedLine[1].Trim();
                }
                else
                {
                    tagLine = currentLine.Trim();
                    dataLine = "";
                }
                try
                {
                    switch (tagLine)
                    {
                        case "SiiNunit":
                            {
                                unsortedDataDict.Add(unsortedOrder, new List<string>());
                                break;
                            }
                        case "":
                        case "{":
                            {
                                break;
                            }
                        case "}":
                            {
                                unsortedOrder++;
                                unsortedDataDict.Add(unsortedOrder, new List<string>());
                                break;
                            }

                        case "user_profile":
                            {
                                unsortedOrder++;
                                unsortedDataDict.Add(unsortedOrder, new List<string>());

                                UserProfileNameless = dataLine.Split(new char[] { '{' })[0].Trim();
                                break;
                            }

                        case "face":
                            {
                                Face = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "brand":
                            {
                                Brand = dataLine;
                                break;
                            }

                        case "map_path":
                            {
                                MapPath = dataLine;
                                break;
                            }

                        case "logo":
                            {
                                Logo = dataLine;
                                break;
                            }

                        case "company_name":
                            {
                                CompanyName = dataLine;
                                break;
                            }

                        case "male":
                            {
                                GenderMale = bool.Parse(dataLine);
                                break;
                            }

                        case "cached_experience":
                            {
                                CachedExperiencePoints = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "cached_distance":
                            {
                                CachedDistance = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "user_data":
                            {
                                UserDataSize = SaveNumber.Parse(dataLine);
                                int userDataCapacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                user_data_array = new string[userDataCapacity];

                                for (int i = 0; i < userDataCapacity; i++)
                                {
                                    lineNumber++;
                                    if (lineNumber >= _fileLines.Length)
                                    {
                                        PreserveRawLine(currentLine);
                                        break;
                                    }

                                    string udNumber = i.ToString(CultureInfo.InvariantCulture);
                                    string udValue;
                                    string parsedNumber;

                                    if (!TryParseUserDataLine(_fileLines[lineNumber], out parsedNumber, out udValue))
                                    {
                                        // Rewind so the outer loop processes this line as a normal tag.
                                        lineNumber--;
                                        break;
                                    }

                                    if (!string.IsNullOrEmpty(parsedNumber))
                                        udNumber = parsedNumber;

                                    if (string.IsNullOrEmpty(udValue))
                                        udValue = "\"\"";

                                    string propertyName = "user_data_" + i.ToString(CultureInfo.InvariantCulture);

                                    if (this.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic) != null)
                                        this[propertyName] = udValue;

                                    int udIndex = SaveNumber.ParseIndex(udNumber, this, currentLine, user_data_array.Length);
                                    if (udIndex >= 0) user_data_array[udIndex] = udValue;
                                }
                                break;
                            }

                        case "active_mods":
                            {
                                ActiveMods = new List<string>(SaveNumber.ParseCapacity(dataLine, this, currentLine));

                                for (int x = 0; x < ActiveMods.Capacity; x++)
                                {
                                    lineNumber++;
                                    lineParts = _fileLines[lineNumber].Split(new char[] { ':' }, 2);
                                    ActiveMods.Add(lineParts[1].Trim());
                                }
                                break;
                            }

                        case "customization":
                            {
                                Customization = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "cached_stats":
                            {
                                CachedStats = new List<SaveNumber>(SaveNumber.ParseCapacity(dataLine, this, currentLine));

                                for (int x = 0; x < CachedStats.Capacity; x++)
                                {
                                    lineNumber++;
                                    lineParts = _fileLines[lineNumber].Split(new char[] { ':' });
                                    CachedStats.Add(SaveNumber.Parse(lineParts[1].Trim()));
                                }
                                break;
                            }

                        case "cached_discovery":
                            {
                                CachedDiscovery = new List<SaveNumber>(SaveNumber.ParseCapacity(dataLine, this, currentLine));

                                for (int x = 0; x < CachedDiscovery.Capacity; x++)
                                {
                                    lineNumber++;
                                    lineParts = _fileLines[lineNumber].Split(new char[] { ':' });
                                    CachedDiscovery.Add(SaveNumber.Parse(lineParts[1].Trim()));
                                }
                                break;
                            }

                        case "version":
                            {
                                Version = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "online_user_name":
                            {
                                OnlineUserName = dataLine;
                                break;
                            }

                        case "online_password":
                            {
                                OnlinePassword = dataLine;
                                break;
                            }

                        case "profile_name":
                            {
                                ProfileName = dataLine;
                                break;
                            }

                        case "creation_time":
                            {
                                CreationTime = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "save_time":
                            {
                                SaveTime = SaveNumber.Parse(dataLine);
                                break;
                            }

                        default:
                            {
                                unsortedDataDict[unsortedOrder].Add(currentLine);

                                IO_Utilities.InfoLogWriter(WriteErrorMsg(tagLine, dataLine));
                                break;
                            }
                    }
                }
                catch (Exception ex)
                {
                    PreserveRawLine(currentLine);
                    if (unsortedDataDict.ContainsKey(unsortedOrder))
                        unsortedDataDict[unsortedOrder].Add(currentLine);
                    IO_Utilities.ErrorLogWriter(WriteErrorMsg(ex.Message, tagLine, dataLine));
                    continue;
                }
            }
        }

        public string PrintOut()
        {
            int unsortedOrder = 0;

            StringBuilder sbResult = new StringBuilder();
            void writeField(string tag, object value)
            {
                if (!IsRawPreserved(tag))
                    sbResult.AppendLine(" " + tag + ": " + value);
            }


            bool verCheck4 = (new sbyte[] { 4 }).Any(x => x == Version);
            bool verCheck5 = (new sbyte[] { 5, 6 }).Any(x => x == Version);

            sbResult.AppendLine("SiiNunit");
            sbResult.AppendLine("{");

            writeUnsortedLines();

            sbResult.AppendLine("user_profile : " + UserProfileNameless + " {");
            writeField("face", Face.ToString());
            writeField("brand", Brand);
            writeField("map_path", MapPath);
            writeField("logo", Logo);
            writeField("company_name", CompanyName.ToString());
            writeField("male", GenderMale.ToString().ToLower());
            writeField("cached_experience", CachedExperiencePoints.ToString());
            writeField("cached_distance", CachedDistance.ToString());

            if (verCheck4)
                sbResult.AppendLine(writeVersionOnline());
            
            writeField("user_data", UserDataSize.ToString());
                if (user_data_array != null)
                {
                    for (int i = 0; i < user_data_array.Length; i++)
                    {
                        string propertyName = "user_data_" + i.ToString(CultureInfo.InvariantCulture);
                        string tag = " user_data[" + i.ToString(CultureInfo.InvariantCulture) + "]: ";

                        if (this.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.NonPublic) != null)
                            sbResult.AppendLine(tag + this[propertyName]);
                        else
                            sbResult.AppendLine(tag + (user_data_array[i] ?? "\"\""));
                    }
                }

            writeField("active_mods", ActiveMods.Capacity.ToString());
                for (int i = 0; i < ActiveMods.Capacity; i++)
                {
                    sbResult.AppendLine(" active_mods[" + i.ToString() + "]: " + ActiveMods[i].ToString());
                }

            writeField("customization", Customization.ToString());

            writeField("cached_stats", CachedStats.Capacity.ToString());
                for (int i = 0; i < CachedStats.Capacity; i++)
                {
                    sbResult.AppendLine(" cached_stats[" + i.ToString() + "]: " + CachedStats[i].ToString());
                }

            writeField("cached_discovery", CachedDiscovery.Capacity.ToString());
                for (int i = 0; i < CachedDiscovery.Capacity; i++)
                {
                    sbResult.AppendLine(" cached_discovery[" + i.ToString() + "]: " + CachedDiscovery[i].ToString());
                }

            if (verCheck5 || !verCheck4)
                sbResult.AppendLine(writeVersionOnline());

            writeField("profile_name", ProfileName.ToString());
            writeField("creation_time", CreationTime.ToString());
            writeField("save_time", SaveTime.ToString());

            writeUnsortedLines();


            sbResult.AppendLine("}");

            writeUnsortedLines();

            string rawLines = WriteUnidentifiedLines();
            if (!string.IsNullOrEmpty(rawLines)) sbResult.AppendLine(rawLines);

            sbResult.AppendLine();
            sbResult.Append("}");

            return sbResult.ToString();


            void writeUnsortedLines()
            {
                if (unsortedDataDict[unsortedOrder].Count > 0)
                {
                    foreach (string line in unsortedDataDict[unsortedOrder])
                        sbResult.AppendLine(line);
                }
                unsortedOrder++;
            }

            string writeVersionOnline()
            {
                StringBuilder sbVerOnline = new StringBuilder();

                if (!IsRawPreserved("version")) sbVerOnline.AppendLine(" version: " + Version.ToString());
                sbVerOnline.AppendLine(" online_user_name: " + OnlineUserName.ToString());
                sbVerOnline.Append    (" online_password: " + OnlinePassword.ToString());

                return sbVerOnline.ToString();
            }
        }

        // 等级、等级名称与档案摘要。
        
        public int[] getPlayerLvl()
        {
            int currentLvl = 0;
            SaveNumber threshold = 0;
            int finalThreshold = Globals.PlayerLevelUps[Globals.PlayerLevelUps.Length - 1];

            foreach (int lvlstep in Globals.PlayerLevelUps)
            {
                SaveNumber nextThreshold = threshold + lvlstep;

                if (CachedExperiencePoints < nextThreshold)
                    return new int[] { currentLvl, nextThreshold.ClampToInt32() };

                threshold = nextThreshold;
                currentLvl++;
            }

            // Keep in step with Economy.getPlayerLvl(): level N starts at the cumulative XP,
            // so the level is the number of whole steps that fit in the remaining XP.
            if (finalThreshold > 0 && threshold <= CachedExperiencePoints)
            {
                System.Numerics.BigInteger remaining = CachedExperiencePoints.Value - threshold.Value;
                System.Numerics.BigInteger steps = remaining / finalThreshold;
                System.Numerics.BigInteger room = int.MaxValue - currentLvl;

                if (steps >= room)
                    return new int[] { int.MaxValue, int.MaxValue };

                currentLvl += (int)steps;
                threshold += (SaveNumber)(steps * finalThreshold);

                long nextThreshold = threshold.ClampToInt64() + finalThreshold;

                return new int[]
                {
                    currentLvl,
                    nextThreshold > int.MaxValue ? int.MaxValue : (int)nextThreshold
                };
            }

            return new int[] { currentLvl, threshold.ClampToInt32() };
        }

        public string getPlayerLvlName(List<LevelNames> _playerLevelNames, int _playerlvl)
        {
            for (int i = _playerLevelNames.Count - 1; i >= 0; i--)
                if (_playerLevelNames[i].LevelLimit <= _playerlvl)
                {
                    return _playerLevelNames[i].LevelName;
                }
            return "";
        }

        public string getProfileSummary(List<LevelNames> _playerLevelNames)
        {
            List<string> _newText = new List<string>();

            int _playerlvl = getPlayerLvl()[0];

            if (_playerlvl > 150)
                _playerlvl = 150;

            // 等级名称按当前 UI 语言显示；lang 里没有译文时保持英文原名
            string _playerLvlName = FormMain.GetLocalizedPlayerLevelName(getPlayerLvlName(_playerLevelNames, _playerlvl));

            long creationSeconds = CreationTime.ClampToInt64();
            string truckingSince;
            try { truckingSince = DateTimeOffset.FromUnixTimeSeconds(creationSeconds).DateTime.ToLocalTime().ToString(); }
            catch (ArgumentOutOfRangeException) { truckingSince = "(timestamp out of range)"; }
            _newText.Add("Trucking since: " + truckingSince);
            _newText.Add(_playerLvlName + " (Level " + _playerlvl.ToString() + ")");
            _newText.Add("Distance driven: " + CachedDistance + " km");
            _newText.Add("Roads explored: " + (ud4_RoadsExplored * 100).ToString("0.00") + "%");
            _newText.Add("Deliveries finished: " + ud5_DeliveriesFinished);
            _newText.Add("Owned Garages: small: " + ud7_OwnedGaradesSmall + ", large: " + ud8_OwnedGaradesLarge);
            _newText.Add("Owned Trucks: " + ud6_OwnedTrucks);
            _newText.Add("Owned Trailers: " + ud16_OwnedTrailers);
            _newText.Add("Total game time spent: " + ud9_GameTimeSpent / 1440 + " day(s) " + Math.Floor(((ud9_GameTimeSpent % 1440).ClampToDecimal() / 1440) * 24) + " hour(s)");
            _newText.Add("Playing time: " + ud10_RealTimeSpent / 60 + " h " + ud10_RealTimeSpent % 60 + " min");

            StringBuilder sbResult = new StringBuilder();

            foreach (string _line in _newText)
                sbResult.AppendLine(_line);

            return sbResult.ToString();
        }

        public void WriteToStream(StreamWriter _streamWriter)
        {
            _streamWriter.Write(PrintOut());
        }
    }
}
