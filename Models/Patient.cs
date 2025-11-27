using System;

namespace Dental.Models
{
    /// <summary>
    /// 患者信息数据实体
    /// </summary>
    public class Patient
    {
        /// <summary>
        /// 主键ID（数据库自增）
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 患者编号（唯一，NOT NULL）
        /// </summary>
        public int No { get; set; }

        /// <summary>
        /// 患者姓名（NOT NULL）
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 身份证号（可选）
        /// </summary>
        public string IdentityCard { get; set; }

        /// <summary>
        /// 联系电话（可选）
        /// </summary>
        public string Tel { get; set; }

        /// <summary>
        /// 创建时间（默认当前时间）
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 更新时间（默认当前时间）
        /// </summary>
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public Patient()
        {
            CreatedAt = DateTime.Now;
            UpdatedAt = DateTime.Now;
        }

        /// <summary>
        /// 带参数的构造函数
        /// </summary>
        /// <param name="no">患者编号</param>
        /// <param name="name">患者姓名</param>
        public Patient(int no, string name) : this()
        {
            No = no;
            Name = name;
        }

        /// <summary>
        /// 验证患者信息是否有效
        /// </summary>
        /// <returns>验证通过返回true，否则返回false</returns>
        public bool Validate()
        {
            // Name字段必须非空
            return !string.IsNullOrWhiteSpace(Name);
        }
    }
}
