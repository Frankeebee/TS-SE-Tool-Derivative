using System;
using System.Collections.Generic;
using System.Linq;

using TS_SE_Tool.Save.Items;
namespace TS_SE_Tool
{
    class CargoLoadVariants
    {
        public SaveNumber UnitsCount { get; set; } = 1;

        public CargoLoadVariants(SaveNumber _UnitsCount)
        {
            UnitsCount = _UnitsCount;
        }

        public override string ToString()
        {
            return UnitsCount.ToString();
        }
    }
}
