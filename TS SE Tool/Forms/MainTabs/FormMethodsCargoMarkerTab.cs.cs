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
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    public partial class FormMain
    {
        //Cargo Market tab

        /// 「随机参数」大按钮。字段声明放在本文件而不是 Designer，
        /// 避免改动 3400 多行的自动生成代码。
        private Button buttonCargoMarketOneClick;

        private void FillFormCargoOffersControls()
        {
            FillCargoMarketCities();
            FillTrailerTypesCM();
            SelectCurrentTrailerTypeAsDefault();
        }

        /// <summary>
        /// 把当前挂车类型设为货物市场 Trailer Type 的默认筛选值；只影响参考列表，不写存档。
        /// </summary>
        private void SelectCurrentTrailerTypeAsDefault()
        {
            string bodyType = GetCurrentTrailerBodyType();

            if (string.IsNullOrEmpty(bodyType))
                return;

            string wanted = NormalizeTrailerType(bodyType);

            if (wanted == "")
                return;

            DataTable types = comboBoxCMTrailerTypes.DataSource as DataTable;

            if (types == null)
                return;

            foreach (DataRow row in types.Rows)
            {
                string candidate = row["TrailerType"].ToString();

                if (string.Equals(NormalizeTrailerType(candidate), wanted, StringComparison.OrdinalIgnoreCase))
                {
                    comboBoxCMTrailerTypes.SelectedValue = candidate;
                    return;
                }
            }
        }

        /// <summary>
        /// 当前使用中的挂车的 body_type。
        /// 优先用 trailer_def 单位里的 body_type（游戏自己写的，权威）；
        /// 拿不到才退回从定义名推断。
        /// </summary>
        private string GetCurrentTrailerBodyType()
        {
            if (SiiNunitData == null || SiiNunitData.SiiNitems == null)
                return "";

            string trailerRef = GetCurrentTrailerRef();

            if (!IsRealRef(trailerRef) || !SiiNunitData.SiiNitems.ContainsKey(trailerRef))
                return "";

            Save.Items.Trailer trailer = SiiNunitData.SiiNitems[trailerRef] as Save.Items.Trailer;

            if (trailer == null)
                return "";

            string definition = trailer.trailer_definition;

            if (string.IsNullOrEmpty(definition))
                return "";

            if (UserTrailerDefDictionary != null && UserTrailerDefDictionary.ContainsKey(definition))
            {
                string bodyType = UserTrailerDefDictionary[definition].body_type;

                if (!string.IsNullOrEmpty(bodyType))
                    return bodyType;
            }

            // 回退：从定义名本身推断
            return definition;
        }

        /// 把类型名归一化，便于宽容比较。
        private static string NormalizeTrailerType(string _raw)
        {
            if (string.IsNullOrEmpty(_raw))
                return "";

            string text = _raw.Trim().Trim('"').Trim();

            int dot = text.LastIndexOf('.');

            if (dot >= 0 && dot + 1 < text.Length)
                text = text.Substring(dot + 1);

            return text.Trim();
        }

        /// <summary>
        /// 创建货物市场页的代码控件（随机参数按钮）；重复调用直接返回。
        /// </summary>
        private void CreateCargoMarketPanelControls()
        {
            if (buttonCargoMarketOneClick != null)
                return;

            Button button = new Button();
            button.Name = "buttonCargoMarketOneClick";
            button.Text = "Randomize params";
            button.Location = new Point(45, 428);
            button.Size = new Size(480, 62);
            button.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
            button.UseVisualStyleBackColor = true;
            button.Click += new EventHandler(buttonCargoMarketOneClick_Click);
            tabPageCargoMarket.Controls.Add(button);

            buttonCargoMarketOneClick = button;
        }

        /// <summary>
        /// 随机参数：写入一组合理值并生成种子；只改内存。
        /// </summary>
        private void buttonCargoMarketOneClick_Click(object sender, EventArgs e)
        {
            numericCargoSeedsCount.Value = RandomValue.Next(8, 17);
            numericCargoSeedsValid.Value = RandomValue.Next(360, 1441);
            numericCargoSeedsSpacing.Value = RandomValue.Next(30, 181);

            // 选好了公司就只改这一家；没选公司就改整个城市。
            // 傻瓜按钮不该因为「忘了先选公司」而毫无反应。
            if (comboBoxCargoMarketSourceCompany.SelectedValue != null)
                buttonCargoMarketRandomizeCargoCompany_Click(sender, e);
            else if (comboBoxCargoMarketSourceCity.SelectedValue != null)
                buttonCargoMarketRandomizeCargoCity_Click(sender, e);
        }

        private void FillCargoMarketCities()
        {
            DataTable combDT = new DataTable();
            DataColumn dc = new DataColumn("City", typeof(string));
            combDT.Columns.Add(dc);

            var keys = new DataColumn[1];
            keys[0] = dc;
            combDT.PrimaryKey = keys;

            dc = new DataColumn("CityName", typeof(string));
            combDT.Columns.Add(dc);


            foreach (City tempcity in from x in CitiesList where !x.Disabled select x)
            {
                combDT.Rows.Add(tempcity.CityName, tempcity.CityNameTranslated);
            }

            combDT.DefaultView.Sort = "CityName ASC";

            comboBoxCargoMarketSourceCity.ValueMember = "City";
            comboBoxCargoMarketSourceCity.DisplayMember = "CityName";
            comboBoxCargoMarketSourceCity.DataSource = combDT;

            DataRow foundRow = combDT.Rows.Find(new object[1] { SiiNunitData.Economy.last_visited_city });
            if (combDT.Rows.Find(new object[1] { SiiNunitData.Economy.last_visited_city }) != null)
                comboBoxCargoMarketSourceCity.SelectedValue = SiiNunitData.Economy.last_visited_city;
        }

        private void comboBoxSourceCityCM_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxCargoMarketSourceCity.SelectedIndex >= 0)
            {
                comboBoxCargoMarketSourceCompany.SelectedIndex = -1;
                comboBoxCargoMarketSourceCompany.Text = "";

                SetupSourceCompaniesCM();
            }

            if (comboBoxCargoMarketSourceCompany.Items.Count > 0)
            {
                comboBoxCargoMarketSourceCompany.SelectedIndex = RandomValue.Next(comboBoxCargoMarketSourceCompany.Items.Count);
            }
        }

        private void SetupSourceCompaniesCM()
        {
            List<Company> CityCompanies = CitiesList.Find(x => x.CityName == comboBoxCargoMarketSourceCity.SelectedValue.ToString()).ReturnCompanies();
            List<Company> RealCompanies = CityCompanies.FindAll(x => !x.Excluded);

            DataTable combDT = new DataTable();
            DataColumn dc = new DataColumn("Company", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("CompanyName", typeof(string));
            combDT.Columns.Add(dc);

            foreach (Company company in RealCompanies)
            {
                combDT.Rows.Add(company.CompanyName, company.CompanyNameTranslated);
            }

            combDT.DefaultView.Sort = "CompanyName ASC";

            comboBoxCargoMarketSourceCompany.ValueMember = "Company";
            comboBoxCargoMarketSourceCompany.DisplayMember = "CompanyName";
            comboBoxCargoMarketSourceCompany.DataSource = combDT;
        }

        private void comboBoxSourceCompanyCM_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxCargoMarketSourceCompany.SelectedValue != null && ExternalCompanies.Count > 0)
            {
                PreparePossibleCargoes();
            }

            PrintCargoSeeds();
        }

        private void comboBoxCMTrailerTypes_SelectedIndexChanged(object sender, EventArgs e)
        {
            PreparePossibleCargoes();
        }

        private void PreparePossibleCargoes()
        {
            listBoxCargoMarketCargoListForCompany.Items.Clear();

            if (comboBoxCargoMarketSourceCompany.SelectedValue == null)
                return;

            ExtCompany t = ExternalCompanies.Find(x => x.CompanyName == comboBoxCargoMarketSourceCompany.SelectedValue.ToString());

            if (t != null)
            {
                List<string> oC = t.outCargo;

                if (oC != null)
                    foreach (string cargo in oC)
                    {
                        if (comboBoxCMTrailerTypes.SelectedValue != null && ExtCargoList.Count > 0)
                        {
                            ExtCargo temp = ExtCargoList.Find(x => x.CargoName == cargo);
                            if (temp != null)
                            {
                                if (temp.BodyTypes.Contains(comboBoxCMTrailerTypes.SelectedValue.ToString()))
                                    listBoxCargoMarketCargoListForCompany.Items.Add(cargo);
                            }
                        }
                    }
            }
        }

        /// <summary>
        /// 按 TruckCraft 参数生成货物市场种子；随机抖动不保证严格递增。
        /// </summary>
        private SaveNumber[] GenerateCargoSeeds(int _count, int _validMinutes, int _spacingMinutes)
        {
            _count = Math.Max(1, Math.Min(64, _count));
            _validMinutes = Math.Max(1, Math.Min(10080, _validMinutes));
            _spacingMinutes = Math.Max(1, Math.Min(1440, _spacingMinutes));

            SaveNumber gameTime = SiiNunitData.Economy.game_time;
            SaveNumber[] seeds = new SaveNumber[_count];

            for (int i = 0; i < _count; i++)
            {
                // Next 是左闭右开，+1 才是闭区间 [0, spacing]
                int jitter = RandomValue.Next(0, _spacingMinutes + 1);

                seeds[i] = gameTime
                         + _validMinutes
                         + ((long)i * _spacingMinutes)
                         + jitter;
            }

            return seeds;
        }

        /// 读界面上的三个参数生成种子。
        private SaveNumber[] GenerateCargoSeedsFromControls()
        {
            return GenerateCargoSeeds(
                decimal.ToInt32(numericCargoSeedsCount.Value),
                decimal.ToInt32(numericCargoSeedsValid.Value),
                decimal.ToInt32(numericCargoSeedsSpacing.Value));
        }

        private void PrintCargoSeeds()
        {
            listBoxCargoMarketSourceCargoSeeds.Items.Clear();

            if (comboBoxCargoMarketSourceCity.SelectedValue != null && comboBoxCargoMarketSourceCompany.SelectedValue != null)
            {
                City seedCity = CitiesList.Find(x => x.CityName == comboBoxCargoMarketSourceCity.SelectedValue.ToString());

                if (seedCity != null)
                {
                    Company seedCompany = seedCity.ReturnCompanies().Find(x => x.CompanyName == comboBoxCargoMarketSourceCompany.SelectedValue.ToString());

                    if (seedCompany != null)
                    {
                        foreach (SaveNumber cargoseed in seedCompany.CargoSeeds)
                        {
                            SaveNumber timeLeft = cargoseed - SiiNunitData.Economy.game_time;

                            listBoxCargoMarketSourceCargoSeeds.Items.Add("" + cargoseed.ToString().PadRight(12, ' ') + " | Time left " + (timeLeft / 60).ToString().PadLeft(2) + " h " +
                                (timeLeft % 60).ToString().PadLeft(2) + " m ");
                        }
                    }
                }
            }
        }

        private void buttonCargoMarketRandomizeCargoCompany_Click(object sender, EventArgs e)
        {
            List<Company> CityCompanies = CitiesList.Find(x => x.CityName == comboBoxCargoMarketSourceCity.SelectedValue.ToString()).ReturnCompanies();
            List<Company> RealCompanies = CityCompanies.FindAll(x => !x.Excluded);

            Company target = RealCompanies.Find(x => x.CompanyName == comboBoxCargoMarketSourceCompany.SelectedValue.ToString());

            if (target == null)
                return;

            target.CargoSeeds = GenerateCargoSeedsFromControls();
            CargoMarketEdited = true;

            PrintCargoSeeds();
        }

        private void buttonCargoMarketResetCargoCompany_Click(object sender, EventArgs e)
        {
            List<Company> CityCompanies = CitiesList.Find(x => x.CityName == comboBoxCargoMarketSourceCity.SelectedValue.ToString()).ReturnCompanies();
            List<Company> RealCompanies = CityCompanies.FindAll(x => !x.Excluded);

            Company target = RealCompanies.Find(x => x.CompanyName == comboBoxCargoMarketSourceCompany.SelectedValue.ToString());

            if (target == null)
                return;

            target.CargoSeeds = new SaveNumber[0];
            CargoMarketEdited = true;

            PrintCargoSeeds();
        }

        private void buttonCargoMarketRandomizeCargoCity_Click(object sender, EventArgs e)
        {
            List<Company> CityCompanies = CitiesList.Find(x => x.CityName == comboBoxCargoMarketSourceCity.SelectedValue.ToString()).ReturnCompanies();
            List<Company> RealCompanies = CityCompanies.FindAll(x => !x.Excluded);

            foreach (Company company in RealCompanies)
            {
                company.CargoSeeds = GenerateCargoSeedsFromControls();
            }

            if (RealCompanies.Count > 0)
                CargoMarketEdited = true;

            PrintCargoSeeds();
        }

        private void buttonCargoMarketResetCargoCity_Click(object sender, EventArgs e)
        {
            List<Company> CityCompanies = CitiesList.Find(x => x.CityName == comboBoxCargoMarketSourceCity.SelectedValue.ToString()).ReturnCompanies();
            List<Company> RealCompanies = CityCompanies.FindAll(x => !x.Excluded);

            foreach (Company company in RealCompanies)
            {
                company.CargoSeeds = new SaveNumber[0];
            }

            if (RealCompanies.Count > 0)
                CargoMarketEdited = true;

            PrintCargoSeeds();
        }

        private void FillTrailerTypesCM()
        {
            DataTable combDT = new DataTable();
            DataColumn dc = new DataColumn("TrailerType", typeof(string));
            combDT.Columns.Add(dc);

            dc = new DataColumn("TrailerTypeName", typeof(string));
            combDT.Columns.Add(dc);

            List<string> TrailerTypes = new List<string>();

            foreach (ExtCargo temp in ExtCargoList)
            {
                foreach (string temptype in temp.BodyTypes)
                {
                    if (TrailerTypes.FindIndex(x => x == temptype) == -1)
                        TrailerTypes.Add(temptype);
                }
            }

            foreach (string trailertype in TrailerTypes)
            {
                combDT.Rows.Add(trailertype, CultureInfo.InvariantCulture.TextInfo.ToTitleCase(trailertype));
            }

            combDT.DefaultView.Sort = "TrailerTypeName ASC";

            comboBoxCMTrailerTypes.ValueMember = "TrailerType";
            comboBoxCMTrailerTypes.DisplayMember = "TrailerTypeName";

            comboBoxCMTrailerTypes.DataSource = combDT;
        }
        //end Cargo Market tab
    }
}
