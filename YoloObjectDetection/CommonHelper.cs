using OpenCvSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace YoloObjectDetection
{
    public class CommonHelper
    {

        /// <summary>
        /// Format time display
        /// </summary>
        public static string FormatTime(double seconds)
        {
            if (double.IsInfinity(seconds) || double.IsNaN(seconds) || seconds < 0)
                return "00:00:00";

            TimeSpan ts = TimeSpan.FromSeconds(seconds);
            if (seconds >= 3600)
                return ts.ToString(@"hh\:mm\:ss");
            else
                return ts.ToString(@"mm\:ss");
        }
    }
    public class DetectionItem
    {
        public string Summary { get; set; } = string.Empty;
    }

    public class ModelItem
    {
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string Des { get; set; } = string.Empty;
        public string DesAll { get; set; } = string.Empty;
        // Display text for the list of classes (populated by the program when scanning models)
        public string ClassesText { get; set; } = string.Empty;
        // Display text for classes with Chinese notes
        public string ClassesWithNotes { get; set; } = string.Empty;
    }

    public static class ClassNameTranslator
    {
        private static readonly Dictionary<string, string> CocoZh = new(StringComparer.OrdinalIgnoreCase)
        {
            ["person"] = "人",
            ["bicycle"] = "自行车",
            ["car"] = "汽车",
            ["motorcycle"] = "摩托车",
            ["airplane"] = "飞机",
            ["bus"] = "公交车",
            ["train"] = "火车",
            ["truck"] = "卡车",
            ["boat"] = "船",
            ["traffic light"] = "红绿灯",
            ["fire hydrant"] = "消防栓",
            ["stop sign"] = "停车标志",
            ["parking meter"] = "停车计时器",
            ["bench"] = "长椅",
            ["bird"] = "鸟",
            ["cat"] = "猫",
            ["dog"] = "狗",
            ["horse"] = "马",
            ["sheep"] = "羊",
            ["cow"] = "牛",
            ["elephant"] = "大象",
            ["bear"] = "熊",
            ["zebra"] = "斑马",
            ["giraffe"] = "长颈鹿",
            ["backpack"] = "背包",
            ["umbrella"] = "雨伞",
            ["handbag"] = "手提包",
            ["tie"] = "领带",
            ["suitcase"] = "行李箱",
            ["frisbee"] = "飞盘",
            ["skis"] = "滑雪板",
            ["snowboard"] = "单板滑雪",
            ["sports ball"] = "球",
            ["kite"] = "风筝",
            ["baseball bat"] = "棒球棒",
            ["baseball glove"] = "棒球手套",
            ["skateboard"] = "滑板",
            ["surfboard"] = "冲浪板",
            ["tennis racket"] = "网球拍",
            ["bottle"] = "瓶子",
            ["wine glass"] = "酒杯",
            ["cup"] = "杯子",
            ["fork"] = "叉子",
            ["knife"] = "刀",
            ["spoon"] = "勺子",
            ["bowl"] = "碗",
            ["banana"] = "香蕉",
            ["apple"] = "苹果",
            ["sandwich"] = "三明治",
            ["orange"] = "橙子",
            ["broccoli"] = "西兰花",
            ["carrot"] = "胡萝卜",
            ["hot dog"] = "热狗",
            ["pizza"] = "披萨",
            ["donut"] = "甜甜圈",
            ["cake"] = "蛋糕",
            ["chair"] = "椅子",
            ["couch"] = "沙发",
            ["potted plant"] = "盆栽",
            ["bed"] = "床",
            ["dining table"] = "餐桌",
            ["toilet"] = "马桶",
            ["tv"] = "电视",
            ["laptop"] = "笔记本",
            ["mouse"] = "鼠标",
            ["remote"] = "遥控器",
            ["keyboard"] = "键盘",
            ["cell phone"] = "手机",
            ["microwave"] = "微波炉",
            ["oven"] = "烤箱",
            ["toaster"] = "烤面包机",
            ["sink"] = "水槽",
            ["refrigerator"] = "冰箱",
            ["book"] = "书",
            ["clock"] = "钟",
            ["vase"] = "花瓶",
            ["scissors"] = "剪刀",
            ["teddy bear"] = "泰迪熊",
            ["hair drier"] = "吹风机",
            ["toothbrush"] = "牙刷",
        };

        public static string GetChinese(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            if (CocoZh.TryGetValue(name.Trim(), out var zh)) return zh;
            return string.Empty;
        }
    }



}
