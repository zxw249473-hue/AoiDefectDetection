using dic_lib;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace AoiDefectDetection
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    [Export(typeof(MyShell))]
    public partial class MyShell : Window
    {
        public MyShell()
        {
            InitializeComponent();
            InitialUi();
        }
        [Import]
        public ViewModel ViewModel
        {
            set { this.DataContext = value; }
        }
        private void InitialUi()
        {
            MinImage.Source = ImageResources.Min;
            MaxImage.Source = ImageResources.Max;
            CloseImage.Source = ImageResources.Close;
        }
    }
}
