using System;
using System.Collections.Generic;
using System.Data.SQLite;
using Dental.Models;
using Dental.Utils;

namespace Dental.Database
{
    /// <summary>
    /// 图像记录数据访问类
    /// 提供图像记录的增删改查操作
    /// </summary>
    public class ImageRepository
    {
        private DatabaseManager dbManager;

        /// <summary>
        /// 构造函数
        /// </summary>
        public ImageRepository()
        {
            dbManager = DatabaseManager.Instance;
        }

        /// <summary>
        /// 添加图像记录
        /// </summary>
        /// <param name="imageInfo">图像信息对象</param>
        /// <returns>新记录ID</returns>
        public int Add(ImageInfo imageInfo)
        {
            try
            {
                imageInfo.CaptureDate = DateTime.Now;

                string sql = @"
                    INSERT INTO Images (patient_id, file_name, file_path, capture_date,
                                       image_width, image_height, file_size, notes, patient_deleted)
                    VALUES (@patient_id, @file_name, @file_path, @capture_date,
                           @image_width, @image_height, @file_size, @notes, @patient_deleted);
                    SELECT last_insert_rowid();
                ";

                object result = dbManager.ExecuteScalar(sql,
                    new SQLiteParameter("@patient_id", imageInfo.PatientId),
                    new SQLiteParameter("@file_name", imageInfo.FileName),
                    new SQLiteParameter("@file_path", imageInfo.FilePath),
                    new SQLiteParameter("@capture_date", imageInfo.CaptureDate.ToString("yyyy-MM-dd HH:mm:ss")),
                    new SQLiteParameter("@image_width", imageInfo.ImageWidth),
                    new SQLiteParameter("@image_height", imageInfo.ImageHeight),
                    new SQLiteParameter("@file_size", imageInfo.FileSize),
                    new SQLiteParameter("@notes", imageInfo.Notes ?? (object)DBNull.Value),
                    new SQLiteParameter("@patient_deleted", imageInfo.PatientDeleted ? 1 : 0)
                );

                int newId = Convert.ToInt32(result);
                imageInfo.Id = newId;

                DiagnosticLogger.Info($"添加图像记录成功：ID={newId}, PatientID={imageInfo.PatientId}, FileName={imageInfo.FileName}");
                return newId;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"添加图像记录失败：PatientID={imageInfo.PatientId}, FileName={imageInfo.FileName}", ex);
                throw;
            }
        }

        /// <summary>
        /// 删除图像记录（仅删除数据库记录，不删除物理文件）
        /// </summary>
        /// <param name="id">图像记录ID</param>
        /// <returns>删除成功返回true</returns>
        public bool Delete(int id)
        {
            try
            {
                string sql = "DELETE FROM Images WHERE id = @id;";
                int rowsAffected = dbManager.ExecuteNonQuery(sql, new SQLiteParameter("@id", id));

                bool success = rowsAffected > 0;
                if (success)
                {
                    DiagnosticLogger.Info($"删除图像记录成功：ID={id}");
                }
                else
                {
                    DiagnosticLogger.Warning($"删除图像记录失败（未找到记录）：ID={id}");
                }

                return success;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"删除图像记录失败：ID={id}", ex);
                throw;
            }
        }

        /// <summary>
        /// 根据ID查询图像记录
        /// </summary>
        /// <param name="id">图像记录ID</param>
        /// <returns>图像信息对象，未找到返回null</returns>
        public ImageInfo GetById(int id)
        {
            try
            {
                string sql = "SELECT * FROM Images WHERE id = @id;";
                using (SQLiteDataReader reader = dbManager.ExecuteReader(sql, new SQLiteParameter("@id", id)))
                {
                    if (reader.Read())
                    {
                        return MapImageInfo(reader);
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"查询图像记录失败：ID={id}", ex);
                throw;
            }
        }

        /// <summary>
        /// 根据患者ID查询所有图像记录
        /// </summary>
        /// <param name="patientId">患者ID</param>
        /// <param name="includeDeleted">是否包含patient_deleted=1的记录</param>
        /// <returns>图像信息列表</returns>
        public List<ImageInfo> GetByPatientId(int patientId, bool includeDeleted = false)
        {
            try
            {
                string sql = "SELECT * FROM Images WHERE patient_id = @patient_id";

                if (!includeDeleted)
                {
                    sql += " AND patient_deleted = 0";
                }

                sql += " ORDER BY capture_date ASC;";

                List<ImageInfo> images = new List<ImageInfo>();
                using (SQLiteDataReader reader = dbManager.ExecuteReader(sql, new SQLiteParameter("@patient_id", patientId)))
                {
                    while (reader.Read())
                    {
                        images.Add(MapImageInfo(reader));
                    }
                }

                DiagnosticLogger.Debug($"查询患者图像记录完成：PatientID={patientId}, 数量={images.Count}, 包含已删除={includeDeleted}");
                return images;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"查询患者图像记录失败：PatientID={patientId}", ex);
                throw;
            }
        }

        /// <summary>
        /// 软删除图像记录（仅标记删除，不删除数据库记录和物理文件）
        /// </summary>
        /// <param name="id">图像记录ID</param>
        /// <returns>删除成功返回true</returns>
        public bool SoftDelete(int id)
        {
            try
            {
                string sql = "UPDATE Images SET patient_deleted = 1 WHERE id = @id;";
                int rowsAffected = dbManager.ExecuteNonQuery(sql, new SQLiteParameter("@id", id));

                bool success = rowsAffected > 0;
                if (success)
                {
                    DiagnosticLogger.Info($"软删除图像记录成功：ID={id}");
                }
                else
                {
                    DiagnosticLogger.Warning($"软删除图像记录失败（未找到记录）：ID={id}");
                }

                return success;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"软删除图像记录失败：ID={id}", ex);
                throw;
            }
        }

        /// <summary>
        /// 标记患者已删除（批量更新）
        /// </summary>
        /// <param name="patientId">患者ID</param>
        /// <returns>更新成功返回true</returns>
        public bool MarkPatientDeleted(int patientId)
        {
            try
            {
                string sql = "UPDATE Images SET patient_deleted = 1 WHERE patient_id = @patient_id;";
                int rowsAffected = dbManager.ExecuteNonQuery(sql, new SQLiteParameter("@patient_id", patientId));

                DiagnosticLogger.Info($"标记患者图像已删除：PatientID={patientId}, 影响行数={rowsAffected}");
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"标记患者图像已删除失败：PatientID={patientId}", ex);
                throw;
            }
        }

        /// <summary>
        /// 获取图像数量
        /// </summary>
        /// <param name="patientId">患者ID</param>
        /// <param name="includeDeleted">是否包含patient_deleted=1的记录</param>
        /// <returns>图像数量</returns>
        public int GetImageCount(int patientId, bool includeDeleted = false)
        {
            try
            {
                string sql = "SELECT COUNT(*) FROM Images WHERE patient_id = @patient_id";

                if (!includeDeleted)
                {
                    sql += " AND patient_deleted = 0";
                }

                sql += ";";

                object result = dbManager.ExecuteScalar(sql, new SQLiteParameter("@patient_id", patientId));
                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"获取图像数量失败：PatientID={patientId}", ex);
                throw;
            }
        }

        /// <summary>
        /// 从DataReader映射ImageInfo对象
        /// </summary>
        /// <param name="reader">DataReader</param>
        /// <returns>ImageInfo对象</returns>
        private ImageInfo MapImageInfo(SQLiteDataReader reader)
        {
            ImageInfo imageInfo = new ImageInfo
            {
                Id = Convert.ToInt32(reader["id"]),
                PatientId = Convert.ToInt32(reader["patient_id"]),
                FileName = reader["file_name"].ToString(),
                FilePath = reader["file_path"].ToString(),
                CaptureDate = DateTime.Parse(reader["capture_date"].ToString()),
                ImageWidth = reader["image_width"] == DBNull.Value ? 0 : Convert.ToInt32(reader["image_width"]),
                ImageHeight = reader["image_height"] == DBNull.Value ? 0 : Convert.ToInt32(reader["image_height"]),
                FileSize = reader["file_size"] == DBNull.Value ? 0 : Convert.ToInt64(reader["file_size"]),
                Notes = reader["notes"] == DBNull.Value ? null : reader["notes"].ToString(),
                PatientDeleted = Convert.ToInt32(reader["patient_deleted"]) == 1
            };

            return imageInfo;
        }
    }
}
