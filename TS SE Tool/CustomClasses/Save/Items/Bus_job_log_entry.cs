using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TS_SE_Tool.Save.DataFormat;

namespace TS_SE_Tool.Save.Items
{
    /// <summary>
    /// 一条已完成的客车任务记录（快速/旅游/合约）。
    /// </summary>
    class Bus_job_log_entry : SiiNBlockCore
    {
        #region variables

        internal SaveNumber flags { get; set; } = 0;

        internal string type { get; set; } = "";

        internal string assigned_bus { get; set; } = "";

        internal string source_bus_stop_name { get; set; } = "";

        internal string target_bus_stop_name { get; set; } = "";

        internal SaveNumber stage_count { get; set; } = 0;

        internal SaveNumber exp_delta { get; set; } = 0;

        internal SaveNumber reward { get; set; } = 0;

        internal SaveNumber travelled_distance { get; set; } = 0;

        internal SaveNumber start_time { get; set; } = 0;

        internal SaveNumber end_time { get; set; } = 0;

        internal SaveNumber total_passengers { get; set; } = 0;

        /// <summary>Settlement satisfaction, 0..1.</summary>
        internal SCS_Float satisfaction { get; set; } = 0;

        // Raw lexemes are kept verbatim: the game writes some strings quoted and
        // some unquoted ("type: quick_job" vs "assigned_bus: \"vehicle...\""),
        // so quoting is decided by the original save, never by this writer.

        internal string JobTypeText { get { return type.Trim('"'); } }
        internal string AssignedBusText { get { return assigned_bus.Trim('"'); } }
        internal string SourceStopText { get { return source_bus_stop_name.Trim('"'); } }
        internal string TargetStopText { get { return target_bus_stop_name.Trim('"'); } }

        #endregion

        internal Bus_job_log_entry()
        { }

        internal Bus_job_log_entry(string[] _input)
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
                        case "":
                        case "bus_job_log_entry":
                        case "}":
                            {
                                break;
                            }

                        case "flags":
                            {
                                flags = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "type":
                            {
                                type = dataLine;
                                break;
                            }

                        case "assigned_bus":
                            {
                                assigned_bus = dataLine;
                                break;
                            }

                        case "source_bus_stop_name":
                            {
                                source_bus_stop_name = dataLine;
                                break;
                            }

                        case "target_bus_stop_name":
                            {
                                target_bus_stop_name = dataLine;
                                break;
                            }

                        case "stage_count":
                            {
                                stage_count = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "exp_delta":
                            {
                                exp_delta = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "reward":
                            {
                                reward = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "travelled_distance":
                            {
                                travelled_distance = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "start_time":
                            {
                                start_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "end_time":
                            {
                                end_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "total_passengers":
                            {
                                total_passengers = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "satisfaction":
                            {
                                satisfaction = dataLine.Trim('"');
                                break;
                            }

                        default:
                            {
                                PreserveRawLine(currentLine);
                                break;
                            }
                    }
                }
                catch
                {
                    PreserveRawLine(currentLine);
                }
            }
        }

        internal string PrintOut(uint _version)
        {
            return PrintOut(_version, null);
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("bus_job_log_entry : " + _nameless + " {");

            returnSB.AppendLine(" flags: " + flags.ToString());
            returnSB.AppendLine(" type: " + type);
            returnSB.AppendLine(" assigned_bus: " + assigned_bus);
            returnSB.AppendLine(" source_bus_stop_name: " + source_bus_stop_name);
            returnSB.AppendLine(" target_bus_stop_name: " + target_bus_stop_name);
            returnSB.AppendLine(" stage_count: " + stage_count.ToString());
            returnSB.AppendLine(" exp_delta: " + exp_delta.ToString());
            returnSB.AppendLine(" reward: " + reward.ToString());
            returnSB.AppendLine(" travelled_distance: " + travelled_distance.ToString());
            returnSB.AppendLine(" start_time: " + start_time.ToString());
            returnSB.AppendLine(" end_time: " + end_time.ToString());
            returnSB.AppendLine(" total_passengers: " + total_passengers.ToString());
            returnSB.AppendLine(" satisfaction: " + satisfaction.ToString());

            string unidentified = WriteUnidentifiedLines();
            if (unidentified.Length > 0)
                returnSB.AppendLine(unidentified);

            returnSB.AppendLine("}");

            string returnString = returnSB.ToString();

            this.removeWritenBlock(_nameless);

            return returnString;
        }
    }
}
