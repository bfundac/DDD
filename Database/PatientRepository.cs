using System;
using System.Collections.Generic;
using System.Data.SQLite;
using Dental.Models;
using Dental.Utils;

namespace Dental.Database
{
    /// <summary>
    /// 患者数据访问类
    /// 提供患者数据的增删改查操作
    /// </summary>
    public class PatientRepository
    {
        private DatabaseManager dbManager;

        /// <summary>
        /// 构造函数
        /// </summary>
        public PatientRepository()
        {
            dbManager = DatabaseManager.Instance;
        }

        /// <summary>
        /// 添加患者（自动生成NO）
        /// </summary>
        /// <param name="patient">患者对象</param>
        /// <returns>新患者ID</returns>
        public int Add(Patient patient)
        {
            try
            {
                // 自动生成NO
                int maxNo = GetMaxNo();
                patient.No = (maxNo == 0) ? 1 : maxNo + 1;

                // 设置时间戳
                patient.CreatedAt = DateTime.Now;
                patient.UpdatedAt = DateTime.Now;

                // 插入数据
                string sql = @"
                    INSERT INTO Patients (no, name, identity_card, tel, created_at, updated_at)
                    VALUES (@no, @name, @identity_card, @tel, @created_at, @updated_at);
                    SELECT last_insert_rowid();
                ";

                object result = dbManager.ExecuteScalar(sql,
                    new SQLiteParameter("@no", patient.No),
                    new SQLiteParameter("@name", patient.Name),
                    new SQLiteParameter("@identity_card", patient.IdentityCard ?? (object)DBNull.Value),
                    new SQLiteParameter("@tel", patient.Tel ?? (object)DBNull.Value),
                    new SQLiteParameter("@created_at", patient.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")),
                    new SQLiteParameter("@updated_at", patient.UpdatedAt.ToString("yyyy-MM-dd HH:mm:ss"))
                );

                int newId = Convert.ToInt32(result);
                patient.Id = newId;

                DiagnosticLogger.Info($"添加患者成功：ID={newId}, NO={patient.No}, Name={patient.Name}");
                return newId;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"添加患者失败：Name={patient.Name}", ex);
                throw;
            }
        }

        /// <summary>
        /// 更新患者信息
        /// </summary>
        /// <param name="patient">患者对象</param>
        /// <returns>更新成功返回true</returns>
        public bool Update(Patient patient)
        {
            try
            {
                patient.UpdatedAt = DateTime.Now;

                string sql = @"
                    UPDATE Patients
                    SET name = @name,
                        identity_card = @identity_card,
                        tel = @tel,
                        updated_at = @updated_at
                    WHERE id = @id;
                ";

                int rowsAffected = dbManager.ExecuteNonQuery(sql,
                    new SQLiteParameter("@name", patient.Name),
                    new SQLiteParameter("@identity_card", patient.IdentityCard ?? (object)DBNull.Value),
                    new SQLiteParameter("@tel", patient.Tel ?? (object)DBNull.Value),
                    new SQLiteParameter("@updated_at", patient.UpdatedAt.ToString("yyyy-MM-dd HH:mm:ss")),
                    new SQLiteParameter("@id", patient.Id)
                );

                bool success = rowsAffected > 0;
                if (success)
                {
                    DiagnosticLogger.Info($"更新患者成功：ID={patient.Id}, Name={patient.Name}");
                }
                else
                {
                    DiagnosticLogger.Warning($"更新患者失败（未找到记录）：ID={patient.Id}");
                }

                return success;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"更新患者失败：ID={patient.Id}", ex);
                throw;
            }
        }

        /// <summary>
        /// 删除患者（软删除：标记is_deleted=1）
        /// </summary>
        /// <param name="id">患者ID</param>
        /// <returns>删除成功返回true</returns>
        public bool Delete(int id)
        {
            SQLiteConnection conn = null;
            SQLiteTransaction transaction = null;

            try
            {
                conn = dbManager.GetConnection();
                transaction = conn.BeginTransaction();

                // 1. 更新Images表，标记patient_deleted=1
                string updateImagesSql = "UPDATE Images SET patient_deleted = 1 WHERE patient_id = @patient_id;";
                using (SQLiteCommand cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = updateImagesSql;
                    cmd.Parameters.AddWithValue("@patient_id", id);
                    cmd.ExecuteNonQuery();
                }

                // 2. 软删除Patients表记录（标记is_deleted=1）
                string softDeletePatientSql = "UPDATE Patients SET is_deleted = 1 WHERE id = @id;";
                using (SQLiteCommand cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = softDeletePatientSql;
                    cmd.Parameters.AddWithValue("@id", id);
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        transaction.Rollback();
                        DiagnosticLogger.Warning($"删除患者失败（未找到记录）：ID={id}");
                        return false;
                    }
                }

                // 3. 提交事务
                transaction.Commit();
                DiagnosticLogger.Info($"删除患者成功：ID={id}");
                return true;
            }
            catch (Exception ex)
            {
                // 回滚事务
                if (transaction != null)
                {
                    try
                    {
                        transaction.Rollback();
                        DiagnosticLogger.Info($"删除患者事务已回滚：ID={id}");
                    }
                    catch (Exception rollbackEx)
                    {
                        DiagnosticLogger.Error("事务回滚失败", rollbackEx);
                    }
                }

                DiagnosticLogger.Error($"删除患者失败：ID={id}", ex);
                return false;
            }
            finally
            {
                if (transaction != null)
                {
                    transaction.Dispose();
                }
                if (conn != null)
                {
                    conn.Dispose();
                }
            }
        }

        /// <summary>
        /// 根据ID查询患者
        /// </summary>
        /// <param name="id">患者ID</param>
        /// <returns>患者对象，未找到返回null</returns>
        public Patient GetById(int id)
        {
            try
            {
                string sql = "SELECT * FROM Patients WHERE id = @id;";
                using (SQLiteDataReader reader = dbManager.ExecuteReader(sql, new SQLiteParameter("@id", id)))
                {
                    if (reader.Read())
                    {
                        return MapPatient(reader);
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"查询患者失败：ID={id}", ex);
                throw;
            }
        }

        /// <summary>
        /// 根据NO查询患者
        /// </summary>
        /// <param name="no">患者编号</param>
        /// <returns>患者对象，未找到返回null</returns>
        public Patient GetByNo(int no)
        {
            try
            {
                string sql = "SELECT * FROM Patients WHERE no = @no AND is_deleted = 0;";
                using (SQLiteDataReader reader = dbManager.ExecuteReader(sql, new SQLiteParameter("@no", no)))
                {
                    if (reader.Read())
                    {
                        return MapPatient(reader);
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"查询患者失败：NO={no}", ex);
                throw;
            }
        }

        /// <summary>
        /// 搜索患者（多字段且关系）
        /// </summary>
        /// <param name="no">患者编号（可选）</param>
        /// <param name="name">患者姓名（可选）</param>
        /// <param name="idCard">身份证号（可选）</param>
        /// <param name="tel">电话（可选）</param>
        /// <returns>患者列表</returns>
        public List<Patient> Search(string no, string name, string idCard, string tel)
        {
            try
            {
                List<string> conditions = new List<string>();
                List<SQLiteParameter> parameters = new List<SQLiteParameter>();

                // 动态构造WHERE子句
                if (!string.IsNullOrWhiteSpace(no) && int.TryParse(no, out int noValue))
                {
                    conditions.Add("no = @no");
                    parameters.Add(new SQLiteParameter("@no", noValue));
                }

                if (!string.IsNullOrWhiteSpace(name))
                {
                    conditions.Add("name LIKE @name");
                    parameters.Add(new SQLiteParameter("@name", $"%{name}%"));
                }

                if (!string.IsNullOrWhiteSpace(idCard))
                {
                    conditions.Add("identity_card LIKE @identity_card");
                    parameters.Add(new SQLiteParameter("@identity_card", $"%{idCard}%"));
                }

                if (!string.IsNullOrWhiteSpace(tel))
                {
                    conditions.Add("tel LIKE @tel");
                    parameters.Add(new SQLiteParameter("@tel", $"%{tel}%"));
                }

                // 始终过滤已删除的患者
                conditions.Add("is_deleted = 0");

                // 构造SQL
                string sql = "SELECT * FROM Patients WHERE " + string.Join(" AND ", conditions);
                sql += " ORDER BY no DESC;";

                // 执行查询
                List<Patient> patients = new List<Patient>();
                using (SQLiteDataReader reader = dbManager.ExecuteReader(sql, parameters.ToArray()))
                {
                    while (reader.Read())
                    {
                        patients.Add(MapPatient(reader));
                    }
                }

                DiagnosticLogger.Debug($"搜索患者完成，结果数量：{patients.Count}");
                return patients;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("搜索患者失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 获取最大NO值
        /// </summary>
        /// <returns>最大NO值，数据库为空返回0</returns>
        public int GetMaxNo()
        {
            try
            {
                string sql = "SELECT IFNULL(MAX(no), 0) FROM Patients;";
                object result = dbManager.ExecuteScalar(sql);
                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("获取最大NO失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 获取所有患者（分页可选）
        /// </summary>
        /// <param name="pageIndex">页码（从0开始）</param>
        /// <param name="pageSize">每页数量</param>
        /// <returns>患者列表</returns>
        public List<Patient> GetAll(int pageIndex = 0, int pageSize = 100)
        {
            try
            {
                string sql = "SELECT * FROM Patients WHERE is_deleted = 0 ORDER BY no DESC LIMIT @limit OFFSET @offset;";
                List<Patient> patients = new List<Patient>();

                using (SQLiteDataReader reader = dbManager.ExecuteReader(sql,
                    new SQLiteParameter("@limit", pageSize),
                    new SQLiteParameter("@offset", pageIndex * pageSize)))
                {
                    while (reader.Read())
                    {
                        patients.Add(MapPatient(reader));
                    }
                }

                return patients;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("获取所有患者失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 从DataReader映射Patient对象
        /// </summary>
        /// <param name="reader">DataReader</param>
        /// <returns>Patient对象</returns>
        private Patient MapPatient(SQLiteDataReader reader)
        {
            Patient patient = new Patient
            {
                Id = Convert.ToInt32(reader["id"]),
                No = Convert.ToInt32(reader["no"]),
                Name = reader["name"].ToString(),
                IdentityCard = reader["identity_card"] == DBNull.Value ? null : reader["identity_card"].ToString(),
                Tel = reader["tel"] == DBNull.Value ? null : reader["tel"].ToString(),
                CreatedAt = DateTime.Parse(reader["created_at"].ToString()),
                UpdatedAt = DateTime.Parse(reader["updated_at"].ToString())
            };

            return patient;
        }
    }
}
