using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;

namespace TS_SE_Tool.Save.Items
{
    class Vehicle_Drv_plate_Accessory : SiiNBlockCore
    {
        internal string text { get; set; } = "";

        internal List<string> slot_name { get; set; } = new List<string>();
        internal List<string> slot_hookup { get; set; } = new List<string>();

        internal string data_path { get; set; } = "";
        internal SaveNumber refund { get; set; } = 0;


        internal Vehicle_Drv_plate_Accessory()
        { }

        internal Vehicle_Drv_plate_Accessory(string[] _input)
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

                        case "slot_name":
                            {
                                slot_name.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("slot_name["):
                            {
                                slot_name.Add(dataLine);
                                break;
                            }

                        case "slot_hookup":
                            {
                                slot_hookup.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("slot_hookup["):
                            {
                                slot_hookup.Add(dataLine);
                                break;
                            }

                        case "data_path":
                            {
                                data_path = dataLine;
                                break;
                            }

                        case "text":
                            {
                                text = dataLine;
                                break;
                            }

                        case "refund":
                            {
                                refund = SaveNumber.Parse(dataLine);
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

            returnSB.AppendLine("vehicle_drv_plate_accessory : " + _nameless + " {");

            returnSB.AppendLine(" text: " + text);

            returnSB.AppendLine(" slot_name: " + slot_name.Count);
            for (int i = 0; i < slot_name.Count; i++)
                returnSB.AppendLine(" slot_name[" + i + "]: " + slot_name[i]);

            returnSB.AppendLine(" slot_hookup: " + slot_hookup.Count);
            for (int i = 0; i < slot_hookup.Count; i++)
                returnSB.AppendLine(" slot_hookup[" + i + "]: " + slot_hookup[i]);

            returnSB.AppendLine(" data_path: " + data_path);
            returnSB.AppendLine(" refund: " + refund.ToString());

            // write back the attributes that were not recognised on load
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