using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Profit_log : SiiNBlockCore
    {
        internal List<string> stats_data { get; set; } = new List<string>();

        internal SaveNumber acc_distance_free { get; set; } = 0;
        internal SaveNumber acc_distance_on_job { get; set; } = 0;
        internal SaveNumber? history_age { get; set; } = null;

        internal Profit_log()
        { }

        internal Profit_log(string[] _input)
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

                        case "stats_data":
                            {
                                stats_data.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("stats_data["):
                            {
                                stats_data.Add(dataLine);
                                break;
                            }

                        case "acc_distance_free":
                            {
                                acc_distance_free = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "acc_distance_on_job":
                            {
                                acc_distance_on_job = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "history_age":
                            {
                                                                history_age = SaveNumber.Parse(dataLine);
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

            returnSB.AppendLine("profit_log : " + _nameless + " {");

            returnSB.AppendLine(" stats_data: " + stats_data.Count);
            for (int i = 0; i < stats_data.Count; i++)
                returnSB.AppendLine(" stats_data[" + i + "]: " + stats_data[i]);

            returnSB.AppendLine(" acc_distance_free: " + acc_distance_free.ToString());
            returnSB.AppendLine(" acc_distance_on_job: " + acc_distance_on_job.ToString());

            returnSB.AppendLine(" history_age: " + (history_age == null ? "nil" : history_age.ToString()));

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