using System;
using System.Runtime.InteropServices;
using Dental.Utils;

namespace Dental.HID
{
    /// <summary>
    /// emDLL.dll P/Invoke封装类
    /// 负责与手柄驱动DLL的交互
    /// </summary>
    public class EmDllInterop : IDisposable
    {
        #region 成员变量

        private bool isInitialized = false;
        private IntPtr deviceHandle = IntPtr.Zero;
        private ButtonCallbackDelegate buttonCallback;  // 必须保存为成员变量，防止GC回收

        #endregion

        #region P/Invoke声明

        /// <summary>
        /// 手柄按钮回调委托
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void ButtonCallbackDelegate();

        /// <summary>
        /// 初始化DLL
        /// </summary>
        /// <returns>0=成功，非0=失败</returns>
        [DllImport("emDLL.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int em_Init();

        /// <summary>
        /// 打开设备
        /// </summary>
        /// <returns>设备句柄，IntPtr.Zero表示设备未连接</returns>
        [DllImport("emDLL.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern IntPtr em_OpenDevice();

        /// <summary>
        /// 注册按钮回调
        /// </summary>
        /// <param name="deviceHandle">设备句柄</param>
        /// <param name="callback">回调委托</param>
        /// <returns>0=成功，非0=失败</returns>
        [DllImport("emDLL.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int em_RegisterCallback(IntPtr deviceHandle, ButtonCallbackDelegate callback);

        /// <summary>
        /// 关闭设备
        /// </summary>
        /// <param name="deviceHandle">设备句柄</param>
        /// <returns>0=成功，非0=失败</returns>
        [DllImport("emDLL.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int em_CloseDevice(IntPtr deviceHandle);

        /// <summary>
        /// 清理DLL资源
        /// </summary>
        [DllImport("emDLL.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern void em_Cleanup();

        #endregion

        #region 公开事件

        /// <summary>
        /// 手柄按钮按下事件
        /// 注意：此事件在后台线程中触发
        /// </summary>
        public event EventHandler ButtonPressed;

        #endregion

        #region 公开方法

        /// <summary>
        /// 初始化DLL和设备
        /// </summary>
        /// <returns>true=成功，false=失败（DLL不存在/设备未连接/平台不匹配）</returns>
        public bool Initialize()
        {
            // 如果已初始化，直接返回
            if (isInitialized)
            {
                return true;
            }

            try
            {
                // 1. 初始化DLL
                int initResult = em_Init();
                if (initResult != 0)
                {
                    DiagnosticLogger.Error($"emDLL.dll初始化失败，返回值: {initResult}");
                    return false;
                }

                // 2. 打开设备
                deviceHandle = em_OpenDevice();
                if (deviceHandle == IntPtr.Zero)
                {
                    DiagnosticLogger.Warning("手柄设备未连接");
                    return false;
                }

                // 3. 创建回调委托（必须保存为成员变量，防止GC回收）
                buttonCallback = new ButtonCallbackDelegate(OnButtonPressed);

                // 4. 注册回调
                int registerResult = em_RegisterCallback(deviceHandle, buttonCallback);
                if (registerResult != 0)
                {
                    DiagnosticLogger.Error($"注册手柄回调失败，返回值: {registerResult}");
                    return false;
                }

                // 5. 标记已初始化
                isInitialized = true;
                DiagnosticLogger.Info("HID设备初始化成功");

                return true;
            }
            catch (DllNotFoundException ex)
            {
                DiagnosticLogger.Error("emDLL.dll未找到，请确认文件存在于程序目录", ex);
                return false;
            }
            catch (BadImageFormatException ex)
            {
                DiagnosticLogger.Error("平台不匹配，请检查项目是否编译为x86（32位）", ex);
                return false;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("HID设备初始化失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (!isInitialized)
            {
                return;
            }

            try
            {
                // 1. 关闭设备
                if (deviceHandle != IntPtr.Zero)
                {
                    em_CloseDevice(deviceHandle);
                    deviceHandle = IntPtr.Zero;
                }

                // 2. 清理DLL资源
                em_Cleanup();

                // 3. 释放委托引用
                buttonCallback = null;

                // 4. 标记未初始化
                isInitialized = false;

                DiagnosticLogger.Info("HID设备已释放");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("释放HID设备资源失败", ex);
                // 即使异常也标记为未初始化
                isInitialized = false;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 手柄按钮按下回调（在emDLL.dll的后台线程中执行）
        /// </summary>
        private void OnButtonPressed()
        {
            try
            {
                DiagnosticLogger.Debug("手柄按钮按下");

                // 触发事件（在后台线程中）
                ButtonPressed?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                // 捕获所有异常，避免崩溃emDLL.dll的后台线程
                DiagnosticLogger.Error("手柄按钮回调处理失败", ex);
            }
        }

        #endregion
    }
}
