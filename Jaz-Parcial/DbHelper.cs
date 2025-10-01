using System;
using System.Data.SQLite;
using System.IO;


namespace Jaz_Parcial
{
    public static class DbHelper
    {
        private static string dbFile = "Escuela.db";

        private static string connectionString = $"Data Source={dbFile};Version=3;";

        public static SQLiteConnection GetConnection()
        {
            if (!File.Exists(dbFile))
            {
                SQLiteConnection.CreateFile(dbFile);
                CreateTables();
            }
            return new SQLiteConnection(connectionString);
        }

        private static void CreateTables()
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();

                string sql = @"
                CREATE TABLE IF NOT EXISTS Alumnos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nombre TEXT NOT NULL,
                    Apellido TEXT NOT NULL,
                    FechaNacimiento DATE NOT NULL,
                    Edad INTEGER NOT NULL,
                    Email TEXT UNIQUE,
                    AñoIngreso INTEGER NOT NULL
                );
            ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
