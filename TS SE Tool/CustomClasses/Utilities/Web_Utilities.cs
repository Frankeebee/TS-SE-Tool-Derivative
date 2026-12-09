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
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Timers;

using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Reflection;
using System.IO;
using System.Threading;
using System.Net.Mime;
using System.Security.Cryptography;
using TS_SE_Tool.Utilities;
using System.Security.Policy;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool.Utilities
{
    public class Web_Utilities
    {
        internal static Web_Utilities External = new Web_Utilities();

        // 无在线版本检查；FormSplash.CheckLatestVersion 只做本地完整性检查。
        // 版本检查 URL 为预留字段，当前无引用。

        internal string linkCheckVersion    = "https://rebrand.ly/TS-SET-CheckVersion";
        internal string linkDownloadVersion = "https://rebrand.ly/TS-SET-Download";
        internal string linkYoutubeTutorial = "https://rebrand.ly/TS-SET-Tutorial";

        internal string linkCheckVersion2 = "https://liptoh.twilightparadox.com/TS-SET-CheckVersion";
        internal string linkDownloadVersion2 = "https://liptoh.twilightparadox.com/TS-SET-Download";

        internal string linkHelpDeveloper = "https://www.paypal.me/LIPtoHCode";
        internal string linkMailDeveloper = "liptoh.codebase@gmail.com";

        // Bug reports go to this fork's issue tracker.
        internal string linkGithubIssues = "https://github.com/Frankeebee/TS-SE-Tool/issues";

        internal string linkSCSforum = "https://forum.scssoft.com/viewtopic.php?f=34&t=266092";
        internal string linkTMPforum = "https://forum.truckersmp.com/index.php?/topic/79561-ts-saveeditor-tool";
        internal string linkGithub = "https://github.com/LIPtoH/TS-SE-Tool";

        internal string linkGithubReleases = "https://github.com/LIPtoH/TS-SE-Tool/releases";
        internal string linkGithubReleasesLatest = "https://github.com/LIPtoH/TS-SE-Tool/releases/latest";
    }
}
