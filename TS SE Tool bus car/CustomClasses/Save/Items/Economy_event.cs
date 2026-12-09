using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Economy_event : SiiNBlockCore
    {
        internal SaveNumber time { get; set; } = 0;

        internal string unit_link { get; set; } = "";

        internal SaveNumber param { get; set; } = 0;

        internal Economy_event()
        { }

        internal Economy_event(SaveNumber _time, string _unit_link, SaveNumber _param)
        {
            time = _time;
            unit_link = _unit_link;
            param = _param;
        }

        internal Economy_event(string[] _input)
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
                try
                {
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

                        case "time":
                            {
                                time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "unit_link":
                            {
                                unit_link = dataLine;
                                break;
                            }

                        case "param":
                            {
                                // Event params can exceed int range (e.g. 2147483648), so parse as SaveNumber.
                                param = SaveNumber.Parse(dataLine);
                                break;
                            }
                    
                         default:
                             {
                                 // [fallback] keep the line so writing back does not drop newer attributes
                                 UnidentifiedLines.Add(currentLine);
                                 break;
                             }
                    }
                }
                catch (Exception ex)
                {
                    UnidentifiedLines.Add(currentLine);
                    Utilities.IO_Utilities.ErrorLogWriter(ex.Message + Environment.NewLine + this.GetType().Name.ToLower() + " | " + tagLine + " = " + dataLine);
                    continue;   // [fix] do not abandon the rest of the block on one bad attribute
                }
            }
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("economy_event : " + _nameless + " {");

            returnSB.AppendLine(" time: " + time.ToString());

            returnSB.AppendLine(" unit_link: " + unit_link);

            returnSB.AppendLine(" param: " + param.ToString());

            // [fallback] append attributes that were not recognised on load
            string unidentified = WriteUnidentifiedLines();
            if (unidentified.Length > 0) returnSB.AppendLine(unidentified);
            returnSB.AppendLine("}");

            returnString = returnSB.ToString();

            this.removeWritenBlock(_nameless);

            return returnString;
        }
    }
}