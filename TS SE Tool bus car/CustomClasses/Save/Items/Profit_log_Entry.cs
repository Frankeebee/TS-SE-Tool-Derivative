using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Profit_log_Entry : SiiNBlockCore
    {
        internal SaveNumber revenue { get; set; } = 0;
        internal SaveNumber wage { get; set; } = 0;
        internal SaveNumber maintenance { get; set; } = 0;
        internal SaveNumber fuel { get; set; } = 0;
        internal SaveNumber distance { get; set; } = 0;

        internal bool distance_on_job { get; set; } = false;

        internal SaveNumber cargo_count { get; set; } = 0;

        internal string cargo { get; set; } = "";
        internal string source_city { get; set; } = "";
        internal string source_company { get; set; } = "";
        internal string destination_city { get; set; } = "";
        internal string destination_company { get; set; } = "";

        internal SaveNumber timestamp_day { get; set; } = 0;

        internal Profit_log_Entry()
        { }

        internal Profit_log_Entry(string[] _input)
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

                        case "revenue":
                            {
                                revenue = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "wage":
                            {
                                wage = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "maintenance":
                            {
                                maintenance = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "fuel":
                            {
                                fuel = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "distance":
                            {
                                distance = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "distance_on_job":
                            {
                                distance_on_job = bool.Parse(dataLine);
                                break;
                            }

                        case "cargo_count":
                            {
                                cargo_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "cargo":
                            {
                                cargo = dataLine;
                                break;
                            }

                        case "source_city":
                            {
                                source_city = dataLine;
                                break;
                            }

                        case "source_company":
                            {
                                source_company = dataLine;
                                break;
                            }

                        case "destination_city":
                            {
                                destination_city = dataLine;
                                break;
                            }

                        case "destination_company":
                            {
                                destination_company = dataLine;
                                break;
                            }

                        case "timestamp_day":
                            {
                                timestamp_day = SaveNumber.Parse(dataLine);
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

            returnSB.AppendLine("profit_log_entry : " + _nameless + " {");

            returnSB.AppendLine(" revenue: " + revenue.ToString());
            returnSB.AppendLine(" wage: " + wage.ToString());
            returnSB.AppendLine(" maintenance: " + maintenance.ToString());
            returnSB.AppendLine(" fuel: " + fuel.ToString());
            returnSB.AppendLine(" distance: " + distance.ToString());

            returnSB.AppendLine(" distance_on_job: " + distance_on_job.ToString().ToLower());

            returnSB.AppendLine(" cargo_count: " + cargo_count.ToString());

            returnSB.AppendLine(" cargo: " + cargo);
            returnSB.AppendLine(" source_city: " + source_city);
            returnSB.AppendLine(" source_company: " + source_company);
            returnSB.AppendLine(" destination_city: " + destination_city);
            returnSB.AppendLine(" destination_company: " + destination_company);

            returnSB.AppendLine(" timestamp_day: " + timestamp_day.ToString());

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