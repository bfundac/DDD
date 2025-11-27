using System;
using System.Windows.Forms;
using Microsoft.Win32;
using Dental.Config;
using Dental.Database;
using Dental.Utils;

namespace Dental
{
    /// <summary>
    /// 应用程序入口
    /// </summary>
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点
        /// </summary>
        [STAThread]
        static void Main()
        {
            // 0. 检查.NET Framework 4.8
            if (!CheckDotNetFramework48())
            {
                MessageBox.Show(
                    "本软件需要 .NET Framework 4.8 或更高版本。\n\n" +
                    "请先安装 .NET Framework 4.8，然后重新运行程序。\n\n" +
                    "点击确定打开下载页面。",
                    "缺少运行环境",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                // 打开下载页面
                try
                {
                    System.Diagnostics.Process.Start("https://dotnet.microsoft.com/download/dotnet-framework/net48");
                }
                catch { }

                return;
            }

            // 禁用Python字节码缓存（环境变量）
            Environment.SetEnvironmentVariable("PYTHONDONTWRITEBYTECODE", "1");

            // 1. 启用视觉样式
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 2. 检查单实例
            SingleInstanceManager singleInstance = new SingleInstanceManager();
            if (!singleInstance.TryAcquire())
            {
                MessageBox.Show("程序已在运行中", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                // 3. 初始化配置
                ConfigManager.Instance.Load();
                int logLevel = ConfigManager.Instance.GetInt("Video", "LogLevel", 2);  // 改为1(Info)以显示调试日志

                // 4. 初始化日志
                DiagnosticLogger.Initialize((LogLevel)logLevel);
                DiagnosticLogger.Info("应用程序启动");

                // 5. 安装全局异常处理
                Application.ThreadException += Application_ThreadException;
                AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

                // 6. 初始化数据库
                try
                {
                    DatabaseManager.Instance.Initialize();
                    DiagnosticLogger.Info("数据库初始化成功");
                }
                catch (Exception ex)
                {
                    DiagnosticLogger.Fatal("数据库初始化失败", ex);
                    MessageBox.Show("数据库初始化失败: " + ex.Message, "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 7. 加载语言文件
                LanguageManager.Instance.Load();
                int language = ConfigManager.Instance.GetInt("Video", "Language", 2);
                LanguageManager.Instance.SetLanguage(language - 1); // 转换为0-based索引

                DiagnosticLogger.Info("基础设施层初始化完成");

                // 8. 启动主窗口
                Application.Run(new Forms.LanguageSelectionForm());

                DiagnosticLogger.Info("应用程序正常退出");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Fatal("应用程序发生未处理异常", ex);
                MessageBox.Show("程序发生严重错误: " + ex.Message, "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // 10. 清理资源
                singleInstance.Release();
            }
        }

        /// <summary>
        /// UI线程异常处理
        /// </summary>
        private static void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            DiagnosticLogger.Error("UI线程异常", e.Exception);
            MessageBox.Show("程序发生错误: " + e.Exception.Message, "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>
        /// 非UI线程异常处理
        /// </summary>
        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception;
            if (ex != null)
            {
                DiagnosticLogger.Fatal("应用程序域未处理异常", ex);
            }
            else
            {
                DiagnosticLogger.Fatal($"应用程序域未处理异常: {e.ExceptionObject}");
            }
        }

        /// <summary>
        /// 检查.NET Framework 4.8是否已安装
        /// </summary>
        /// <returns>已安装返回true，否则返回false</returns>
        private static bool CheckDotNetFramework48()
        {
            try
            {
                // 读取注册表检查.NET Framework 4.8
                // 路径: HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full
                using (RegistryKey ndpKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32)
                    .OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full\"))
                {
                    if (ndpKey == null)
                        return false;

                    // 读取Release值
                    // .NET Framework 4.8 的 Release 值 >= 528040
                    object releaseObj = ndpKey.GetValue("Release");
                    if (releaseObj == null)
                        return false;

                    int release = (int)releaseObj;
                    return release >= 528040;
                }
            }
            catch
            {
                // 读取注册表失败，假定未安装
                return false;
            }
        }
    }
}
