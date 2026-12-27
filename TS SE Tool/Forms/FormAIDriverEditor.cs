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
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool
{
    public partial class FormAIDriverEditor : Form
    {
        FormMain MainForm = Application.OpenForms.OfType<FormMain>().Single();

        private CheckBox[] ADRbuttonArray = new CheckBox[6];
        private CheckBox[,] SkillButtonArray = new CheckBox[5, 6];

        internal Driver driverData;

        internal FormAIDriverEditor(Driver _driver)
        {
            driverData = _driver;

            InitializeComponent();

            PrepareForm();
        }

        private void PrepareForm()
        {
            this.Icon = Properties.Resources.MainIco;

            CreateProfilePanelControls();
            FillFormProfileControls();

            MainForm.HelpTranslateControl(this);
            MainForm.HelpTranslateFormMethod(this, toolTipAIDriverEditor);

            // 司机技能面板按当前游戏套用 ETS2/ATS 文案映射（README 第 5 节）
            MainForm.ApplySkillTextMapping(this, true, toolTipAIDriverEditor);

            labelDriverNameText.Text = driverData.driverNameTranslated;

            buttonSave.DialogResult = DialogResult.OK;
            buttonCancel.DialogResult = DialogResult.Cancel;
        }

        private void CreateProfilePanelControls()
        {
            // 技能显示顺序：长途、贵重、易碎、加急、节油、危险品；数据槽 0 为 ADR，显示在最后一行。
            int pSkillsNameHeight = 64, pSkillsNameWidth = 64, pSkillsNameOffset = 5, pSkillsNamelOffset = 12;

            for (int i = 0; i < 6; i++)
            {
                int slot = (i + 1) % 6;   // 行 -> 技能槽位（ADR 槽位 0 放到最后一行）

                Panel Ppanel = new Panel();
                groupBoxDriverSkill.Controls.Add(Ppanel);

                Ppanel.Parent = groupBoxDriverSkill;
                Ppanel.Location = new Point(pSkillsNamelOffset, 17 + (pSkillsNameHeight + pSkillsNameOffset) * i);
                Ppanel.BorderStyle = BorderStyle.None;
                Ppanel.Size = new Size(pSkillsNameWidth, pSkillsNameHeight);
                // 用司机专用键，悬浮提示才会走 tooltipdriverSkillsPanel*（司机文案）
                Ppanel.Name = "driverSkillsPanel" + slot.ToString();

                Bitmap bgimg = new Bitmap(MainForm.SkillImgS[slot], pSkillsNameHeight, pSkillsNameWidth);
                Ppanel.BackgroundImage = bgimg;

                Label slabel = new Label();
                groupBoxDriverSkill.Controls.Add(slabel);
                // 司机技能标签使用 labelDriverSkill*，与玩家技能文案区分
                slabel.Name = "labelDriverSkill" + slot.ToString();
                slabel.Location = new Point(pSkillsNamelOffset * 2 + pSkillsNameWidth, 17 + (pSkillsNameHeight + pSkillsNameOffset) * i);
                slabel.AutoSize = true;
            }

            int bADRHeight = 48, bADRWidth = 48, pOffset = 6, lOffset = pSkillsNameWidth + pSkillsNamelOffset * 2;

            for (int i = 0; i < 6; i++)
            {
                CheckBox Ppanel = new CheckBox();
                groupBoxDriverSkill.Controls.Add(Ppanel);

                Ppanel.Parent = groupBoxDriverSkill;

                Ppanel.Location = new Point(lOffset + (bADRWidth + pOffset) * i, 17 + 14 + (pSkillsNameHeight + pSkillsNameOffset) * 5);
                Ppanel.Appearance = Appearance.Button;
                Ppanel.FlatStyle = FlatStyle.Flat;
                Ppanel.Size = new Size(bADRWidth, bADRHeight);
                Ppanel.Name = "buttonADR" + i.ToString();
                Ppanel.Checked = false;
                Ppanel.Padding = new Padding(0, 0, 1, 2);
                Ppanel.BackgroundImageLayout = ImageLayout.Stretch;

                Ppanel.BackgroundImage = MainForm.SkillImgSBG[0];
                Ppanel.Image = MainForm.ADRImgSGrey[i];
                Ppanel.FlatAppearance.BorderSize = 0;

                Ppanel.MouseEnter += new EventHandler(ADRbutton_MouseEnter);
                Ppanel.MouseLeave += new EventHandler(ADRbutton_MouseLeave);
                Ppanel.Click += new EventHandler(ADRbutton_Click);
                Ppanel.CheckedChanged += new EventHandler(ADRbutton_CheckedChanged);
                Ppanel.MouseHover += new EventHandler(ADRbutton_MouseHover);

                ADRbuttonArray[i] = Ppanel;
            }

            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < 6; j++)
                {
                    CheckBox Ppanel = new CheckBox();
                    groupBoxDriverSkill.Controls.Add(Ppanel);

                    Ppanel.Parent = groupBoxDriverSkill;

                    Ppanel.Location = new Point(lOffset + (bADRWidth + pOffset) * j, 17 + 14 + (pSkillsNameHeight + pSkillsNameOffset) * i);
                    Ppanel.Appearance = Appearance.Button;
                    Ppanel.FlatStyle = FlatStyle.Flat;
                    Ppanel.Size = new Size(bADRWidth, bADRHeight);
                    Ppanel.Name = "buttonSkill" + i.ToString() + j.ToString();
                    Ppanel.Checked = false;
                    Ppanel.Padding = new Padding(0, 0, 1, 2);
                    Ppanel.BackgroundImageLayout = ImageLayout.Zoom;

                    Ppanel.BackgroundImage = MainForm.SkillImgSBG[0];
                    Ppanel.FlatAppearance.BorderSize = 0;

                    Ppanel.MouseEnter += new EventHandler(Skillbutton_MouseEnter);
                    Ppanel.MouseLeave += new EventHandler(Skillbutton_MouseLeave);
                    Ppanel.Click += new EventHandler(Skillbutton_Click);
                    Ppanel.CheckedChanged += new EventHandler(Skillbutton_CheckedChanged);

                    SkillButtonArray[i, j] = Ppanel;
                }
            }

            FitDriverSkillGroupBox();
        }

        /// <summary>
        /// 按实际控件位置计算技能框高度，避免 AutoScaleMode.Font 缩放后裁切第六行。
        /// </summary>
        private void FitDriverSkillGroupBox()
        {
            int bottom = 0;

            foreach (Control control in groupBoxDriverSkill.Controls)
            {
                if (control is Panel || control is CheckBox)
                {
                    if (control.Bottom > bottom)
                        bottom = control.Bottom;
                }
            }

            if (bottom <= 0)
                return;

            // 12 px keeps the final row off the group box border
            groupBoxDriverSkill.Height = bottom + 12;

            // Make sure the taller skills box and the bottom buttons still fit the window.
            int requiredHeight = tableLayoutPanel1.Padding.Vertical +
                (int)tableLayoutPanel1.RowStyles[0].Height +
                groupBoxDriverSkill.Height + groupBoxDriverSkill.Margin.Vertical +
                (int)tableLayoutPanel1.RowStyles[2].Height + 12;

            if (ClientSize.Height < requiredHeight)
                ClientSize = new Size(ClientSize.Width, requiredHeight);
        }

        private void FillFormProfileControls()
        {
            char[] ADR = Convert.ToString(driverData.adr.ClampToInt64(), 2).PadLeft(6, '0').ToCharArray();

            for (int i = 0; i < 6; i++)
            {
                if (driverData.getADRbit(i))
                    ADRbuttonArray[i].Checked = true;
            }

            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < driverData.playerSkills[i + 1]; j++)
                {
                    SkillButtonArray[i, j].Checked = true;
                }
            }
        }

        //Skill buttons
        private void Skillbutton_Click(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            int skillIndex = SaveNumber.Parse(thisbutton.Name.Substring(11, 1)).ClampToInt32();
            byte buttonIndex = SaveNumber.Parse(thisbutton.Name.Substring(12, 1)).ClampToByte();

            SaveNumber[] tmp = driverData.playerSkills;

            if (thisbutton.Checked)
            {
                for (int j = 0; j < buttonIndex; j++)
                    SkillButtonArray[skillIndex, j].Checked = true;

                tmp[++skillIndex] = ++buttonIndex;
            }
            else
            {
                for (int j = 5; j >= buttonIndex; j--)
                    SkillButtonArray[skillIndex, j].Checked = false;

                tmp[++skillIndex] = buttonIndex;
            }

            driverData.playerSkills = tmp;
        }

        private void Skillbutton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            if (thisbutton.Checked)
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[3];
            else
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[0];
        }

        private void Skillbutton_MouseEnter(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            int skillIndex = SaveNumber.Parse(thisbutton.Name.Substring(11, 1)).ClampToInt32();
            byte buttonIndex = SaveNumber.Parse(thisbutton.Name.Substring(12, 1)).ClampToByte();

            for (int j = 0; j <= buttonIndex; j++)
            {
                if (!SkillButtonArray[skillIndex, j].Checked)
                    SkillButtonArray[skillIndex, j].BackgroundImage = MainForm.SkillImgSBG[1];
            }

            for (int j = buttonIndex; j < 6; j++)
            {
                if (SkillButtonArray[skillIndex, j].Checked)
                    SkillButtonArray[skillIndex, j].BackgroundImage = MainForm.SkillImgSBG[0];
            }
        }

        private void Skillbutton_MouseLeave(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;


            int i = SaveNumber.Parse(thisbutton.Name.Substring(11, 1)).ClampToInt32();

            for (int j = 0; j <= SaveNumber.Parse(thisbutton.Name.Substring(12, 1)).ClampToInt32(); j++)
            {
                if (!SkillButtonArray[i, j].Checked)
                {
                    SkillButtonArray[i, j].BackgroundImage = MainForm.SkillImgSBG[0];
                }
            }

            for (int j = SaveNumber.Parse(thisbutton.Name.Substring(12, 1)).ClampToInt32(); j < 6; j++)
            {
                if (SkillButtonArray[i, j].Checked)
                {
                    SkillButtonArray[i, j].BackgroundImage = MainForm.SkillImgSBG[3];
                }

            }
        }

        private void ADRbutton_Click(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            byte adrIndex = SaveNumber.Parse(thisbutton.Name.Substring(9, 1)).ClampToByte();

            if (thisbutton.Checked)
                driverData.setADRbit(adrIndex, true);
            else
                driverData.setADRbit(adrIndex, false);

            thisbutton.BackgroundImage = MainForm.SkillImgSBG[1];
        }

        private void ADRbutton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            byte adrIndex = SaveNumber.Parse(thisbutton.Name.Substring(9, 1)).ClampToByte();

            if (thisbutton.Checked)
            {
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[3];
                thisbutton.Image = MainForm.ADRImgS[adrIndex];
            }
            else
            {
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[0];
                thisbutton.Image = MainForm.ADRImgSGrey[adrIndex];
            }
        }

        private void ADRbutton_MouseEnter(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            thisbutton.BackgroundImage = MainForm.SkillImgSBG[1];
        }

        private void ADRbutton_MouseHover(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            byte adrIndex = SaveNumber.Parse(thisbutton.Name.Substring(9, 1)).ClampToByte();

            if (thisbutton.Checked)
            {
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[1];
                thisbutton.Image = MainForm.ADRImgS[adrIndex];
            }
            else
            {
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[1];
                thisbutton.Image = MainForm.ADRImgSGrey[adrIndex];
            }
        }

        private void ADRbutton_MouseLeave(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            if (thisbutton.Checked)
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[3];
            else
                thisbutton.BackgroundImage = MainForm.SkillImgSBG[0];
        }

        //end Skill buttons
    }
}
