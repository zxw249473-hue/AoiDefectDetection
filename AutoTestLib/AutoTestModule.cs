using Prism.Mef.Modularity;
using Prism.Modularity;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoTestLib
{
    [ModuleExport(typeof(AutoTestModule))]
    public class AutoTestModule : IModule
    {
        private readonly IRegionManager RegionManager;
        [ImportingConstructor]
        public AutoTestModule(IRegionManager regionManager)
        {
            this.RegionManager = regionManager;
        }
        public void Initialize()
        {
            RegionManager.RegisterViewWithRegion("MainNavigationContent", typeof(AutoTestView));
            //RegionManager.RequestNavigate("MainNavigationContent", "ProjectManageView");
        }
    }
}
