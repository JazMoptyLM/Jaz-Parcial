using Jaz_Parcial;
using Jaz_Parcial.Data;
using Jaz_Parcial.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Globalization;
using Jaz_Parcial.Models;

namespace Jaz_Parcial.Data
{
    public class AlumnoRepositorySqlite : IAlumnoRepository
    {
        // Guardamos fechas como TEXT en formato ISO para evitar problemas regionales
        private const string DateFormat = "yyyy-MM-dd";

        public void Insert(Alumno alumno)
        {
            if (alumno == null) throw new ArgumentNullException("alumno");

            alumno.Normalizar();
            var valid = alumno.Validar();
            if (!valid.IsValid)
                throw new ApplicationException(string.Join("\n", valid.Errors.ToArray()));

            if (ExistsEmail(alumno.Email))
                throw new ApplicationException("El Email ya está registrado.");

            int edad = Alumno.CalcularEdad(alumno.FechaNacimiento, DateTime.Today);

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                const string sql = @"
                    INSERT INTO Alumnos (Nombre, Apellido, FechaNacimiento, Edad, Email, AñoIngreso)
                    VALUES (@Nombre, @Apellido, @FechaNacimiento, @Edad, @Email, @AñoIngreso);
                    SELECT last_insert_rowid();
                ";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", alumno.Nombre);
                    cmd.Parameters.AddWithValue("@Apellido", alumno.Apellido);
                    cmd.Parameters.AddWithValue("@FechaNacimiento", alumno.FechaNacimiento.ToString(DateFormat, CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@Edad", edad);
                    cmd.Parameters.AddWithValue("@Email", alumno.Email);
                    cmd.Parameters.AddWithValue("@AñoIngreso", alumno.AñoIngreso);

                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        alumno.Id = Convert.ToInt32(result);
                }
            }
        }

        public List<Alumno> GetAll()
        {
            var list = new List<Alumno>();
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                const string sql = @"
                    SELECT Id, Nombre, Apellido, FechaNacimiento, Edad, Email, AñoIngreso
                    FROM Alumnos
                    ORDER BY Apellido, Nombre;
                ";
                using (var cmd = new SQLiteCommand(sql, conn))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        list.Add(MapAlumno(rd));
                    }
                }
            }
            return list;
        }

        public Alumno GetById(int id)
        {
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                const string sql = @"
                    SELECT Id, Nombre, Apellido, FechaNacimiento, Edad, Email, AñoIngreso
                    FROM Alumnos
                    WHERE Id = @Id;
                ";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                            return MapAlumno(rd);
                    }
                }
            }
            // C# 7.3 permite devolver null como referencia
            return null;
        }

        public List<Alumno> Search(string texto)
        {
            var list = new List<Alumno>();
            if (texto == null) texto = string.Empty;
            string like = "%" + texto.Trim() + "%";

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                const string sql = @"
                    SELECT Id, Nombre, Apellido, FechaNacimiento, Edad, Email, AñoIngreso
                    FROM Alumnos
                    WHERE Nombre LIKE @q OR Apellido LIKE @q
                    ORDER BY Apellido, Nombre;
                ";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@q", like);
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            list.Add(MapAlumno(rd));
                        }
                    }
                }
            }
            return list;
        }

        public void Update(Alumno alumno)
        {
            if (alumno == null) throw new ArgumentNullException("alumno");
            if (alumno.Id <= 0) throw new ArgumentException("Id inválido para actualización.");

            alumno.Normalizar();
            var valid = alumno.Validar();
            if (!valid.IsValid)
                throw new ApplicationException(string.Join("\n", valid.Errors.ToArray()));

            if (ExistsEmail(alumno.Email, alumno.Id))
                throw new ApplicationException("El Email ya está registrado por otro alumno.");

            int edad = Alumno.CalcularEdad(alumno.FechaNacimiento, DateTime.Today);

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                const string sql = @"
                    UPDATE Alumnos
                    SET Nombre = @Nombre,
                        Apellido = @Apellido,
                        FechaNacimiento = @FechaNacimiento,
                        Edad = @Edad,
                        Email = @Email,
                        AñoIngreso = @AñoIngreso
                    WHERE Id = @Id;
                ";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", alumno.Nombre);
                    cmd.Parameters.AddWithValue("@Apellido", alumno.Apellido);
                    cmd.Parameters.AddWithValue("@FechaNacimiento", alumno.FechaNacimiento.ToString(DateFormat, CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@Edad", edad);
                    cmd.Parameters.AddWithValue("@Email", alumno.Email);
                    cmd.Parameters.AddWithValue("@AñoIngreso", alumno.AñoIngreso);
                    cmd.Parameters.AddWithValue("@Id", alumno.Id);

                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void Delete(int id)
        {
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                const string sql = @"DELETE FROM Alumnos WHERE Id = @Id;";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public bool ExistsEmail(string email, int excludeId = 0)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;

            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
                const string sql = @"
            SELECT 1
            FROM Alumnos
            WHERE Email = @Email AND (@ExcludeId = 0 OR Id <> @ExcludeId)
            LIMIT 1;
        ";
                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email.Trim().ToLowerInvariant());
                    cmd.Parameters.AddWithValue("@ExcludeId", excludeId);

                    object result = cmd.ExecuteScalar();
                    return result != null && result != DBNull.Value;
                }
            }
        }


        // -------- Helpers --------
        private static Alumno MapAlumno(IDataRecord r)
        {
            var a = new Alumno();
            a.Id = r["Id"] is DBNull ? 0 : Convert.ToInt32(r["Id"]);
            a.Nombre = r["Nombre"] == DBNull.Value ? string.Empty : r["Nombre"].ToString();
            a.Apellido = r["Apellido"] == DBNull.Value ? string.Empty : r["Apellido"].ToString();
            a.Email = r["Email"] == DBNull.Value ? string.Empty : r["Email"].ToString();
            a.AñoIngreso = r["AñoIngreso"] is DBNull ? 0 : Convert.ToInt32(r["AñoIngreso"]);

            // FechaNacimiento almacenada como TEXT ISO (yyyy-MM-dd)
            if (r["FechaNacimiento"] != DBNull.Value)
            {
                DateTime fn;
                var raw = r["FechaNacimiento"].ToString();
                if (DateTime.TryParseExact(raw, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out fn))
                    a.FechaNacimiento = fn;
                else
                    a.FechaNacimiento = Convert.ToDateTime(r["FechaNacimiento"]); // fallback
            }

            // Ignoramos Edad de DB para mostrar la calculada en tiempo real:
            // int edadDb = r["Edad"] is DBNull ? 0 : Convert.ToInt32(r["Edad"]);
            // a.Edad es calculada desde la propiedad del modelo.

            a.Normalizar();
            return a;
        }
    }
}

