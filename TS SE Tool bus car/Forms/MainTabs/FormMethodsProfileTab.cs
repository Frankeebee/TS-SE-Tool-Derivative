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
        // v1.62 bus build: six bus skills, THREE levels each (the game UI draws three
        // pips under every skill icon), on the same grid the truck build used
        // (icon + name on the left, level buttons on the right).
        //   0 Longer Duties        -> economy.long_duty
        //   1 Demanding Timetables -> economy.tight_schedule
        //   2 Premium Service      -> economy.satisfaction_decrease
        //   3 Cushioned Journey    -> economy.low_acceleration
        //   4 Passenger Favourite  -> economy.satisfaction_increase
        //   5 Ecodriving           -> economy.ecodriving
        // (this order is both the in-save field order and the in-game UI row order, verified
        //  against decrypted bus saves; the icon slot mapping lives in MethodsReadWrite)
        private void CreateProfilePanelControls()
        {
            int skillIconSize = 64, skillIconOffset = 5, skillIconLeft = 12;
            int levelWidth = 48, levelHeight = 48, levelOffset = 6;

            for (int i = 0; i < 6; i++)
            {
                int rowTop = 17 + (skillIconSize + skillIconOffset) * i;
                int buttonLeft = skillIconLeft * 2 + skillIconSize;

                Panel iconPanel = new Panel();
                iconPanel.Location = new Point(skillIconLeft, rowTop);
                iconPanel.BorderStyle = BorderStyle.None;
                iconPanel.Size = new Size(skillIconSize, skillIconSize);
                iconPanel.Name = "profileSkillsPanel" + i.ToString();
                groupBoxProfileSkill.Controls.Add(iconPanel);

                try
                {
                    iconPanel.BackgroundImage = new Bitmap(SkillImgS[i], skillIconSize, skillIconSize);
                }
                catch
                { }

                Label skillLabel = new Label();
                skillLabel.Name = "labelProfileSkill" + i.ToString();
                skillLabel.Location = new Point(buttonLeft, rowTop - 1);
                skillLabel.AutoSize = true;
                skillLabel.BackColor = Color.Transparent;
                groupBoxProfileSkill.Controls.Add(skillLabel);

                // Each bus skill tops out at 3 points in game, so only three level
                // buttons are drawn per row (BusSkillMaxPoints, see FormMethodsBusTab).
                for (int j = 0; j < BusSkillMaxPoints; j++)
                {
                    CheckBox levelBox = new CheckBox();
                    levelBox.Location = new Point(buttonLeft + (levelWidth + levelOffset) * j, rowTop + 14);
                    levelBox.Appearance = Appearance.Button;
                    levelBox.FlatStyle = FlatStyle.Flat;
                    levelBox.Size = new Size(levelWidth, levelHeight);
                    levelBox.Name = "busSkill" + i.ToString() + "_" + j.ToString();
                    levelBox.Checked = false;
                    levelBox.Padding = new Padding(0, 0, 1, 2);
                    levelBox.BackgroundImageLayout = ImageLayout.Stretch;
                    levelBox.BackgroundImage = SkillImgSBG[0];
                    levelBox.FlatAppearance.BorderSize = 0;

                    levelBox.MouseEnter += new EventHandler(BusSkillButton_MouseEnter);
                    levelBox.MouseLeave += new EventHandler(BusSkillButton_MouseLeave);
                    levelBox.Click += new EventHandler(BusSkillButton_Click);
                    levelBox.CheckedChanged += new EventHandler(BusSkillButton_CheckedChanged);

                    busSkillButtons[i, j] = levelBox;
                    groupBoxProfileSkill.Controls.Add(levelBox);
                }
            }

            FitProfileSkillGroupBox();
        }

        /// <summary>
        /// The skill grid uses absolute pixel coordinates while the group box height comes from the
        /// designer and is rescaled by AutoScaleMode.Font at runtime; the two can drift apart and
        /// clip the last skill row. Size the box from the controls actually created.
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
        /// buttons are then visible without scrolling. In car mode the colour column moves to
        /// the left and the transport-record list takes the right side.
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

            if (IsCarMode && groupBoxCarRecords != null)
            {
                groupBoxProfileUserColorsShort.Location = new Point(margin, margin);
                groupBoxProfileUserColorsShort.Height = colorsHeight;

                int recordsLeft = margin + colorsWidth + margin;
                int recordsWidth = Math.Max(200, pageWidth - recordsLeft - margin);

                groupBoxCarRecords.Location = new Point(recordsLeft, margin);
                groupBoxCarRecords.Size = new Size(recordsWidth, colorsHeight);
            }
            else
            {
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

            FillBusSkillControls();

            // ATS car profiles: the transport-record list is the rating stat
            if (IsCarMode)
                FillCarRecordsList();

            panelProfileUserColors.VerticalScroll.Value = 0;
            panelProfileUserColors.AutoScrollPosition = new Point(0, 0);

            CreateUserColorsButtons();

            UpdateUserColorsButtons();
        }

        private void FillBusSkillControls()
        {
            if (SiiNunitData == null)
                return;

            SiiNunitData.Economy.setPlayerBusSkillsArray();

            for (int i = 0; i < 6; i++)
            {
                int level = 0;

                try
                {
                    level = SiiNunitData.Economy._playerBusSkills[i].ClampToInt32();
                }
                catch
                {
                    level = 0;
                }

                for (int j = 0; j < BusSkillMaxPoints; j++)
                {
                    if (busSkillButtons[i, j] == null)
                        continue;

                    // A save that somehow holds 4..6 points just shows every pip as filled;
                    // the stored value is left alone until the user clicks a button.
                    busSkillButtons[i, j].Checked = j < level;
                }
            }
        }

        private int BusSkillIndexFromName(string _name)
        {
            try
            {
                int separator = _name.IndexOf('_');
                return SaveNumber.Parse(_name.Substring(8, separator - 8)).ClampToInt32();
            }
            catch
            {
                return -1;
            }
        }

        private int BusSkillLevelFromName(string _name)
        {
            try
            {
                int separator = _name.IndexOf('_');
                return SaveNumber.Parse(_name.Substring(separator + 1)).ClampToInt32() + 1;
            }
            catch
            {
                return 0;
            }
        }

        private void BusSkillButton_Click(object sender, EventArgs e)
        {
            CheckBox thisButton = sender as CheckBox;

            if (thisButton == null || SiiNunitData == null)
                return;

            int skillIndex = BusSkillIndexFromName(thisButton.Name);

            if (skillIndex < 0 || skillIndex > 5)
                return;

            int level = BusSkillLevelFromName(thisButton.Name);

            if (!thisButton.Checked)
                level--;

            if (level < 0)
                level = 0;

            for (int j = 0; j < 6; j++)
            {
                if (busSkillButtons[skillIndex, j] == null)
                    continue;

                busSkillButtons[skillIndex, j].Checked = j < level;
            }

            SiiNunitData.Economy.setPlayerBusSkillsArray();
            SiiNunitData.Economy._playerBusSkills[skillIndex] = level;
            SiiNunitData.Economy.getPlayerBusSkillsFromArray();
        }

        private void BusSkillButton_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox thisButton = sender as CheckBox;

            if (thisButton == null)
                return;

            thisButton.BackgroundImage = thisButton.Checked ? SkillImgSBG[3] : SkillImgSBG[0];
        }

        private void BusSkillButton_MouseEnter(object sender, EventArgs e)
        {
            CheckBox thisButton = sender as CheckBox;

            if (thisButton == null)
                return;

            int skillIndex = BusSkillIndexFromName(thisButton.Name);
            int buttonIndex = BusSkillLevelFromName(thisButton.Name) - 1;

            if (skillIndex < 0)
                return;

            for (int j = 0; j <= buttonIndex && j < 6; j++)
                if (busSkillButtons[skillIndex, j] != null && !busSkillButtons[skillIndex, j].Checked)
                    busSkillButtons[skillIndex, j].BackgroundImage = SkillImgSBG[1];
        }

        private void BusSkillButton_MouseLeave(object sender, EventArgs e)
        {
            CheckBox thisButton = sender as CheckBox;

            if (thisButton == null)
                return;

            int skillIndex = BusSkillIndexFromName(thisButton.Name);

            if (skillIndex < 0)
                return;

            for (int j = 0; j < 6; j++)
            {
                if (busSkillButtons[skillIndex, j] == null)
                    continue;

                busSkillButtons[skillIndex, j].BackgroundImage = busSkillButtons[skillIndex, j].Checked ? SkillImgSBG[3] : SkillImgSBG[0];
            }
        }

        // Bus level-up XP (1.62 bus mode); index N = XP needed for level N -> N+1.
        // Lower steps (0->1 .. 29->30) are the individually measured values listed below. From
        // 30->31 upward the cost is a flat +6800, and the play test verified that flat section
        // up to the 50->51 step (i.e. levels 30 through 51 were checked, not just up to 30).
        // The 51->52 .. 100->101 steps were NOT tested and are assumed to stay at 6800 too.
        //   0->1 200, 1->2 500, 2->3 700, 3->4 900, 4->5 1000, 5->6 1100, 6->7 1300,
        //   7->8 1600, 8->9 1700, 9->10 2100, 10->11 2300, 11->12 2600, 12->13 2700,
        //   13->14 2900, 14->15 3000, 15->16 3100, 16->17 3400, 17->18 3700, 18->19 4000,
        //   19->20 4300, 20->21 4600, 21->22 4700, 22->23 4900, 23->24 5200, 24->25 5700,
        //   25->26 5900, 26->27 6000, 27->28 6200, 28->29 6600, 29->30 6800, then +6800 each.
        //   Cumulative (verified up to level 51, extrapolated past it): 200 / 700 / 1400 /
        //   2300 / 3300 / 4400 / 5700 / 7300 / 9000 / 11100 / 13400 / 16000 / 18700 / 21600 /
        //   24600 / 27700 / 31100 / 34800 / 38800 / 43100 / 47700 / 52400 / 57300 / 62500 / 68200 /
        //   74100 / 80100 / 86300 / 92900 / 99700 / 106500 / ... / 242500 (50->51) / ... / 582500 (100->101).
        private static readonly int[] BusLevelUps =
        {
            200, 500, 700, 900, 1000, 1100, 1300, 1600, 1700, 2100, 2300, 2600, 2700, 2900, 3000,
            3100, 3400, 3700, 4000, 4300, 4600, 4700, 4900, 5200, 5700, 5900, 6000, 6200, 6600, 6800,
            6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800,
            6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800,
            6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800,
            6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800,
            6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800, 6800
};

        // The bus build supports levels 0..100; higher XP is clamped to 100.
        private const int BusMaxSupportedLevel = 100;

        // How far past the level start line the written XP sits: 1 = the first XP that belongs to
        // the level. Writing the exact boundary is ambiguous for the game's level counter, and a
        // level-0 profile that is edited to level N gets no skill point when it is still read as
        // level N-1. See the remarks on SetBusPlayerLevel.
        private const long BusLevelEntryOffsetXp = 1;

        private static readonly int[] BusLevelTitleLimits = { 0, 5, 10, 15, 20, 25, 30, 40, 50, 100 };
        // Built per call, so the titles follow a language switch at runtime.
        private static string[] BusLevelTitles()
        {
            return new string[]
            {
                FormMain.GetLocalizedText("bcBusLevel0", "Newbie"),
                FormMain.GetLocalizedText("bcBusLevel1", "Enthusiast"),
                FormMain.GetLocalizedText("bcBusLevel2", "Skilled Worker"),
                FormMain.GetLocalizedText("bcBusLevel3", "Professional"),
                FormMain.GetLocalizedText("bcBusLevel4", "Master"),
                FormMain.GetLocalizedText("bcBusLevel5", "Instructor"),
                FormMain.GetLocalizedText("bcBusLevel6", "Elite"),
                FormMain.GetLocalizedText("bcBusLevel7", "King of the Road"),
                FormMain.GetLocalizedText("bcBusLevel8", "Legend"),
                FormMain.GetLocalizedText("bcBusLevel9", "Divine Champion")
            };
        }
        private static readonly Color[] BusLevelTitleColors =
        {
            Color.FromArgb(224, 224, 224),
            Color.FromArgb(69, 194, 148),
            Color.FromArgb(117, 186, 234),
            Color.FromArgb(58, 136, 244),
            Color.FromArgb(88, 71, 240),
            Color.FromArgb(218, 147, 86),
            Color.FromArgb(220, 84, 84),
            Color.FromArgb(166, 92, 224),
            Color.FromArgb(222, 172, 40),
            Color.FromArgb(250, 244, 208)
        };

        /// <summary>
        /// Level and next-level threshold from the bus XP counter.
        /// </summary>
        /// <remarks>
        /// Level N starts at the cumulative XP of the N steps before it (level 0 = 0 XP,
        /// level 1 = 200 XP, ...), so an exact step boundary is the first point of the next
        /// level and never one level above it. Past the end of the table every level costs the
        /// same as the last step, and the level keeps growing - that is what lets the caller
        /// notice a save that is already beyond <see cref="BusMaxSupportedLevel"/> and leave its
        /// XP untouched instead of flattening it to the top of the ladder.
        /// </remarks>
        private static int GetBusLevel(long _xp, out long _nextThreshold)
        {
            int level = 0;
            long threshold = 0;

            foreach (int step in BusLevelUps)
            {
                long nextThreshold = threshold + step;

                if (_xp < nextThreshold)
                {
                    _nextThreshold = nextThreshold;
                    return level;
                }

                threshold = nextThreshold;
                level++;
            }

            // Off the end of the table: extrapolate with the last step so the returned level
            // keeps increasing and the "beyond cap" test below can actually fire.
            int lastStep = BusLevelUps[BusLevelUps.Length - 1];

            if (lastStep > 0 && threshold <= _xp)
            {
                long steps = (_xp - threshold) / lastStep;

                if (steps > int.MaxValue - level)
                {
                    _nextThreshold = long.MaxValue;
                    return int.MaxValue;
                }

                level += (int)steps;
                threshold += steps * lastStep;

                _nextThreshold = threshold > long.MaxValue - lastStep
                    ? long.MaxValue
                    : threshold + lastStep;

                return level;
            }

            _nextThreshold = threshold;
            return level;
        }

        private static int GetBusLevelTitleIndex(int _level)
        {
            for (int i = BusLevelTitleLimits.Length - 1; i >= 0; i--)
                if (_level >= BusLevelTitleLimits[i])
                    return i;

            return 0;
        }

/// <summary>
        /// Writes the bus XP of level _level: the first XP that belongs to that level (level 0 = 0,
        /// level 1 = level start + <see cref="BusLevelEntryOffsetXp"/>), never the exact boundary
        /// value. If the loaded save already exceeds the highest supported level, the original XP
        /// value is preserved and nothing is written.
        /// </summary>
        /// <remarks>
        /// The save has no skill point / level-up counter to fill in: <c>economy</c> carries only the
        /// six bus skill fields plus <c>bus_experience_points</c>, and the <c>player</c> block has
        /// nothing related either (checked on the 7 decrypted bus saves). Two things therefore have
        /// to line up before a level-0 profile can spend a point:
        /// <list type="number">
        /// <item>the XP must read as the requested level. Writing exactly on the level boundary is
        /// ambiguous - a game that advances a level only once XP passes the threshold still reads
        /// level N-1 there and grants no point at all - while one XP inside the level reads as level
        /// N under either convention;</item>
        /// <item>the screen-access list must not mark the skill screen as already opened. The save
        /// made after an in-game level-up has no "screen.skills" entry, the tool-edited save does,
        /// and that difference is what keeps the edited profile from receiving its points. See
        /// <see cref="Economy.ClearSkillScreenAccess"/>.</item>
        /// </list>
        /// </remarks>
        private void SetBusPlayerLevel(int _level)
        {
            if (SiiNunitData == null)
                return;

            // Preserve beyond-table saves: when the current XP maps past the highest supported
            // level (100), the tool cannot reproduce that value from its table, so keep the
            // original XP and do not overwrite it.
            long currentXp = 0;

            try
            {
                currentXp = SiiNunitData.Economy.bus_experience_points.ClampToInt64();
            }
            catch
            {
                currentXp = 0;
            }

            if (GetBusLevel(currentXp, out _) > BusMaxSupportedLevel)
                return;

            if (_level < 0)
                _level = 0;

            if (_level > BusMaxSupportedLevel)
                _level = BusMaxSupportedLevel;

            long xp = 0;

            for (int i = 0; i < _level && i < BusLevelUps.Length; i++)
                xp += BusLevelUps[i];

            // Land one XP inside the target level instead of on its boundary (see the remarks on
            // this method): that one point is what makes the game read a level-0 profile as level N,
            // which is where its skill points come from. Level 0 stays at 0 XP.
            if (_level > 0 && xp <= long.MaxValue - BusLevelEntryOffsetXp)
                xp += BusLevelEntryOffsetXp;

            SiiNunitData.Economy.bus_experience_points = xp;

            // XP alone is not enough. A save that still lists "screen.skills" in the
            // screen-access list keeps the skill screen marked as opened, and the game then shows
            // the edited level without handing out its skill points (the profile cannot spend
            // anything). Clearing the entry together with the XP write reproduces the save an
            // in-game level-up produces - see Economy.ClearSkillScreenAccess for the diff evidence.
            SiiNunitData.Economy.ClearSkillScreenAccess();
        }

        private void FormUpdatePlayerLevel()
        {
            // ETS2 buses store a real player level. ATS cars have no level system: their rating
            // is a score evaluated dynamically from the transport records, not a persisted level.
            // Never show the ETS2 bus level in ATS mode.
            if (GameType == "ATS")
            {
                ShowCarLevelPlaceholder();
                return;
            }

            if (SiiNunitData == null)
                return;

            long xp = 0;

            try
            {
                xp = SiiNunitData.Economy.bus_experience_points.ClampToInt64();
            }
            catch
            {
                xp = 0;
            }

            if (xp < 0)
                xp = 0;

            long nextThreshold;
            int rawLevel = GetBusLevel(xp, out nextThreshold);
            int level = Math.Min(rawLevel, BusMaxSupportedLevel);

            int titleIndex = GetBusLevelTitleIndex(level);
            labelPlayerLevelName.Text = BusLevelTitles()[titleIndex];
            panelPlayerLevel.BackColor = BusLevelTitleColors[titleIndex];

            labelPlayerLevelNumber.Text = level.ToString();

            labelPlayerExperience.Text = xp.ToString();
            labelPlayerExperienceNxtLvlThreshhold.Text = rawLevel > BusMaxSupportedLevel
                ? "—"
                : nextThreshold.ToString();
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
            SetBusPlayerLevel(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() + 1);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlPlus10_Click(object sender, EventArgs e)
        {
            SetBusPlayerLevel(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() + 10);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMax_Click(object sender, EventArgs e)
        {
            SetBusPlayerLevel(BusMaxSupportedLevel);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMinus01_Click(object sender, EventArgs e)
        {
            SetBusPlayerLevel(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() - 1);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMinus10_Click(object sender, EventArgs e)
        {
            SetBusPlayerLevel(SaveNumber.Parse(labelPlayerLevelNumber.Text).ClampToInt32() - 10);

            FormUpdatePlayerLevel();
        }

        private void buttonPlayerLvlMin_Click(object sender, EventArgs e)
        {
            SetBusPlayerLevel(0);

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


