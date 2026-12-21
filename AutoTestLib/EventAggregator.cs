using Prism.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AoiDefectDetection
{
    public class OpenCameraEvent : PubSubEvent
    {

    }
    public class UpdateCameraConnectStatusEvent : PubSubEvent<bool>
    {

    }
    public class ConnectPlcEvent : PubSubEvent
    {

    }
    public class DisConnectPlcEvent : PubSubEvent
    {

    }
    public class UpdatePlcConnectStatusEvent : PubSubEvent<bool>
    {

    }
    public class ConnectTempHumidEvent: PubSubEvent
    {

    }
    public class DisConnectTempHumidEvent : PubSubEvent
    {

    }
    public class UpdateTempHumidConnectStatusEvent: PubSubEvent<bool>
    {

    }
}