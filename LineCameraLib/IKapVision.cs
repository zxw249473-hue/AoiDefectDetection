
using HalconDotNet;
using IKapBoardClassLibrary;
using IKapC.NET;
using LineCameraLib.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using static IKapBoardClassLibrary.IKapBoard;

namespace LineCameraLib
{

    public class IKapVision : AbstractLineCamera
    {
        delegate void IKapCallBackProc(IntPtr pParam);
        [DllImport("kernel32.dll")]
        private static extern void CopyMemory(IntPtr Destination, IntPtr Source, int Length);

        private IntPtr m_hBoard = new IntPtr(-1);//采集卡设备句柄。

        private IntPtr m_hCamera = new IntPtr(-1);// 相机设备句柄。


        /// <summary>
        /// 清除buffer在打开相机之前
        /// </summary>
        /// <param name="openCameraParam"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public override bool ClearBufferBeforeOpenCamera(OpenCameraParam openCameraParam, out string errorMsg)
        {
            errorMsg = string.Empty;
            bool result = false;
            try
            {
                uint res = (uint)ItkStatusErrorId.ITKSTATUS_OK;
                res = IKapCLib.ItkManInitialize();//初始化运行环境
                if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                {
                    errorMsg = "初始化运行环境失败";
                    ReleaseEnvironment();
                    return result;
                }
                uint numCameras = 0;
                res = IKapCLib.ItkManGetDeviceCount(ref numCameras);  // 枚举可用相机的数量。在打开相机前，必须调用 ItkManGetDeviceCount() 函数。
                if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK || numCameras < 1)
                {
                    errorMsg = "没有找到相机";
                    ReleaseEnvironment();
                    return result;
                }
                // Open CameraLink camera.
                for (uint i = 0; i < numCameras; i++)
                {
                    IKapCLib.ITKDEV_INFO di = new IKapCLib.ITKDEV_INFO();
                    res = IKapCLib.ItkManGetDeviceInfo(i, ref di);  // 获取相机设备信息
                    if (di.DeviceClass == "CoaXPress" && di.SerialNumber != "" && di.SerialNumber == openCameraParam.Sn)// 当设备为 CameraLink 相机且序列号正确时。
                    {
                        IKapCLib.ITK_CXP_DEV_INFO cxpDevInfo = new IKapCLib.ITK_CXP_DEV_INFO();
                        IKapBoard.IKAP_CXP_BOARD_INFO cxpBoardInfo = new IKapBoard.IKAP_CXP_BOARD_INFO();

                        res = IKapCLib.ItkManGetCXPDeviceInfo(i, ref cxpDevInfo);// 获取CoaXPress相机设备信息。
                        res = IKapCLib.ItkDevOpen(i, (int)ItkDeviceAccessMode.ITKDEV_VAL_ACCESS_MODE_EXCLUSIVE, ref m_hCamera);   // 打开相机
                        if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                        {
                            errorMsg = "初始化运行环境失败";
                            ReleaseEnvironment();
                            return result;
                        }

                        res = IKapCLib.ItkDevLoadConfigurationFromFile(m_hCamera, openCameraParam.CameraConfigPath);
                        if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                        {
                            errorMsg = "加载相机配置文件失败！";
                            ReleaseEnvironment();
                            return result;
                        }

                        CopyCXPInfo(cxpDevInfo, ref cxpBoardInfo);
                        m_hBoard = IKapBoard.IKapOpenCXP((uint)BoardType.IKBoardALL, cxpBoardInfo.BoardIndex, cxpBoardInfo);    // 打开采集卡。
                        if (m_hBoard.Equals(-1))
                        {
                            string sErrMsg = "";
                            IKapBoard.IKAPERRORINFO tIKei = new IKapBoardClassLibrary.IKapBoard.IKAPERRORINFO();
                            IKapBoard.IKapGetLastError(ref tIKei, true); // 获取错误码信息。
                            errorMsg = string.Concat("Error",
                                                    sErrMsg,
                                                    "Board Type\t = 0x", tIKei.uBoardType.ToString("X4"), "\n",
                                                    "Board Index\t = 0x", tIKei.uBoardIndex.ToString("X4"), "\n",
                                                    "Error Code\t = 0x", tIKei.uErrorCode.ToString("X4"), "\n"
                                                    );
                            ReleaseEnvironment();
                            return result;
                        }
                        string name = "";
                        if (di.UserDefinedName == "")
                        {
                            name = string.Format("IK-CL-{0}-{1}", di.FullName, di.SerialNumber);
                        }
                        else
                        {
                            name = string.Format("IK-CL-{0}-{1}", di.UserDefinedName, di.SerialNumber);
                        }
                        int ret = (int)ErrorCode.IK_RTN_OK;
                        ret = IKapBoard.IKapLoadConfigurationFromFile(m_hBoard, openCameraParam.GatherCardConfigPath);//加载采集卡配置文件
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "加载配置文件失败：" + errorMsg;
                            return result;
                        }
                        ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_COUNT, BufferCount);// 设置图像缓冲区帧数。
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "设置图像缓冲区帧数失败：" + errorMsg;
                            return result;
                        }
                        ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_AUTO_CLEAR, 0);
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "关闭自动清除缓冲区失败：" + errorMsg;
                            return result;
                        }
                        for (int k = 0; k < BufferCount; k++)
                        {
                            IKAPBUFFERSTATUS iKAPBUFFERSTATUS = new IKAPBUFFERSTATUS();
                            ret = IKapBoard.IKapGetBufferStatus(m_hBoard, k, ref iKAPBUFFERSTATUS);
                            if (CheckIKapBoard(ret, out errorMsg) == false)
                            {
                                errorMsg = "GetBufferStatus失败：" + errorMsg;
                                return result;
                            }
                            if (iKAPBUFFERSTATUS.uFull == 1)
                            {
                                ret = IKapBoard.IKapReleaseBuffer(m_hBoard, k);
                                if (CheckIKapBoard(ret, out errorMsg) == false)
                                {
                                    errorMsg = "ReleaseBuffer失败：" + errorMsg;
                                    return result;
                                }
                            }
                        }
                        ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_AUTO_CLEAR, 1);
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "开启自动清除缓冲区失败：" + errorMsg;
                            return result;
                        }
                        result = true;
                    }
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return result;
        }

        /// <summary>
        /// 打开相机
        /// </summary>
        /// <param name="openCameraParam"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public override bool OpenCamera(OpenCameraParam openCameraParam, out string errorMsg)
        {
            errorMsg = string.Empty;
            bool result = false;
            try
            {
                uint res = (uint)ItkStatusErrorId.ITKSTATUS_OK;
                res = IKapCLib.ItkManInitialize();//初始化运行环境
                if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                {
                    errorMsg = "初始化运行环境失败";
                    ReleaseEnvironment();
                    return result;
                }

                uint numCameras = 0;
                res = IKapCLib.ItkManGetDeviceCount(ref numCameras);  // 枚举可用相机的数量。在打开相机前，必须调用 ItkManGetDeviceCount() 函数。
                if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK || numCameras < 1)
                {
                    errorMsg = "没有找到相机";
                    ReleaseEnvironment();
                    return result;
                }

                // 打开CameraLink相机。
                //
                // Open CameraLink camera.
                for (uint i = 0; i < numCameras; i++)
                {
                    IKapCLib.ITKDEV_INFO di = new IKapCLib.ITKDEV_INFO();
                    res = IKapCLib.ItkManGetDeviceInfo(i, ref di);  // 获取相机设备信息
                    if (di.DeviceClass == "CoaXPress" && di.SerialNumber != "" && di.SerialNumber == openCameraParam.Sn)// 当设备为 CameraLink 相机且序列号正确时。
                    {
                        IKapCLib.ITK_CXP_DEV_INFO cxpDevInfo = new IKapCLib.ITK_CXP_DEV_INFO();
                        IKapBoard.IKAP_CXP_BOARD_INFO cxpBoardInfo = new IKapBoard.IKAP_CXP_BOARD_INFO();

                        res = IKapCLib.ItkManGetCXPDeviceInfo(i, ref cxpDevInfo);// 获取CoaXPress相机设备信息。
                        res = IKapCLib.ItkDevOpen(i, (int)ItkDeviceAccessMode.ITKDEV_VAL_ACCESS_MODE_EXCLUSIVE, ref m_hCamera);   // 打开相机
                        if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                        {
                            errorMsg = "初始化运行环境失败";
                            ReleaseEnvironment();
                            return result;
                        }

                        res = IKapCLib.ItkDevLoadConfigurationFromFile(m_hCamera, openCameraParam.CameraConfigPath);
                        if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                        {
                            errorMsg = "加载相机配置文件失败！";
                            ReleaseEnvironment();
                            return result;
                        }

                        CopyCXPInfo(cxpDevInfo, ref cxpBoardInfo);
                        m_hBoard = IKapBoard.IKapOpenCXP((uint)BoardType.IKBoardALL, cxpBoardInfo.BoardIndex, cxpBoardInfo);    // 打开采集卡。
                        if (m_hBoard.Equals(-1))
                        {
                            string sErrMsg = "";
                            IKapBoard.IKAPERRORINFO tIKei = new IKapBoardClassLibrary.IKapBoard.IKAPERRORINFO();
                            IKapBoard.IKapGetLastError(ref tIKei, true); // 获取错误码信息。
                            errorMsg = string.Concat("Error",
                                                    sErrMsg,
                                                    "Board Type\t = 0x", tIKei.uBoardType.ToString("X4"), "\n",
                                                    "Board Index\t = 0x", tIKei.uBoardIndex.ToString("X4"), "\n",
                                                    "Error Code\t = 0x", tIKei.uErrorCode.ToString("X4"), "\n"
                                                    );
                            ReleaseEnvironment();
                            return result;
                        }


                        string name = "";
                        if (di.UserDefinedName == "")
                        {
                            name = string.Format("IK-CL-{0}-{1}", di.FullName, di.SerialNumber);
                        }
                        else
                        {
                            name = string.Format("IK-CL-{0}-{1}", di.UserDefinedName, di.SerialNumber);
                        }
                        int ret = (int)ErrorCode.IK_RTN_OK;
                        //  LoadConfig(@"D:\34.vlcf");

                        ret = IKapBoard.IKapLoadConfigurationFromFile(m_hBoard, openCameraParam.GatherCardConfigPath);//加载采集卡配置文件
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "加载配置文件失败：" + errorMsg;
                            return result;
                        }

                        ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_COUNT, BufferCount);// 设置图像缓冲区帧数。
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "设置图像缓冲区帧数失败：" + errorMsg;
                            return result;
                        }

                        //ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_MODE, 1);// 设置触发模式，硬触发。
                        //if (CheckIKapBoard(ret, out errorMsg) == false)
                        //{
                        //    errorMsg = "设置图像触发模式失败：" + errorMsg;
                        //    return result;
                        //}


                        int timeout = -1;
                        ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_TIME_OUT, timeout);// 设置超时时间
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "设置超时时间失败：" + errorMsg;
                            return result;
                        }

                        int grab_mode = (int)GrabMode.IKP_GRAB_NON_BLOCK;
                        ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_GRAB_MODE, grab_mode);  // 设置采集模式。
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "设置采集模式失败：" + errorMsg;
                            return result;
                        }

                        int transfer_mode = (int)FrameTransferMode.IKP_FRAME_TRANSFER_SYNCHRONOUS_NEXT_EMPTY_WITH_PROTECT;
                        ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_TRANSFER_MODE, transfer_mode); // 设置传输模式。
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "设置传输模式失败：" + errorMsg;
                            return result;
                        }

                        // 注册回调函数
                        //
                        // Register callback functions.
                        OnGrabStartProc = new IKapCallBackProc(OnGrabStartFunc);
                        ret = IKapBoard.IKapRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_GrabStart, Marshal.GetFunctionPointerForDelegate(OnGrabStartProc), m_hBoard);
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "注册开始采集触发回调函数失败：" + errorMsg;
                            return result;
                        }

                        OnFrameReadyProc = new IKapCallBackProc(OnFrameReadyFunc);
                        ret = IKapBoard.IKapRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_FrameReady, Marshal.GetFunctionPointerForDelegate(OnFrameReadyProc), m_hBoard);
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "注册采集完一帧触发回调函数失败：" + errorMsg;
                            return result;
                        }

                        OnFrameLostProc = new IKapCallBackProc(OnFrameLostFunc);
                        ret = IKapBoard.IKapRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_FrameLost, Marshal.GetFunctionPointerForDelegate(OnFrameLostProc), m_hBoard);
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "注册丢帧触发回调函数失败：" + errorMsg;
                            return result;
                        }

                        OnTimeoutProc = new IKapCallBackProc(OnTimeoutFunc);
                        ret = IKapBoard.IKapRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_TimeOut, Marshal.GetFunctionPointerForDelegate(OnTimeoutProc), m_hBoard);
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "注册超时触发回调函数失败：" + errorMsg;
                            return result;
                        }

                        OnGrabStopProc = new IKapCallBackProc(OnGrabStopFunc);
                        ret = IKapBoard.IKapRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_GrabStop, Marshal.GetFunctionPointerForDelegate(OnGrabStopProc), m_hBoard);
                        if (CheckIKapBoard(ret, out errorMsg) == false)
                        {
                            errorMsg = "注册停止采集触发回调函数失败：" + errorMsg;
                            return result;
                        }
                        result = true;

                    }
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return result;
        }

        private void ReleaseEnvironment()
        {
            IKapCLib.ItkManTerminate();
        }


        /// <summary>
        /// 触发开始采集图像
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public override bool StartGrabbing(out string errorMsg)
        {
            errorMsg = string.Empty;
            bool result = false;
            try
            {
                int HimgCount = queue_HimgInfo.Count;
                for (int i = 0; i < HimgCount; i++)
                {
                    HimgInfos himgInfo = new HimgInfos();
                    queue_HimgInfo.TryDequeue(out himgInfo);
                }
                int bmpCount = queue_BmpInfo.Count;
                for (int i = 0; i < bmpCount; i++)
                {
                    BmpInfos bmpInfo = new BmpInfos();
                    queue_BmpInfo.TryDequeue(out bmpInfo);
                }
                ImgIndex = 0;
                uint res = (uint)ItkStatusErrorId.ITKSTATUS_OK;
                int ret = (int)ErrorCode.IK_RTN_OK;

                ret = IKapBoard.IKapStartGrab(m_hBoard, 0);
                if (CheckIKapBoard(ret, out errorMsg) == false)
                {
                    errorMsg = "等待抓取失败：" + errorMsg;
                    return result;
                }
                res = IKapCLib.ItkDevExecuteCommand(m_hCamera, "AcquisitionStart");
                if (ret != 1)
                {
                    return false;
                }
                result = true;
                return result;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return result;
        }

        /// <summary>
        /// 复制 CXP 信息
        /// </summary>
        /// <param name="srcInfo"></param>
        /// <param name="dstInfo"></param>
        private void CopyCXPInfo(IKapCLib.ITK_CXP_DEV_INFO srcInfo, ref IKapBoard.IKAP_CXP_BOARD_INFO dstInfo)
        {
            dstInfo.BoardIndex = srcInfo.BoardIndex;
            dstInfo.CameraIndex = srcInfo.CameraId;
            dstInfo.MasterPort = srcInfo.MasterPort;
            dstInfo.SlaveCount = srcInfo.SlaveCount;

            dstInfo.Reserved = new byte[252];
            for (int j = 0; j < srcInfo.Reserved.Length; j++)
            {
                dstInfo.Reserved[j] = (byte)srcInfo.Reserved.ElementAt(0);
            }

            dstInfo.SlavePort = new uint[7];
            for (int j = 0; j < srcInfo.SlavePort.Length; j++)
            {
                dstInfo.SlavePort[j] = srcInfo.SlavePort[j];
            }
        }

        /// <summary>
        /// 关闭相机
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public override bool CloseCamera(out string errorMsg)
        {
            errorMsg = string.Empty;
            try
            {
                int ret = IKapBoard.IKapStopGrab(m_hBoard);
                UnRegisterCallback();
            }
            catch { }
            if (!m_hBoard.Equals(-1))
            {
                IKapBoard.IKapClose(m_hBoard);
                m_hBoard = (IntPtr)(-1);
            }
            if (!m_hCamera.Equals(-1))
            {
                IKapCLib.ItkDevClose(m_hCamera);
                m_hCamera = (IntPtr)(-1);
            }
            IKapCLib.ItkManTerminate();
            return true;
        }

        /// <summary>
        /// 软触发
        /// </summary>
        /// <returns></returns>
        public bool SoftExecute()
        {
            int ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_SOFTWARE_TRIGGER_START, 1);

            if (ret != 1)
            {
                return false;
            }
            return true;
        }
        /// <summary>
        /// 抓取一帧图像
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public bool GrabOne(out string errorMsg)
        {
            bool result = false;
            uint res = (uint)ItkStatusErrorId.ITKSTATUS_OK;
            int ret = (int)ErrorCode.IK_RTN_OK;

            res = IKapCLib.ItkDevExecuteCommand(m_hCamera, "AcquisitionStop");
            ret = IKapBoard.IKapStartGrab(m_hBoard, FrameCount);
            if (CheckIKapBoard(ret, out errorMsg) == false)
            {
                errorMsg = "开始抓取失败：" + errorMsg;
                return result;
            }
            res = IKapCLib.ItkDevExecuteCommand(m_hCamera, "AcquisitionStart");
            ret = IKapBoard.IKapWaitGrab(m_hBoard);
            if (CheckIKapBoard(ret, out errorMsg) == false)
            {
                errorMsg = "等待抓取失败：" + errorMsg;
                return result;
            }
            ret = IKapBoard.IKapStopGrab(m_hBoard);
            if (ret != 1)
            {
                return false;
            }
            result = true;
            return result;
        }

        /// <summary>
        /// 停止采集图像
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public override bool StopGrabbing(out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {
                int ret = IKapBoard.IKapStopGrab(m_hBoard);
                if (ret != 1)
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            result = true;
            return result;
        }
        /// <summary>
        /// 设置曝光时间
        /// </summary>
        /// <param name="Value"></param>
        /// <returns></returns>
        public bool SetExposureTime(double Value)
        {
            IntPtr hFeature = new IntPtr(-1);
            uint res = IKapCLib.ItkDevAllocFeature(m_hCamera, "TDIStage", ref hFeature);

            long exposure = (long)Value;
            res = IKapCLib.ItkFeatureSetInt64(hFeature, exposure);
            IKapCLib.ItkDevFreeFeature(hFeature);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                return false;
            return true;
        }

        /// <summary>
        /// 获取曝光时间
        /// </summary>
        /// <param name="Value"></param>
        /// <returns></returns>
        public bool GetExposureTime(out double Value)
        {
            Value = 0;
            IntPtr hFeature = new IntPtr(-1);
            uint res = IKapCLib.ItkDevAllocFeature(m_hCamera, "TDIStage", ref hFeature);

            long exposure = 0;
            res = IKapCLib.ItkFeatureGetInt64(hFeature, ref exposure);
            IKapCLib.ItkDevFreeFeature(hFeature);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                return false;
            Value = exposure;
            return true;
        }

        /// <summary>
        /// 设置增益
        /// </summary>
        /// <param name="Value"></param>
        /// <returns></returns>
        public bool SetGain(double Value)
        {
            IntPtr hFeature = new IntPtr(-1);
            uint res = IKapCLib.ItkDevAllocFeature(m_hCamera, "DigitalGain", ref hFeature);
            res = IKapCLib.ItkFeatureSetDouble(hFeature, Value);
            IKapCLib.ItkDevFreeFeature(hFeature);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                return false;
            return true;
        }
        public override string GetLastError()
        {
            IKapBoard.IKAPERRORINFO tIKei = new IKapBoard.IKAPERRORINFO();
            IKapBoard.IKapGetLastError(ref tIKei, true);
            return tIKei.uErrorCode.ToString();
        }

        /// <summary>
        /// 获取增益
        /// </summary>
        /// <param name="Value"></param>
        /// <returns></returns>
        public bool GetGain(out double Value)
        {
            Value = 0;
            IntPtr hFeature = new IntPtr(-1);
            uint res = IKapCLib.ItkDevAllocFeature(m_hCamera, "DigitalGain", ref hFeature);

            res = IKapCLib.ItkFeatureGetDouble(hFeature, ref Value);
            IKapCLib.ItkDevFreeFeature(hFeature);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                return false;
            return true;
        }


        public bool SetLineRate(double Rate)
        {
            IntPtr hFeature = new IntPtr(-1);
            uint res = IKapCLib.ItkDevAllocFeature(m_hCamera, "AcquisitionLineRate", ref hFeature);

            res = IKapCLib.ItkFeatureSetDouble(hFeature, Rate);
            IKapCLib.ItkDevFreeFeature(hFeature);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                return false;
            return true;
        }

        public bool GetLineRate(out double Rate)
        {
            Rate = 0;
            IntPtr hFeature = new IntPtr(-1);
            uint res = IKapCLib.ItkDevAllocFeature(m_hCamera, "AcquisitionLineRate", ref hFeature);

            res = IKapCLib.ItkFeatureGetDouble(hFeature, ref Rate);
            IKapCLib.ItkDevFreeFeature(hFeature);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
                return false;
            return true;
        }

        public override bool SetImgHeight(int Height, out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {
                ImageHeight = Height;
                int ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_HEIGHT, Height);
                if (ret != (int)ErrorCode.IK_RTN_OK)
                {
                    return false;
                }
                else
                {
                    result = true;
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return result;
        }

        public override bool GetImgHeight(out int Height, out string errorMsg)
        {
            Height = 0;
            errorMsg = string.Empty;
            bool result = false;
            try
            {
                int ret = IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_HEIGHT, ref Height);
                if (ret != (int)ErrorCode.IK_RTN_OK)
                {
                    result = false;
                }
                else
                {
                    result = true;
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return result;
        }

        public bool SetBufferCount(int Count)
        {
            int ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_COUNT, Count);
            if (ret != (int)ErrorCode.IK_RTN_OK)
            {
                return false;
            }
            return true;
        }

        public bool GetBufferCount(out int Count)
        {
            Count = 0;
            int ret = IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_COUNT, ref Count);
            if (ret != (int)ErrorCode.IK_RTN_OK)
            {
                return false;
            }
            return true;
        }

        public override bool SetFrameCount(int Count, out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {
                int ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_OUTTER_MODE_FRAME_COUNT, Count);//设置外触发采集帧数
                ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_SOFTWARE_TRIGGER_COUNT, Count);//设置外触发采集帧数
                                                                                                       //内触发采集帧数设置，此相机不需要
                if (ret != (int)ErrorCode.IK_RTN_OK)
                {
                    result = false;
                }
                else
                {
                    result = true;
                }
                FrameCount = Count;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
            }
            return result;
        }

        public override bool GetFramCount(out int Count)
        {
            Count = FrameCount;
            return true; ;
        }



        public override bool SetLineTrig(int TrigSource)
        {
            string syncName = "TriggerMode";
            string syncParameter = "On";
            uint res = IKapCLib.ItkDevFromString(m_hCamera, syncName, syncParameter);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
            {
                return false;
            }
            return true;
        }

        public bool ReSetLineTrig()
        {
            string syncName = "TriggerMode";
            string syncParameter = "Off";
            uint res = IKapCLib.ItkDevFromString(m_hCamera, syncName, syncParameter);
            if (res != (uint)ItkStatusErrorId.ITKSTATUS_OK)
            {
                return false;
            }
            return true;
        }

        public override bool SetSoftTrig(out string errorMsg)
        {
            bool result = false;
            int ret = (int)ErrorCode.IK_RTN_OK;

            ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_MODE, (int)BoardTriggerMode.IKP_BOARD_TRIGGER_MODE_VAL_INNER); // 设置采集卡触发模式。
            if (CheckIKapBoard(ret, out errorMsg) == false)
            {
                errorMsg = " 设置采集卡触发模式失败：" + errorMsg;
                return result;
            }

            ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_SOURCE, (int)BoardTriggerSource.IKP_BOARD_TRIGGER_SOURCE_VAL_SOFTWARE); // 设置采集卡触发源。
            if (CheckIKapBoard(ret, out errorMsg) == false)
            {
                errorMsg = "设置采集卡触发源失败：" + errorMsg;
                return result;
            }

            if (ret != (int)ErrorCode.IK_RTN_OK)
            {
                return false;
            }
            result = true;
            return true;
        }

        public override bool SetHardTrig(int TrigSource, out string errorMsg)
        {
            bool result = false;
            int ret = (int)ErrorCode.IK_RTN_OK;
            try
            {
                ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_MODE, (int)BoardTriggerMode.IKP_BOARD_TRIGGER_MODE_VAL_OUTTER);
                if (CheckIKapBoard(ret, out errorMsg) == false)
                {
                    errorMsg = "设置采集卡触发源失败：" + errorMsg;
                    return result;
                }
                ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_SOURCE, (int)BoardTriggerSource.IKP_BOARD_TRIGGER_SOURCE_VAL_GENERAL_INPUT1);
                if (CheckIKapBoard(ret, out errorMsg) == false)
                {
                    errorMsg = "设置采集卡触发源失败：" + errorMsg;
                    return result;
                }
                if (ret != (int)ErrorCode.IK_RTN_OK)
                {
                    return false;
                }
                result = true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            return result;
        }


        public override bool SetFrameTrigger(out string errorMsg)
        {
            bool result = false;
            int ret = (int)ErrorCode.IK_RTN_OK;
            ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_SOFTWARE_TRIGGER_START, 1);
            if (CheckIKapBoard(ret, out errorMsg) == false)
            {
                errorMsg = "设置采集卡触发源失败：" + errorMsg;
                return result;
            }

            if (ret != (int)ErrorCode.IK_RTN_OK)
            {
                return false;
            }
            result = true;
            return result;
        }



        public bool ReSetTrig()
        {
            int ret = IKapBoard.IKapSetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_MODE, (int)BoardTriggerMode.IKP_BOARD_TRIGGER_MODE_VAL_INNER);
            if (ret != (int)ErrorCode.IK_RTN_OK)
            {
                return false;
            }
            return true;
        }

        public override HObject[] ConvertToHimg(IntPtr SourIntPtr, int Width, int Height, object Para)
        {
            int m_nWidth = 0, m_nHeight = 0, m_nSize = 0;
            int nImageType = -1; int m_nDataFormat = 8;
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_TYPE, ref nImageType);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_WIDTH, ref m_nWidth);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_HEIGHT, ref m_nHeight);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_SIZE, ref m_nSize);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_DATA_FORMAT, ref m_nDataFormat);
            if (nImageType == 0)//黑白图
            {
                HObject[] himgs = new HObject[Division];
                int nBayerPattern = -1;
                IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_BAYER_PATTERN, ref nBayerPattern);
                switch (nBayerPattern)
                {
                    case 1:
                        HOperatorSet.GenImage1(out HObject HImg, "byte", m_nWidth, m_nHeight, SourIntPtr);
                        HOperatorSet.CfaToRgb(HImg, out HImg, "hayer_bg", "bilinear");
                        himgs[0] = HImg;
                        break;
                    case 2:
                        HOperatorSet.GenImage1(out HImg, "byte", m_nWidth, m_nHeight, SourIntPtr);
                        HOperatorSet.CfaToRgb(HImg, out HImg, "hayer_rg", "bilinear");
                        himgs[0] = HImg;
                        break;
                    case 3:
                        HOperatorSet.GenImage1(out HImg, "byte", m_nWidth, m_nHeight, SourIntPtr);
                        HOperatorSet.CfaToRgb(HImg, out HImg, "hayer_gb", "bilinear");
                        himgs[0] = HImg;
                        break;
                    case 4:
                        HOperatorSet.GenImage1(out HImg, "byte", m_nWidth, m_nHeight, SourIntPtr);
                        HOperatorSet.CfaToRgb(HImg, out HImg, "hayer_gr", "bilinear");
                        himgs[0] = HImg;
                        break;
                    default://黑白
                        for (int i = 0; i < Division; i++)
                        {
                            IntPtr pBufForImage = IntPtr.Zero;
                            pBufForImage = Marshal.AllocHGlobal((int)m_nWidth * m_nHeight / Division);

                            int nStride = m_nSize / m_nHeight;
                            //  获取采集卡数据位
                            if (m_nDataFormat == 8)
                            {
                                for (int index = 0; index < m_nHeight / Division; index++)
                                {
                                    IntPtr iptrDst = pBufForImage + nStride * index;
                                    IntPtr iptrSrc = SourIntPtr + nStride * (index * Division + i);
                                    CopyMemory(iptrDst, iptrSrc, nStride);
                                }
                                HOperatorSet.GenImage1(out HObject m_Image, "byte", (HTuple)m_nWidth, (HTuple)m_nHeight / Division, (HTuple)pBufForImage);
                                Marshal.FreeHGlobal(pBufForImage);
                                himgs[i] = m_Image;
                            }
                        }
                        break;
                }
                return himgs;
            }
            else if (nImageType == 1)//RGB彩色
            {
                if (isExtractImage)
                {
                    HObject[] himgs = new HObject[Division];
                    for (int i = 0; i < Division; i++)
                    {
                        IntPtr pBufForImage = IntPtr.Zero;
                        pBufForImage = Marshal.AllocHGlobal(m_nWidth * m_nHeight * 3 / Division);
                        int nStride = m_nWidth * 3;

                        for (int index = 0; index < m_nHeight / Division; index++)
                        {
                            IntPtr iptrDst = pBufForImage + nStride * index;
                            IntPtr iptrSrc = SourIntPtr + nStride * (index * Division + i);
                            CopyMemory(iptrDst, iptrSrc, nStride);
                        }
                        HOperatorSet.GenImageInterleaved(out HObject m_Image, pBufForImage, "bgr", m_nWidth, m_nHeight / Division, 0, "byte", 0, 0, 0, 0, -1, 0);
                        Marshal.FreeHGlobal(pBufForImage);
                        himgs[i] = m_Image;
                    }
                    return himgs;
                }
                else
                {
                    HObject[] himgs = new HObject[Division];
                    for (int i = 0; i < Division; i++)
                    {
                        int nStride = m_nWidth * 3;
                        IntPtr iptrDst = IntPtr.Zero;
                        iptrDst = Marshal.AllocHGlobal(m_nWidth * m_nHeight * 3 / Division);

                        IntPtr iptrSrc = SourIntPtr + nStride * i / Division * m_nHeight;
                        CopyMemory(iptrDst, iptrSrc, nStride * m_nHeight / Division);
                        HOperatorSet.GenImageInterleaved(out HObject m_Image, iptrDst, "bgr", m_nWidth, m_nHeight / Division, 0, "byte", 0, 0, 0, 0, -1, 0);
                        Marshal.FreeHGlobal(iptrDst);
                        himgs[i] = m_Image;
                    }
                    return himgs;
                }
            }
            else if (nImageType == 3)
            {
                if (isExtractImage)
                {
                    HObject[] himgs = new HObject[Division];
                    for (int i = 0; i < Division; i++)
                    {
                        IntPtr pBufForImage = IntPtr.Zero;
                        pBufForImage = Marshal.AllocHGlobal(m_nWidth * m_nHeight * 3 / Division);
                        int nStride = m_nWidth * 3;

                        for (int index = 0; index < m_nHeight / Division; index++)
                        {
                            IntPtr iptrDst = pBufForImage + nStride * index;
                            IntPtr iptrSrc = SourIntPtr + nStride * (index * Division + i);
                            CopyMemory(iptrDst, iptrSrc, nStride);
                        }
                        HOperatorSet.GenImageInterleaved(out HObject m_Image, pBufForImage, "bgr", m_nWidth, m_nHeight / Division, 0, "byte", 0, 0, 0, 0, -1, 0);
                        Marshal.FreeHGlobal(pBufForImage);
                        himgs[i] = m_Image;
                    }
                    return himgs;
                }
                else
                {
                    HObject[] himgs = new HObject[Division];
                    for (int i = 0; i < Division; i++)
                    {
                        int nStride = m_nWidth * 3;
                        IntPtr iptrDst = IntPtr.Zero;
                        iptrDst = Marshal.AllocHGlobal(m_nWidth * m_nHeight * 3 / Division);

                        IntPtr iptrSrc = SourIntPtr + nStride * i / Division * m_nHeight;
                        CopyMemory(iptrDst, iptrSrc, nStride * m_nHeight / Division);
                        HOperatorSet.GenImageInterleaved(out HObject m_Image, iptrDst, "bgr", m_nWidth, m_nHeight / Division, 0, "byte", 0, 0, 0, 0, -1, 0);
                        Marshal.FreeHGlobal(iptrDst);
                        himgs[i] = m_Image;
                    }
                    return himgs;
                }
            }
            return null;
        }

        public override Bitmap[] ConvertToBmp(IntPtr SourIntPtr, int Width, int Height, object Para)
        {
            int m_nWidth = 0, m_nHeight = 0, m_nSize = 0;
            int nImageType = -1; int m_nDataFormat = 8;
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_TYPE, ref nImageType);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_WIDTH, ref m_nWidth);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_IMAGE_HEIGHT, ref m_nHeight);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_FRAME_SIZE, ref m_nSize);
            IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_DATA_FORMAT, ref m_nDataFormat);
            if (nImageType == 0)//黑白图
            {
                Bitmap[] bitmaps = new Bitmap[Division];
                for (int i = 0; i < Division; i++)
                {
                    bitmaps[i] = new Bitmap(m_nWidth, m_nHeight / Division, PixelFormat.Format8bppIndexed);
                    Rectangle rect = new Rectangle(0, 0, bitmaps[i].Width, bitmaps[i].Height);
                    BitmapData bitmapData = bitmaps[i].LockBits(rect, ImageLockMode.ReadWrite, bitmaps[i].PixelFormat);
                    int nStride = m_nSize / m_nHeight;
                    //  获取采集卡数据位
                    if (m_nDataFormat == 8)
                    {
                        for (int index = 0; index < bitmaps[i].Height; index++)
                        {
                            IntPtr iptrDst = bitmapData.Scan0 + bitmapData.Stride * index;
                            IntPtr iptrSrc = SourIntPtr + nStride * (index * Division + i);
                            CopyMemory(iptrDst, iptrSrc, nStride);
                        }
                        bitmaps[i].UnlockBits(bitmapData);

                        ColorPalette palette = bitmaps[i].Palette;
                        for (int Index = 0; Index <= byte.MaxValue; Index++)
                        {
                            palette.Entries[Index] = System.Drawing.Color.FromArgb(byte.MaxValue, Index, Index, Index);
                        }
                        bitmaps[i].Palette = palette;
                    }
                }
                return bitmaps;
            }
            else if (nImageType == 2 || nImageType == 4)//彩色非RGB
            {
                Bitmap[] bitmaps = new Bitmap[1];
                Bitmap m_bmp = new Bitmap(m_nWidth, m_nHeight, PixelFormat.Format24bppRgb);
                Rectangle rect = new Rectangle(0, 0, m_bmp.Width, m_bmp.Height);
                BitmapData bitmapData = m_bmp.LockBits(rect, ImageLockMode.ReadWrite, m_bmp.PixelFormat);
                int nShift = m_nDataFormat - 8;
                int nStride = bitmapData.Stride;
                int nCount = 0;
                byte[] pByteData = new byte[m_nSize];
                byte[] pDstData = new byte[(m_nSize * 3) / 4];
                Marshal.Copy(SourIntPtr, pByteData, 0, m_nSize);
                //获取采集卡数据位
                if (m_nDataFormat == 8)
                {
                    //仅读取R、G、B三个通道，C通道舍去不读
                    for (int i = 0; i < m_bmp.Height; i++)
                    {
                        for (int j = 0; j < nStride; j = j + 3)
                        {
                            pDstData[i * nStride + j] = (byte)(pByteData[nCount]);
                            pDstData[i * nStride + j + 1] = (byte)(pByteData[nCount + 1]);
                            pDstData[i * nStride + j + 2] = (byte)(pByteData[nCount + 2]);
                            nCount += 4;
                        }
                    }
                    Marshal.Copy(pDstData, 0, bitmapData.Scan0, (m_nSize * 3 / 4));
                    m_bmp.UnlockBits(bitmapData);
                    bitmaps[0] = m_bmp;
                    return bitmaps;
                }
                return bitmaps;
            }
            else//RGB彩色
            {
                Division = 1;
                Bitmap[] bitmaps = new Bitmap[Division];
                for (int i = 0; i < Division; i++)
                {
                    Bitmap m_bmp = new Bitmap(m_nWidth, m_nHeight / Division, PixelFormat.Format24bppRgb);
                    Rectangle rect = new Rectangle(0, 0, m_bmp.Width, m_bmp.Height);
                    BitmapData bitmapData = m_bmp.LockBits(rect, ImageLockMode.ReadWrite, m_bmp.PixelFormat);

                    int length = m_nSize / Division;
                    int nStride = m_nSize / m_nHeight;//图像在内存中的宽度
                    IntPtr iptrDst = bitmapData.Scan0;
                    IntPtr iptrSrc = SourIntPtr + bitmapData.Stride * i * m_nHeight / Division;
                    CopyMemory(iptrDst, iptrSrc, length);
                    m_bmp.UnlockBits(bitmapData);
                    bitmaps[i] = m_bmp;
                }
                return bitmaps;
            }
        }

        public void GetTrigStatus(out bool IsSoftWareTrig, out bool IsHardWareTrig, out bool IsLineTrig, out int TrigSource, out int LineTrigSource)
        {
            IsSoftWareTrig = false; IsHardWareTrig = false; IsLineTrig = false; TrigSource = 0; LineTrigSource = 0;
            int Trigmode = 0;
            int ret = IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_MODE, ref Trigmode);
            if (ret != (int)ErrorCode.IK_RTN_OK)
            {
                return;
            }
            if (Trigmode == 1)
            {
                int Trigsource = 0;
                ret = IKapBoard.IKapGetInfo(m_hBoard, (uint)INFO_ID.IKP_BOARD_TRIGGER_SOURCE, ref Trigsource);
                TrigSource = Trigsource;
                if (Trigsource == 6)
                {
                    IsHardWareTrig = false;
                    IsSoftWareTrig = true;
                }
                else
                {
                    IsHardWareTrig = true;
                    IsSoftWareTrig = false;
                }
            }
            else
            {
                IsHardWareTrig = false;
                IsSoftWareTrig = false;
            }
            uint puf = 256;
            StringBuilder stringBuilder = new StringBuilder();
            IKapCLib.ItkDevToString(m_hCamera, "TriggerMode", stringBuilder, ref puf);
            IsLineTrig = stringBuilder.ToString() == "On";
        }



        /// <summary>
        /// 判断 IKapBoard 函数是否成功调用。
        /// </summary>
        /// <param name="ret"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        static bool CheckIKapBoard(int ret, out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            if (ret != (int)ErrorCode.IK_RTN_OK)
            {
                IKapBoard.IKAPERRORINFO tIKei = new IKapBoardClassLibrary.IKapBoard.IKAPERRORINFO();
                IKapBoard.IKapGetLastError(ref tIKei, true);// 获取错误码信息。
                errorMsg = string.Concat("Error",
                                        "Board Type\t = 0x", tIKei.uBoardType.ToString("X4"), "\n",
                                        "Board Index\t = 0x", tIKei.uBoardIndex.ToString("X4"), "\n",
                                        "Error Code\t = 0x", tIKei.uErrorCode.ToString("X4"), "\n"
                                        );
            }
            else
            {
                result = true;
            }
            return result;
        }

        /// <summary>
        /// 清除回调函数。
        /// </summary>
        private void UnRegisterCallback()
        {
            int ret = (int)ErrorCode.IK_RTN_OK;
            ret = IKapBoard.IKapUnRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_GrabStart);
            ret = IKapBoard.IKapUnRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_FrameReady);
            ret = IKapBoard.IKapUnRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_FrameLost);
            ret = IKapBoard.IKapUnRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_TimeOut);
            ret = IKapBoard.IKapUnRegisterCallback(m_hBoard, (uint)CallBackEvents.IKEvent_GrabStop);
        }


        #region Callback
        /* @brief：本函数被注册为一个回调函数。当图像采集开始时，函数被调用。
         *
         * @brief：This function is registered as a callback function. When starting grabbing images, the function will be called. */
        IKapCallBackProc OnGrabStartProc;

        /* @brief：本函数被注册为一个回调函数。当采集丢帧时，函数被调用。
         *
         * @brief：This function is registered as a callback function. When grabbing frame lost, the function will be called. */
        IKapCallBackProc OnFrameLostProc;

        /* @brief：本函数被注册为一个回调函数。当图像采集超时时，函数被调用。
         *
         * @brief：This function is registered as a callback function. When grabbing images time out, the function will be called. */
        IKapCallBackProc OnTimeoutProc;

        /* @brief：本函数被注册为一个回调函数。当一帧图像采集完成时，函数被调用。
         *
         * @brief：This function is registered as a callback function. When a frame of image grabbing ready, the function will be called. */
        IKapCallBackProc OnFrameReadyProc;

        /* @brief：本函数被注册为一个回调函数。当图像采集停止时，函数被调用。
         *
         * @brief：This function is registered as a callback function. When stopping grabbing images, the function will be called. */
        IKapCallBackProc OnGrabStopProc;

        /* @brief：本函数被注册为一个回调函数。当指定行图像采集完成时，函数被调用。
         *
         * @brief：This function is registered as a callback function. When the specified lines image grabbing is finished, the function will be called. */
        IKapCallBackProc OnGrabLineEndProc;


        /// <summary>
        ///  注册为一个回调函数。当图像采集开始时，函数被调用
        /// </summary>
        /// <param name="pParam"></param>
        public void OnGrabStartFunc(IntPtr pParam)
        {
            //Console.WriteLine("Start grabbing image");
        }

        /* @brief：本函数被注册为一个回调函数。当采集丢帧时，函数被调用。
         * @param[in] pParam：输入参数。
         *
         * @brief：This function is registered as a callback function. When grabbing frame lost, the function will be called.
         * @param[in] pParam：Input parameter. */
        public void OnFrameLostFunc(IntPtr pParam)
        {
            //Console.WriteLine("Grab frame lost");
        }

        /* @brief：本函数被注册为一个回调函数。当图像采集超时时，函数被调用。
         * @param[in] pParam：输入参数。
         *
         * @brief：This function is registered as a callback function. When grabbing images time out, the function will be called.
         * @param[in] pParam：Input parameter. */
        public void OnTimeoutFunc(IntPtr pParam)
        {
        }

        /* @brief：本函数被注册为一个回调函数。当一帧图像采集完成时，函数被调用。
         * @param[in] pParam：输入参数。
         *
         * @brief：This function is registered as a callback function. When a frame of image grabbing ready, the function will be called.
         * @param[in] pParam：Input parameter. */
        public void OnFrameReadyFunc(IntPtr pParam)
        {
            try
            {
                IntPtr hDev = (IntPtr)pParam;
                IntPtr pUserBuffer = IntPtr.Zero;
                int nFrameSize = 0;
                int nFrameCount = 0;
                int bufferIndex = 0;
                IKapBoard.IKAPBUFFERSTATUS status = new IKapBoard.IKAPBUFFERSTATUS();
                IKapBoard.IKapGetInfo(hDev, (uint)INFO_ID.IKP_FRAME_COUNT, ref nFrameCount);
                IKapBoard.IKapGetInfo(hDev, (uint)INFO_ID.IKP_CURRENT_BUFFER_INDEX, ref bufferIndex);
                if (status.uFull == 1)
                {
                    IKapBoard.IKapGetInfo(hDev, (uint)INFO_ID.IKP_FRAME_SIZE, ref nFrameSize);
                    IKapBoard.IKapGetBufferAddress(hDev, bufferIndex, ref pUserBuffer);
                    string errorMsg = string.Empty;
                    OutputObj(pUserBuffer, 0, 0, null, out errorMsg);
                }
            }
            catch (Exception ex)
            {
            }
        }

        /* @brief：本函数被注册为一个回调函数。当图像采集停止时，函数被调用。
         * @param[in] pParam：输入参数。
         *
         * @brief：This function is registered as a callback function. When stopping grabbing images, the function will be called.
         * @param[in] pParam：Input parameter. */
        public void OnGrabStopFunc(IntPtr pParam)
        {
            IKapCLib.ItkDevExecuteCommand(m_hCamera, "AcquisitionStop");
        }
        #endregion
    }
}