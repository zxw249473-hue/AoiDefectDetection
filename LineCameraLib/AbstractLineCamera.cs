using HalconDotNet;
using LineCameraLib.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace LineCameraLib
{
    public abstract class AbstractLineCamera
    {
        public ConcurrentQueue<HimgInfos> queue_HimgInfo = new ConcurrentQueue<HimgInfos>();//存储halcon图像队列
        public ConcurrentQueue<BmpInfos> queue_BmpInfo = new ConcurrentQueue<BmpInfos>();//存储bitmap图像队列
        protected int FrameCount { get; set; } = 1;//每一列采集帧数
        protected int ColumnCount { get; set; } = 1;//总共采集多少列
        public int Division { get; set; } = 1;//分时
        protected int ImgIndex { get; set; }//采集的第几帧图像 
        protected bool isExtractImage { get; set; } = false;//是否按照行抽图
        public int ImageHeight { get; set; } = 1500;//一帧图像高度
        protected int BufferCount { get; set; } = 2;//图像缓存区数量

        /// <summary>
        /// 获取上一次错误
        /// </summary>
        /// <returns></returns>
        public abstract string GetLastError();

        /// <summary>
        /// 设置图像高度
        /// </summary>
        /// <param name="Height"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool SetImgHeight(int Height, out string errorMsg);

        /// <summary>
        /// 获取图像高度
        /// </summary>
        /// <param name="Height"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool GetImgHeight(out int Height, out string errorMsg);

        /// <summary>
        /// 设置帧触发
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool SetFrameTrigger(out string errorMsg);

        /// <summary>
        /// 设置行触发
        /// </summary>
        /// <param name="TrigSource"></param>
        /// <returns></returns>
        public abstract bool SetLineTrig(int TrigSource);

        /// <summary>
        /// 设置软触发
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool SetSoftTrig(out string errorMsg);

        /// <summary>
        /// 设置硬触发
        /// </summary>
        /// <param name="TrigSource"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool SetHardTrig(int TrigSource, out string errorMsg);

        /// <summary>
        /// 获取帧数
        /// </summary>
        /// <param name="Count"></param>
        /// <returns></returns>
        public abstract bool GetFramCount(out int Count);

        /// <summary>
        /// 设置帧数
        /// </summary>
        /// <param name="Count"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool SetFrameCount(int Count, out string errorMsg);

        /// <summary>
        /// 清除图像缓存
        /// </summary>
        /// <param name="openCameraParam"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool ClearBufferBeforeOpenCamera(OpenCameraParam openCameraParam, out string errorMsg);


        /// <summary>
        /// 打开相机
        /// </summary>
        /// <param name="daHuaCameraParam"></param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool OpenCamera(OpenCameraParam openCameraParam, out string errorMsg);

        /// <summary>
        /// 关闭相机
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool CloseCamera(out string errorMsg);

        /// <summary>
        /// 开始抓取图像
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool StartGrabbing(out string errorMsg);

        /// <summary>
        /// 停止抓取图像
        /// </summary>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public abstract bool StopGrabbing(out string errorMsg);

        /// <summary>
        /// 获取Bitmap
        /// </summary>
        /// <param name="SourIntPtr"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <param name="Para"></param>
        /// <returns></returns>
        public abstract Bitmap[] ConvertToBmp(IntPtr SourIntPtr, int Width, int Height, object Para);

        /// <summary>
        /// 获取HObject
        /// </summary>
        /// <param name="SourIntPtr"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <param name="Para"></param>
        /// <returns></returns>
        public abstract HObject[] ConvertToHimg(IntPtr SourIntPtr, int Width, int Height, object Para);

        /// <summary>
        /// 设置几分时
        /// </summary>
        /// <param name="division"></param>
        public void SetDivision(int division)
        {
            this.Division = division;
        }

        /// <summary>
        /// 设置是否按照行抽图
        /// </summary>
        /// <param name="_isExtractImage"></param>
        public void SetisExtractImage(bool _isExtractImage)
        {
            this.isExtractImage = _isExtractImage;
        }

        /// <summary>
        /// 设置采集列数
        /// </summary>
        /// <param name="_columnCount"></param>
        public void SetColumnCount(int _columnCount)
        {
            this.ColumnCount = _columnCount;
        }

        /// <summary>
        /// 输出图像
        /// </summary>
        /// <param name="SourIntPtr"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <param name="Para"></param>
        /// <param name="errorMsg"></param>
        /// <param name="outImgType"></param>
        public void OutputObj(IntPtr SourIntPtr, int Width, int Height, object Para, out string errorMsg, OutImgType outImgType = OutImgType.Ptr)
        {
            errorMsg = string.Empty;
            try
            {
                switch (outImgType)
                {
                    case OutImgType.Non:
                        break;
                    case OutImgType.Bmp:
                        {
                            Bitmap[] bmps = ConvertToBmp(SourIntPtr, Width, Height, Para);
                            BmpInfos bmpInfo = new BmpInfos();
                            bmpInfo.HeightIndex = ImgIndex % FrameCount;
                            bmpInfo.ColumnIndex = ImgIndex / FrameCount;
                            bmpInfo.BImgs = bmps;
                            queue_BmpInfo.Enqueue(bmpInfo);
                            ImgIndex++;
                            if (ImgIndex == FrameCount * ColumnCount)
                            {
                                ImgIndex = 0;
                            }
                            break;
                        }
                    case OutImgType.Himg:
                        {
                            HObject[] himgs = ConvertToHimg(SourIntPtr, Width, Height, Para);
                            HimgInfos himgInfo = new HimgInfos();
                            himgInfo.HeightIndex = ImgIndex % FrameCount;
                            himgInfo.ColumnIndex = ImgIndex / FrameCount;
                            himgInfo.Himgs = himgs;
                            queue_HimgInfo.Enqueue(himgInfo);
                            ImgIndex++;
                            if (ImgIndex == FrameCount * ColumnCount)
                            {
                                ImgIndex = 0;
                            }
                            break;
                        }
                    case OutImgType.Ptr:
                        {
                            BmpInfos bmpInfo = new BmpInfos();
                            bmpInfo.HeightIndex = ImgIndex % FrameCount;
                            bmpInfo.ColumnIndex = ImgIndex / FrameCount;
                            bmpInfo.IntPtr_Image = SourIntPtr;
                            queue_BmpInfo.Enqueue(bmpInfo);
                            ImgIndex++;
                            if (ImgIndex == FrameCount * ColumnCount)
                            {
                                ImgIndex = 0;
                            }
                            break;
                        }
                }
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
        }
    }

    public enum OutImgType
    {
        Non,
        Bmp,
        Himg,
        Ptr
    }

    public class HimgInfos
    {
        /// <summary>
        /// 当前帧高度索引
        /// </summary>
        public int HeightIndex = 0;

        /// <summary>
        /// 当前帧列索引
        /// </summary>
        public int ColumnIndex { get; set; }

        /// <summary>
        /// 图像
        /// </summary>
        public HObject[] Himgs;
    }

    public class BmpInfos
    {
        /// <summary>
        /// 当前帧高度索引
        /// </summary>
        public int HeightIndex = 0;

        /// <summary>
        /// 当前帧列索引
        /// </summary>
        public int ColumnIndex = 0;

        /// <summary>
        /// 图像
        /// </summary>
        public Bitmap[] BImgs;

        public IntPtr IntPtr_Image;
    }


}
