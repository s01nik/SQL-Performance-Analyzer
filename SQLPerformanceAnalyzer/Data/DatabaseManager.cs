using System;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace SQLPerformanceAnalyzer.Data
{
    public static class DatabaseManager
    {
        private static string _dbFile = "history.db";
        private static string _connString = $"Data Source={_dbFile};Version=3;";

        public static void Initialize()
        {
            using (var conn = new SQLiteConnection(_connString))
            {
                conn.Open();
                string sql = @"CREATE TABLE IF NOT EXISTS History (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT, 
                                QueryText TEXT, 
                                Score REAL, 
                                Date TEXT)";
                using (var cmd = new SQLiteCommand(sql, conn)) cmd.ExecuteNonQuery();
            }
        }

        public static int Save(string query, double score)
        {
            using (var conn = new SQLiteConnection(_connString))
            {
                conn.Open();

                string sql = @"
        INSERT INTO History (QueryText, Score, Date)
        VALUES (@q, @s, @d);

        SELECT last_insert_rowid();
        ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@q", query);
                    cmd.Parameters.AddWithValue("@s", score);
                    cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));

                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public static DataTable GetHistory()
        {
            var dt = new DataTable();
            using (var conn = new SQLiteConnection(_connString))
            {
                conn.Open();
                string sql = "SELECT Id, QueryText, Score, Date FROM History ORDER BY Id DESC";
                using (var adapter = new SQLiteDataAdapter(sql, conn)) adapter.Fill(dt);
            }
            return dt;
        }
    }
}