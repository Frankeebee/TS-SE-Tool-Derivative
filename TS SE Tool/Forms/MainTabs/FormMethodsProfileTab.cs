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
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using TS_SE_Tool.Utilities;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool
{
    public partial class FormMain
    {
        //Profile tab
        private void CreateProfilePanelControls()
        {
            // In-game skill page order (game 1.62, see development-README section 5) is:
            //   Long Distance, High Value Cargo, Fragile Cargo, Just-In-Time Delivery,
            //   Ecodriving, then Hazardous Cargo (ADR) last.
            // The tool keeps the ADR certificate at data slot 0 (SkillImgS[0] / labelProfileSkill0 /
            // ADRbuttonArray), so every display row draws slot (row + 1) % 6:
            // rows 0..4 = skill slots 1..5, the last row = ADR (slot 0).
            // ETS2/ATS wording for slots 5 and 0 is resolved by ApplySkillTextMapping.
            int pSkillsNameHeight = 64, pSkillsNameWidth = 64, pSkillsNameOffset = 5, pSkillsNamelOffset = 12;
            
            for (int i = 0; i < 6; i++)
            {
                int slot = (i + 1) % 6;   // row -> skill slot (see the note above)

                Panel Ppanel = new Panel();
                groupBoxProfileSkill.Controls.Add(Ppanel);

                Ppanel.Parent = groupBoxProfileSkill;
                Ppanel.Location = new Point(pSkillsNamelOffset, 17 + (pSkillsNameHeight + pSkillsNameOffset) * i);
                Ppanel.BorderStyle = BorderStyle.None;
                Ppanel.Size = new Size(pSkillsNameWidth, pSkillsNameHeight);
                Ppanel.Name = "profileSkillsPanel" + slot.ToString();

                Bitmap bgimg = new Bitmap(SkillImgS[slot], pSkillsNameHeight, pSkillsNameWidth);
                Ppanel.BackgroundImage = bgimg;

                Label slabel = new Label();
                groupBoxProfileSkill.Controls.Add(slabel);
                slabel.Name = "labelProfileSkill" + slot.ToString();
                slabel.Location = new Point(pSkillsNamelOffset * 2 + pSkillsNameWidth, 17 + (pSkillsNameHeight + pSkillsNameOffset) * i);
                slabel.AutoSize = true;
            }

            int bADRHeight = 48, bADRWidth = 48, pOffset = 6, lOffset = pSkillsNameWidth + pSkillsNamelOffset * 2;
            
            for (int i = 0; i < 6; i++)
            {
                CheckBox Ppanel = new CheckBox();
                groupBoxProfileSkill.Controls.Add(Ppanel);

                Ppanel.Parent = groupBoxProfileSkill;

                // ADR (Hazardous Cargo) is the last row in game, so its class buttons move
                // from row 0 down to the last row; the five skills take rows 0..4 below.
                Ppanel.Location = new Point(lOffset + (bADRWidth + pOffset) * i, 17 + 14 + (pSkillsNameHeight + pSkillsNameOffset) * 5);
                Ppanel.Appearance = Appearance.Button;
                Ppanel.FlatStyle = FlatStyle.Flat;
                Ppanel.Size = new Size(bADRWidth, bADRHeight);
                Ppanel.Name = "buttonADR" + i.ToString();
                Ppanel.Checked = false;
                Ppanel.Padding = new Padding(0, 0, 1, 2);
                Ppanel.BackgroundImageLayout = ImageLayout.Stretch;

                Ppanel.BackgroundImage = SkillImgSBG[0];
                Ppanel.Image = ADRImgSGrey[i];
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
                    groupBoxProfileSkill.Controls.Add(Ppanel);

                    Ppanel.Parent = groupBoxProfileSkill;

                    Ppanel.Location = new Point(lOffset + (bADRWidth + pOffset) * j, 17 + 14 + (pSkillsNameHeight + pSkillsNameOffset) * i);
                    Ppanel.Appearance = Appearance.Button;
                    Ppanel.FlatStyle = FlatStyle.Flat;
                    Ppanel.Size = new Size(bADRWidth, bADRHeight);
                    Ppanel.Name = "buttonSkill" + i.ToString() + j.ToString();
                    Ppanel.Checked = false;
                    Ppanel.Padding = new Padding(0, 0, 1, 2);
                    Ppanel.BackgroundImageLayout = ImageLayout.Zoom;

                    Ppanel.BackgroundImage = SkillImgSBG[0];
                    Ppanel.FlatAppearance.BorderSize = 0;
                    
                    Ppanel.MouseEnter += new EventHandler(Skillbutton_MouseEnter);
                    Ppanel.MouseLeave += new EventHandler(Skillbutton_MouseLeave);
                    Ppanel.Click += new EventHandler(Skillbutton_Click);
                    Ppanel.CheckedChanged += new EventHandler(Skillbutton_CheckedChanged);

                    SkillButtonArray[i, j] = Ppanel;
                }
            }

            FitProfileSkillGroupBox();
        }

        /// <summary>
        /// 按实际控件位置计算分组框高度，避免缩放后裁切末行。
        /// </summary>
        private void FitProfileSkillGroupBox()
        {
            int bottom = 0;

            foreach (Control control in groupBoxProfileSkill.Controls)
            {
                // labels are AutoSize and sit above their icon; only the real grid cells count
                if (control is Panel || control is CheckBox)
                {
                    if (control.Bottom > bottom)
                        bottom = control.Bottom;
                }
            }

            if (bottom <= 0)
                return;

            // 12 px keeps the final row off the group box border
            int needed = bottom + 12;

            if (needed > groupBoxProfileSkill.Height)
                groupBoxProfileSkill.Height = needed;

            LayoutProfileTab();
        }

        /// <summary>
        /// Keeps the profile columns inside the page viewport. The colour column ends with
        /// "+ slot" and "Share colors", so its bottom must stay above the page edge; both
        /// buttons are then visible without scrolling.
        /// </summary>
        private void LayoutProfileTab()
        {
            if (tabPageProfile == null || tabPageProfile.IsDisposed ||
                groupBoxProfileUserColorsShort == null || groupBoxProfileUserColorsShort.IsDisposed)
                return;

            const int margin = 6;

            int pageWidth = tabPageProfile.ClientSize.Width;
            int pageHeight = tabPageProfile.ClientSize.Height;
            int colorsWidth = groupBoxProfileUserColorsShort.Width;
            int colorsHeight = Math.Max(140, pageHeight - margin * 2);

            int colorsLeft = Math.Min(432,
                Math.Max(margin + 200, pageWidth - margin - colorsWidth));

            groupBoxProfileUserColorsShort.Location = new Point(colorsLeft, margin);
            groupBoxProfileUserColorsShort.Height = colorsHeight;

            if (groupBoxProfileSkill != null)
            {
                int skillWidth = colorsLeft - groupBoxProfileSkill.Left - margin;

                if (skillWidth >= 200 && groupBoxProfileSkill.Width != skillWidth)
                    groupBoxProfileSkill.Width = skillWidth;
            }

            // Two compact fixed rows keep both buttons fully visible even when the page is
            // shorter than the designer size after font auto-scaling.
            if (tableLayoutPanelUserColors != null && tableLayoutPanelUserColors.RowStyles.Count >= 3)
            {
                tableLayoutPanelUserColors.RowStyles[1].Height = 42F;
                tableLayoutPanelUserColors.RowStyles[2].Height = 42F;
            }
        }

        private void ProfilePage_SizeChanged(object sender, EventArgs e)
        {
            LayoutProfileTab();
        }

        private void FillFormProfileControls()
        {
            // The grid may have been rescaled since it was built (AutoScaleMode.Font), so re-fit
            // the skill box whenever the page is actually drawn.
            FitProfileSkillGroupBox();

            FormUpdatePlayerLevel();

            char[] ADR = Convert.ToString(SiiNunitData.Economy.adr.ClampToInt64(), 2).PadLeft(6, '0').ToCharArray();

            Array.Reverse(ADR);

            for (int i = 0; i < ADR.Length; i++)
            {
                if (ADR[i] == '1')
                    ADRbuttonArray[i].Checked = true;
            }

            for (int i = 0; i < 5; i++)
            {
                for (int j = 0; j < SiiNunitData.Economy._playerSkills[i + 1]; j++)
                {
                    SkillButtonArray[i, j].Checked = true;
                }
            }

            panelProfileUserColors.VerticalScroll.Value = 0;
            panelProfileUserColors.AutoScrollPosition = new Point(0, 0);

            CreateUserColorsButtons();

            UpdateUserColorsButtons();
        }

        // 存档里最近一次解析出的等级英文名称，作为取当前语言译文的键。
        private string playerLevelNameKey;

        /// <summary>
        /// 语言切换后按当前 UI 语言刷新等级名称标签。尚未加载存档时保持占位符。
        /// </summary>
        private void ApplyPlayerLevelNameText()
        {
            if (labelPlayerLevelName == null)
                return;

            labelPlayerLevelName.Text = SiiNunitData == null || string.IsNullOrEmpty(playerLevelNameKey)
                ? "*****"
                : GetLocalizedPlayerLevelName(playerLevelNameKey);
        }

        private void FormUpdatePlayerLevel()
        {
            if (SiiNunitData == null)
                return;

            int[] playerLvlPlus = SiiNunitData.Economy.getPlayerLvl();
            int playerlvl = playerLvlPlus[0];

            // In-game max level is 150; saves with (hacked) XP beyond that are shown as 150
            // and their extrapolated next-level requirement is not displayed.
            if (playerlvl > 150)
                playerlvl = 150;

            for (int i = PlayerLevelNames.Count - 1; i >= 0; i--)
                if (PlayerLevelNames[i].LevelLimit <= playerlvl)
                {
                    // 名称按当前 UI 语言显示，lang 里没有译文时仍是英文原名
                    playerLevelNameKey = PlayerLevelNames[i].LevelName;
                    labelPlayerLevelName.Text = GetLocalizedPlayerLevelName(playerLevelNameKey);
                    panelPlayerLevel.BackColor = PlayerLevelNames[i].NameColor;
                    break;
                }

            labelPlayerLevelNumber.Text = playerlvl.ToString();

            labelPlayerExperience.Text = SiiNunitData.Economy.experience_points.ToString();

            // Above the cap there is no next level to show (level 150 itself still has one, matching
            // Economy.setPlayerExp, which keeps writing XP at exactly 150).
            labelPlayerExperienceNxtLvlThreshhold.Text = playerLvlPlus[0] > 150 ? "—" : playerLvlPlus[1].ToString();
        }

        private void CreateUserColorsButtons()
        {
            int padding = 3, width = 24, height = 24, spacing = 4;
            int usableSpace = groupBoxProfileUserColorsShort.Bounds.Width;
                        
            if (MainSaveFileInfoData.Version >= 49)
            {
                int ucc = SiiNunitData.Economy.user_colors.Count / 4;
                int btnNumber = 0;

                for (int i = 0; i < ucc; i++)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        Button rb = new Button();
                        rb.Name = "buttonUC" + btnNumber.ToString();
                        rb.Text = null;

                        int x = padding + j * width + spacing * j;
                        int y = (spacing + height) * (i);

                        rb.Location = new Point(padding + j * width + spacing * j, (spacing + height) * i);
                        rb.Size = new Size(width, height);
                        rb.FlatStyle = FlatStyle.Flat;
                        rb.Enabled = false;

                        rb.Click += new EventHandler(SelectColor);

                        panelProfileUserColors.Controls.Add(rb);
                        btnNumber++;
                    }
                }

                tableLayoutPanelUserColors.RowStyles[1].Height = 42;

                if (ucc >= 40)
                    buttonAddUserColor.Enabled = false;
                else
                    buttonAddUserColor.Enabled = true;

                panelProfileUserColors.VerticalScroll.Maximum = 1500; //Virtual height
                panelProfileUserColors.MouseWheel += new MouseEventHandler(this.panelProfileUserColors_MouseWheel);
            }
            else
                for (int i = 0; i < SiiNunitData.Economy.user_colors.Count; i++)
                {
                    Button rb = new Button();
                    rb.Name = "buttonUC" + i.ToString();
                    rb.Text = null;
                    rb.Location = new Point((usableSpace - width * 3) / 2, 8 + (padding * 2 + height * 2) * i);
                    rb.Size = new Size(width * 3, height * 2);
                    rb.FlatStyle = FlatStyle.Flat;
                    rb.Enabled = false;

                    rb.Click += new EventHandler(SelectColor);

                    panelProfileUserColors.Controls.Add(rb);
                }
        }

        private void panelProfileUserColors_MouseWheel(object sender, MouseEventArgs e)
        {
            if (e.Delta != 0)
            {
                int scroll = 28;
                int location = Math.Abs(panelProfileUserColors.AutoScrollPosition.Y);

                if (e.Delta < 0)
                {
                    if (location + scroll < panelProfileUserColors.VerticalScroll.Maximum)
                    {
                        location += scroll;
                        panelProfileUserColors.VerticalScroll.Value = location;
                    }
                    else
                    {
                        location = panelProfileUserColors.VerticalScroll.Maximum;
                        panelProfileUserColors.AutoScrollPosition = new Point(0, location);
                    }
                }
                else
                {
                    if (location - scroll > 0)
                    {
                        location -= scroll;
                        panelProfileUserColors.VerticalScroll.Value = location;
                    }
                    else
                    {
                        location = 0;
                        panelProfileUserColors.AutoScrollPosition = new Point(0, location);
                    }
                }
            }
        }

        private void buttonProfileShareColors_Click(object sender, EventArgs e)
        {
            FormShareUserColors FormWindow = new FormShareUserColors();
            FormWindow.ShowDialog();
            UpdateUserColorsButtons();
        }

        private void UpdateUserColorsButtons()
        {
            if (MainSaveFileInfoData.Version >= 49)
            {
                int padding = 3, width = 24, height = 24, spacing = 4;

                for (int i = 0; i < SiiNunitData.Economy.user_colors.Count; i++)
                {
                    Button btn = null;
                    string btnname = "buttonUC" + i.ToString();

                    if (panelProfileUserColors.Controls.ContainsKey(btnname))
                    {
                        btn = panelProfileUserColors.Controls[btnname] as Button;

                        applyButtonVisuals(btn, i);
                    }
                    else
                    {
                        for (int j = 0; j < 4; j++)
                        {
                            btn = new Button();
                            btn.Name = "buttonUC" + i.ToString();
                            btn.Text = null;

                            int x = padding + j * width + spacing * j;
                            int y = (spacing + height) * (i / 4);

                            btn.Location = new Point(x, y);
                            btn.Size = new Size(width, height);
                            btn.FlatStyle = FlatStyle.Flat;
                            btn.Enabled = false;

                            btn.Click += new EventHandler(SelectColor);

                            panelProfileUserColors.Controls.Add(btn);

                            applyButtonVisuals(btn, i);

                            i++;
                        }

                        i--;
                    }
                }

                //Scroll panel to the top to properly add buttons
                panelProfileUserColors.AutoScrollPosition = new Point(0, 0);

                panelProfileUserColors.VerticalScroll.Maximum = (height + spacing) * SiiNunitData.Economy.user_colors.Count / 4;

                //Return to top position
                int location = panelProfileUserColors.VerticalScroll.Maximum - panelProfileUserColors.Height;

                if (location > 0)
                {
                    panelProfileUserColors.AutoScrollPosition = new Point(0, location);
                    panelProfileUserColors.VerticalScroll.Value = location;
                }
                //
            }
            else
            {
                int padding = 6, width = 23;

                for (int i = 0; i < SiiNunitData.Economy.user_colors.Count; i++)
                {
                    Button btn = null;
                    string btnname = "buttonUC" + i.ToString();

                    if (panelProfileUserColors.Controls.ContainsKey(btnname))
                    {
                        btn = panelProfileUserColors.Controls[btnname] as Button;
                    }
                    else
                    {
                        btn.Name = "buttonUC" + i.ToString();
                        btn.Text = null;
                        btn.Location = new Point(6 + (padding + width) * (i), 19);
                        btn.Size = new Size(width, 23);
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.Enabled = false;
                        btn.Click += new EventHandler(SelectColor);

                        panelProfileUserColors.Controls.Add(btn);
                    }

                    if (btn != null)
                    {
                        applyButtonVisuals(btn, i);
                    }
                }
            }

            void applyButtonVisuals(Button _btn, int _idx)
            {
                _btn.Enabled = true;

                if (SiiNunitData.Economy.user_colors[_idx].color.A == 0)
                {
                    _btn.Text = "X";
                    _btn.BackColor = Color.FromKnownColor(KnownColor.Control);
                }
                else
                {
                    _btn.Text = "";
                    _btn.BackColor = SiiNunitData.Economy.user_colors[_idx].color;
                }
            }
        }

        private void DeleteUserColorsButtons()
        {
            short counter = 0;
            do
            {
                try
                {
                    Control[] tempArray = panelProfileUserColors.Controls.Find("buttonUC" + counter, false);

                    if (tempArray.Length > 0)
                    {
                        panelProfileUserColors.Controls.Remove(tempArray[0]);
                        counter++;
                    }
                    else
                    {
                        break;
                    }
                }
                catch
                {
                    break;
                }

            } while (true);
        }

        internal void SelectColor(object sender, EventArgs e)
        {
            Button obj = sender as Button;
            Color BC = obj.BackColor;

            if (obj.Text != "")
                BC = Color.White;

            OpenPainter.ColorPicker.FormColorPicker frm = new OpenPainter.ColorPicker.FormColorPicker(BC);
            frm.Font = SystemFonts.DialogFont;

            if (frm.ShowDialog() == DialogResult.OK)
            {
                int index = SaveNumber.Parse(obj.Name.Substring(8)).ClampToInt32();

                SiiNunitData.Economy.user_colors[index].color = frm.PrimaryColor;

                if (frm.PrimaryColor.A != 0)
                {
                    obj.Text = "";
                    obj.BackColor = frm.PrimaryColor;
                }
                else
                {
                    obj.Text = "X";
                    obj.BackColor = Color.FromKnownColor(KnownColor.Control);
                }
            }

            if (MainSaveFileInfoData.Version >= 49)
            {
                RemoveUserColorUnused4slot();
                RemoveUserColorUnused4slotUI();
                UpdateUserColorsButtons();
            }
        }

        private void buttonAddUserColor_Click(object sender, EventArgs e)
        {
            AddUserColor4slot();
        }

        internal void AddUserColor4slot()
        {
            for (int i = 0; i < 4; i++)
            {
                SiiNunitData.Economy.user_colors.Add(new Save.DataFormat.SCS_Color(0, 0, 0, 0));
            }

            //Scroll panel to the top to properly add buttons
            panelProfileUserColors.AutoScrollPosition = new Point(0, 0);

            UpdateUserColorsButtons();


            //Return to top position
            int location = panelProfileUserColors.VerticalScroll.Maximum - panelProfileUserColors.Height;

            if (location > 0)
            {
                panelProfileUserColors.AutoScrollPosition = new Point(0, location);
                panelProfileUserColors.VerticalScroll.Value = location;
            }
        }

        internal void RemoveUserColorUnused4slot()
        {
            int counter = SiiNunitData.Economy.user_colors.Count - 1;
            int slotCount = SiiNunitData.Economy.user_colors.Count / 4;

            try
            {
                for (int iCol = 0; iCol < slotCount; iCol++)
                {
                    bool delete = false;

                    for (int i = 0; i < 4; i++)
                    {
                        if (SiiNunitData.Economy.user_colors[counter - i].color.A == 0)
                        {
                            delete = true;
                        }
                        else
                        {
                            delete = false;
                            break;
                        }
                    }

                    counter = counter - 4;

                    if (delete)
                    {
                        for (int i = 4; i > 0; i--)
                        {
                            int btnNumber = counter + i;
                            SiiNunitData.Economy.user_colors.RemoveAt(btnNumber);
                        }
                    }
                    else
                    {
                        break;
                    }
                }
            }
            catch
            { }
        }

        internal void RemoveUserColorUnused4slotUI()
        {
            List<string> btnList = new List<string>();

            foreach (Control ctrl in panelProfileUserColors.Controls)
            {
                btnList.Add(ctrl.Name.Substring(8, ctrl.Name.Length - 8));
            }

            foreach (string btnNumber in btnList)
            {
                if (SaveNumber.Parse(btnNumber).ClampToInt32() >= SiiNunitData.Economy.user_colors.Count)
                    panelProfileUserColors.Controls.Remove(panelProfileUserColors.Controls.Find("buttonUC" + btnNumber.ToString(), false)[0]);
            }

            if (SiiNunitData.Economy.user_colors.Count / 4 >= 40)
                buttonAddUserColor.Enabled = false;
            else
                buttonAddUserColor.Enabled = true;
        }

        //Profile buttons
        private void buttonPlayerLvlPlus01_Click(object sender, EventArgs e)
        {
            SiiNunitData.Economy.setPlayerExp(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() + 1);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlPlus10_Click(object sender, EventArgs e)
        {
            SiiNunitData.Economy.setPlayerExp(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() + 10);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMax_Click(object sender, EventArgs e)
        {
            SiiNunitData.Economy.setPlayerExp(150);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMinus01_Click(object sender, EventArgs e)
        {
            SiiNunitData.Economy.setPlayerExp(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() - 1);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMinus10_Click(object sender, EventArgs e)
        {
            SiiNunitData.Economy.setPlayerExp(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() - 10);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMin_Click(object sender, EventArgs e)
        {
            SiiNunitData.Economy.setPlayerExp(0);

            FormUpdatePlayerLevel();
        }
        // end profile buttons

        //Skill buttons
        private void Skillbutton_Click(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            int skillIndex = SaveNumber.Parse(thisbutton.Name.Substring(11, 1)).ClampToInt32();
            byte buttonIndex = SaveNumber.Parse(thisbutton.Name.Substring(12, 1)).ClampToByte();

            if (thisbutton.Checked)
            {
                for (int j = 0; j < buttonIndex; j++)                
                    SkillButtonArray[skillIndex, j].Checked = true;

                SiiNunitData.Economy._playerSkills[++skillIndex] = ++buttonIndex;
            }
            else
            {
                for (int j = 5; j >= buttonIndex; j--)                
                    SkillButtonArray[skillIndex, j].Checked = false;

                SiiNunitData.Economy._playerSkills[++skillIndex] = buttonIndex;
            }
        }

        private void Skillbutton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            if (thisbutton.Checked)            
                thisbutton.BackgroundImage = SkillImgSBG[3];            
            else            
                thisbutton.BackgroundImage = SkillImgSBG[0];
        }

        private void Skillbutton_MouseEnter(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            int skillIndex = SaveNumber.Parse(thisbutton.Name.Substring(11, 1)).ClampToInt32();
            byte buttonIndex = SaveNumber.Parse(thisbutton.Name.Substring(12, 1)).ClampToByte();

            for (int j = 0; j <= buttonIndex; j++)
            {
                if (!SkillButtonArray[skillIndex, j].Checked)                
                    SkillButtonArray[skillIndex, j].BackgroundImage = SkillImgSBG[1];
            }

            for (int j = buttonIndex; j < 6; j++)
            {
                if (SkillButtonArray[skillIndex, j].Checked)                
                    SkillButtonArray[skillIndex, j].BackgroundImage = SkillImgSBG[0];                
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
                    SkillButtonArray[i, j].BackgroundImage = SkillImgSBG[0];
                }
            }

            for (int j = SaveNumber.Parse(thisbutton.Name.Substring(12, 1)).ClampToInt32(); j < 6; j++)
            {
                if (SkillButtonArray[i, j].Checked)
                {
                    SkillButtonArray[i, j].BackgroundImage = SkillImgSBG[3];
                }

            }
        }

        private void ADRbutton_Click(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            if (TextUtilities.ExtractFirstNumber(thisbutton.Name, out int number))
            {
                char[] ADR = Convert.ToString(SiiNunitData.Economy._playerSkills[0].ClampToInt64(), 2).PadLeft(6, '0').ToCharArray();

                Array.Reverse(ADR);

                if (thisbutton.Checked)
                    ADR[number] = '1';
                else
                    ADR[number] = '0';

                Array.Reverse(ADR);
                SiiNunitData.Economy._playerSkills[0] = Convert.ToByte(new string(ADR), 2);

                thisbutton.BackgroundImage = SkillImgSBG[1];
            }            
        }

        private void ADRbutton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            byte adrIndex = SaveNumber.Parse(thisbutton.Name.Substring(9, 1)).ClampToByte();

            if (thisbutton.Checked)
            {
                thisbutton.BackgroundImage = SkillImgSBG[3];
                thisbutton.Image = ADRImgS[adrIndex];
            }
            else
            {
                thisbutton.BackgroundImage = SkillImgSBG[0];
                thisbutton.Image = ADRImgSGrey[adrIndex];
            }
        }

        private void ADRbutton_MouseEnter(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            thisbutton.BackgroundImage = SkillImgSBG[1];
        }

        private void ADRbutton_MouseHover(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            byte adrIndex = SaveNumber.Parse(thisbutton.Name.Substring(9, 1)).ClampToByte();

            if (thisbutton.Checked)
            {
                thisbutton.BackgroundImage = SkillImgSBG[1];
                thisbutton.Image = ADRImgS[adrIndex];
            }
            else
            {
                thisbutton.BackgroundImage = SkillImgSBG[1];
                thisbutton.Image = ADRImgSGrey[adrIndex];
            }
        }

        private void ADRbutton_MouseLeave(object sender, EventArgs e)
        {
            CheckBox thisbutton = sender as CheckBox;

            if (thisbutton.Checked)
                thisbutton.BackgroundImage = SkillImgSBG[3];
            else
                thisbutton.BackgroundImage = SkillImgSBG[0];
        }

        //end Skill buttons
        //end Profile tab
    }
}

