using AoiDefectDetection;
using HalconDotNet;
using HslCommunication;
using HslCommunication.ModBus;
using HslCommunication.Profinet.Omron;
using LineCameraLib;
using LineCameraLib.Models;
using ParamLib;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using Prism.Regions;
using ScottPlot;
using ScottPlot.WPF;
using System;
using System.CodeDom;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using System.Xml.Linq;
using VisionAlgorithmLib;
using sColor = ScottPlot.Color;

namespace AutoTestLib
{
    [Export(typeof(AutoTestViewModel))]
    public class AutoTestViewModel:BindableBase
    {
        List<int> defectCountList = new List<int>();
        Action StateMachine;
        AutoTestView UserControlAutoTest;
        HSmartWindowControlWPF hSmartWindowControlWPF;
        WpfPlot plotLine;
        WpfPlot plotBar;
        WpfPlot plotPie;
        int OkCount;
        int NGCount;
        AutoResetEvent autoResetEvent = new AutoResetEvent(false);
        int Division = 1;
        int image_Width = 16384;
        int image_Height;
        DefectDetection defectDetection = new DefectDetection();
        [DllImport("kernel32.dll")]
        public static extern void CopyMemory(IntPtr Destination, IntPtr Source, int Length);
        ConcurrentQueue<HObject> queueImage = new ConcurrentQueue<HObject>();
        CancellationTokenSource tokenSource;
        CancellationToken token;
        Fins_Tcp fins_Tcp;
        OmronFinsNet omronFinsNet;
        ModbusRtu modbusRtu;
        AbstractLineCamera camera;
        IRegionManager RegionManager { get; set; }
        IEventAggregator EventAggregator { get; set; }
        [ImportingConstructor]
        public AutoTestViewModel(IRegionManager regionManager, IEventAggregator eventAggregator)
        {
            this.RegionManager = regionManager;
            this.EventAggregator = eventAggregator;
            this.EventAggregator.GetEvent<OpenCameraEvent>().Subscribe(ConnectCamera);
            this.EventAggregator.GetEvent<ConnectPlcEvent>().Subscribe(ConnectPlc);
            this.EventAggregator.GetEvent<DisConnectPlcEvent>().Subscribe(DisConnectPlc);
            this.EventAggregator.GetEvent<ConnectTempHumidEvent>().Subscribe(ConnectTempHumid);
            this.EventAggregator.GetEvent<DisConnectTempHumidEvent>().Subscribe(DisConnectTempHumid);
            InitialCommand();
        }
        #region 属性定义
        private bool _StartTestIsEnabled = true;
        public bool StartTestIsEnabled//绑定开始按钮的Enabled属性
        {
            get { return _StartTestIsEnabled; }
            set { SetProperty(ref _StartTestIsEnabled, value); }
        }
        private bool _EndTestIsEnabled = false;
        public bool EndTestIsEnabled//绑定停止按钮的Enabled属性
        {
            get { return _EndTestIsEnabled; }
            set { SetProperty(ref _EndTestIsEnabled, value); }
        }
        public ObservableCollection<DefectRow> DefectRows { get; }= new ObservableCollection<DefectRow>();
        private string _TestResultText = "NG";
        public string TestResultText//绑定测试结果OK/NG
        {
            get { return _TestResultText; }
            set { SetProperty(ref _TestResultText, value); }
        }
        private Brush _TestResultBackground = Brushes.Red;
        public Brush TestResultBackground//绑定测试结果背景色
        {
            get { return _TestResultBackground; }
            set { SetProperty(ref _TestResultBackground, value); }
        }
        private double temp;
        public double Temp//温度
        {
            get { return temp; }
            set { SetProperty(ref temp, value); }
        }
        private double humidity;
        public double Humidity//湿度
        {
            get { return humidity; }
            set { SetProperty(ref humidity, value); }
        }
        #endregion
        #region 命令定义
        public ICommand CommandStartTest { get; set; }
        public ICommand CommandEndTest { get; set; }
        public ICommand CommandUserControlLoaded { get; set; }
        #endregion
        #region 命令实现
        private void StartTest()
        {
            try
            {
                StartTestIsEnabled = false;
                EndTestIsEnabled = true;
                tokenSource = new CancellationTokenSource();
                token = tokenSource.Token;
                InitialCapture();
                Task.Run(GatherImage);
                Task.Run(Work);
                Task.Run(ImageProcess);
                Task.Run(GetTempAndHumidity);
            }
            catch(Exception e)
            {
                MessageBox.Show($"启动测试失败：{e.Message}");
                StartTestIsEnabled = true;
                EndTestIsEnabled = false;
                tokenSource.Cancel();
            }
        }
        private void EndTest()
        {
            try
            {
                tokenSource.Cancel();
                StartTestIsEnabled = true;
                EndTestIsEnabled = false;
            }
            catch(Exception e)
            {
                MessageBox.Show($"停止测试失败:{e.Message}");
                StartTestIsEnabled = false;
                EndTestIsEnabled = true;
            }
        }
        private void UserControlLoaded(UserControl obj)
        {
            this.UserControlAutoTest = obj as AutoTestView;
            this.hSmartWindowControlWPF = UserControlAutoTest.hSmartWindowControlWPF;
            this.plotLine = UserControlAutoTest.plotLine;
            this.plotBar = UserControlAutoTest.plotBar;
            this.plotPie = UserControlAutoTest.plotPie;
        }
        #endregion
        #region 方法
        private void InitialCommand()
        {
            CommandStartTest = new DelegateCommand(StartTest);
            CommandEndTest = new DelegateCommand(EndTest);
            CommandUserControlLoaded = new DelegateCommand<UserControl>(UserControlLoaded);
        }
        private void Work()
        {
            while (true)
            {
                StateMachine();
                Thread.Sleep(5);
                if (token.IsCancellationRequested)
                {
                    break;
                }
            }
        }
        /// <summary>
        /// 获取PLC开始采集信号
        /// </summary>
        private void GetStartSignal()
        {
            OperateResult<byte[]> operateResult = omronFinsNet.Read("D100", 1);
            short startSignal = 0;
            if (operateResult.IsSuccess)
            {
                startSignal = omronFinsNet.ByteTransform.TransInt16(operateResult.Content, 0);
            }
            if(startSignal == 1)
            {
                omronFinsNet.Write("D100", (short)2);
                StateMachine = GetEndSignal;
            }
        }
        /// <summary>
        /// 获取PLC结束采集信号
        /// </summary>
        private void GetEndSignal()
        {
            OperateResult<byte[]> operateResult = omronFinsNet.Read("D101", 1);
            short endSignal = 0;
            if (operateResult.IsSuccess)
            {
                endSignal = omronFinsNet.ByteTransform.TransInt16(operateResult.Content, 0);
            }
            if (endSignal == 1)
            {
                if (GlobalParam.GetInstance().Param.IsSimulateTest)
                {
                    HObject image = null;
                    HOperatorSet.ReadImage(out image, "缺陷检测.png");
                    queueImage.Enqueue(image);
                }
                autoResetEvent.WaitOne();//等待处理完所有图像才允许PLC进行下一步动作
                autoResetEvent.Reset();
                omronFinsNet.Write("D101", (short)2);
                StateMachine = GetStartSignal;
            }
        }
        public void ConnectCamera()//打开相机事件，放入事件聚合器
        {
            string errorMsg = string.Empty;
            bool isCameraConnected = false;
            try
            {
                camera = LineCameraFactory.GetLineCameraInstance(LineCameraBrand.AiKe);
                camera.SetDivision(1);
                camera.SetisExtractImage(false);//是否抽图
                OpenCameraParam openCameraParam = new OpenCameraParam();
                openCameraParam.Sn = GlobalParam.GetInstance().Param.CameraSn;
                openCameraParam.GatherCardConfigPath = GlobalParam.GetInstance().Param.GatherCardConfigPath;
                openCameraParam.CameraConfigPath = GlobalParam.GetInstance().Param.CameraConfigPath;
                camera.ClearBufferBeforeOpenCamera(openCameraParam, out errorMsg);
                camera?.CloseCamera(out errorMsg);
                isCameraConnected = camera.OpenCamera(openCameraParam, out errorMsg);
            }
            catch(Exception e)
            {
                errorMsg = e.Message + e.StackTrace;
            }
            if (isCameraConnected)
            {
                this.EventAggregator.GetEvent<UpdateCameraConnectStatusEvent>().Publish(true);
            }
            else
            {
                this.EventAggregator.GetEvent<UpdateCameraConnectStatusEvent>().Publish(false);
            }
            if (GlobalParam.GetInstance().Param.IsSimulateTest)
            {
                this.EventAggregator.GetEvent<UpdateCameraConnectStatusEvent>().Publish(true);
            }
        }
        /// <summary>
        /// 采集图像
        /// </summary>
        private void GatherImage()
        {
            while (true)
            {
                try
                {
                    BmpInfos bmpInfos;
                    if (camera.queue_BmpInfo.TryDequeue(out bmpInfos))
                    {
                        HObject[] himgs = new HObject[Division];
                        for (int i = 0; i < Division; i++)
                        {
                            int nStride = image_Width * 3;
                            IntPtr iptrDst = IntPtr.Zero;
                            iptrDst = Marshal.AllocHGlobal(image_Width * image_Height * 3 / Division);
                            IntPtr iptrSrc = bmpInfos.IntPtr_Image + nStride * i / Division * image_Height;
                            CopyMemory(iptrDst, iptrSrc, nStride * image_Height / Division);
                            HOperatorSet.GenImageInterleaved(out HObject m_Image, iptrDst, "bgr", image_Width, image_Height / Division, 0, "byte", 0, 0, 0, 0, -1, 0);
                            Marshal.FreeHGlobal(iptrDst);
                            himgs[i] = m_Image;
                            queueImage.Enqueue(himgs[0]);
                        }
                    }
                }
                catch (Exception ex)
                {

                }
                if (token.IsCancellationRequested)
                {
                    break;
                }
                Thread.Sleep(5);
            }
        }
        /// <summary>
        /// 初始化采集
        /// </summary>
        private void InitialCapture()
        {
            image_Height = GlobalParam.GetInstance().Param.ImageHeight;
            string errorMsg = string.Empty;
            camera.StopGrabbing(out errorMsg);
            Thread.Sleep(100);
            bool setHeightResult = camera.SetImgHeight(image_Height, out errorMsg);
            camera.StartGrabbing(out errorMsg);
            StateMachine = GetStartSignal;
        }
        /// <summary>
        /// 连接PLC
        /// </summary>
        private void ConnectPlc()
        {
            string errorMsg = string.Empty;
            OperateResult operateResult = default(OperateResult);
            try
            {
                string plcIp = GlobalParam.GetInstance().Param.PlcIp;
                int plcPort = GlobalParam.GetInstance().Param.PlcPort;
                omronFinsNet = new OmronFinsNet(plcIp, plcPort);
                operateResult = omronFinsNet.ConnectServer();
            }
            catch(Exception ex)
            {
                errorMsg = ex.Message + ex.StackTrace;
            }
            if (operateResult.IsSuccess)
            {
                this.EventAggregator.GetEvent<UpdatePlcConnectStatusEvent>().Publish(true);
            }
            else
            {
                this.EventAggregator.GetEvent<UpdatePlcConnectStatusEvent>().Publish(false);
            }
        }
        /// <summary>
        /// 断开PLC连接
        /// </summary>
        private void DisConnectPlc()
        {
            string errorMsg = string.Empty;
            OperateResult operateResult = default(OperateResult);
            try
            {
                if(omronFinsNet != null)
                {
                    operateResult = omronFinsNet.ConnectClose();
                }
            }
            catch(Exception ex)
            {
                errorMsg = ex.Message;
            }
            if (operateResult.IsSuccess)
            {
                this.EventAggregator.GetEvent<UpdatePlcConnectStatusEvent>().Publish(false);
            }
        }
        /// <summary>
        /// 打开温湿度计串口连接
        /// </summary>
        private void ConnectTempHumid()
        {
            string errorMsg = string.Empty;
            OperateResult operateResult = default(OperateResult);
            try
            {
                string portName = GlobalParam.GetInstance().Param.PortName;
                string baud = GlobalParam.GetInstance().Param.Baud;
                string databit = GlobalParam.GetInstance().Param.DataBit;
                string parity = GlobalParam.GetInstance().Param.Parity;
                string stopbit = GlobalParam.GetInstance().Param.StopBit;
                string openStr = portName + "-" + baud + "-" + databit + "-" + parity + "-" + stopbit;
                modbusRtu = new ModbusRtu(1);
                modbusRtu.SerialPortInni(openStr);
                operateResult = modbusRtu.Open();
            }
            catch(Exception ex)
            {
                errorMsg = ex.Message;
            }
            if(operateResult.IsSuccess)
            {
                this.EventAggregator.GetEvent<UpdateTempHumidConnectStatusEvent>().Publish(true);
            }
            else
            {
                this.EventAggregator.GetEvent<UpdateTempHumidConnectStatusEvent>().Publish(false);
            }
        }
        /// <summary>
        /// 关闭温湿度计串口连接
        /// </summary>
        private void DisConnectTempHumid()
        {
            if(modbusRtu != null)
            {
                modbusRtu.Close();
                this.EventAggregator.GetEvent<UpdateTempHumidConnectStatusEvent>().Publish(false);
            }
        }
        /// <summary>
        /// 图像算法处理
        /// </summary>
        private void ImageProcess()
        {
            while (true)
            {
                try
                {
                    if(queueImage.Count > 0)
                    {
                        HObject himg = new HObject();
                        if(queueImage.TryDequeue(out himg))
                        {
                            SaveImg(himg);
                            DefectParam defectParam = new DefectParam(
                               GlobalParam.GetInstance().Param.DarkDownLimit,
                                GlobalParam.GetInstance().Param.DarkUpLimit,
                                 GlobalParam.GetInstance().Param.LightDownLimit,
                                  GlobalParam.GetInstance().Param.LightUpLimit,
                                   GlobalParam.GetInstance().Param.AreaMin,
                                    GlobalParam.GetInstance().Param.AreaMax
                               );
                            int defectCount = 0;
                            HObject region;
                            defectDetection.DefectDetectionAlgorithm(himg, defectParam, out region, out defectCount);
                            if(defectCount == 0)
                            {
                                OkCount++;
                            }
                            else
                            {
                                NGCount++;
                            }
                            DrawLine(plotLine, defectCount);
                            DrawBar(plotBar);
                            DrawPieChart(plotPie);
                            UpdateDefectTable(region);
                            UpdateTestResult(defectCount == 0);
                            ShowImg(himg,region);
                        }
                        autoResetEvent.Set();
                    }
                }
                catch(Exception ex)
                {

                }
                if (token.IsCancellationRequested)
                {
                    break;
                }
                
                Thread.Sleep(5);
            }
        }
        /// <summary>
        /// 读取温湿度
        /// </summary>
        private  void GetTempAndHumidity()
        {
            while (true)
            {
                try
                {
                    OperateResult<double> ReadTemp = default(OperateResult<double>);
                    OperateResult<double> ReadHumidity = default(OperateResult<double>);
                    if (modbusRtu != null && modbusRtu.IsOpen())
                    {
                        ReadTemp = modbusRtu.ReadDouble("0");
                        ReadHumidity = modbusRtu.ReadDouble("4");
                    }
                    if (ReadTemp.IsSuccess)
                    {
                        Temp = ReadTemp.Content;
                    }
                    if (ReadHumidity.IsSuccess)
                    {
                        Humidity = ReadHumidity.Content;
                    }
                }
                catch(Exception ex)
                {

                }
                if (token.IsCancellationRequested)
                {
                    break;
                }
                Thread.Sleep(500);
            }
        }
        /// <summary>
        /// 将采集到的图像显示到Halcon控件
        /// </summary>
        private void ShowImg(HObject img, HObject region)
        {
            try
            {
                hSmartWindowControlWPF.HalconWindow.ClearWindow();
                hSmartWindowControlWPF.HalconWindow.DispObj(img);
                hSmartWindowControlWPF.HalconWindow.SetColor("red");
                hSmartWindowControlWPF.HalconWindow.DispObj(region);
                HTuple regionNumber = new HTuple();
                HOperatorSet.CountObj(region, out regionNumber);
                double[] rowArray = new double[regionNumber.I];
                double[] columnArray = new double[regionNumber.I];
                string[] textArray = new string[regionNumber.I];
                for (int i = 0; i < regionNumber.I; i++)
                {
                    HObject selectRegion = new HObject();
                    HOperatorSet.SelectObj(region, out selectRegion, i + 1);
                    HTuple row1 = new HTuple();
                    HTuple column1 = new HTuple();
                    HTuple row2 = new HTuple();
                    HTuple column2 = new HTuple();
                    HOperatorSet.SmallestRectangle1(selectRegion, out row1, out column1, out row2, out column2);
                    rowArray[i] = row1.D;
                    columnArray[i] = column1.D;
                    textArray[i] = (i + 1).ToString();
                }
                HOperatorSet.SetFont(hSmartWindowControlWPF.HalconWindow, "宋体-16");
                HOperatorSet.DispText(hSmartWindowControlWPF.HalconWindow, textArray, "image", rowArray, columnArray, "green", "box", "false");
            }
            catch (Exception ex)
            {

            }
        }
        /// <summary>
        /// 保存图像
        /// </summary>
        /// <param name="img"></param>
        private void SaveImg(HObject img)
        {
            try
            {
                if (GlobalParam.GetInstance().Param.IsSaveImage)
                {
                    string imagefileName = DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + GlobalParam.GetInstance().Param.SelectedSaveFormat;
                    string time = DateTime.Now.ToString("yyyyMMdd");
                    string imageFilePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(GlobalParam.GetInstance().Param.CurrentProjectPath), "SaveMap", time, imagefileName);
                    string dir = System.IO.Path.GetDirectoryName(imageFilePath);
                    if (Directory.Exists(dir) == false)
                    {
                        Directory.CreateDirectory(dir);
                    }
                    switch (GlobalParam.GetInstance().Param.SelectedSaveFormat)
                    {
                        case ".jpg":
                            HOperatorSet.WriteImage(img, "jpeg", 0, imageFilePath);
                            break;
                        case ".bmp":
                            HOperatorSet.WriteImage(img, "bmp", 0, imageFilePath);
                            break;
                    }
                }
            }
            catch (Exception ex)
            {

            }
        }
        /// <summary>
        /// 绘制折线图
        /// </summary>
        /// <param name="plot"></param>
        /// <param name="defectCount"></param>
        private void DrawLine(WpfPlot plot, int defectCount)
        {
            plot.Dispatcher.Invoke(() =>
            {
                const int maxPoints = 10;

                if (defectCountList.Count >= maxPoints)
                {
                    defectCountList.RemoveAt(0);
                }

                defectCountList.Add(defectCount);

                double[] xs = new double[defectCountList.Count];
                for (int i = 0; i < xs.Length; i++)
                {
                    xs[i] = i + 1;
                }

                var chart = plot.Plot;
                chart.Clear();
                chart.FigureBackground.Color = ScottPlot.Colors.Transparent;
                chart.Title("缺陷数量监控");

                chart.Axes.Color(ScottPlot.Colors.White);
                chart.Axes.SetLimitsX(0, 12);

                double yTop = (defectCountList.Max() + 3.0) * 1.1;
                chart.Axes.SetLimitsY(0, yTop);

                var scatter = chart.Add.Scatter(xs, defectCountList.ToArray());
                scatter.LineWidth = 2;
                scatter.Color = new sColor(255, 0, 0);
                scatter.MarkerSize = 10;
                scatter.MarkerShape = MarkerShape.FilledDiamond;
                scatter.MarkerFillColor = new sColor(0, 0, 255);

                double labelOffset = yTop * 0.02;
                for (int i = 0; i < xs.Length; i++)
                {
                    var label = chart.Add.Text(
                        defectCountList[i].ToString(),
                        xs[i],
                        defectCountList[i] + labelOffset);

                    label.LabelFontColor = ScottPlot.Colors.White;
                    label.LabelFontSize = 10;
                    label.LabelAlignment = Alignment.MiddleLeft;
                }

                chart.Font.Automatic();
                plot.Refresh();
            });
        }
        /// <summary>
        /// 绘制柱状图
        /// </summary>
        /// <param name="plot"></param>
        private void DrawBar(WpfPlot plot)
        {
            plot.Dispatcher.Invoke(new Action(() =>
            {
                plot.Plot.Clear();
                plot.Plot.FigureBackground.Color = ScottPlot.Colors.Transparent;
                double[] values = { OkCount, NGCount };
                // 添加柱状图
                var bar = plot.Plot.Add.Bars(values);
                plot.Plot.Title("检测结果统计");
                bar.LegendText = "OK/NG数量";          // 这是图例中显示的文字
                plot.Plot.Axes.Color(ScottPlot.Colors.White);
                var legend = plot.Plot.ShowLegend(Alignment.UpperRight);           // 启用图例显示                                                            // 2. 修改图例背景色 (例如设为半透明白色)
                legend.BackgroundColor = new ScottPlot.Color(0x0C, 0x12, 0x40);// 半透明                                                                // 3. (可选) 设置图例文字颜色
                legend.FontColor = ScottPlot.Colors.White;
                // 4. (可选) 设置图例边框
                legend.OutlineColor = ScottPlot.Colors.Gray;
                legend.OutlineWidth = 1;

                // 可选：设置柱子颜色（使用 System.Drawing.Color）
                // 启用数值显示
                for (int i = 0; i < values.Length; i++)
                {
                    // 坐标：柱子X位置, 柱子顶部Y值
                    var text = plot.Plot.Add.Text(values[i].ToString(), i, values[i] + values[i] * 0.05);
                    text.LabelStyle.ForeColor = ScottPlot.Colors.White;   // 红色数值
                    text.LabelStyle.FontSize = 12;
                    text.LabelStyle.Bold = false;
                }
                bar.Color = new sColor(0, 255, 0);

                double[] xPositions = { 0, 1 };
                string[] xLabels = { "OK", "NG" };

                // 创建一个手动刻度生成器
                var manualTickGen = new ScottPlot.TickGenerators.NumericManual();

                // 将位置和文字添加到生成器中
                for (int i = 0; i < xPositions.Length; i++)
                {
                    manualTickGen.AddMajor(xPositions[i], xLabels[i]);
                }

                plot.Plot.Axes.Bottom.TickGenerator = manualTickGen;


                // 5. 刷新图表
                plot.Plot.Axes.AutoScale();
                int maxVal = Math.Max(OkCount, NGCount);
                plot.Plot.Axes.SetLimits(-0.5, 3, 0, maxVal + maxVal * 0.1);
                plot.Plot.Font.Automatic();
                plot.Refresh();

            }));
        }
        /// <summary>
        /// 绘制饼图
        /// </summary>
        /// <param name="plot"></param>
        private void DrawPieChart(WpfPlot plot)
        {
            plot.Dispatcher.Invoke(new Action(() => { plot.Plot.FigureBackground.Color = ScottPlot.Colors.Transparent; }));
            plot.Plot.Clear();
            // 数据：各产品销售额（万元）
            // 准备数据
            double total = OkCount + NGCount;

            // 创建 PieSlice 集合，每个切片包含数值和标签
            List<PieSlice> slices = new List<PieSlice>
{
    new PieSlice()
    {
        Value = OkCount,
        Label = $"OK\n{(OkCount / total) * 100:F1}%",  // 直接在标签中显示百分比
        FillColor = new sColor (0,255,0)  // 可选：设置颜色
    },
    new PieSlice()
    {
        Value = NGCount,
        Label = $"NG\n{(NGCount / total) * 100:F1}%",
        FillColor = new sColor (255,0,0)
    }
};

            // 添加饼图
            var pie = plot.Plot.Add.Pie(slices);
            pie.Slices[0].LabelBackgroundColor = new ScottPlot.Color(0x0C, 0x12, 0x40); ;
            pie.Slices[0].LabelFontColor = ScottPlot.Colors.White;
            pie.Slices[1].LabelBackgroundColor = new ScottPlot.Color(0x0C, 0x12, 0x40); ;
            pie.Slices[1].LabelFontColor = ScottPlot.Colors.White;
            // 可选设置
            pie.ExplodeFraction = 0.1;      // 扇区分离效果
            pie.SliceLabelDistance = 1.2;   // 标签距离

            // 隐藏不需要的轴和网格
            plot.Plot.Axes.Frameless();
            plot.Plot.HideGrid();
            plot.Plot.Axes.Color(ScottPlot.Colors.White);
            // 标题和样式
            plot.Plot.Title("产品检测OK/NG占比");
            plot.Plot.Font.Automatic();
            plot.Plot.Axes.AutoScale();
            plot.Refresh();
        }
        /// <summary>
        /// 绘制表格
        /// </summary>
        /// <param name="regions"></param>
        private void UpdateDefectTable(HObject regions)
        {
            HOperatorSet.AreaCenter(
                regions, out HTuple areas, out HTuple rows, out HTuple columns);

            try
            {
                var results = new DefectRow[areas.Length];

                for (int i = 0; i < areas.Length; i++)
                {
                    results[i] = new DefectRow
                    {
                        ID = i + 1,
                        Area = areas[i].L
                    };
                }

                UserControlAutoTest.Dispatcher.Invoke(() =>
                {
                    DefectRows.Clear();

                    foreach (DefectRow result in results)
                    {
                        DefectRows.Add(result);
                    }
                });
            }
            finally
            {
                areas.Dispose();
                rows.Dispose();
                columns.Dispose();
            }
        }
        /// <summary>
        /// 更新测试结果OK/NG
        /// </summary>
        /// <param name="isOk"></param>
        private void UpdateTestResult(bool isOk)
        {
            if (isOk)
            {
                TestResultText = "OK";
                TestResultBackground = Brushes.LimeGreen;
            }
            else
            {
                TestResultText = "NG";
                TestResultBackground = Brushes.Red;
            }
        }
        #endregion
    }
}
