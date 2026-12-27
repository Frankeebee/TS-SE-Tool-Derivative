using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Driver_Player : SiiNBlockCore
    {
        internal string profit_log { get; set; } = "";

        internal Driver_Player()
        { }

        internal Driver_Player(string[] _input)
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

                    case "profit_log":
                        {
                            profit_log = dataLine;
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

            returnSB.AppendLine("driver_player : " + _nameless + " {");

            returnSB.AppendLine(" profit_log: " + profit_log);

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