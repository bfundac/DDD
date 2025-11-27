using System;
using System.Threading;

namespace Dental.Utils
{
    /// <summary>
    /// 单实例运行控制
    /// 确保程序只运行一个实例
    /// </summary>
    public class SingleInstanceManager
    {
        private const string MutexName = "Global\\Dental_SingleInstance";
        private Mutex appMutex;
        private bool hasAcquired = false;

        /// <summary>
        /// 尝试获取单实例锁
        /// </summary>
        /// <returns>成功返回true，已有实例运行返回false</returns>
        public bool TryAcquire()
        {
            try
            {
                // 尝试创建全局Mutex
                appMutex = new Mutex(true, MutexName, out bool createdNew);

                if (createdNew)
                {
                    hasAcquired = true;
                    DiagnosticLogger.Info("成功获取单实例锁");
                    return true;
                }
                else
                {
                    DiagnosticLogger.Warning("程序已在运行中");
                    return false;
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("获取单实例锁失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 释放单实例锁
        /// </summary>
        public void Release()
        {
            if (hasAcquired && appMutex != null)
            {
                try
                {
                    appMutex.ReleaseMutex();
                    appMutex.Dispose();
                    appMutex = null;
                    hasAcquired = false;
                    DiagnosticLogger.Info("释放单实例锁");
                }
                catch (Exception ex)
                {
                    DiagnosticLogger.Error("释放单实例锁失败", ex);
                }
            }
        }
    }
}
