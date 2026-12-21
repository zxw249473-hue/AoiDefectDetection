using LineCameraLib.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LineCameraLib
{
    public class LineCameraFactory
    {
        public static AbstractLineCamera GetLineCameraInstance(LineCameraBrand lineCameraBrand)
        {
            AbstractLineCamera camera = null;
            switch (lineCameraBrand)
            {
                case LineCameraBrand.AiKe:
                    camera = new IKapVision();
                    break;
            }
            return camera;
        }
    }
}
