using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Dental.Models;
using Dental.Utils;

namespace Dental.Config
{
    /// <summary>
    /// Language.sil多语言配置文件管理器
    /// </summary>
    public class LanguageManager
    {
        private static LanguageManager instance;
        private static readonly object lockObj = new object();

        private string languageFilePath = "Language.sil";
        private Dictionary<string, LanguageConfig> languageConfigs;
        private int currentLanguageIndex = 1; // 默认简体中文（索引1）

        /// <summary>
        /// 单例实例
        /// </summary>
        public static LanguageManager Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (lockObj)
                    {
                        if (instance == null)
                        {
                            instance = new LanguageManager();
                        }
                    }
                }
                return instance;
            }
        }

        /// <summary>
        /// 语言文件路径
        /// </summary>
        public string LanguageFilePath
        {
            get { return languageFilePath; }
        }

        /// <summary>
        /// 当前语言索引（0=英语, 1=简体中文, 2=繁体中文, 3=西班牙语, 4=德语）
        /// </summary>
        public int CurrentLanguageIndex
        {
            get { return currentLanguageIndex; }
        }

        /// <summary>
        /// 私有构造函数
        /// </summary>
        private LanguageManager()
        {
            languageConfigs = new Dictionary<string, LanguageConfig>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 加载语言文件
        /// </summary>
        public void Load()
        {
            try
            {
                // 如果语言文件不存在，创建默认文件
                if (!File.Exists(languageFilePath))
                {
                    DiagnosticLogger.Info("Language.sil不存在，创建默认语言文件");
                    CreateDefaultLanguageFile();
                }

                // 清空缓存
                languageConfigs.Clear();

                // 读取语言文件（UTF-8 BOM编码）
                string[] lines = File.ReadAllLines(languageFilePath, Encoding.UTF8);

                foreach (string line in lines)
                {
                    string trimmedLine = line.Trim();

                    // 跳过空行和注释
                    if (string.IsNullOrEmpty(trimmedLine) || trimmedLine.StartsWith(";"))
                        continue;

                    // 解析：控件名.属性名=文本1~!@#文本2~!@#文本3~!@#文本4~!@#文本5
                    int equalIndex = trimmedLine.IndexOf('=');
                    if (equalIndex > 0)
                    {
                        string key = trimmedLine.Substring(0, equalIndex).Trim();
                        string textsStr = trimmedLine.Substring(equalIndex + 1);

                        // 按分隔符分割文本
                        string[] texts = textsStr.Split(new string[] { "~!@#" }, StringSplitOptions.None);

                        if (texts.Length == 5)
                        {
                            // 解析控件名和属性名
                            int dotIndex = key.LastIndexOf('.');
                            if (dotIndex > 0)
                            {
                                string controlName = key.Substring(0, dotIndex);
                                string propertyName = key.Substring(dotIndex + 1);

                                LanguageConfig config = new LanguageConfig(controlName, propertyName, texts);
                                languageConfigs[key] = config;
                            }
                        }
                        else
                        {
                            DiagnosticLogger.Warning($"Language.sil格式错误（文本数量不是5）: {line}");
                        }
                    }
                }

                DiagnosticLogger.Info($"Language.sil加载成功，共{languageConfigs.Count}条配置");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("加载Language.sil失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 获取文本（通过控件名和属性名）
        /// </summary>
        /// <param name="controlName">控件名</param>
        /// <param name="propertyName">属性名</param>
        /// <returns>对应语言的文本</returns>
        public string GetText(string controlName, string propertyName)
        {
            string key = $"{controlName}.{propertyName}";
            return GetText(key);
        }

        /// <summary>
        /// 获取文本（通过完整key）
        /// </summary>
        /// <param name="key">格式：控件名.属性名</param>
        /// <returns>对应语言的文本</returns>
        public string GetText(string key)
        {
            if (languageConfigs.ContainsKey(key))
            {
                try
                {
                    return languageConfigs[key].GetText(currentLanguageIndex);
                }
                catch (Exception ex)
                {
                    DiagnosticLogger.Warning($"获取文本失败: {key}, 原因: {ex.Message}");
                    return key; // 返回key本身，避免界面空白
                }
            }

            return key; // 未找到，返回key本身
        }

        /// <summary>
        /// 设置当前语言
        /// </summary>
        /// <param name="languageIndex">语言索引（0=英语, 1=简体中文, 2=繁体中文, 3=西班牙语, 4=德语）</param>
        public void SetLanguage(int languageIndex)
        {
            if (languageIndex < 0 || languageIndex >= 5)
            {
                DiagnosticLogger.Warning($"无效的语言索引: {languageIndex}");
                return;
            }

            currentLanguageIndex = languageIndex;
            DiagnosticLogger.Info($"切换语言: {languageIndex}");
        }

        /// <summary>
        /// 应用语言到窗体（递归遍历所有控件）
        /// </summary>
        /// <param name="form">窗体</param>
        public void ApplyLanguage(Form form)
        {
            try
            {
                // 处理窗体自身
                ApplyToControl(form);

                // 递归处理所有控件
                ApplyToControlsRecursive(form.Controls);

                DiagnosticLogger.Debug($"应用语言到窗体: {form.Name}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"应用语言到窗体失败: {form.Name}", ex);
            }
        }

        /// <summary>
        /// 递归应用语言到控件集合
        /// </summary>
        /// <param name="controls">控件集合</param>
        private void ApplyToControlsRecursive(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                ApplyToControl(control);

                // 递归处理子控件
                if (control.HasChildren)
                {
                    ApplyToControlsRecursive(control.Controls);
                }

                // 处理菜单项
                if (control is MenuStrip menuStrip)
                {
                    ApplyToMenuItems(menuStrip.Items);
                }
                else if (control is ToolStrip toolStrip)
                {
                    ApplyToToolStripItems(toolStrip.Items);
                }
            }
        }

        /// <summary>
        /// 应用语言到单个控件
        /// </summary>
        /// <param name="control">控件</param>
        private void ApplyToControl(Control control)
        {
            string key = $"{control.Name}.Text";
            if (languageConfigs.ContainsKey(key))
            {
                control.Text = GetText(key);
            }
        }

        /// <summary>
        /// 应用语言到菜单项
        /// </summary>
        /// <param name="items">菜单项集合</param>
        private void ApplyToMenuItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                string key = $"{item.Name}.Text";
                if (languageConfigs.ContainsKey(key))
                {
                    item.Text = GetText(key);
                }

                // 递归处理子菜单
                if (item is ToolStripMenuItem menuItem && menuItem.HasDropDownItems)
                {
                    ApplyToMenuItems(menuItem.DropDownItems);
                }
            }
        }

        /// <summary>
        /// 应用语言到工具栏项
        /// </summary>
        /// <param name="items">工具栏项集合</param>
        private void ApplyToToolStripItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                string key = $"{item.Name}.Text";
                if (languageConfigs.ContainsKey(key))
                {
                    item.Text = GetText(key);
                }
            }
        }

        /// <summary>
        /// 创建默认语言文件
        /// </summary>
        private void CreateDefaultLanguageFile()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("; Language Configuration File");
                sb.AppendLine("; Format: ControlName.PropertyName=English~!@#SimplifiedChinese~!@#TraditionalChinese~!@#Spanish~!@#German");
                sb.AppendLine();

                // 添加一些默认的翻译
                sb.AppendLine("Button_OK.Text=OK~!@#确定~!@#確定~!@#Aceptar~!@#OK");
                sb.AppendLine("Button_Cancel.Text=Cancel~!@#取消~!@#取消~!@#Cancelar~!@#Abbrechen");
                sb.AppendLine("Button_Add.Text=Add~!@#添加~!@#添加~!@#Agregar~!@#Hinzufügen");
                sb.AppendLine("Button_Edit.Text=Edit~!@#编辑~!@#編輯~!@#Editar~!@#Bearbeiten");
                sb.AppendLine("Button_Delete.Text=Delete~!@#删除~!@#刪除~!@#Eliminar~!@#Löschen");
                sb.AppendLine("Button_Search.Text=Search~!@#搜索~!@#搜索~!@#Buscar~!@#Suchen");
                sb.AppendLine("Button_Exit.Text=Exit~!@#退出~!@#退出~!@#Salir~!@#Beenden");
                sb.AppendLine("Label_Name.Text=Name~!@#姓名~!@#姓名~!@#Nombre~!@#Name");

                // 使用UTF-8 BOM编码
                byte[] bomBytes = Encoding.UTF8.GetPreamble();
                byte[] contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
                byte[] fileBytes = new byte[bomBytes.Length + contentBytes.Length];
                Buffer.BlockCopy(bomBytes, 0, fileBytes, 0, bomBytes.Length);
                Buffer.BlockCopy(contentBytes, 0, fileBytes, bomBytes.Length, contentBytes.Length);

                File.WriteAllBytes(languageFilePath, fileBytes);
                DiagnosticLogger.Info("创建默认Language.sil成功");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("创建默认Language.sil失败", ex);
                throw;
            }
        }
    }
}
