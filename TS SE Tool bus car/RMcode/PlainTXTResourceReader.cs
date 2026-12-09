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
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Resources;

namespace TS_SE_Tool
{
    class PlainTXTResourceReader : IResourceReader
    {

        private string language;

        public PlainTXTResourceReader (CultureInfo culture) //(string _dsn, CultureInfo culture)
        {
            language = culture.Name;
        }

        public IDictionaryEnumerator GetEnumerator()
        {
            Dictionary<string, string> dict = new Dictionary<string, string>();
            //Base
            try
            {
                StreamReader reader = OpenLanguageFile("Default");

                while (!reader.EndOfStream)
                {
                    string[] linechunk;
                    string line = reader.ReadLine();

                    if (line != "" && !line.StartsWith("[") && !line.StartsWith("#"))
                    {
                        linechunk = line.Split(new char[] { ';' }, 2);
                        dict.Add(linechunk[0], linechunk[1]);
                    }
                }

                reader.Close();
            }
            catch  // ignore
            { }
            //LNG
            try
            {
                StreamReader reader = OpenLanguageFile(language);
                                
                while (!reader.EndOfStream)
                {
                    string[] linechunk;
                    string line = reader.ReadLine();

                    if (line != "" && !line.StartsWith("[") && !line.StartsWith("#"))
                    {
                        linechunk = line.Split(new char[] { ';' }, 2);

                        if (dict.ContainsKey(linechunk[0]) && linechunk[1] != "")
                            dict[linechunk[0]] = linechunk[1];
                    }
                }

                reader.Close();
            }
            catch  // ignore
            { }

            return dict.GetEnumerator();
        }

        public void Close()
        {

        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        void IDisposable.Dispose()
        {
        }

        // 语言基线（lngfile.txt 的副本）编在程序集内，外部文件缺失时回退到它
        internal const string EmbeddedLanguageResourcePrefix = "TS_SE_Tool.Resources.lang.";

        internal static bool EmbeddedLanguageExists(string _cultureName)
        {
            return FindEmbeddedLanguageResourceName(_cultureName) != null;
        }

        /// <summary>
        /// 找该语言的内嵌资源名。MSBuild 会把 zh-CN 这类目录名的 '-' 换成 '_'，故两边归一化后比较。
        /// </summary>
        internal static string FindEmbeddedLanguageResourceName(string _cultureName)
        {
            if (String.IsNullOrEmpty(_cultureName))
                return null;

            string target = (EmbeddedLanguageResourcePrefix + _cultureName + ".lngfile.txt").Replace('-', '_');

            try
            {
                foreach (string resourceName in Assembly.GetExecutingAssembly().GetManifestResourceNames())
                {
                    if (String.Equals(resourceName.Replace('-', '_'), target, StringComparison.OrdinalIgnoreCase))
                        return resourceName;
                }
            }
            catch
            {
                // 枚举失败按没有基线处理
            }

            return null;
        }

        /// <summary>
        /// 优先读运行目录的 lang\{语言}\lngfile.txt，缺失时用内嵌基线；都没有返回 null。
        /// </summary>
        private static StreamReader OpenLanguageFile(string _cultureName)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "lang", _cultureName, "lngfile.txt");

            if (File.Exists(path))
                return new StreamReader(path, Encoding.UTF8);

            Stream stream = null;
            string embeddedName = FindEmbeddedLanguageResourceName(_cultureName);

            if (embeddedName != null)
                stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(embeddedName);

            if (stream == null)
                return null;

            return new StreamReader(stream, Encoding.UTF8);
        }

    }
}
