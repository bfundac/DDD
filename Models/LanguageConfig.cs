using System;

namespace Dental.Models
{
    /// <summary>
    /// 多语言文本配置
    /// </summary>
    public class LanguageConfig
    {
        /// <summary>
        /// 控件名称（如Button_Add）
        /// </summary>
        public string ControlName { get; set; }

        /// <summary>
        /// 属性名称（如Text或Caption）
        /// </summary>
        public string PropertyName { get; set; }

        /// <summary>
        /// 5种语言文本数组
        /// 索引: 0=英语, 1=简体中文, 2=繁体中文, 3=西班牙语, 4=德语
        /// </summary>
        public string[] Texts { get; set; }

        /// <summary>
        /// 带参数的构造函数
        /// </summary>
        /// <param name="controlName">控件名称</param>
        /// <param name="propertyName">属性名称</param>
        /// <param name="texts">5种语言文本数组</param>
        public LanguageConfig(string controlName, string propertyName, string[] texts)
        {
            if (texts == null || texts.Length != 5)
            {
                throw new ArgumentException("Texts数组长度必须为5");
            }

            ControlName = controlName;
            PropertyName = propertyName;
            Texts = texts;
        }

        /// <summary>
        /// 获取指定语言的文本
        /// </summary>
        /// <param name="languageIndex">语言索引 (0=英语, 1=简体中文, 2=繁体中文, 3=西班牙语, 4=德语)</param>
        /// <returns>对应语言的文本</returns>
        public string GetText(int languageIndex)
        {
            if (languageIndex < 0 || languageIndex >= 5)
            {
                throw new ArgumentOutOfRangeException(nameof(languageIndex), "语言索引必须在0-4之间");
            }

            return Texts[languageIndex];
        }
    }
}
