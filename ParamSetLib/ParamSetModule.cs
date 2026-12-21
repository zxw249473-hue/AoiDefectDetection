using Prism.Mef.Modularity;
using Prism.Modularity;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParamSetLib
{
    [ModuleExport(typeof(ParamSetModule))]
    public class ParamSetModule : IModule
    {
        private readonly IRegionManager RegionManager;
        [ImportingConstructor]
        public ParamSetModule(IRegionManager regionManager)
        {
            this.RegionManager = regionManager;
        }
        public void Initialize()
        {
            
        }
    }
}
