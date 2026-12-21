using Prism.Mef.Modularity;
using Prism.Modularity;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProjectManageLib
{
    [ModuleExport(typeof(ProjectManageModule))]
    public class ProjectManageModule : IModule
    {
        private readonly IRegionManager RegionManager;
        [ImportingConstructor]
        public ProjectManageModule(IRegionManager regionManager)
        {
           this.RegionManager = regionManager;
        }
        public void Initialize()
        {
            RegionManager.RegisterViewWithRegion("MainNavigationContent", typeof(ProjectManageView));
            RegionManager.RequestNavigate("MainNavigationContent", "ProjectManageView");
        }
    }
}
