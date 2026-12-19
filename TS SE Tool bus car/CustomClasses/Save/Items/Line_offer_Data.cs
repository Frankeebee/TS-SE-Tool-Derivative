using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    /// <summary>
    /// 一条客车市场报价；regular 为合约线路，tourist 为旅游线路。
    /// 字符串字段按原文保存。
    /// </summary>
    internal class Line_offer_Data : SiiNBlockCore
    {
        /// <summary>"regular" or "tourist" - raw token, may keep the savefile quotes.</summary>
        internal string type { get; set; } = "";

        /// <summary>Owning stop, e.g. <c>bus_stop.city.tekirdag</c>; an empty slot is <c>""</c> (never written) or <c>"null"</c> (cleared).</summary>
        internal string source { get; set; } = "";

        internal List<string> saved_targets { get; set; } = new List<string>();

        internal List<SaveNumber> targets_distances { get; set; } = new List<SaveNumber>();
        internal List<SaveNumber> targets_times { get; set; } = new List<SaveNumber>();
        internal List<SaveNumber> targets_ferry_times { get; set; } = new List<SaveNumber>();
        internal List<SaveNumber> targets_base_times { get; set; } = new List<SaveNumber>();

        internal SaveNumber departure_time_of_day { get; set; } = 0;

        internal string bus_name { get; set; } = "";

        internal SaveNumber expiration_time { get; set; } = 0;

        internal SaveNumber tight_schedule_rank { get; set; } = 0;
        internal SaveNumber satisfaction_decrease_rank { get; set; } = 0;
        internal SaveNumber low_acceleration_rank { get; set; } = 0;

        internal Line_offer_Data()
        { }

        internal Line_offer_Data(string[] _input)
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
                        case "":
                            {
                                break;
                            }

                        case "type":
                            {
                                type = dataLine;
                                break;
                            }

                        case "source":
                            {
                                source = dataLine;
                                break;
                            }

                        case "saved_targets":
                            {
                                saved_targets.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s1 when s1.StartsWith("saved_targets["):
                            {
                                saved_targets.Add(dataLine);
                                break;
                            }

                        case "targets_distances":
                            {
                                targets_distances.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s2 when s2.StartsWith("targets_distances["):
                            {
                                targets_distances.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "targets_times":
                            {
                                targets_times.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s3 when s3.StartsWith("targets_times["):
                            {
                                targets_times.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "targets_ferry_times":
                            {
                                targets_ferry_times.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s4 when s4.StartsWith("targets_ferry_times["):
                            {
                                targets_ferry_times.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "targets_base_times":
                            {
                                targets_base_times.Capacity = SaveNumber.ParseCapacity(dataLine, this, currentLine);
                                break;
                            }

                        case var s5 when s5.StartsWith("targets_base_times["):
                            {
                                targets_base_times.Add(SaveNumber.Parse(dataLine));
                                break;
                            }

                        case "departure_time_of_day":
                            {
                                departure_time_of_day = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "bus_name":
                            {
                                bus_name = dataLine;
                                break;
                            }

                        case "expiration_time":
                            {
                                expiration_time = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "tight_schedule_rank":
                            {
                                tight_schedule_rank = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "satisfaction_decrease_rank":
                            {
                                satisfaction_decrease_rank = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "low_acceleration_rank":
                            {
                                low_acceleration_rank = SaveNumber.Parse(dataLine);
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
                    Utilities.IO_Utilities.ErrorLogWriter(ex.Message + Environment.NewLine + GetType().Name.ToLower() + " | " + tagLine + " = " + dataLine);
                    continue;   // [fix] do not abandon the rest of the block on one bad attribute
                }
            }
        }


        internal string Kind
        {
            get { return Unquote(type); }
        }

        internal string SourceName
        {
            get { return Unquote(source); }
        }

        internal string BusName
        {
            get { return Unquote(bus_name); }
        }

        /// <summary>source 为 null/空，或 saved_targets 为空时视为可复用空槽。</summary>
        internal bool IsEmpty
        {
            get
            {
                string src = SourceName;
                return src == "null" || src.Length == 0 || saved_targets.Count == 0;
            }
        }

        /// <summary>Targets without quoting, in route order.</summary>
        internal List<string> TargetNames()
        {
            List<string> result = new List<string>(saved_targets.Count);

            foreach (string entry in saved_targets)
                result.Add(Unquote(entry));

            return result;
        }

        internal static string Unquote(string _value)
        {
            if (string.IsNullOrEmpty(_value)) return "";

            string v = _value.Trim();

            if (v.Length >= 2 && v[0] == '"' && v[v.Length - 1] == '"')
                return v.Substring(1, v.Length - 2);

            return v;
        }

        /// <summary>按存档常规形式为未加引号的标识符包裹双引号；null 输出空字符串。</summary>
        internal static string Quote(string _value)
        {
            if (_value == null) return "\"\"";
            return "\"" + _value + "\"";
        }

        /// <summary>
        /// Keeps every parallel <c>targets_*</c> array the same length as
        /// <c>saved_targets</c>. The game requires it and a mismatched block
        /// makes the offer unusable.
        /// </summary>
        internal void NormalizeArrays(SaveNumber? fillerDistance = null, SaveNumber? fillerTime = null)
        {
            int n = saved_targets.Count;

            SaveNumber dist = fillerDistance ?? (SaveNumber)0;
            SaveNumber time = fillerTime ?? (SaveNumber)0;

            NormalizeOne(targets_distances, n, dist);
            NormalizeOne(targets_times, n, time);
            NormalizeOne(targets_ferry_times, n, (SaveNumber)0);
            NormalizeOne(targets_base_times, n, time);
        }

        private static void NormalizeOne(List<SaveNumber> list, int count, SaveNumber filler)
        {
            while (list.Count < count) list.Add(filler);
            while (list.Count > count) list.RemoveAt(list.Count - 1);
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("line_offer_data : " + _nameless + " {");

            returnSB.AppendLine(" type: " + type);
            returnSB.AppendLine(" source: " + source);

            returnSB.AppendLine(" saved_targets: " + saved_targets.Count);
            for (int i = 0; i < saved_targets.Count; i++)
                returnSB.AppendLine(" saved_targets[" + i + "]: " + saved_targets[i]);

            AppendArray(returnSB, "targets_distances", targets_distances);
            AppendArray(returnSB, "targets_times", targets_times);
            AppendArray(returnSB, "targets_ferry_times", targets_ferry_times);
            AppendArray(returnSB, "targets_base_times", targets_base_times);

            returnSB.AppendLine(" departure_time_of_day: " + departure_time_of_day.ToString());

            returnSB.AppendLine(" bus_name: " + bus_name);

            returnSB.AppendLine(" expiration_time: " + expiration_time.ToString());
            returnSB.AppendLine(" tight_schedule_rank: " + tight_schedule_rank.ToString());
            returnSB.AppendLine(" satisfaction_decrease_rank: " + satisfaction_decrease_rank.ToString());
            returnSB.AppendLine(" low_acceleration_rank: " + low_acceleration_rank.ToString());

            // [fallback] append attributes that were not recognised on load
            string unidentified = WriteUnidentifiedLines();
            if (unidentified.Length > 0) returnSB.AppendLine(unidentified);

            returnSB.AppendLine("}");

            removeWritenBlock(_nameless);

            return returnSB.ToString();
        }

        private static void AppendArray(StringBuilder _sb, string _tag, List<SaveNumber> _values)
        {
            _sb.AppendLine(" " + _tag + ": " + _values.Count);
            for (int i = 0; i < _values.Count; i++)
                _sb.AppendLine(" " + _tag + "[" + i + "]: " + _values[i].ToString());
        }
    }
}
