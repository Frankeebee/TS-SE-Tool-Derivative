using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Ferry_log : SiiNBlockCore
    {
        internal List<string> entries { get; set; } = new List<string>();

        internal Ferry_log()
        { }

        internal Ferry_log(string[] _input)
        {
            string tagLine = "", dataLine = "";

            foreach (string currentLine in _input)
            {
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

                switch (tagLine)
                {
                    case "}":
                        {
                            break;
                        }

                    case "":
                        {
                            break;
                        }

                    case "entries":
                        {
                            entries.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                            break;
                        }

                    case var s when s.StartsWith("entries["):
                        {
                            entries.Add(dataLine);
                            break;
                        }

                
                     default:
                         {
                             // unknown attribute: keep the line so writing back does not drop it
                             UnidentifiedLines.Add(currentLine);
                             break;
                         }
                }
            }
        }

        internal string PrintOut(uint _version)
        {
            return PrintOut(_version, null);
        }
        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("ferry_log : " + _nameless + " {");

            returnSB.AppendLine(" entries: " + entries.Count);
            for (int i = 0; i < entries.Count; i++)
                returnSB.AppendLine(" entries[" + i + "]: " + entries[i]);

            // write back the attributes that were not recognised on load
            string unidentified = WriteUnidentifiedLines();
            if (unidentified.Length > 0) returnSB.AppendLine(unidentified);
            returnSB.AppendLine("}");

            returnString = returnSB.ToString();

            this.removeWritenBlock(_nameless);

            return returnString;
        }
    }
}