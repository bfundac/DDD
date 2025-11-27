using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AForge.Video.DirectShow;
using Dental.Utils;

namespace Dental.Video
{
    /// <summary>
    /// 视频设备信息
    /// </summary>
    public class VideoDeviceInfo
    {
        /// <summary>
        /// 设备索引（0-based）
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// 设备名称（如"Logitech Webcam C270"）
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// DirectShow Moniker字符串
        /// </summary>
        public string MonikerString { get; set; }

        /// <summary>
        /// Vendor ID（如"046D"）
        /// </summary>
        public string VID { get; set; }

        /// <summary>
        /// Product ID（如"0825"）
        /// </summary>
        public string PID { get; set; }

        /// <summary>
        /// 显示名称（带VID/PID，用于ListBox绑定）
        /// </summary>
        public string DisplayName
        {
            get { return GetDisplayName(); }
        }

        /// <summary>
        /// 获取显示名称（带VID/PID）
        /// </summary>
        /// <returns>格式："设备名 (VID:xxxx PID:xxxx)"</returns>
        public string GetDisplayName()
        {
            if (!string.IsNullOrEmpty(VID) && !string.IsNullOrEmpty(PID) &&
                VID != "未知" && PID != "未知")
            {
                return $"{Name} (VID:{VID} PID:{PID})";
            }
            return Name;
        }
    }

    /// <summary>
    /// 视频分辨率能力
    /// </summary>
    public struct VideoCapability
    {
        /// <summary>
        /// 分辨率宽度
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// 分辨率高度
        /// </summary>
        public int Height { get; set; }

        /// <summary>
        /// 最大帧率
        /// </summary>
        public int MaxFrameRate { get; set; }

        /// <summary>
        /// 获取显示名称
        /// </summary>
        /// <returns>格式："640x480 @ 30fps"</returns>
        public override string ToString()
        {
            return $"{Width}x{Height} @ {MaxFrameRate}fps";
        }
    }

    /// <summary>
    /// DirectShow视频设备管理器
    /// 管理设备枚举、VID/PID解析、设备切换、状态检测
    /// </summary>
    public class VideoDeviceManager
    {
        private List<VideoDeviceInfo> devices;
        private int currentDeviceIndex = -1;

        /// <summary>
        /// 已枚举的设备列表
        /// </summary>
        public List<VideoDeviceInfo> Devices
        {
            get { return devices; }
        }

        /// <summary>
        /// 当前选中的设备索引
        /// </summary>
        public int CurrentDeviceIndex
        {
            get { return currentDeviceIndex; }
            set { currentDeviceIndex = value; }
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        public VideoDeviceManager()
        {
            devices = new List<VideoDeviceInfo>();
        }

        /// <summary>
        /// 枚举所有DirectShow视频设备
        /// </summary>
        /// <returns>设备列表</returns>
        public List<VideoDeviceInfo> EnumerateDevices()
        {
            try
            {
                devices.Clear();

                // 使用AForge.NET枚举DirectShow设备
                FilterInfoCollection videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);

                if (videoDevices.Count == 0)
                {
                    DiagnosticLogger.Warning("未检测到视频设备");
                    return devices;
                }

                // 遍历设备并创建VideoDeviceInfo
                for (int i = 0; i < videoDevices.Count; i++)
                {
                    FilterInfo filterInfo = videoDevices[i];

                    VideoDeviceInfo deviceInfo = new VideoDeviceInfo
                    {
                        Index = i,
                        Name = filterInfo.Name,
                        MonikerString = filterInfo.MonikerString
                    };

                    // 解析VID/PID
                    ParseVidPid(deviceInfo);

                    devices.Add(deviceInfo);

                    DiagnosticLogger.Debug($"枚举到设备: {deviceInfo.GetDisplayName()}");
                }

                DiagnosticLogger.Info($"枚举视频设备完成，共{devices.Count}个设备");
                return devices;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("枚举视频设备失败", ex);
                return devices;
            }
        }

        /// <summary>
        /// 解析VID/PID（从MonikerString提取）
        /// </summary>
        /// <param name="deviceInfo">设备信息</param>
        private void ParseVidPid(VideoDeviceInfo deviceInfo)
        {
            try
            {
                // Moniker字符串格式示例：@device:pnp:\\?\usb#vid_046d&pid_0825&mi_00#...
                // 正则表达式匹配VID和PID
                string pattern = @"vid_([0-9a-fA-F]{4}).*pid_([0-9a-fA-F]{4})";
                Match match = Regex.Match(deviceInfo.MonikerString, pattern, RegexOptions.IgnoreCase);

                if (match.Success)
                {
                    deviceInfo.VID = match.Groups[1].Value.ToUpper();
                    deviceInfo.PID = match.Groups[2].Value.ToUpper();
                }
                else
                {
                    deviceInfo.VID = "未知";
                    deviceInfo.PID = "未知";
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"解析VID/PID失败: {deviceInfo.Name}", ex);
                deviceInfo.VID = "未知";
                deviceInfo.PID = "未知";
            }
        }

        /// <summary>
        /// 获取设备支持的分辨率列表
        /// </summary>
        /// <param name="deviceIndex">设备索引</param>
        /// <returns>分辨率列表</returns>
        public List<VideoCapability> GetDeviceCapabilities(int deviceIndex)
        {
            List<VideoCapability> capabilities = new List<VideoCapability>();

            try
            {
                // 检查索引有效性
                if (deviceIndex < 0 || deviceIndex >= devices.Count)
                {
                    DiagnosticLogger.Warning($"无效的设备索引: {deviceIndex}");
                    return capabilities;
                }

                // 创建临时VideoCaptureDevice对象
                VideoCaptureDevice device = new VideoCaptureDevice(devices[deviceIndex].MonikerString);

                // 获取分辨率列表
                foreach (var capability in device.VideoCapabilities)
                {
                    VideoCapability videoCapability = new VideoCapability
                    {
                        Width = capability.FrameSize.Width,
                        Height = capability.FrameSize.Height,
                        MaxFrameRate = capability.MaximumFrameRate
                    };

                    capabilities.Add(videoCapability);
                }

                // 释放临时设备对象
                device = null;

                DiagnosticLogger.Debug($"获取设备分辨率列表: {devices[deviceIndex].Name}, 共{capabilities.Count}个");
                return capabilities;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"获取设备分辨率列表失败: {deviceIndex}", ex);
                return capabilities;
            }
        }

        /// <summary>
        /// 检查设备是否可用
        /// </summary>
        /// <param name="deviceIndex">设备索引</param>
        /// <returns>可用返回true</returns>
        public bool IsDeviceAvailable(int deviceIndex)
        {
            try
            {
                // 检查索引有效性
                if (deviceIndex < 0 || deviceIndex >= devices.Count)
                {
                    return false;
                }

                // 尝试创建临时设备对象
                VideoCaptureDevice device = new VideoCaptureDevice(devices[deviceIndex].MonikerString);
                device = null;

                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Warning($"设备不可用: {deviceIndex}, 原因: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取设备显示名称（带VID/PID）
        /// </summary>
        /// <param name="deviceIndex">设备索引</param>
        /// <returns>显示名称</returns>
        public string GetDeviceDisplayName(int deviceIndex)
        {
            if (deviceIndex >= 0 && deviceIndex < devices.Count)
            {
                return devices[deviceIndex].GetDisplayName();
            }
            return "未知设备";
        }

        /// <summary>
        /// 获取可用设备数量（自动枚举设备）
        /// </summary>
        /// <returns>设备数量</returns>
        public int GetAvailableDevicesCount()
        {
            // 如果设备列表为空，先枚举设备
            if (devices.Count == 0)
            {
                EnumerateDevices();
            }
            return devices.Count;
        }
    }
}
