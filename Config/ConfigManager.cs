using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Dental.Utils;

namespace Dental.Config
{
    /// <summary>
    /// Sys.ini配置文件管理器
    /// </summary>
    public class ConfigManager
    {
        private static ConfigManager instance;
        private static readonly object lockObj = new object();

        private string configFilePath = "Sys.ini";
        private Dictionary<string, Dictionary<string, string>> configCache;

        /// <summary>
        /// 单例实例
        /// </summary>
        public static ConfigManager Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (lockObj)
                    {
                        if (instance == null)
                        {
                            instance = new ConfigManager();
                        }
                    }
                }
                return instance;
            }
        }

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public string ConfigFilePath
        {
            get { return configFilePath; }
        }

        /// <summary>
        /// 私有构造函数
        /// </summary>
        private ConfigManager()
        {
            configCache = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 加载配置文件
        /// </summary>
        public void Load()
        {
            try
            {
                // 如果配置文件不存在，创建默认配置
                if (!File.Exists(configFilePath))
                {
                    DiagnosticLogger.Info("Sys.ini不存在，创建默认配置");
                    CreateDefaultConfig();
                }

                // 清空缓存
                configCache.Clear();

                // 读取配置文件
                string[] lines = File.ReadAllLines(configFilePath, Encoding.UTF8);
                string currentSection = "";

                foreach (string line in lines)
                {
                    string trimmedLine = line.Trim();

                    // 跳过空行和注释
                    if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith(";"))
                        continue;

                    // 解析节名
                    if (trimmedLine.StartsWith("[") && trimmedLine.EndsWith("]"))
                    {
                        currentSection = trimmedLine.Substring(1, trimmedLine.Length - 2).ToLower();
                        if (!configCache.ContainsKey(currentSection))
                        {
                            configCache[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        }
                        continue;
                    }

                    // 解析键值对
                    int equalIndex = trimmedLine.IndexOf('=');
                    if (equalIndex > 0 && !string.IsNullOrEmpty(currentSection))
                    {
                        string key = trimmedLine.Substring(0, equalIndex).Trim().ToLower();
                        string value = trimmedLine.Substring(equalIndex + 1).Trim();
                        configCache[currentSection][key] = value;
                    }
                }

                DiagnosticLogger.Info("Sys.ini加载成功");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("加载Sys.ini失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 保存配置文件
        /// </summary>
        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();

                foreach (var section in configCache)
                {
                    sb.AppendLine($"[{section.Key}]");
                    foreach (var kvp in section.Value)
                    {
                        sb.AppendLine($"{kvp.Key}={kvp.Value}");
                    }
                    sb.AppendLine();
                }

                File.WriteAllText(configFilePath, sb.ToString(), Encoding.UTF8);
                DiagnosticLogger.Info("Sys.ini保存成功");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("保存Sys.ini失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 获取字符串配置值
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>配置值</returns>
        public string GetValue(string section, string key, string defaultValue = "")
        {
            section = section.ToLower();
            key = key.ToLower();

            if (configCache.ContainsKey(section) && configCache[section].ContainsKey(key))
            {
                return configCache[section][key];
            }

            return defaultValue;
        }

        /// <summary>
        /// 获取整数配置值
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>配置值</returns>
        public int GetInt(string section, string key, int defaultValue = 0)
        {
            string value = GetValue(section, key);
            if (int.TryParse(value, out int result))
            {
                return result;
            }
            return defaultValue;
        }

        /// <summary>
        /// 获取指定范围内的整数配置值
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="defaultValue">默认值</param>
        /// <param name="min">最小值（包含）</param>
        /// <param name="max">最大值（包含）</param>
        /// <returns>配置值（如果超出范围，返回默认值）</returns>
        public int GetIntInRange(string section, string key, int defaultValue, int min, int max)
        {
            int value = GetInt(section, key, defaultValue);

            if (value < min || value > max)
            {
                DiagnosticLogger.Warning(
                    $"配置值超出范围: {section}.{key}={value} (有效范围: {min}-{max}), 使用默认值{defaultValue}");
                return defaultValue;
            }

            return value;
        }

        /// <summary>
        /// 设置配置值
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="value">值</param>
        public void SetValue(string section, string key, string value)
        {
            section = section.ToLower();
            key = key.ToLower();

            if (!configCache.ContainsKey(section))
            {
                configCache[section] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            configCache[section][key] = value;
        }

        /// <summary>
        /// 创建默认配置文件
        /// </summary>
        private void CreateDefaultConfig()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("[Video]");
                sb.AppendLine("Language=2");
                sb.AppendLine("VideoSource=1");
                sb.AppendLine("CaptureWidth=640");
                sb.AppendLine("CaptureHeight=480");
                sb.AppendLine("DeviceIndex=0");
                sb.AppendLine("Num=6");
                sb.AppendLine("LogLevel=2");

                File.WriteAllText(configFilePath, sb.ToString(), Encoding.UTF8);
                DiagnosticLogger.Info("创建默认Sys.ini成功");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("创建默认Sys.ini失败", ex);
                throw;
            }
        }
    }
}
