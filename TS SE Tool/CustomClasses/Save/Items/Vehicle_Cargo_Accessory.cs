using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;

namespace TS_SE_Tool.Save.Items
{
    class Vehicle_Cargo_Accessory : SiiNBlockCore
    {
        internal string cargo_data { get; set; } = "";
        internal SaveNumber model_seed { get; set; } = 0;

        internal string loading_method { get; set; } = "";
        internal string lashing_method { get; set; } = "";
        internal string lashing_gear_type { get; set; } = "";
        internal Vector_3i lashing_hook_angle_constraints { get; set; } = new Vector_3i();

        internal SaveNumber units_to_visualize { get; set; } = 0;
        internal SaveNumber models_count { get; set; } = 0;
        internal SCS_Float_3 model_dimensions { get; set; } = new SCS_Float_3();

        internal string data_path { get; set; } = "";
        internal SaveNumber refund { get; set; } = 0;


        internal Vehicle_Cargo_Accessory()
        { }

        internal Vehicle_Cargo_Accessory(string[] _input)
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

                        case "cargo_data":
                            {
                                cargo_data = dataLine;
                                break;
                            }

                        case "model_seed":
                            {
                                model_seed = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "loading_method":
                            {
                                loading_method = dataLine;
                                break;
                            }

                        case "lashing_method":
                            {
                                lashing_method = dataLine;
                                break;
                            }

                        case "lashing_gear_type":
                            {
                                lashing_gear_type = dataLine;
                                break;
                            }

                        case "lashing_hook_angle_constraints":
                            {
                                lashing_hook_angle_constraints = new Vector_3i(dataLine);
                                break;
                            }

                        case "units_to_visualize":
                            {
                                units_to_visualize = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "models_count":
                            {
                                models_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "model_dimensions":
                            {
                                model_dimensions = new SCS_Float_3(dataLine);
                                break;
                            }

                        case "data_path":
                            {
                                data_path = dataLine;
                                break;
                            }

                        case "refund":
                            {
                                refund = SaveNumber.Parse(dataLine);
                                break;
                            }
                    
                         default:
                             {
                                 UnidentifiedLines.Add(currentLine);
                                 break;
                             }
                    }
                }
                catch (Exception ex)
                {
                    UnidentifiedLines.Add(currentLine);
                    Utilities.IO_Utilities.ErrorLogWriter(ex.Message + Environment.NewLine + this.GetType().Name.ToLower() + " | " + tagLine + " = " + dataLine);
                    continue;
                }
            }
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("vehicle_cargo_accessory : " + _nameless + " {");

            returnSB.AppendLine(" cargo_data: " + cargo_data);
            returnSB.AppendLine(" model_seed: " + model_seed.ToString());

            returnSB.AppendLine(" loading_method: " + loading_method);
            returnSB.AppendLine(" lashing_method: " + lashing_method);
            returnSB.AppendLine(" lashing_gear_type: " + lashing_gear_type);
            returnSB.AppendLine(" lashing_hook_angle_constraints: " + lashing_hook_angle_constraints.ToString());

            returnSB.AppendLine(" units_to_visualize: " + units_to_visualize);
            returnSB.AppendLine(" models_count: " + models_count);
            returnSB.AppendLine(" model_dimensions: " + model_dimensions.ToString());

            returnSB.AppendLine(" data_path: " + data_path);
            returnSB.AppendLine(" refund: " + refund.ToString());

            // [fallback] append attributes that were not recognised on load
            string unidentified = WriteUnidentifiedLines();
            if (unidentified.Length > 0) returnSB.AppendLine(unidentified);
            returnSB.AppendLine("}");

            returnString = returnSB.ToString();

            this.removeWritenBlock(_nameless);

            return returnString;
        }

        public override string ToString()
        {
            return base.ToString().Split(new char[] { '.' })[3];
        }
    }
}