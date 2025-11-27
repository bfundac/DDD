using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Dental.Utils
{
    /// <summary>
    /// 日志级别枚举
    /// </summary>
    public enum LogLevel
    {
        Debug = 0,      // 调试信息
        Info = 1,       // 一般信息
        Warning = 2,    // 警告（设备断开、配置错误、性能慢）
        Error = 3,      // 错误（崩溃、数据丢失、功能不可用）
        Fatal = 4       // 致命错误
    }

    /// <summary>
    /// 诊断日志器 - 提供分级日志记录功能
    /// </summary>
    public static class DiagnosticLogger
    {
        private static string logDirectory = "Logs";
        private static LogLevel currentLogLevel = LogLevel.Warning;
        private static string logFilePath = null;
        private static readonly object logLock = new object();
        private static readonly Dictionary<string, Stopwatch> timers = new Dictionary<string, Stopwatch>();
        private static bool isInitialized = false;

        /// <summary>
        /// 日志目录路径
        /// </summary>
        public static string LogDirectory
        {
            get { return logDirectory; }
        }

        /// <summary>
        /// 当前日志级别
        /// </summary>
        public static LogLevel CurrentLogLevel
        {
            get { return currentLogLevel; }
        }

        /// <summary>
        /// 当前日志文件路径
        /// </summary>
        public static string LogFilePath
        {
            get { return logFilePath; }
        }

        /// <summary>
        /// 初始化日志器
        /// </summary>
        /// <param name="logLevel">日志级别</param>
        public static void Initialize(LogLevel logLevel)
        {
            if (isInitialized)
                return;

            currentLogLevel = logLevel;

            // 创建日志目录
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }

            isInitialized = true;
            Info($"DiagnosticLogger已初始化，日志级别：{logLevel}");
        }

        /// <summary>
        /// 记录日志
        /// </summary>
        /// <param name="level">日志级别</param>
        /// <param name="message">日志消息</param>
        public static void Log(LogLevel level, string message)
        {
            // 检查日志级别
            if (level < currentLogLevel)
                return;

            try
            {
                // 生成日志文件名（按日期分割）
                string todayLogFile = Path.Combine(logDirectory, $"{DateTime.Now:yyyy-MM-dd}.txt");

                // 格式化日志行
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                int threadId = Thread.CurrentThread.ManagedThreadId;
                string levelStr = level.ToString().ToUpper();
                string logLine = $"[{timestamp}] [{levelStr}] [Thread:{threadId}] {message}";

                // 线程安全写入文件
                lock (logLock)
                {
                    // 更新当前日志文件路径
                    logFilePath = todayLogFile;

                    // 追加写入日志
                    File.AppendAllText(logFilePath, logLine + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                // 日志记录失败，输出到控制台（避免无限递归）
                Console.WriteLine($"[DiagnosticLogger] 写入日志失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 记录调试信息
        /// </summary>
        /// <param name="message">消息</param>
        public static void Debug(string message)
        {
            Log(LogLevel.Debug, message);
        }

        /// <summary>
        /// 记录一般信息
        /// </summary>
        /// <param name="message">消息</param>
        public static void Info(string message)
        {
            Log(LogLevel.Info, message);
        }

        /// <summary>
        /// 记录警告信息
        /// </summary>
        /// <param name="message">消息</param>
        public static void Warning(string message)
        {
            Log(LogLevel.Warning, message);
        }

        /// <summary>
        /// 记录错误信息
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="ex">异常对象（可选）</param>
        public static void Error(string message, Exception ex = null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(message);

            if (ex != null)
            {
                sb.AppendLine($"  异常: {ex.GetType().FullName}: {ex.Message}");
                sb.AppendLine($"  堆栈: {ex.StackTrace}");
            }

            Log(LogLevel.Error, sb.ToString().TrimEnd());
        }

        /// <summary>
        /// 记录致命错误
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="ex">异常对象（可选）</param>
        public static void Fatal(string message, Exception ex = null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(message);

            if (ex != null)
            {
                sb.AppendLine($"  异常: {ex.GetType().FullName}: {ex.Message}");
                sb.AppendLine($"  堆栈: {ex.StackTrace}");
            }

            Log(LogLevel.Fatal, sb.ToString().TrimEnd());
        }

        /// <summary>
        /// 开始性能计时
        /// </summary>
        /// <param name="operationName">操作名称</param>
        public static void StartTimer(string operationName)
        {
            lock (logLock)
            {
                if (!timers.ContainsKey(operationName))
                {
                    timers[operationName] = new Stopwatch();
                }

                timers[operationName].Restart();
            }
        }

        /// <summary>
        /// 停止性能计时并记录耗时
        /// </summary>
        /// <param name="operationName">操作名称</param>
        public static void StopTimer(string operationName)
        {
            lock (logLock)
            {
                if (timers.ContainsKey(operationName))
                {
                    timers[operationName].Stop();
                    long elapsedMs = timers[operationName].ElapsedMilliseconds;
                    Info($"操作\"{operationName}\"耗时: {elapsedMs}ms");
                }
                else
                {
                    Warning($"操作\"{operationName}\"未启动计时器");
                }
            }
        }
    }
}
