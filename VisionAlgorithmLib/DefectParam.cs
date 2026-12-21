using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VisionAlgorithmLib
{
    public class DefectParam
    {
        public int DarkDownLimit { get; set; }
        public int DarkUpLimit { get; set; }
        public int LightDownLimit { get; set; }
        public int LightUpLimit { get; set; }

        public int AreaMin { get; set; }

        public int AreaMax { get; set; }
        public DefectParam(int darkDownLimit, int darkUpLimit, int lightDownLimit, int lightUpLimit, int areaMin, int areaMax)
        {
            DarkDownLimit = darkDownLimit;
            DarkUpLimit = darkUpLimit;
            LightDownLimit = lightDownLimit;
            LightUpLimit = lightUpLimit;
            AreaMin = areaMin;
            AreaMax = areaMax;
        }
    }
}
