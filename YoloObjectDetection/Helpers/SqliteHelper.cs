using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using YoloObjectDetection.Data;

namespace YoloObjectDetection.Helpers
{
    public static class SqliteHelper
    {
        // Reflection-based helper: tries to use Microsoft.Data.Sqlite or System.Data.SQLite at runtime.
        public static IEnumerable<Record> QueryRecords(string dbPath, string nameLike, DateTime start, DateTime end)
        {
            if (string.IsNullOrEmpty(dbPath) || !File.Exists(dbPath))
                throw new FileNotFoundException("SQLite database file not found", dbPath);

            // Prepare SQL with simple escaping (nameLike inserted as literal)
            string whereName = string.IsNullOrEmpty(nameLike) ? "1=1" : $"Name LIKE '%{EscapeSql(nameLike)}%'";
            var startIso = start.ToString("o", CultureInfo.InvariantCulture);
            var endIso = end.ToString("o", CultureInfo.InvariantCulture);
            string sql = $@"SELECT Name, Similarity, Position, RecognizeTime, OriginalFileName, ImagePath
FROM Detections
WHERE {whereName}
  AND (RecognizeTime BETWEEN '{EscapeSql(startIso)}' AND '{EscapeSql(endIso)}')
ORDER BY RecognizeTime DESC
LIMIT 2000";

            // Try to load Microsoft.Data.Sqlite first, then System.Data.SQLite
            Assembly asm = null;
            Type connType = null;
            try
            {
                asm = Assembly.Load(new AssemblyName("Microsoft.Data.Sqlite"));
                connType = asm.GetType("Microsoft.Data.Sqlite.SqliteConnection");
            }
            catch { }

            if (connType == null)
            {
                try
                {
                    asm = Assembly.Load(new AssemblyName("System.Data.SQLite"));
                    connType = asm.GetType("System.Data.SQLite.SQLiteConnection");
                }
                catch { }
            }

            if (connType == null)
                throw new InvalidOperationException("未找到 SQLite 提供程序。请在项目中添加 Microsoft.Data.Sqlite 或 System.Data.SQLite 包。");

            var list = new List<Record>();
            var conn = Activator.CreateInstance(connType, new object[] { $"Data Source={dbPath}" });
            dynamic dconn = conn;
            dconn.Open();
            try
            {
                dynamic cmd = dconn.CreateCommand();
                cmd.CommandText = sql;
                dynamic reader = cmd.ExecuteReader();
                while ((bool)reader.Read())
                {
                    var r = new Record();
                    r.Name = GetStringSafe(reader, 0);
                    r.Similarity = GetDoubleSafe(reader, 1);
                    r.Position = GetStringSafe(reader, 2);
                    var timeStr = GetStringSafe(reader, 3);
                    if (!string.IsNullOrEmpty(timeStr))
                    {
                        DateTime dt;
                        if (DateTime.TryParse(timeStr, null, DateTimeStyles.RoundtripKind, out dt))
                            r.RecognizeTime = dt;
                        else
                        {
                            long ticks;
                            if (long.TryParse(timeStr, out ticks))
                                r.RecognizeTime = DateTime.FromFileTimeUtc(ticks);
                            else
                                r.RecognizeTime = DateTime.MinValue;
                        }
                    }
                    r.OriginalFileName = GetStringSafe(reader, 4);
                    r.ImagePath = GetStringSafe(reader, 5);
                    list.Add(r);
                }
            }
            finally
            {
                try { dconn.Close(); } catch { }
            }

            return list;
        }

        private static string EscapeSql(string s)
        {
            return s.Replace("'", "''");
        }

        private static string GetStringSafe(dynamic reader, int idx)
        {
            try
            {
                if ((bool)reader.IsDBNull(idx)) return null;
                return (string)reader.GetString(idx);
            }
            catch
            {
                try
                {
                    var v = reader.GetValue(idx);
                    return v?.ToString();
                }
                catch { return null; }
            }
        }

        private static double GetDoubleSafe(dynamic reader, int idx)
        {
            try
            {
                if ((bool)reader.IsDBNull(idx)) return 0;
                return (double)reader.GetDouble(idx);
            }
            catch
            {
                try
                {
                    var v = reader.GetValue(idx);
                    if (v == null) return 0;
                    double d;
                    if (double.TryParse(v.ToString(), out d)) return d;
                }
                catch { }
                return 0;
            }
        }
    }
}

