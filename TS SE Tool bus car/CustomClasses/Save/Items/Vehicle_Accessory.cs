using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;

namespace TS_SE_Tool.Save.Items
{
    class Vehicle_Accessory : SiiNBlockCore
    {
        internal string data_path { get; set; } = "";
        internal SaveNumber refund { get; set; } = 0;

        internal string accType { get; set; } = "generalpart";

        internal Vehicle_Accessory()
        { }

        internal Vehicle_Accessory(string[] _input)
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

                        case "data_path":
                            {
                                data_path = dataLine;

                                //Type
                                string pathString = data_path.Split(new char[] { '"' })[1];

                                switch (pathString)
                                {
                                    case var s when s.Contains("/data.sii"):
                                        accType = "basepart";
                                        break;

                                    case var s when s.Contains("chassis"):
                                        accType = "chassis";
                                        break;

                                    case var s when s.Contains("body"):
                                        accType = "body";
                                        break;

                                    case var s when s.Contains("cabin"):
                                        accType = "cabin";
                                        break;

                                    case var s when s.Contains("engine"):
                                        accType = "engine";
                                        break;

                                    case var s when s.Contains("transmission"):
                                        accType = "transmission";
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

            returnSB.AppendLine("vehicle_accessory : " + _nameless + " {");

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