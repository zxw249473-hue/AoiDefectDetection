using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParamLib
{
    public class Param
    {
        public string CurrentProjectPath { get; set; }//当前工程文件路径
        public string CameraSn {  get; set; }//相机序列号
        public string CameraConfigPath { get; set; }//相机配置文件路径
        public string GatherCardConfigPath { get; set; }//采集卡配置文件路径
        public int ImageHeight { get; set; }//图像高度
        public bool IsSimulateTest { get; set; }//是否开启仿真测试
        public string PlcIp { get; set; }//PLC的Ip地址
        public int PlcPort { get; set; }//PLC的端口号
        public string PcIp {  get; set; }//本机Ip地址
        public int DarkDownLimit { get; set; }//暗缺陷阈值下限
        public int DarkUpLimit { get; set; }//暗缺陷阈值上限
        public int LightDownLimit { get; set; }//亮缺陷阈值下限
        public int LightUpLimit { get; set; }//亮缺陷阈值上限
        public int AreaMin { get; set; }//缺陷面积阈值下限
        public int AreaMax { get; set; }//缺陷面积阈值上限
        public bool IsSaveImage { get; set; }//是否保存图片
        public string SelectedSaveFormat { get; set; }//选中的存图格式
        public string PortName { get; set; } = "COM1";//串口名称
        public string Baud { get; set; } = "9600";//波特率
        public string DataBit { get; set; } = "8";//数据位
        public string Parity { get; set; } = "N";//校验位
        public string StopBit { get; set; } = "1";//停止位
    }
}
