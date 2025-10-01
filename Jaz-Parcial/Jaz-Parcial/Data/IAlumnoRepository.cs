using System.Collections.Generic;
using Jaz_Parcial.Models;

namespace Jaz_Parcial.Data
{
    public interface IAlumnoRepository
    {
        // Alta
        void Insert(Alumno alumno);

        // Lectura
        List<Alumno> GetAll();
        Alumno GetById(int id);
        List<Alumno> Search(string texto); // Buscar por nombre o apellido

        // Modificación
        void Update(Alumno alumno);

        // Baja
        void Delete(int id);

        // Validación de unicidad de email
        bool ExistsEmail(string email, int excludeId = 0);

    }
}

