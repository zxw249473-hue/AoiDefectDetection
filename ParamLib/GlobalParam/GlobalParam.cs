using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace ParamLib
{
    public class GlobalParam
    {
        private static GlobalParam Instance;
        public static GlobalParam GetInstance()
        {
            if(Instance == null)
            {
                Instance = new GlobalParam();
            }
            return Instance;
        }
        private GlobalParam()
        {
            Param = new Param();
        }
        public Param Param;
        /// <summary>
        /// 保存参数
        /// </summary>
        /// <param name="fileName">存放参数的文件路径</param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public bool SaveParam(string fileName, out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {
                string paramStr = JsonConvert.SerializeObject(Param);
                string dir = Path.GetDirectoryName(fileName);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(fileName, paramStr);
                result = true;
            }
            catch(Exception e)
            {
                errorMsg = e.Message + e.StackTrace;
            }
            return result;
        }
        /// <summary>
        /// 加载参数
        /// </summary>
        /// <param name="fileName">存放参数的文件路径</param>
        /// <param name="errorMsg"></param>
        /// <returns></returns>
        public bool LoadParam(string fileName,out string errorMsg)
        {
            bool result = false;
            errorMsg = string.Empty;
            try
            {
                string paramStr = File.ReadAllText(fileName);
                Param = JsonConvert.DeserializeObject<Param>(paramStr);
                result = true;
            }
            catch(Exception e)
            {
                errorMsg = e.Message + e.StackTrace;
            }
            return result;
        }
    }
}
