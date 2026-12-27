using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TS_SE_Tool.Utilities;
using TS_SE_Tool.Save.DataFormat;
using TS_SE_Tool.CustomClasses.Global;

namespace TS_SE_Tool.Save.Items
{
    class Bank_Loan : SiiNBlockCore
    {
        internal SaveNumber amount { get; set; } = 0;

        internal SaveNumber original_amount { get; set; } = 0;

        internal SaveNumber time_stamp { get; set; } = 0;

        internal SCS_Float interest_rate { get; set; } = 0;

        internal SaveNumber duration { get; set; } = 0;

        internal Bank_Loan()
        { }

        internal Bank_Loan(string[] _input)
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

                        case "amount":
                            {
                                amount = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "original_amount":
                            {
                                original_amount = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "time_stamp":
                            {
                                time_stamp = SaveNumber.Parse(dataLine);
                                break;
                            }

                        case "interest_rate":
                            {
                                interest_rate = dataLine;
                                break;
                            }

                        case "duration":
                            {
                                duration = SaveNumber.Parse(dataLine);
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

        internal string PrintOut(uint _version)
        {
            return PrintOut(_version, null);
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("bank_loan : " + _nameless + " {");

            returnSB.AppendLine(" amount: " + amount);
            returnSB.AppendLine(" original_amount: " + original_amount);
            returnSB.AppendLine(" time_stamp: " + time_stamp);
            returnSB.AppendLine(" interest_rate: " + interest_rate.ToString());
            returnSB.AppendLine(" duration: " + duration);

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