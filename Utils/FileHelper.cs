using System;
using System.IO;

namespace Dental.Utils
{
    /// <summary>
    /// 文件和目录操作的辅助类
    /// </summary>
    public static class FileHelper
    {
        /// <summary>
        /// 确保目录存在（不存在则创建）
        /// </summary>
        /// <param name="path">目录路径</param>
        public static void EnsureDirectoryExists(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                    DiagnosticLogger.Debug($"创建目录: {path}");
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"创建目录失败: {path}", ex);
                throw;
            }
        }

        /// <summary>
        /// 安全删除文件（文件不存在不报错）
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>删除成功返回true，否则返回false</returns>
        public static bool SafeDeleteFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    DiagnosticLogger.Debug($"删除文件: {filePath}");
                    return true;
                }
                return true; // 文件不存在也算成功
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Warning($"删除文件失败: {filePath}, 原因: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 创建患者目录（包括正式目录和临时目录）
        /// </summary>
        /// <param name="patientNo">患者编号</param>
        public static void CreatePatientDirectory(int patientNo)
        {
            try
            {
                // 创建患者正式图像目录
                string patientDir = GetPatientDirectory(patientNo);
                EnsureDirectoryExists(patientDir);

                // 创建患者临时图像目录
                string tempDir = GetTempDirectory(patientNo);
                EnsureDirectoryExists(tempDir);

                DiagnosticLogger.Info($"创建患者目录: NO={patientNo}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"创建患者目录失败: NO={patientNo}", ex);
                throw;
            }
        }

        /// <summary>
        /// 获取临时目录路径
        /// </summary>
        /// <param name="patientNo">患者编号</param>
        /// <returns>临时目录路径（Picture/temp/{patientNo}/）</returns>
        public static string GetTempDirectory(int patientNo)
        {
            string appDir = GetApplicationDirectory();
            return Path.Combine(appDir, "Picture", "temp", patientNo.ToString());
        }

        /// <summary>
        /// 获取患者目录路径
        /// </summary>
        /// <param name="patientNo">患者编号</param>
        /// <returns>患者目录路径（Picture/{patientNo}/）</returns>
        public static string GetPatientDirectory(int patientNo)
        {
            string appDir = GetApplicationDirectory();
            return Path.Combine(appDir, "Picture", patientNo.ToString());
        }

        /// <summary>
        /// 获取应用根目录
        /// </summary>
        /// <returns>应用根目录路径</returns>
        public static string GetApplicationDirectory()
        {
            return AppDomain.CurrentDomain.BaseDirectory;
        }
    }
}
