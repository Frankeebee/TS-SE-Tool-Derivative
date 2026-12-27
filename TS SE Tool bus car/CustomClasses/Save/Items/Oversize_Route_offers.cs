using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Oversize_Route_offers : SiiNBlockCore
    {
        internal List<string> offers { get; set; } = new List<string>();

        internal string route { get; set; } = "";

        internal Oversize_Route_offers()
        { }

        internal Oversize_Route_offers(string[] _input)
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

                    case "offers":
                        {
                            offers.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                            break;
                        }

                    case var s when s.StartsWith("offers["):
                        {
                            offers.Add(dataLine);
                            break;
                        }

                    case "route":
                        {
                            route = dataLine;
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

        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("oversize_route_offers : " + _nameless + " {");

            returnSB.AppendLine(" offers: " + offers.Count);
            for (int i = 0; i < offers.Count; i++)
                returnSB.AppendLine(" offers[" + i + "]: " + offers[i]);

            returnSB.AppendLine(" route: " + route);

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