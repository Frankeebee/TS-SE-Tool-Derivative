using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    class Job_offer_Data : SiiNBlockCore
    {
        internal Save.DataFormat.SCS_String target { get; set; } = "";

        internal SaveNumber? expiration_time { get; set; } = null;

        internal SaveNumber? urgency { get; set; } = 0;

        internal SaveNumber shortest_distance_km { get; set; } = 0;

        internal SaveNumber ferry_time { get; set; } = 0;
        internal SaveNumber ferry_price { get; set; } = 0;

        internal string cargo { get; set; } = "";

        internal string company_truck { get; set; } = "";

        internal string trailer_variant { get; set; } = "";
        internal string trailer_definition { get; set; } = "";

        internal SaveNumber units_count { get; set; } = 0;

        internal SaveNumber fill_ratio { get; set; } = 0;

        internal List<DataFormat.SCS_Placement> trailer_place { get; set; } = new List<DataFormat.SCS_Placement>();


        internal Job_offer_Data()
        { }

        internal Job_offer_Data(string[] _input)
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

                        case "target":
                            {
                                target = dataLine;
                                break;
                            }

                        case "expiration_time":
                            {
                                                                expiration_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "urgency":
                            {
                                                                urgency = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "shortest_distance_km":
                            {
                                shortest_distance_km = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "ferry_time":
                            {
                                ferry_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "ferry_price":
                            {
                                ferry_price = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "cargo":
                            {
                                cargo = dataLine;
                                break;
                            }

                        case "company_truck":
                            {
                                company_truck = dataLine;
                                break;
                            }

                        case "trailer_variant":
                            {
                                trailer_variant = dataLine;
                                break;
                            }

                        case "trailer_definition":
                            {
                                trailer_definition = dataLine;
                                break;
                            }

                        case "units_count":
                            {
                                units_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "fill_ratio":
                            {
                                fill_ratio = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "trailer_place":
                            {
                                trailer_place.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("trailer_place["):
                            {
                                trailer_place.Add(new DataFormat.SCS_Placement(dataLine));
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

            returnSB.AppendLine("job_offer_data : " + _nameless + " {");

            returnSB.AppendLine(" target: " + target.ToString());

            returnSB.AppendLine(" expiration_time: " + (expiration_time == null ? "nil" : expiration_time.ToString()));
            returnSB.AppendLine(" urgency: " + (urgency == null ? "nil" : urgency.ToString()));
            returnSB.AppendLine(" shortest_distance_km: " + shortest_distance_km.ToString());
            returnSB.AppendLine(" ferry_time: " + ferry_time.ToString());
            returnSB.AppendLine(" ferry_price: " + ferry_price.ToString());

            returnSB.AppendLine(" cargo: " + cargo);

            returnSB.AppendLine(" company_truck: " + company_truck);

            returnSB.AppendLine(" trailer_variant: " + trailer_variant);
            returnSB.AppendLine(" trailer_definition: " + trailer_definition);

            returnSB.AppendLine(" units_count: " + units_count.ToString());
            returnSB.AppendLine(" fill_ratio: " + fill_ratio.ToString());

            returnSB.AppendLine(" trailer_place: " + trailer_place.Count);
            for (int i = 0; i < trailer_place.Count; i++)
                returnSB.AppendLine(" trailer_place[" + i + "]: " + trailer_place[i]);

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