using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Dental.Utils;

namespace Dental.Video
{
    /// <summary>
    /// 视频帧接收者接口
    /// </summary>
    public interface IVideoFrameReceiver
    {
        /// <summary>
        /// 接收视频帧
        /// </summary>
        /// <param name="frame">视频帧</param>
        void OnFrameReceived(Bitmap frame);
    }

    /// <summary>
    /// 视频捕获事件处理器
    /// 处理VideoCapture的NewFrame事件，实现多订阅者模式，将视频帧分发给多个订阅者
    /// </summary>
    public class VideoCaptureHandler
    {
        private VideoCapture videoCapture;
        private List<IVideoFrameReceiver> subscribers;
        private readonly object subscriberLock = new object();

        /// <summary>
        /// 当前订阅者数量
        /// </summary>
        public int SubscriberCount
        {
            get
            {
                lock (subscriberLock)
                {
                    return subscribers.Count;
                }
            }
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        public VideoCaptureHandler()
        {
            subscribers = new List<IVideoFrameReceiver>();
        }

        /// <summary>
        /// 初始化（传入VideoCapture对象）
        /// </summary>
        /// <param name="capture">视频捕获对象</param>
        public void Initialize(VideoCapture capture)
        {
            try
            {
                if (capture == null)
                {
                    DiagnosticLogger.Error("Initialize失败：VideoCapture对象为null");
                    return;
                }

                // 如果之前已初始化，先取消订阅
                if (videoCapture != null)
                {
                    videoCapture.NewFrame -= OnNewFrame;
                }

                // 保存VideoCapture引用
                videoCapture = capture;

                // 订阅VideoCapture的NewFrame事件
                videoCapture.NewFrame += OnNewFrame;

                DiagnosticLogger.Info("VideoCaptureHandler初始化成功");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("VideoCaptureHandler初始化失败", ex);
            }
        }

        /// <summary>
        /// 添加订阅者
        /// </summary>
        /// <param name="receiver">视频帧接收者</param>
        public void Subscribe(IVideoFrameReceiver receiver)
        {
            try
            {
                if (receiver == null)
                {
                    DiagnosticLogger.Warning("Subscribe失败：receiver为null");
                    return;
                }

                lock (subscriberLock)
                {
                    // 检查是否已存在
                    if (subscribers.Contains(receiver))
                    {
                        DiagnosticLogger.Warning("订阅者已存在，跳过重复订阅");
                        return;
                    }

                    // 添加到订阅者列表
                    subscribers.Add(receiver);
                    DiagnosticLogger.Info($"新订阅者已添加，当前订阅者数量={subscribers.Count}");
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("添加订阅者失败", ex);
            }
        }

        /// <summary>
        /// 移除订阅者
        /// </summary>
        /// <param name="receiver">视频帧接收者</param>
        public void Unsubscribe(IVideoFrameReceiver receiver)
        {
            try
            {
                if (receiver == null)
                {
                    DiagnosticLogger.Warning("Unsubscribe失败：receiver为null");
                    return;
                }

                lock (subscriberLock)
                {
                    // 从订阅者列表移除
                    bool removed = subscribers.Remove(receiver);

                    if (removed)
                    {
                        DiagnosticLogger.Info($"订阅者已移除，当前订阅者数量={subscribers.Count}");
                    }
                    else
                    {
                        DiagnosticLogger.Warning("订阅者不在列表中，无法移除");
                    }
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("移除订阅者失败", ex);
            }
        }

        /// <summary>
        /// 处理NewFrame事件（私有方法）
        /// </summary>
        /// <param name="sender">事件源</param>
        /// <param name="e">事件参数</param>
        private void OnNewFrame(object sender, NewFrameEventArgs e)
        {
            try
            {
                // 获取订阅者副本（避免遍历时列表被修改）
                List<IVideoFrameReceiver> currentSubscribers;
                lock (subscriberLock)
                {
                    // 如果没有订阅者，直接返回
                    if (subscribers.Count == 0)
                    {
                        return;
                    }

                    // 创建副本
                    currentSubscribers = subscribers.ToList();
                }

                // 遍历订阅者，分发视频帧
                foreach (var receiver in currentSubscribers)
                {
                    try
                    {
                        // 调用订阅者的OnFrameReceived方法
                        receiver.OnFrameReceived(e.Frame);
                    }
                    catch (Exception ex)
                    {
                        // 某个订阅者处理失败，记录日志但不影响其他订阅者
                        DiagnosticLogger.Warning($"订阅者处理帧失败: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("OnNewFrame事件处理失败", ex);
            }
        }

        /// <summary>
        /// 清理所有订阅者
        /// </summary>
        public void ClearSubscribers()
        {
            try
            {
                lock (subscriberLock)
                {
                    int count = subscribers.Count;
                    subscribers.Clear();
                    DiagnosticLogger.Info($"已清理所有订阅者，共{count}个");
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("清理订阅者失败", ex);
            }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            try
            {
                // 取消订阅VideoCapture的NewFrame事件
                if (videoCapture != null)
                {
                    videoCapture.NewFrame -= OnNewFrame;
                    videoCapture = null;
                }

                // 清理所有订阅者
                ClearSubscribers();

                DiagnosticLogger.Info("VideoCaptureHandler资源已释放");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("释放VideoCaptureHandler资源失败", ex);
            }
        }
    }
}
