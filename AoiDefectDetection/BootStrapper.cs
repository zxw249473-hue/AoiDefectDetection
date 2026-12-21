using Prism.Mef;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace AoiDefectDetection
{
    public class BootStrapper:MefBootstrapper
    {
        private readonly string ApplicationPath = Environment.CurrentDirectory + "\\lib\\";
        protected override DependencyObject CreateShell()
        {
            return this.Container.GetExportedValue<MyShell>();
        }
        protected override void InitializeShell()
        {
            base.InitializeShell();
            Application.Current.MainWindow = (Window)Shell;
            Application.Current.MainWindow.Show();
        }
        protected override void ConfigureAggregateCatalog()
        {
            base.ConfigureAggregateCatalog();
            this.AggregateCatalog.Catalogs.Add(new AssemblyCatalog(typeof(BootStrapper).Assembly));
            DirectoryCatalog catalog = new DirectoryCatalog(ApplicationPath);
            this.AggregateCatalog.Catalogs.Add(catalog);
        }
    }
}
