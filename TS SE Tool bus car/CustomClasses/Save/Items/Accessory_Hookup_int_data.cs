using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;

namespace TS_SE_Tool.Save.Items
{
    class Accessory_Hookup_int_data : SiiNBlockCore
    {
        #region variables

        internal List<string> data { get; set; } = new List<string>();

        internal SCS_String model { get; set; } = "";
        internal SCS_String coll { get; set; } = "";

        internal string look { get; set; } = "";
        internal string variant { get; set; } = "";
        internal string electric_type { get; set; } = "";

        internal SCS_String name { get; set; } = "";
        internal SCS_String icon { get; set; } = "";
        internal bool original_part { get; set; } = false;
        internal bool sync_over_network { get; set; } = false;

        internal SaveNumber? steam_inventory_id { get; set; } = null;
        
        #endregion

        internal Accessory_Hookup_int_data()
        { }

        internal Accessory_Hookup_int_data(string[] _input)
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
                        
                        case "data":
                            {
                                data.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s when s.StartsWith("data["):
                            {
                                data.Add(dataLine);
                                break;
                            }
                        
                        case "model":
                            {
                                model = dataLine;
                                break;
                            }

                        case "coll":
                            {
                                coll = dataLine;
                                break;
                            }

                        case "look":
                            {
                                look = dataLine;
                                break;
                            }

                        case "variant":
                            {
                                variant = dataLine;
                                break;
                            }

                        case "electric_type":
                            {
                                electric_type = dataLine;
                                break;
                            }

                        case "name":
                            {
                                name = dataLine;
                                break;
                            }

                        case "icon":
                            {
                                icon = dataLine;
                                break;
                            }
                        case "original_part":
                            {
                                original_part = bool.Parse(dataLine);
                                break;
                            }

                        case "sync_over_network":
                            {
                                sync_over_network = bool.Parse(dataLine);
                                break;
                            }

                        case "steam_inventory_id":
                            {
                                                                steam_inventory_id = SaveNumber.Parse(dataLine);
                                break;
                            }
                            
                        default:
                            {
                                UnidentifiedLines.Add(dataLine);
                                break;
                            }
                    }
                }
                catch (FormatException ex)
                {
                    UnidentifiedLines.Add(currentLine);
                    IO_Utilities.ErrorLogWriter(WriteErrorMsg(ex.Message, tagLine, dataLine));
                    continue;
                }
                catch (Exception ex)
                {
                    UnidentifiedLines.Add(currentLine);
                    IO_Utilities.ErrorLogWriter(WriteErrorMsg(ex.Message, tagLine, dataLine));
                    continue;   // [fix] do not abandon the rest of the block on one bad attribute
                }
            }
        }

        internal string PrintOut(uint _version)
        {
            return PrintOut(_version, null);
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("accessory_hookup_int_data : " + _nameless + " {");
            
            returnSB.AppendLine(" data: " + data.Count);
            for (int i = 0; i < data.Count; i++)
                returnSB.AppendLine(" data[" + i + "]: " + data[i]);
            
            returnSB.AppendLine(" model: " + model.ToString());
            returnSB.AppendLine(" coll: " + coll.ToString());

            returnSB.AppendLine(" look: " + look);
            returnSB.AppendLine(" variant: " + variant);
            returnSB.AppendLine(" electric_type: " + electric_type);

            returnSB.AppendLine(" name: " + name.ToString());
            returnSB.AppendLine(" icon: " + icon.ToString());
            returnSB.AppendLine(" original_part: " + original_part.ToString().ToLower());
            returnSB.AppendLine(" sync_over_network: " + sync_over_network.ToString().ToLower());

            returnSB.AppendLine(" steam_inventory_id: " + (steam_inventory_id == null ? "nil" : steam_inventory_id.ToString()));
            
            returnSB.AppendLine(WriteUnidentifiedLines());

            returnSB.AppendLine("}");

            returnString = returnSB.ToString();

            this.removeWritenBlock(_nameless);

            return returnString;
        }
    }
}
