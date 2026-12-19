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
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TS_SE_Tool
{
    /// <summary>
    /// </summary>
    internal class FormSpecialThanks : Form
    {
        private const int ContentWidth = 424;
        private const int SideMargin = 18;
        private const int TopMargin = 16;
        private const int BottomMargin = 16;
        private const int ButtonHeight = 28;
        private const int PanelGap = 12;
        private const int WindowHeight = 340;

        internal FormSpecialThanks()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();

            int panelHeight = WindowHeight - TopMargin - PanelGap - ButtonHeight - BottomMargin;

            // The credits live in a read-only RichTextBox: the whole text can be selected and
            // copied with Ctrl+C, DetectUrls turns the Bilibili address into a real hyperlink,
            // and CreditsContentMouseClick also makes the BV number itself clickable.
            RichTextBox textContent = new RichTextBox();
            textContent.Name = "richTextBoxCredits";
            textContent.ReadOnly = true;
            textContent.BorderStyle = BorderStyle.None;
            textContent.BackColor = SystemColors.Control;
            textContent.DetectUrls = true;
            textContent.ScrollBars = RichTextBoxScrollBars.Vertical;
            textContent.WordWrap = true;
            textContent.Location = new Point(SideMargin, TopMargin);
            textContent.Size = new Size(ContentWidth, panelHeight);
            textContent.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            textContent.TabIndex = 0;
            textContent.LinkClicked += CreditsLinkClicked;
            textContent.MouseClick += CreditsContentMouseClick;

            // CJK bold fonts turn into dense, blurred strokes at UI sizes. Use the regular
            // Segoe UI / Microsoft YaHei UI face and keep the title larger for emphasis.
            Font bodyFont = new Font("Segoe UI", 9F, FontStyle.Regular);
            textContent.Font = bodyFont;
            AppendCreditsLine(textContent, FormMain.GetLocalizedText("bcThanksTitleBracket", "[Special Thanks]"), new Font("Segoe UI", 14F, FontStyle.Regular));
            AppendCreditsLine(textContent, FormMain.GetLocalizedText("bcThanksOrder", "(no particular order)"), bodyFont);
            AppendCreditsLine(textContent, "", bodyFont);
            AppendCreditsLine(textContent, FormMain.GetLocalizedText("bcThanksUploader", "Bilibili uploader: I64I"), bodyFont);
            AppendCreditsLine(textContent, FormMain.GetLocalizedText("bcThanksBV", "BV id of the solution video: BV1ezVEeKE9D"), bodyFont);
            AppendCreditsLine(textContent, CreditsVideoUrl, bodyFont);
            AppendCreditsLine(textContent, FormMain.GetLocalizedText("bcThanksSolution", "Provided the fix for the greyed-out skill options after editing the level XP of a level 0 profile"), bodyFont);

            Button buttonOK = new Button();
            buttonOK.Name = "buttonOK";
            buttonOK.Text = FormMain.GetLocalizedText("bcThanksOk", "OK");
            buttonOK.DialogResult = DialogResult.OK;
            buttonOK.Size = new Size(96, ButtonHeight);
            buttonOK.Location = new Point(SideMargin + ContentWidth - buttonOK.Width,
                                          WindowHeight - BottomMargin - buttonOK.Height);
            buttonOK.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            buttonOK.Font = bodyFont;
            buttonOK.UseVisualStyleBackColor = true;

            this.AcceptButton = buttonOK;
            this.CancelButton = buttonOK;
            this.AutoScaleDimensions = new SizeF(6F, 13F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(ContentWidth + SideMargin * 2, WindowHeight);
            this.Controls.Add(textContent);
            this.Controls.Add(buttonOK);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormSpecialThanks";
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = FormMain.GetLocalizedText("bcThanksTitle", "Special Thanks");

            this.ResumeLayout(false);
        }

        /// <summary>The Bilibili video from the credit note; also the target of the BV-number click.</summary>
        private const string CreditsVideoUrl = "https://www.bilibili.com/video/BV1ezVEeKE9D?t=79.3";

        /// <summary>Appends one line with its own font, so the title can stay larger than the body.</summary>
        private static void AppendCreditsLine(RichTextBox _box, string _text, Font _font)
        {
            _box.SelectionFont = _font;
            _box.AppendText(_text + Environment.NewLine);
        }

        private void CreditsLinkClicked(object sender, LinkClickedEventArgs e)
        {
            OpenCreditsLink(e.LinkText);
        }

        /// <summary>Clicking anywhere on the line that carries the BV number opens the video.</summary>
        private void CreditsContentMouseClick(object sender, MouseEventArgs e)
        {
            RichTextBox box = sender as RichTextBox;

            if (box == null)
                return;

            int line = box.GetLineFromCharIndex(box.GetCharIndexFromPosition(e.Location));

            if (line < 0 || line >= box.Lines.Length)
                return;

            if (box.Lines[line].IndexOf("BV1ezVEeKE9D", StringComparison.OrdinalIgnoreCase) < 0)
                return;

            OpenCreditsLink(CreditsVideoUrl);
        }

        private static void OpenCreditsLink(string _url)
        {
            try
            {
                Process.Start(_url);
            }
            catch
            {
                // A missing browser must not take the credits window down with it.
            }
        }
    }
}
