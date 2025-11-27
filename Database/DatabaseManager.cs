using System;
using System.Data;
using System.Data.SQLite;
using System.IO;
using Dental.Utils;

namespace Dental.Database
{
    /// <summary>
    /// SQLite数据库管理器
    /// 管理数据库连接、初始化表结构、提供连接池
    /// </summary>
    public class DatabaseManager
    {
        private static DatabaseManager instance;
        private static readonly object lockObj = new object();

        private string dbFilePath = Path.Combine("Database", "Patient.db");
        private string connectionString;

        /// <summary>
        /// 单例实例
        /// </summary>
        public static DatabaseManager Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (lockObj)
                    {
                        if (instance == null)
                        {
                            instance = new DatabaseManager();
                        }
                    }
                }
                return instance;
            }
        }

        /// <summary>
        /// 数据库文件路径
        /// </summary>
        public string DbFilePath
        {
            get { return dbFilePath; }
        }

        /// <summary>
        /// 数据库连接字符串
        /// </summary>
        public string ConnectionString
        {
            get { return connectionString; }
        }

        /// <summary>
        /// 私有构造函数
        /// </summary>
        private DatabaseManager()
        {
            connectionString = $"Data Source={dbFilePath};Version=3;UTF8Encoding=True;";
        }

        /// <summary>
        /// 初始化数据库（创建文件和表）
        /// </summary>
        public void Initialize()
        {
            try
            {
                // 确保Database目录存在
                string dbDirectory = Path.GetDirectoryName(dbFilePath);
                FileHelper.EnsureDirectoryExists(dbDirectory);

                // 检查数据库文件是否存在
                bool dbExists = DatabaseExists();

                if (!dbExists)
                {
                    DiagnosticLogger.Info("数据库不存在，创建数据库文件");
                    SQLiteConnection.CreateFile(dbFilePath);
                }

                // 创建表结构
                CreateTables();

                DiagnosticLogger.Info("数据库初始化成功");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("数据库初始化失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 检查数据库是否存在
        /// </summary>
        /// <returns>存在返回true，否则返回false</returns>
        public bool DatabaseExists()
        {
            return File.Exists(dbFilePath);
        }

        /// <summary>
        /// 获取数据库连接
        /// </summary>
        /// <returns>SQLite连接对象</returns>
        public SQLiteConnection GetConnection()
        {
            try
            {
                SQLiteConnection connection = new SQLiteConnection(connectionString);
                connection.Open();

                // 启用外键约束（SQLite默认禁用）
                using (SQLiteCommand cmd = connection.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA foreign_keys = ON";
                    cmd.ExecuteNonQuery();
                }

                return connection;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("获取数据库连接失败", ex);
                throw;
            }
        }

        /// <summary>
        /// 创建表结构
        /// </summary>
        private void CreateTables()
        {
            using (SQLiteConnection conn = GetConnection())
            {
                using (SQLiteCommand cmd = conn.CreateCommand())
                {
                    // 创建Patients表
                    cmd.CommandText = @"
                        CREATE TABLE IF NOT EXISTS Patients (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            no INTEGER UNIQUE NOT NULL,
                            name TEXT NOT NULL,
                            identity_card TEXT,
                            tel TEXT,
                            created_at TEXT DEFAULT CURRENT_TIMESTAMP,
                            updated_at TEXT DEFAULT CURRENT_TIMESTAMP,
                            is_deleted INTEGER DEFAULT 0
                        );
                    ";
                    cmd.ExecuteNonQuery();

                    // 创建Images表
                    cmd.CommandText = @"
                        CREATE TABLE IF NOT EXISTS Images (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            patient_id INTEGER NOT NULL,
                            file_name TEXT NOT NULL,
                            file_path TEXT NOT NULL,
                            capture_date TEXT DEFAULT CURRENT_TIMESTAMP,
                            image_width INTEGER,
                            image_height INTEGER,
                            file_size INTEGER,
                            notes TEXT,
                            patient_deleted INTEGER DEFAULT 0,
                            FOREIGN KEY (patient_id) REFERENCES Patients(id) ON DELETE RESTRICT
                        );
                    ";
                    cmd.ExecuteNonQuery();

                    // 创建索引
                    cmd.CommandText = "CREATE UNIQUE INDEX IF NOT EXISTS idx_no ON Patients(no);";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "CREATE INDEX IF NOT EXISTS idx_name ON Patients(name);";
                    cmd.ExecuteNonQuery();

                    cmd.CommandText = "CREATE INDEX IF NOT EXISTS idx_patient_id ON Images(patient_id);";
                    cmd.ExecuteNonQuery();

                    DiagnosticLogger.Info("数据库表结构创建成功");
                }
            }
        }

        /// <summary>
        /// 执行非查询SQL语句
        /// </summary>
        /// <param name="sql">SQL语句</param>
        /// <param name="parameters">参数</param>
        /// <returns>受影响的行数</returns>
        public int ExecuteNonQuery(string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteConnection conn = GetConnection())
            {
                using (SQLiteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    if (parameters != null)
                    {
                        cmd.Parameters.AddRange(parameters);
                    }

                    return cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// 执行标量查询
        /// </summary>
        /// <param name="sql">SQL语句</param>
        /// <param name="parameters">参数</param>
        /// <returns>查询结果</returns>
        public object ExecuteScalar(string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteConnection conn = GetConnection())
            {
                using (SQLiteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    if (parameters != null)
                    {
                        cmd.Parameters.AddRange(parameters);
                    }

                    return cmd.ExecuteScalar();
                }
            }
        }

        /// <summary>
        /// 执行查询并返回DataReader
        /// </summary>
        /// <param name="sql">SQL语句</param>
        /// <param name="parameters">参数</param>
        /// <returns>DataReader对象</returns>
        public SQLiteDataReader ExecuteReader(string sql, params SQLiteParameter[] parameters)
        {
            // 注意：调用者需要负责释放connection
            SQLiteConnection conn = GetConnection();
            try
            {
                SQLiteCommand cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                if (parameters != null)
                {
                    cmd.Parameters.AddRange(parameters);
                }

                return cmd.ExecuteReader(CommandBehavior.CloseConnection);
            }
            catch
            {
                conn.Dispose();
                throw;
            }
        }
    }
}
