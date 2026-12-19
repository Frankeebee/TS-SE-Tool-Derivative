using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;

namespace TS_SE_Tool.Save.Items
{
    class Vehicle_Wheel_Accessory : SiiNBlockCore
    {

        internal SaveNumber offset { get; set; } = 0;
        internal SCS_Float_3 paint_color { get; set; } = new SCS_Float_3();

        internal string data_path { get; set; } = "";
        internal SaveNumber refund { get; set; } = 0;

        internal string accType { get; set; } = "generalpart";

        internal Vehicle_Wheel_Accessory()
        { }

        internal Vehicle_Wheel_Accessory(string[] _input)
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

                        case "offset":
                            {
                                offset = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "paint_color":
                            {
                                paint_color = new SCS_Float_3(dataLine);
                                break;
                            }

                        case "data_path":
                            {
                                data_path = dataLine;

                                //Type
                                string pathString = data_path.Split(new char[] { '"' })[1];

                                switch (pathString)
                                {
                                    // /x_tire/ 与 /x_wheel/ 均为 1.62 乘用车轮配件路径。
                                    case var s when s.Contains("/f_tire/") || s.Contains("/r_tire/") || s.Contains("/f_wheel/") || s.Contains("/r_wheel/") || s.Contains("/t_wheel/") || s.Contains("/x_tire/") || s.Contains("/x_wheel/"):
                                        accType = "tire";
                                        break;
                                }

                                break;
                            }

                        case "refund":
                            {
                                refund = SaveNumber.Parse(dataLine);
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

            returnSB.AppendLine("vehicle_wheel_accessory : " + _nameless + " {");

            returnSB.AppendLine(" offset: " + offset.ToString());
            returnSB.AppendLine(" paint_color: " + paint_color.ToString());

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
