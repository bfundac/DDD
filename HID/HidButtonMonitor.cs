using System;
using System.Threading;
using Dental.Utils;

namespace Dental.HID
{
    /// <summary>
    /// 手柄按钮监听器
    /// 提供统一的按钮事件接口，负责线程同步（后台线程→UI线程）
    /// </summary>
    public class HidButtonMonitor : IDisposable
    {
        #region 成员变量

        private EmDllInterop emDllInterop;
        private SynchronizationContext uiContext;
        private bool isEnabled = false;

        #endregion

        #region 公开事件

        /// <summary>
        /// 手柄按钮按下事件（已封送到UI线程，可安全更新UI）
        /// </summary>
        public event EventHandler ButtonPressed;

        #endregion

        #region 公开属性

        /// <summary>
        /// 手柄功能是否可用
        /// </summary>
        public bool IsEnabled
        {
            get { return isEnabled; }
        }

        #endregion

        #region 公开方法

        /// <summary>
        /// 初始化监听器
        /// </summary>
        /// <returns>true=成功，false=失败（DLL不存在/设备未连接）</returns>
        public bool Initialize()
        {
            try
            {
                // 1. 创建EmDllInterop实例
                emDllInterop = new EmDllInterop();

                // 2. 尝试初始化DLL和设备
                bool initSuccess = emDllInterop.Initialize();

                if (initSuccess)
                {
                    // 3. 订阅按钮事件
                    emDllInterop.ButtonPressed += OnButtonPressedInternal;

                    // 4. 捕获UI线程的SynchronizationContext
                    uiContext = SynchronizationContext.Current;

                    if (uiContext == null)
                    {
                        DiagnosticLogger.Warning("未能捕获UI线程上下文，HidButtonMonitor可能不在UI线程中初始化");
                    }

                    // 5. 标记为可用
                    isEnabled = true;

                    DiagnosticLogger.Info("手柄功能已启用");
                    return true;
                }
                else
                {
                    // 初始化失败，优雅降级
                    isEnabled = false;
                    DiagnosticLogger.Warning("手柄功能不可用，请使用空格键捕获图像");
                    return false;
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("HidButtonMonitor初始化失败", ex);
                isEnabled = false;
                return false;
            }
        }

        /// <summary>
        /// 启动监听
        /// </summary>
        public void Start()
        {
            if (!isEnabled)
            {
                DiagnosticLogger.Warning("手柄功能未启用，无法启动监听");
                return;
            }

            DiagnosticLogger.Info("手柄监听已启动");
            // 注意：emDLL.dll在Initialize后自动开始监听，无需额外启动
        }

        /// <summary>
        /// 停止监听
        /// </summary>
        public void Stop()
        {
            if (!isEnabled)
            {
                return;
            }

            DiagnosticLogger.Info("手柄监听已停止");
            // 注意：停止监听只需取消订阅事件或调用Dispose
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            try
            {
                if (emDllInterop != null)
                {
                    // 1. 取消订阅事件
                    emDllInterop.ButtonPressed -= OnButtonPressedInternal;

                    // 2. 释放EmDllInterop资源
                    emDllInterop.Dispose();

                    // 3. 清空引用
                    emDllInterop = null;
                }

                isEnabled = false;

                DiagnosticLogger.Info("HidButtonMonitor已释放");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("释放HidButtonMonitor资源失败", ex);
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 内部按钮事件处理（后台线程）
        /// 负责将事件封送到UI线程
        /// </summary>
        private void OnButtonPressedInternal(object sender, EventArgs e)
        {
            try
            {
                if (!isEnabled)
                {
                    return;
                }

                // 检查UI上下文
                if (uiContext == null)
                {
                    // 未能捕获UI上下文，直接触发事件（风险：可能跨线程）
                    DiagnosticLogger.Warning("未能捕获UI上下文，在后台线程中触发事件");
                    ButtonPressed?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    // 使用Post异步封送到UI线程
                    uiContext.Post(_ =>
                    {
                        try
                        {
                            ButtonPressed?.Invoke(this, EventArgs.Empty);
                        }
                        catch (Exception ex)
                        {
                            DiagnosticLogger.Error("手柄事件处理失败", ex);
                        }
                    }, null);
                }
            }
            catch (Exception ex)
            {
                // 捕获所有异常，避免崩溃后台线程
                DiagnosticLogger.Error("手柄事件封送失败", ex);
            }
        }

        #endregion
    }
}
