using AoiDefectDetection;
using ParamLib;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Input;

namespace ProjectManageLib
{
    [Export(typeof(ProjectManageViewModel))]
    public class ProjectManageViewModel:BindableBase
    {
        IRegionManager RegionManager { get; set; }
        IEventAggregator EventAggregator { get; set; }
        [ImportingConstructor]
        public ProjectManageViewModel(IRegionManager regionManager, IEventAggregator eventAggregator)
        {
            this.RegionManager = regionManager;
            this.EventAggregator = eventAggregator;
            InitialCommand();
        }
        #region 属性定义
        private bool _PopupIsOpen;
        public bool PopupIsOpen//绑定Popup的IsOpen属性
        {
            get {  return _PopupIsOpen; }
            set { SetProperty(ref  _PopupIsOpen, value); }
        }
        private string _ProjectName;
        public string ProjectName//绑定工程名称TextBox的Text属性
        {
            get { return _ProjectName; }
            set { SetProperty(ref _ProjectName, value); }
        }
        private string _ProjectPath;
        public string ProjectPath//绑定工程路径TextBox的Text属性
        {
            get { return _ProjectPath; }
            set { SetProperty(ref _ProjectPath, value); }
        }
        #endregion
        #region 命令定义
        public ICommand CommandNewProject {  get; set; }//绑定新建工程按钮(BtnNewProject)
        public ICommand CommandClosePopup {  get; set; }//绑定退出按钮(BtnClosePopup)
        public ICommand CommandSelectProjectPath { get; set; }//绑定选择工程路径按钮(BtnSelectProject)
        public ICommand CommandCreateProject { get; set; }//绑定新建按钮(BtnCreateProject)
        public ICommand CommandOpenProject { get; set; } //绑定打开工程按钮(BtnOpenProject)
        #endregion
        #region 命令实现
        private void NewProject()
        {
            PopupIsOpen = true;
        }
        private void ClosePopup()
        {
            PopupIsOpen = false;
        }
        private void SelectProjectPath()
        {
            using(FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
            {
                if(folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    ProjectPath = folderBrowserDialog.SelectedPath;
                }
            }
        }
        private void CreateProject()
        {
            string projectName = this.ProjectName;
            if (string.IsNullOrEmpty(projectName))
            {
                MessageBox.Show("新建失败：工程名称不能为空！");
                return;
            }
            string projectPath = this.ProjectPath;
            if (string.IsNullOrEmpty(projectPath))
            {
                MessageBox.Show("新建失败：工程路径不能为空！");
                return;
            }
            string filePath = Path.Combine(projectPath, projectName, projectName + ".json");
            if (File.Exists(filePath))
            {
                MessageBox.Show("新建失败：存在同名工程文件！");
                return;
            }
            string errorMsg;
            GlobalParam.GetInstance().Param.CurrentProjectPath = filePath;
            if(GlobalParam.GetInstance().SaveParam(filePath, out errorMsg))
            {
                MessageBox.Show("新建成功！");
            }
            else
            {
                MessageBox.Show($"新建失败：{errorMsg}");
            }
        }
        private void OpenProject()
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "json文件|*.json";
                if(openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string errorMsg;
                    if(GlobalParam.GetInstance().LoadParam(openFileDialog.FileName,out errorMsg))
                    {
                        GlobalParam.GetInstance().Param.CurrentProjectPath=openFileDialog.FileName;
                        this.EventAggregator.GetEvent<OpenCameraEvent>().Publish();
                        this.EventAggregator.GetEvent<ConnectPlcEvent>().Publish();
                        this.EventAggregator.GetEvent<ConnectTempHumidEvent>().Publish();
                        MessageBox.Show("打开工程成功！");
                    }
                    else
                    {
                        MessageBox.Show($"打开工程失败:{errorMsg}");
                    }
                }
            }
        }
        #endregion
        #region 方法
        private void InitialCommand()
        {
            CommandNewProject = new DelegateCommand(NewProject);
            CommandClosePopup = new DelegateCommand(ClosePopup);
            CommandSelectProjectPath = new DelegateCommand(SelectProjectPath);
            CommandCreateProject = new DelegateCommand(CreateProject);
            CommandOpenProject = new DelegateCommand(OpenProject);
        }
        #endregion
    }
}
