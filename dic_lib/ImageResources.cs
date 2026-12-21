using dic_lib.Properties;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace dic_lib
{
    public static class ImageResources
    {
        public static BitmapImage Start
        {
            get { return ConvertToBitmapImage(Resources.试运行); }
        }
        public static BitmapImage Min
        {
            get { return ConvertToBitmapImage(Resources.最小化); }
        }
        public static BitmapImage Max
        {
            get { return ConvertToBitmapImage(Resources.最大化); }
        }
        public static BitmapImage Close
        {
            get { return ConvertToBitmapImage(Resources.关闭); }
        }
        /// <summary>
        /// 将Bitmap转成BitmapImage
        /// </summary>
        /// <param name="bitmap"></param>
        /// <returns></returns>
        private static BitmapImage ConvertToBitmapImage(Bitmap bitmap)
        {
            using (var memory = new MemoryStream())
            {
                bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Png);
                memory.Position = 0;

                var bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = memory;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                return bitmapImage;
            }
        }
    }
}
