using HalconDotNet;
using Microsoft.Win32;
using ParamLib;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VisionAlgorithmLib;


namespace ParamSetLib
{
    [Export(typeof(ParamSetViewModel))]
    public class ParamSetViewModel:BindableBase
    {
        HObject image;
        ParamSetView UserControl_ParamSetView;
        HSmartWindowControlWPF hSmartWindowControlWPF_ParamSet;
        IRegionManager RegionManager { get; set; }
        IEventAggregator EventAggregator { get; set; }
        [ImportingConstructor]
        public ParamSetViewModel(IRegionManager regionManager,IEventAggregator eventAggregator)
        {
            this.RegionManager = regionManager;
            this.EventAggregator = eventAggregator;
            InitialCommand();
            _SaveFormatCollection = new ObservableCollection<string>();
            _SaveFormatCollection.Add(".jpg");
            _SaveFormatCollection.Add(".bmp");
        }
        #region 属性定义
        private string _CameraSn;
        public string CameraSn//相机序列号
        {
            get { return _CameraSn; }
            set { SetProperty(ref _CameraSn, value); }
        }
        private string _CameraConfigPath;
        public string CameraConfigPath//相机配置文件路径
        {
            get { return _CameraConfigPath; }
            set { SetProperty(ref _CameraConfigPath, value); }
        }
        private string _GatherCardConfigPath;
        public string GatherCardConfigPath//采集卡配置文件路径
        {
            get { return _GatherCardConfigPath; }
            set { SetProperty(ref _GatherCardConfigPath, value); }
        }
        private bool _IsSimulateTest;
        public bool IsSimulateTest//是否开启仿真测试
        {
            get { return _IsSimulateTest; }
            set { SetProperty(ref _IsSimulateTest, value); }
        }
        private string _PlcIp;
        public string PlcIp//PLC的ip地址
        {
            get { return _PlcIp; }
            set { SetProperty(ref _PlcIp, value); }
        }
        private int _PlcPort;
        public int PlcPort//PLC的端口号
        {
            get { return _PlcPort; }
            set { SetProperty(ref _PlcPort, value); }
        }
        private string _PcIp;
        public string PcIp//本机的ip地址
        {
            get { return _PcIp; }
            set { SetProperty(ref _PcIp, value); }
        }
        private int _DarkDownLimit;
        public int DarkDownLimit//暗缺陷阈值下限
        {
            get { return _DarkDownLimit; }
            set { SetProperty (ref _DarkDownLimit, value); }
        }
        private int _DarkUpLimit;
        public int DarkUpLimit//暗缺陷阈值上限
        {
            get { return _DarkUpLimit; }
            set { SetProperty (ref _DarkUpLimit, value); }
        }
        private int _LightDownLimit;
        public int LightDownLimit//亮缺陷阈值下限
        {
            get { return _LightDownLimit; }
            set { SetProperty (ref _LightDownLimit, value); }
        }
        private int _LightUpLimit;
        public int LightUpLimit//亮缺陷阈值上限
        {
            get { return _LightUpLimit; }
            set { SetProperty (ref _LightUpLimit, value); }
        }
        private int _AreaMin;
        public int AreaMin//缺陷面积阈值下限
        {
            get { return _AreaMin; }
            set { SetProperty (ref _AreaMin, value); }
        }
        private int _AreaMax;
        public int AreaMax//缺陷面积阈值上限
        {
            get { return _AreaMax; }
            set { SetProperty (ref _AreaMax, value); }
        }
        private bool _IsSaveImage;
        public bool IsSaveImage//是否存图
        {
            get { return _IsSaveImage; }
            set { SetProperty (ref _IsSaveImage, value); }
        }
        private string _SelectedSaveFormat;
        public string SelectedSaveFormat//选中的存图格式
        {
            get { return _SelectedSaveFormat; }
            set { SetProperty (ref _SelectedSaveFormat, value); }
        }
        private ObservableCollection<string> _SaveFormatCollection;
        public ObservableCollection<string> SaveFormatCollection
        {
            get { return _SaveFormatCollection; }
            set { SetProperty(ref _SaveFormatCollection, value); }
        }
        private string _PortName;
        public string PortName//绑定串口名称
        {
            get { return _PortName; }
            set { SetProperty (ref _PortName, value); }
        }
        private string _Baud;
        public string Baud//绑定串口波特率
        {
            get { return _Baud; }
            set { SetProperty(ref _Baud, value); }
        }
        private string _DataBit;
        public string DataBit//绑定串口数据位
        {
            get { return _DataBit; }
            set { SetProperty(ref _DataBit, value); }
        }
        private string _Parity;
        public string Parity//绑定串口校验位
        {
            get { return _Parity; }
            set { SetProperty(ref _Parity, value); }
        }
        private string _StopBit;
        public string StopBit//绑定串口名称
        {
            get { return _StopBit; }
            set { SetProperty(ref _StopBit, value); }
        }
        #endregion
        #region 命令定义
        public ICommand CommandWindowLoaded { get; set; }
        public ICommand CommandSaveParam { get; set; }
        public ICommand CommandLoadImage { get; set; }
        public ICommand CommandSimulateTest { get; set; }
        #endregion
        #region 命令实现
        private void WindowLoaded(UserControl userControl)
        {
            UserControl_ParamSetView = userControl as ParamSetView;
            hSmartWindowControlWPF_ParamSet = UserControl_ParamSetView.hSmartWindowControlWPF_ParamSet;
            LoadParam();
        }
        private void SaveParam()
        {
            GlobalParam.GetInstance().Param.CameraSn = CameraSn;
            GlobalParam.GetInstance().Param.CameraConfigPath = CameraConfigPath;
            GlobalParam.GetInstance().Param.GatherCardConfigPath = GatherCardConfigPath;
            GlobalParam.GetInstance().Param.IsSimulateTest = IsSimulateTest;
            GlobalParam.GetInstance().Param.PlcIp = PlcIp;
            GlobalParam.GetInstance().Param.PlcPort = PlcPort;
            GlobalParam.GetInstance().Param.PcIp = PcIp;
            GlobalParam.GetInstance().Param.DarkDownLimit = DarkDownLimit;
            GlobalParam.GetInstance().Param.DarkUpLimit = DarkUpLimit;
            GlobalParam.GetInstance().Param.LightDownLimit = LightDownLimit;
            GlobalParam.GetInstance().Param.LightUpLimit = LightUpLimit;
            GlobalParam.GetInstance().Param.AreaMin = AreaMin;
            GlobalParam.GetInstance().Param.AreaMax = AreaMax;
            GlobalParam.GetInstance().Param.IsSaveImage = IsSaveImage;
            GlobalParam.GetInstance().Param.SelectedSaveFormat = SelectedSaveFormat;
            GlobalParam.GetInstance().Param.PortName = PortName;
            GlobalParam.GetInstance().Param.Baud = Baud;
            GlobalParam.GetInstance().Param.DataBit = DataBit;
            GlobalParam.GetInstance().Param.Parity = Parity;
            GlobalParam.GetInstance().Param.StopBit = StopBit;
            if(GlobalParam.GetInstance().SaveParam(GlobalParam.GetInstance().Param.CurrentProjectPath, out string errorMsg) == false)
            {
                MessageBox.Show($"参数保存失败：{errorMsg}");
            }
            else
            {
                MessageBox.Show("参数保存成功");
            }
        }
        private void LoadImage()
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "图像文件|*.jpg;*.png;*.bmp;*.tiff|所有文件|*.*";
            openFileDialog.Title = "选择图像文件";
            if(openFileDialog.ShowDialog() == true)
            {
                string filePath = openFileDialog.FileName;
                HOperatorSet.ReadImage(out image, filePath);
                //获取图像尺寸
                HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);
                HOperatorSet.SetPart(hSmartWindowControlWPF_ParamSet.HalconWindow, 0, 0, height - 1, width - 1);
                HOperatorSet.DispObj(image, hSmartWindowControlWPF_ParamSet.HalconWindow);
                hSmartWindowControlWPF_ParamSet.SetFullImagePart();
            }
        }
        private void SimulateTest()
        {
            try
            {
                DefectDetection defectDetection = new DefectDetection();
                DefectParam defectParam = new DefectParam(DarkDownLimit, DarkUpLimit, LightDownLimit, LightUpLimit, AreaMin, AreaMax);
                int defectCount = 0;
                HObject region = new HObject();
                defectDetection.DefectDetectionAlgorithm(image,defectParam, out region, out defectCount);
                UpdateResult(image, region);
            }
            catch(Exception e)
            {
                MessageBox.Show($"仿真测试异常：{e.Message}");
            }
        }
        #endregion
        #region 方法
        private void InitialCommand()
        {
            CommandWindowLoaded = new DelegateCommand<UserControl>(WindowLoaded);
            CommandSaveParam = new DelegateCommand(SaveParam);
            CommandLoadImage = new DelegateCommand(LoadImage);
            CommandSimulateTest = new DelegateCommand(SimulateTest);
        }
        private void LoadParam()
        {
            CameraSn = GlobalParam.GetInstance().Param.CameraSn;
            CameraConfigPath = GlobalParam.GetInstance().Param.CameraConfigPath;
            GatherCardConfigPath = GlobalParam.GetInstance().Param.GatherCardConfigPath;
            IsSimulateTest = GlobalParam.GetInstance().Param.IsSimulateTest;
            PlcIp = GlobalParam.GetInstance().Param.PlcIp;
            PlcPort = GlobalParam.GetInstance().Param.PlcPort;
            PcIp = GlobalParam.GetInstance().Param.PcIp;
            DarkDownLimit = GlobalParam.GetInstance().Param.DarkDownLimit;
            DarkUpLimit = GlobalParam.GetInstance().Param.DarkUpLimit;
            LightDownLimit = GlobalParam.GetInstance().Param.LightDownLimit;
            LightUpLimit = GlobalParam.GetInstance().Param.LightUpLimit;
            AreaMin = GlobalParam.GetInstance().Param.AreaMin;
            AreaMax = GlobalParam.GetInstance().Param.AreaMax;
            IsSaveImage = GlobalParam.GetInstance().Param.IsSaveImage;
            SelectedSaveFormat = GlobalParam.GetInstance().Param.SelectedSaveFormat;
            PortName = GlobalParam.GetInstance().Param.PortName;
            Baud = GlobalParam.GetInstance().Param.Baud;
            DataBit = GlobalParam.GetInstance().Param.DataBit;
            Parity = GlobalParam.GetInstance().Param.Parity;
            StopBit = GlobalParam.GetInstance().Param.StopBit;
        }
        private void UpdateResult(HObject img,HObject region)
        {
            hSmartWindowControlWPF_ParamSet.HalconWindow.ClearWindow();
            HOperatorSet.GetImageSize(img,out HTuple width,out HTuple height);
            HOperatorSet.SetPart(hSmartWindowControlWPF_ParamSet.HalconWindow, 0, 0, height - 1, width - 1);
            HOperatorSet.DispObj(img, hSmartWindowControlWPF_ParamSet.HalconWindow);
            hSmartWindowControlWPF_ParamSet.HalconWindow.SetColor("red");
            HOperatorSet.DispObj(region, hSmartWindowControlWPF_ParamSet.HalconWindow);
            hSmartWindowControlWPF_ParamSet.SetFullImagePart();
        }
        #endregion
    }
}
