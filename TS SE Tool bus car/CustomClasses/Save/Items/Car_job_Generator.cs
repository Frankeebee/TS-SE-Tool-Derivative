using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TS_SE_Tool.Save.Items
{
    internal class Car_job_Generator : SiiNBlockCore
    {

        #region variables

        internal SaveNumber car_offers { get; set; } = 0;

        #endregion

        internal Car_job_Generator()
        { }

        internal Car_job_Generator(string[] _input)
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
                        case "car_job_generator":
                        case "}":
                            {
                                break;
                            }

                        case "car_offers":
                            {
                                car_offers = SaveNumber.Parse(dataLine);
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

        internal string PrintOut(uint _version)
        {
            return PrintOut(_version, null);
        }

        internal string PrintOut(uint _version, string _nameless)
        {
            string returnString = "";

            StringBuilder returnSB = new StringBuilder();

            returnSB.AppendLine("car_job_generator : " + _nameless + " {");

            returnSB.AppendLine(" car_offers: " + car_offers.ToString());

            // [fallback] append attributes that were not recognised on load
            string unidentified = WriteUnidentifiedLines();
            if (unidentified.Length > 0) returnSB.AppendLine(unidentified);
            returnSB.AppendLine("}");

            returnString = returnSB.ToString();

            this.removeWritenBlock(_nameless);

            return returnString;
        }
    }
}
