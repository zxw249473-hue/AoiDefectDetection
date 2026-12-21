using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace AoiDefectDetection
{
    [Export(typeof(ViewModel))]
    public class ViewModel:BindableBase
    {
        
        Window Window { get; set; }
        bool IsMax { get; set; } = true;
        IRegionManager RegionManager { get; set; }
        IEventAggregator EventAggregator { get; set; }
        [ImportingConstructor]
        public ViewModel(IRegionManager regionManager,IEventAggregator eventAggregator)
        {
            this.RegionManager = regionManager;
            this.EventAggregator = eventAggregator;
            this.EventAggregator.GetEvent<UpdateCameraConnectStatusEvent>().Subscribe(UpdateCameraConnectStatus);
            this.EventAggregator.GetEvent<UpdatePlcConnectStatusEvent>().Subscribe(UpdatePlcConnectStatus);
            this.EventAggregator.GetEvent<UpdateTempHumidConnectStatusEvent>().Subscribe(UpdateTempHumidConnectStatus);
            InitialCommand();
        }
        #region 属性定义
        private WindowState _shellWindowState;
        public WindowState ShellWindowState
        {
            get { return _shellWindowState; }
            set { SetProperty(ref _shellWindowState, value); }
        }
        private string _cameraConnectStatusText = "相机未连接";
        public string CameraConnectStatusText//绑定相机连接状态文本
        {
            get { return _cameraConnectStatusText; }
            set { SetProperty(ref _cameraConnectStatusText, value); }
        }
        private Brush _cameraConnectStatusColor = new SolidColorBrush(Colors.Red);
        public Brush CameraConnectStatusColor//绑定相机连接状态背景色
        {
            get { return _cameraConnectStatusColor; }
            set { SetProperty(ref _cameraConnectStatusColor, value); }
        }
        private string _plcConnectStatusText = "PLC未连接";
        public string PlcConnectStatusText//绑定PLC连接状态本文
        {
            get { return _plcConnectStatusText; }
            set { SetProperty(ref _plcConnectStatusText, value); }
        }
        private Brush _plcConnectStatusColor = new SolidColorBrush(Colors.Red);
        public Brush PlcConnectStatusColor//绑定PLC连接状态背景色
        {
            get { return _plcConnectStatusColor; }
            set { SetProperty(ref _plcConnectStatusColor, value); }
        }
        private string _TempHumidConnectStatusText = "温湿度计未连接";
        public string TempHumidConnectStatusText//绑定温湿度计连接状态文本
        {
            get { return _TempHumidConnectStatusText; }
            set { SetProperty(ref _TempHumidConnectStatusText, value); }
        }
        private Brush _TempHumidConnectStatusColor = new SolidColorBrush(Colors.Red);
        public Brush TempHumidConnectStatusColor//绑定温湿度计连接状态背景色
        {
            get { return _TempHumidConnectStatusColor; }
            set { SetProperty(ref _TempHumidConnectStatusColor, value);}
        }
        #endregion
        #region 命令定义
        public ICommand CommandMinWindow { get; set; }
        public ICommand CommandMaxWindow { get; set; }
        public ICommand CommandCloseWindow { get; set; }
        public ICommand CommandWindowLoaded { get; set; }
        public ICommand CommandNavigationView {  get; set; }
        #endregion
        #region 命令实现
        private void MinWindow()
        {
            this.ShellWindowState = WindowState.Minimized;
        }
        private void MaxWindow()
        {
            if (IsMax)
            {
                this.Window.Width = 1200;
                this.Window.Height = 800;
                this.Window.Left = 100;
                this.Window.Top = 100;
                this.IsMax = false;
            }
            else
            {
                this.Window.Width = SystemParameters.WorkArea.Width;
                this.Window.Height = SystemParameters.WorkArea.Height;
                this.Window.Left = 0;
                this.Window.Top = 0;
                this.IsMax = true;
            }
        }
        private void CloseWindow()
        {
            if (MessageBox.Show("确定要关闭？", "提示", MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) == MessageBoxResult.OK)
            {
                if(PlcConnectStatusText == "PLC已连接")
                    this.EventAggregator.GetEvent<DisConnectPlcEvent>().Publish();
                if(TempHumidConnectStatusText == "温湿度计已连接")
                    this.EventAggregator.GetEvent<DisConnectTempHumidEvent>().Publish();
                Process.GetCurrentProcess().Kill();
            }
        }
        private void WindowLoaded(Window obj)
        {
            this.Window = obj;
            this.Window.Width = SystemParameters.WorkArea.Width;
            this.Window.Height = SystemParameters.WorkArea.Height;
            this.Window.Left = 0;
            this.Window.Top = 0;
            this.ShellWindowState = WindowState.Normal;
            this.IsMax = true;
        }
        private void NavigationView(string viewName)
        {
            RegionManager.RequestNavigate("MainNavigationContent", viewName);
        }
        #endregion
        #region 方法
        private void InitialCommand()
        {
            CommandMinWindow = new DelegateCommand(MinWindow);
            CommandMaxWindow = new DelegateCommand(MaxWindow);
            CommandCloseWindow = new DelegateCommand(CloseWindow);
            CommandWindowLoaded = new DelegateCommand<Window>(WindowLoaded);
            CommandNavigationView = new DelegateCommand<string>(NavigationView);
        }
        private void UpdateCameraConnectStatus(bool isConnected)//更新相机连接状态方法，传入事件聚合器
        {
            if (isConnected)
            {
                CameraConnectStatusText = "相机已连接";
                CameraConnectStatusColor = new SolidColorBrush(Colors.LimeGreen);
            }
            else
            {
                CameraConnectStatusText = "相机未连接";
                CameraConnectStatusColor = new SolidColorBrush(Colors.Red);
            }
        }
        private void UpdatePlcConnectStatus(bool isConnected)//更新PLC连接状态方法，传入事件聚合器
        {
            if (isConnected)
            {
                PlcConnectStatusText = "PLC已连接";
                PlcConnectStatusColor = new SolidColorBrush(Colors.LimeGreen);
            }
            else
            {
                PlcConnectStatusText = "PLC未连接";
                PlcConnectStatusColor = new SolidColorBrush(Colors.Red);
            }
        }
        private void UpdateTempHumidConnectStatus(bool isConnected)//更新温湿度计连接状态方法
        {
            if (isConnected)
            {
                TempHumidConnectStatusText = "温湿度计已连接";
                TempHumidConnectStatusColor = new SolidColorBrush(Colors.LimeGreen);
            }
            else
            {
                TempHumidConnectStatusText = "温湿度计未连接";
                TempHumidConnectStatusColor = new SolidColorBrush(Colors.Red);
            }
        }
        #endregion
    }
}
