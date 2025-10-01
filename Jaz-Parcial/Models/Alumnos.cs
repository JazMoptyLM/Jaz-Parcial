using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Jaz_Parcial.Models
{
    public class Alumno
    {
        // PK autoincremental (lo llena la DB en el alta)
        public int Id { get; set; }

        // Requeridos
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public DateTime FechaNacimiento { get; set; } = DateTime.Today;
        public string Email { get; set; } = string.Empty;
        public int AñoIngreso { get; set; }

        // Calculado (NO se setea manualmente)
        public int Edad => CalcularEdad(FechaNacimiento, DateTime.Today);

        public Alumno() { }

        public Alumno(string nombre, string apellido, DateTime fechaNacimiento, string email, int añoIngreso)
        {
            Nombre = nombre;
            Apellido = apellido;
            FechaNacimiento = fechaNacimiento;
            Email = email;
            AñoIngreso = añoIngreso;
            Normalizar();
        }

        public void Normalizar()
        {
            Nombre = (Nombre ?? string.Empty).Trim();
            Apellido = (Apellido ?? string.Empty).Trim();
            Email = (Email ?? string.Empty).Trim().ToLowerInvariant();
        }

        public (bool IsValid, List<string> Errors) Validar()
        {
            var errores = new List<string>();

            // Requeridos
            if (string.IsNullOrWhiteSpace(Nombre)) errores.Add("El Nombre es obligatorio.");
            if (string.IsNullOrWhiteSpace(Apellido)) errores.Add("El Apellido es obligatorio.");
            if (FechaNacimiento == default) errores.Add("La Fecha de Nacimiento es obligatoria.");

            // Fecha no futura
            if (FechaNacimiento.Date > DateTime.Today)
                errores.Add("La Fecha de Nacimiento no puede ser futura.");

            // Email (la unicidad se valida en la capa de datos; aquí validamos formato básico)
            if (!string.IsNullOrWhiteSpace(Email) && !ExistsEmail(Email))
                errores.Add("El Email no tiene un formato válido.");

            // AñoIngreso: > 2000 y <= año actual
            var añoActual = DateTime.Today.Year;
            if (AñoIngreso <= 2000 || AñoIngreso > añoActual)
                errores.Add($"El Año de Ingreso debe ser > 2000 y <= {añoActual}.");

            // Edad derivada no negativa (protección adicional)
            if (Edad < 0)
                errores.Add("La Edad calculada no puede ser negativa. Verifique la Fecha de Nacimiento.");

            return (errores.Count == 0, errores);
        }

        public override string ToString()
        {
            return $"{Id} - {Apellido}, {Nombre} ({Email}) - Ingreso: {AñoIngreso} - Edad: {Edad}";
        }

        // ---------- Helpers ----------
        public static int CalcularEdad(DateTime nacimiento, DateTime hoy)
        {
            int edad = hoy.Year - nacimiento.Year;
            if (nacimiento.Date > hoy.AddYears(-edad)) edad--;
            return edad;
        }

        public static bool ExistsEmail(string email)
        {
            // Regex sencilla (suficiente para validar formato). La unicidad se verifica en DB.
            var re = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                               RegexOptions.Compiled | RegexOptions.IgnoreCase);
            return re.IsMatch(email);
        }

        // Mapeo desde un data record (útil al leer con SQLiteDataReader)
        public static Alumno FromRecord(IDataRecord r)
        {
            // Asume nombres de columnas tal cual la tabla: Id, Nombre, Apellido, FechaNacimiento, Edad, Email, AñoIngreso
            return new Alumno
            {
                Id = r["Id"] is DBNull ? 0 : Convert.ToInt32(r["Id"]),
                Nombre = r["Nombre"]?.ToString() ?? string.Empty,
                Apellido = r["Apellido"]?.ToString() ?? string.Empty,
                FechaNacimiento = r["FechaNacimiento"] is DBNull
                    ? DateTime.Today
                    : Convert.ToDateTime(r["FechaNacimiento"]),
                // Edad es calculada, pero si querés mostrar la de DB podés ignorarla o compararla
                Email = r["Email"]?.ToString() ?? string.Empty,
                AñoIngreso = r["AñoIngreso"] is DBNull ? 0 : Convert.ToInt32(r["AñoIngreso"])
            };
        }
    }
}
