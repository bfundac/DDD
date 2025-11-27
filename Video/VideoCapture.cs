using System;
using System.Drawing;
using AForge.Video;
using AForge.Video.DirectShow;
using Dental.Utils;

namespace Dental.Video
{
    /// <summary>
    /// 视频捕获核心类
    /// 封装AForge.NET的VideoCaptureDevice，提供实时预览、单帧捕获、分辨率设置等功能
    /// </summary>
    public class VideoCapture : IDisposable
    {
        private VideoCaptureDevice videoCaptureDevice;
        private string monikerString;
        private Bitmap latestFrame;
        private readonly object frameLock = new object();

        /// <summary>
        /// 当前设备的Moniker字符串
        /// </summary>
        public string MonikerString
        {
            get { return monikerString; }
        }

        /// <summary>
        /// 是否正在运行
        /// </summary>
        public bool IsRunning
        {
            get { return videoCaptureDevice != null && videoCaptureDevice.IsRunning; }
        }

        /// <summary>
        /// 当前分辨率
        /// </summary>
        public Size CurrentResolution { get; private set; }

        /// <summary>
        /// 最新捕获的帧（只读）
        /// </summary>
        public Bitmap LatestFrame
        {
            get
            {
                lock (frameLock)
                {
                    return latestFrame;
                }
            }
        }

        /// <summary>
        /// 新帧到达事件
        /// </summary>
        public event EventHandler<NewFrameEventArgs> NewFrame;

        /// <summary>
        /// 初始化设备
        /// </summary>
        /// <param name="monikerString">设备Moniker字符串</param>
        /// <param name="width">分辨率宽度</param>
        /// <param name="height">分辨率高度</param>
        /// <returns>初始化成功返回true</returns>
        public bool Initialize(string monikerString, int width = 640, int height = 480)
        {
            try
            {
                if (string.IsNullOrEmpty(monikerString))
                {
                    DiagnosticLogger.Error("MonikerString不能为空");
                    return false;
                }

                // 如果已有设备，先释放
                if (videoCaptureDevice != null)
                {
                    Stop();
                    Dispose();
                }

                this.monikerString = monikerString;

                // 创建VideoCaptureDevice对象
                videoCaptureDevice = new VideoCaptureDevice(monikerString);

                // 设置分辨率
                if (videoCaptureDevice.VideoCapabilities != null && videoCaptureDevice.VideoCapabilities.Length > 0)
                {
                    // 查找匹配的分辨率
                    VideoCapabilities targetCapability = null;
                    foreach (var capability in videoCaptureDevice.VideoCapabilities)
                    {
                        if (capability.FrameSize.Width == width && capability.FrameSize.Height == height)
                        {
                            targetCapability = capability;
                            break;
                        }
                    }

                    // 设置分辨率
                    if (targetCapability != null)
                    {
                        videoCaptureDevice.VideoResolution = targetCapability;
                        CurrentResolution = new Size(width, height);
                        DiagnosticLogger.Info($"设置分辨率: {width}x{height}");
                    }
                    else
                    {
                        // 使用默认分辨率（第一项）
                        videoCaptureDevice.VideoResolution = videoCaptureDevice.VideoCapabilities[0];
                        CurrentResolution = videoCaptureDevice.VideoCapabilities[0].FrameSize;
                        DiagnosticLogger.Warning($"未找到分辨率{width}x{height}，使用默认分辨率{CurrentResolution.Width}x{CurrentResolution.Height}");
                    }
                }
                else
                {
                    CurrentResolution = new Size(width, height);
                }

                // 订阅NewFrame事件
                videoCaptureDevice.NewFrame += OnNewFrame;

                DiagnosticLogger.Info($"视频设备初始化成功: {monikerString.Substring(0, Math.Min(50, monikerString.Length))}...");
                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("视频设备初始化失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 启动实时预览
        /// </summary>
        /// <returns>启动成功返回true</returns>
        public bool Start()
        {
            try
            {
                if (videoCaptureDevice == null)
                {
                    DiagnosticLogger.Error("设备未初始化");
                    return false;
                }

                if (videoCaptureDevice.IsRunning)
                {
                    DiagnosticLogger.Warning("设备已在运行中");
                    return true;
                }

                videoCaptureDevice.Start();
                DiagnosticLogger.Info("视频预览已启动");
                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("启动视频预览失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 停止实时预览
        /// </summary>
        public void Stop()
        {
            try
            {
                if (videoCaptureDevice != null && videoCaptureDevice.IsRunning)
                {
                    videoCaptureDevice.SignalToStop();
                    videoCaptureDevice.WaitForStop();
                    DiagnosticLogger.Info("视频预览已停止");
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("停止视频预览失败", ex);
            }
        }

        /// <summary>
        /// 单帧捕获（返回Bitmap副本）
        /// </summary>
        /// <returns>捕获的帧，失败返回null</returns>
        public Bitmap CaptureFrame()
        {
            lock (frameLock)
            {
                if (latestFrame != null)
                {
                    try
                    {
                        // 返回副本
                        return (Bitmap)latestFrame.Clone();
                    }
                    catch (Exception ex)
                    {
                        DiagnosticLogger.Error("捕获帧失败", ex);
                        return null;
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// 设置分辨率
        /// </summary>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <returns>设置成功返回true</returns>
        public bool SetResolution(int width, int height)
        {
            try
            {
                if (videoCaptureDevice == null)
                {
                    return false;
                }

                bool wasRunning = videoCaptureDevice.IsRunning;

                // 停止预览
                if (wasRunning)
                {
                    Stop();
                }

                // 查找匹配的分辨率
                if (videoCaptureDevice.VideoCapabilities != null)
                {
                    foreach (var capability in videoCaptureDevice.VideoCapabilities)
                    {
                        if (capability.FrameSize.Width == width && capability.FrameSize.Height == height)
                        {
                            videoCaptureDevice.VideoResolution = capability;
                            CurrentResolution = new Size(width, height);
                            DiagnosticLogger.Info($"分辨率已更改: {width}x{height}");

                            // 恢复预览
                            if (wasRunning)
                            {
                                Start();
                            }

                            return true;
                        }
                    }
                }

                DiagnosticLogger.Warning($"未找到分辨率: {width}x{height}");
                return false;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("设置分辨率失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 显示设备属性页
        /// </summary>
        /// <param name="parentWindowHandle">父窗口句柄</param>
        public void ShowPropertyPage(IntPtr parentWindowHandle)
        {
            try
            {
                if (videoCaptureDevice != null)
                {
                    videoCaptureDevice.DisplayPropertyPage(parentWindowHandle);
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("显示设备属性页失败", ex);
            }
        }

        /// <summary>
        /// 新帧事件处理
        /// </summary>
        private void OnNewFrame(object sender, AForge.Video.NewFrameEventArgs eventArgs)
        {
            try
            {
                // 更新最新帧（克隆副本）
                lock (frameLock)
                {
                    if (latestFrame != null)
                    {
                        latestFrame.Dispose();
                    }
                    latestFrame = (Bitmap)eventArgs.Frame.Clone();
                }

                // 触发外部订阅的NewFrame事件
                NewFrame?.Invoke(this, new NewFrameEventArgs { Frame = eventArgs.Frame });
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("处理新帧失败", ex);
            }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            try
            {
                Stop();

                if (videoCaptureDevice != null)
                {
                    videoCaptureDevice.NewFrame -= OnNewFrame;
                    videoCaptureDevice = null;
                }

                lock (frameLock)
                {
                    if (latestFrame != null)
                    {
                        latestFrame.Dispose();
                        latestFrame = null;
                    }
                }

                DiagnosticLogger.Info("视频设备资源已释放");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("释放视频设备资源失败", ex);
            }
        }
    }

    /// <summary>
    /// 新帧事件参数
    /// </summary>
    public class NewFrameEventArgs : EventArgs
    {
        /// <summary>
        /// 视频帧
        /// </summary>
        public Bitmap Frame { get; set; }
    }
}
