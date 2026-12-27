using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Ferry_log_Entry : SiiNBlockCore
    {
        internal string ferry { get; set; } = "";

        internal string connection { get; set; } = "";

        internal SaveNumber last_visit { get; set; } = 0;

        internal SaveNumber use_count { get; set; } = 0;

        internal Ferry_log_Entry()
        { }

        internal Ferry_log_Entry(string[] _input)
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

                        case "ferry":
                            {
                                ferry = dataLine;
                                break;
                            }

                        case "connection":
                            {
                                connection = dataLine;
                                break;
                            }

                        case "last_visit":
                            {
                                last_visit = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "use_count":
                            {
                                use_count = SaveNumber.Parse(dataLine);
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
                catch (Exception ex)
                {
                    UnidentifiedLines.Add(currentLine);
                    Utilities.IO_Utilities.ErrorLogWriter(ex.Message + Environment.NewLine + this.GetType().Name.ToLower() + " | " + tagLine + " = " + dataLine);
                    continue;   // one bad attribute must not abort the rest of the block
                }
            }
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("ferry_log_entry : " + _nameless + " {");

            returnSB.AppendLine(" ferry: " + ferry);
            returnSB.AppendLine(" connection: " + connection);

            returnSB.AppendLine(" last_visit: " + last_visit.ToString());
            returnSB.AppendLine(" use_count: " + use_count.ToString());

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