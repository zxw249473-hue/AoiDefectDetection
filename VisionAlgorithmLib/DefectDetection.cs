using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace VisionAlgorithmLib
{
    public class DefectDetection
    {
        /// <summary>
        /// 缺陷检测算法
        /// </summary>
        /// <param name="himg">输入图像</param>
        /// <param name="defectParam">输入参数</param>
        /// <param name="defectRegions">输出缺陷区域</param>
        /// <param name="defectCount">输出缺陷区域个数</param>
        public void DefectDetectionAlgorithm(HObject himg,DefectParam defectParam, out HObject defectRegions, out int defectCount)
        {
            HTuple hv_light_downLimit = new HTuple(defectParam.LightDownLimit);
            HTuple hv_light_upLimit = new HTuple(defectParam.LightUpLimit);
            HTuple hv_dark_downLimit = new HTuple(defectParam.DarkDownLimit);
            HTuple hv_dark_upLimit = new HTuple(defectParam.DarkUpLimit);
            HTuple hv_areaMin = new HTuple(defectParam.AreaMin);
            HTuple hv_areaMax = new HTuple(defectParam.AreaMax);



            // Local iconic variables 

            HObject ho_GrayImage, ho_Region, ho_RegionFillUp;
            HObject ho_ConnectedRegions, ho_SelectedRegions, ho_Circle;
            HObject ho_RegionErosion, ho_ImageReduced, ho_ImageResult;
            HObject ho_Region1, ho_Region2, ho_RegionUnion, ho_ConnectedRegions1;

            // Local control variables 

            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Radius = new HTuple(), hv_Area = new HTuple();
            HTuple hv_Row1 = new HTuple(), hv_Column1 = new HTuple();
            // Initialize local and output iconic variables 
            HOperatorSet.GenEmptyObj(out defectRegions);
            HOperatorSet.GenEmptyObj(out ho_GrayImage);
            HOperatorSet.GenEmptyObj(out ho_Region);
            HOperatorSet.GenEmptyObj(out ho_RegionFillUp);
            HOperatorSet.GenEmptyObj(out ho_ConnectedRegions);
            HOperatorSet.GenEmptyObj(out ho_SelectedRegions);
            HOperatorSet.GenEmptyObj(out ho_Circle);
            HOperatorSet.GenEmptyObj(out ho_RegionErosion);
            HOperatorSet.GenEmptyObj(out ho_ImageReduced);
            HOperatorSet.GenEmptyObj(out ho_ImageResult);
            HOperatorSet.GenEmptyObj(out ho_Region1);
            HOperatorSet.GenEmptyObj(out ho_Region2);
            HOperatorSet.GenEmptyObj(out ho_RegionUnion);
            HOperatorSet.GenEmptyObj(out ho_ConnectedRegions1);
            HTuple HdefectCount = new HTuple();
            //RGB转灰度图像
            ho_GrayImage.Dispose();
            HOperatorSet.Rgb1ToGray(himg, out ho_GrayImage);
            //定位
            //阈值分割
            ho_Region.Dispose();
            HOperatorSet.Threshold(himg, out ho_Region, 10, 255);
            //填充
            ho_RegionFillUp.Dispose();
            HOperatorSet.FillUp(ho_Region, out ho_RegionFillUp);
            //连通
            ho_ConnectedRegions.Dispose();
            HOperatorSet.Connection(ho_RegionFillUp, out ho_ConnectedRegions);
            //筛选面积最大的
            ho_SelectedRegions.Dispose();
            HOperatorSet.SelectShapeStd(ho_ConnectedRegions, out ho_SelectedRegions, "max_area",
                70);
            //获取最小外接圆的圆心和半径
            hv_Row.Dispose(); hv_Column.Dispose(); hv_Radius.Dispose();
            HOperatorSet.SmallestCircle(ho_SelectedRegions, out hv_Row, out hv_Column, out hv_Radius);
            //生成这个圆
            ho_Circle.Dispose();
            HOperatorSet.GenCircle(out ho_Circle, hv_Row, hv_Column, hv_Radius);
            //腐蚀
            ho_RegionErosion.Dispose();
            HOperatorSet.ErosionCircle(ho_Circle, out ho_RegionErosion, 30);
            //获取区域图像
            ho_ImageReduced.Dispose();
            HOperatorSet.ReduceDomain(ho_GrayImage, ho_RegionErosion, out ho_ImageReduced
                );
            //图像预处理
            ho_ImageResult.Dispose();
            HOperatorSet.MultImage(ho_ImageReduced, ho_ImageReduced, out ho_ImageResult,
                0.008, 0);
            //获取亮斑点缺陷
            ho_Region1.Dispose();
            HOperatorSet.Threshold(ho_ImageResult, out ho_Region1, hv_light_downLimit, hv_light_upLimit);
            //获取暗斑点缺陷
            ho_Region2.Dispose();
            HOperatorSet.Threshold(ho_ImageResult, out ho_Region2, hv_dark_downLimit, hv_dark_upLimit);
            //求亮暗并集
            ho_RegionUnion.Dispose();
            HOperatorSet.Union2(ho_Region1, ho_Region2, out ho_RegionUnion);
            ho_ConnectedRegions1.Dispose();
            HOperatorSet.Connection(ho_RegionUnion, out ho_ConnectedRegions1);
            //area_center (ConnectedRegions1, Area, Row1, Column1)
            //tuple_length (Area, Length)
            //筛选出面积在areaMin和areaMax之间的缺陷
            defectRegions.Dispose();
            HOperatorSet.SelectShape(ho_ConnectedRegions1, out defectRegions, "area",
                "and", hv_areaMin, hv_areaMax);
            //计算缺陷个数
            hv_Area.Dispose(); hv_Row1.Dispose(); hv_Column1.Dispose();
            HOperatorSet.AreaCenter(defectRegions, out hv_Area, out hv_Row1, out hv_Column1);
            HdefectCount.Dispose();
            HOperatorSet.TupleLength(hv_Area, out HdefectCount);
            defectCount = HdefectCount.I;
            ho_GrayImage.Dispose();
            ho_Region.Dispose();
            ho_RegionFillUp.Dispose();
            ho_ConnectedRegions.Dispose();
            ho_SelectedRegions.Dispose();
            ho_Circle.Dispose();
            ho_RegionErosion.Dispose();
            ho_ImageReduced.Dispose();
            ho_ImageResult.Dispose();
            ho_Region1.Dispose();
            ho_Region2.Dispose();
            ho_RegionUnion.Dispose();
            ho_ConnectedRegions1.Dispose();

            hv_Row.Dispose();
            hv_Column.Dispose();
            hv_Radius.Dispose();
            hv_Area.Dispose();
            hv_Row1.Dispose();
            hv_Column1.Dispose();

            return;
        }
    }
}
