/*
   Copyright 2016-2022 LIPtoH <liptoh.codebase@gmail.com>

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using TS_SE_Tool.Save.Items;
using System.Numerics;
namespace TS_SE_Tool
{
    internal class Driver
    {
        FormMain MainForm = Application.OpenForms.OfType<FormMain>().Single();
        internal string driverNameless { get; set; } = "";

        internal driverState state { get; set; } = driverState.Player;

        public enum driverState : byte
        {
            Player,
            Driver,
            DismissedDriver,
            FreeDriver
        }

        internal SaveNumber adr { get; set; } = 0;
        internal SaveNumber long_dist { get; set; } = 0;
        internal SaveNumber heavy { get; set; } = 0;
        internal SaveNumber fragile { get; set; } = 0;
        internal SaveNumber urgent { get; set; } = 0;
        internal SaveNumber mechanical { get; set; } = 0;

        internal string driverNameTranslated
        {
            get
            {
                if (this.state == driverState.Player)
                    return Utilities.TextUtilities.FromHexToString(Globals.SelectedProfile);

                // 司机模组防御：名字表可能已被模组改写而工具读不到，
                // 只暴露存档里的字段名，避免与游戏内姓名混淆。
                if (DriverModGuard.ForceRawDriverIds)
                    return this.driverNameless;

                if (MainForm.DriverNames.ContainsKey(this.driverNameless))
                    return MainForm.DriverNames[this.driverNameless].TrimStart(new char[] { '+' });

                return this.driverNameless;
            }

            set
            { }
        }

        internal SaveNumber[] playerSkills
        {
            get
            {
                return new SaveNumber[] { adr, long_dist, heavy, fragile, urgent, mechanical };
            }
            set 
            {
                this.adr = value[0];
                this.long_dist = value[1];
                this.heavy = value[2];
                this.fragile = value[3];
                this.urgent = value[4];
                this.mechanical = value[5];
            }
        }

        internal bool getADRbit(int b)
        {
            return (this.adr.Value & (BigInteger.One << b)) != BigInteger.Zero;
        }

        internal void setADRbit(int b, bool state)
        {
            BigInteger mask = BigInteger.One << b;
            BigInteger value = this.adr.Value;
            if (state)
                value |= mask;
            else if ((value & mask) != BigInteger.Zero)
                value ^= mask;
            this.adr = value;
        }

        public Driver()
        { }

        public Driver(string _driverNameless)
        {
            driverNameless = _driverNameless;
        }
        public Driver(string _driverNameless, driverState _state)
        {
            driverNameless = _driverNameless;
            state = _state;
        }
    }
}
