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
using System.Reflection;
using System.IO;
using System.Threading;
using System.Net;
using System.Net.Mime;
using System.Diagnostics;
using System.Security.Cryptography;
using TS_SE_Tool.Utilities;

namespace TS_SE_Tool
{
    public partial class FormSplash : Form
    {
        string[] NewVersion = { "", "" };
        FormMain MainForm = Application.OpenForms.OfType<FormMain>().Single();

        bool CheckForUpdates = true;

        public FormSplash()
        {
            InitializeComponent();

            MainForm.HelpTranslateFormMethod(this);

            labelTSSE.Text = Utilities.AssemblyData.AssemblyProduct;

            string translatedString = MainForm.ResourceManagerMain.GetString(labelVersion.Name, Thread.CurrentThread.CurrentUICulture);
            if (translatedString != null)
                labelVersion.Text = String.Format(translatedString, Utilities.AssemblyData.AssemblyVersion);
            else
                labelVersion.Text = String.Format("{0} (alpha)", Utilities.AssemblyData.AssemblyVersion);

            labelSupportDeveloper.Visible = false;
            buttonSupportDeveloper.Visible = false;

            // The bus build links to GitHub only and keeps a single help link (Local PDF),
            // so the unused rows (donation block) are folded away and the window shrinks.
            tableLayoutPanel2.RowStyles[9] = new RowStyle(SizeType.Absolute, 0F);
            tableLayoutPanel2.RowStyles[10] = new RowStyle(SizeType.Absolute, 0F);

            ClientSize = new Size(ClientSize.Width, 268);
        }

        private void FormSplash_Load(object sender, EventArgs e)
        {
            try
            {
                CheckForUpdates = Properties.Settings.Default.CheckUpdatesOnStartup;
            }
            catch
            {
                MessageBox.Show("Please update manually in order to fix it.", "Installation corrupted", MessageBoxButtons.OK, MessageBoxIcon.Error);
                buttonOK.Click -= new EventHandler(this.buttonOK_Click);
                buttonOK.Text = "Close application";
                buttonOK.Click += new EventHandler(this.buttonOK_ClickCloseApp);
            }

            CheckLatestVersion();
        }

        private void FormSplash_Shown(object sender, EventArgs e)
        { }

        //Actions
        private void linkLabelNewVersion_Click(object sender, EventArgs e)
        {
            // [custom build] update flow removed - never offer to download the stock release
        }
        //Links
        private void linkLabelGitHub_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(Utilities.Web_Utilities.External.linkGithubReleasesLatest);
        }

        private void linkLabelHelpLocalPDF_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            string file = "HowTo.pdf";

            if (File.Exists(file))
                Process.Start(file);
            else
                MessageBox.Show("Missing manual. Try to repair via update", "HowTo.pdf not found");
        }

        //Main button
        private void buttonOK_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void buttonOK_ClickCloseApp(object sender, EventArgs e)
        {
            // Application.Exit() enumerates Application.OpenForms; when this handler runs
            // from a button click the forms collection can still be changing, which throws
            // "Collection was modified" and shows an error dialog instead of closing.
            // Terminate the process directly so the Close button always works.
            Environment.Exit(0);
        }

        private void buttonSupportDeveloper_Click(object sender, EventArgs e)
        {
            string url = Utilities.Web_Utilities.External.linkHelpDeveloper;

            DialogResult result = MessageBox.Show("This will open " + url + " web-page.\nDo you want to continue?", "Support developer", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation, MessageBoxDefaultButton.Button2);
            if (result == DialogResult.Yes)
                System.Diagnostics.Process.Start(url);
        }

        //Extra
        private void CheckLatestVersion()
        {
            // ---------------------------------------------------------------
            // [custom build] The online update check has been removed entirely.
            //
            // Reasons:
            //   * the only download sources available serve the stock 0.3.11.0 release,
            //     which would silently replace this build;
            //   * it ran once a day on first start (LastUpdateCheck + splash).
            //
            // What is kept: the LOCAL integrity check (MainForm.TssetFoldersExist).
            // If the distribution is missing img/ lang/ etc. the user is still warned
            // and the app still refuses to continue, but nothing is fetched from the net.
            // ---------------------------------------------------------------
            tableLayoutPanel2.RowStyles[3] = new RowStyle(SizeType.Absolute, 0F);

            if (MainForm.TssetFoldersExist)
            {
                buttonOK.Click += new EventHandler(buttonOK_Click);
                buttonOK.Text = "OK";
            }
            else
            {
                SetLinkLabelNewVersionvisual(visualStatus.neutralBold);
                linkLabelNewVersion.Text = "Your version is lacking important files!\r\nPlease reinstall the tool.";

                buttonOK.Click += new EventHandler(buttonOK_ClickCloseApp);
                buttonOK.Text = "Close";
            }
        }

        //
        internal enum visualStatus : SByte
        {
            neutral = 0,
            good = 1,
            neutralBold = 2,
            neutralLinked = 3,
            bad = -1
        }

        private void SetLinkLabelNewVersionvisual(visualStatus _status)
        {
            switch (_status)
            {
                case visualStatus.neutral:
                    {
                        linkLabelNewVersion.Links[0].Enabled = false;

                        linkLabelNewVersion.LinkBehavior = LinkBehavior.NeverUnderline;
                        linkLabelNewVersion.LinkColor = this.ForeColor;
                        linkLabelNewVersion.DisabledLinkColor = this.ForeColor;
                        linkLabelNewVersion.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Regular, GraphicsUnit.Point, 204);

                        break;
                    }

                case visualStatus.neutralBold:
                    {
                        linkLabelNewVersion.Links[0].Enabled = false;

                        linkLabelNewVersion.LinkBehavior = LinkBehavior.NeverUnderline;
                        linkLabelNewVersion.LinkColor = this.ForeColor;
                        linkLabelNewVersion.DisabledLinkColor = this.ForeColor;
                        linkLabelNewVersion.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 204);

                        break;
                    }

                case visualStatus.neutralLinked:
                    {
                        linkLabelNewVersion.Links[0].Enabled = true;

                        linkLabelNewVersion.LinkBehavior = LinkBehavior.AlwaysUnderline;
                        linkLabelNewVersion.LinkColor = this.ForeColor;
                        linkLabelNewVersion.DisabledLinkColor = this.ForeColor;
                        linkLabelNewVersion.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 204);

                        break;
                    }

                case visualStatus.good:
                    {
                        linkLabelNewVersion.Links[0].Enabled = true;

                        linkLabelNewVersion.LinkBehavior = LinkBehavior.AlwaysUnderline;
                        linkLabelNewVersion.LinkColor = Color.LimeGreen;
                        linkLabelNewVersion.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 204);

                        break;
                    }

                case visualStatus.bad:
                    {
                        linkLabelNewVersion.Links[0].Enabled = false;

                        linkLabelNewVersion.LinkBehavior = LinkBehavior.NeverUnderline;
                        linkLabelNewVersion.DisabledLinkColor = Color.Crimson;
                        linkLabelNewVersion.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold, GraphicsUnit.Point, 204);

                        break;
                    }
            }
        }

    }
}

