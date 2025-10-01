using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Jaz_Parcial.Data;   
using Jaz_Parcial.Models;    

namespace Jaz_Parcial
{
    public partial class Form1 : Form
    {
        private readonly IAlumnoRepository _repo = new AlumnoRepositorySqlite();
        private List<Alumno> _alumnos = new List<Alumno>();

        public Form1()
        {
            InitializeComponent();

            // Valores iniciales y eventos
            numAnioIngreso.Minimum = 2001;
            numAnioIngreso.Maximum = DateTime.Today.Year;
            numAnioIngreso.Value = DateTime.Today.Year;

            btnAgregar.Click += btnAgregar_Click;
            btnModificar.Click += btnModificar_Click;
            btnEliminar.Click += btnEliminar_Click;
            btnLimpiar.Click += btnLimpiar_Click;
            txtBuscar.TextChanged += txtBuscar_TextChanged;
            dgvAlumnos.SelectionChanged += dgvAlumnos_SelectionChanged;

            // Config del grid (por si no lo hiciste en diseñador)
            dgvAlumnos.AutoGenerateColumns = false;
            dgvAlumnos.MultiSelect = false;
            dgvAlumnos.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvAlumnos.ReadOnly = true;
            dgvAlumnos.AllowUserToAddRows = false;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Asegurar DB creada (como ya tenías)
            using (var conn = DbHelper.GetConnection())
            {
                conn.Open();
            }

            CargarAlumnos();
        }

        // ----------------- CRUD UI -----------------

        private void CargarAlumnos()
        {
            try
            {
                _alumnos = _repo.GetAll();
                RefrescarGrid(_alumnos);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar alumnos: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefrescarGrid(List<Alumno> datos)
        {
            dgvAlumnos.DataSource = null;
            dgvAlumnos.DataSource = datos;
        }

        private void btnAgregar_Click(object sender, EventArgs e)
        {
            try
            {
                var alumno = ObtenerAlumnoDesdeFormulario();
                var valid = alumno.Validar();
                if (!valid.IsValid)
                {
                    MessageBox.Show(string.Join("\n", valid.Errors.ToArray()), "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (_repo.ExistsEmail(alumno.Email))
                {
                    MessageBox.Show("El email ya está registrado.", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _repo.Insert(alumno);
                CargarAlumnos();
                LimpiarFormulario();
                MessageBox.Show("Alumno agregado correctamente.", "OK",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo agregar el alumno: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnModificar_Click(object sender, EventArgs e)
        {
            var sel = ObtenerSeleccionado();
            if (sel == null)
            {
                MessageBox.Show("Seleccioná un alumno de la lista.", "Atención",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var alumno = ObtenerAlumnoDesdeFormulario();
                alumno.Id = sel.Id; // mantener el Id
                var valid = alumno.Validar();
                if (!valid.IsValid)
                {
                    MessageBox.Show(string.Join("\n", valid.Errors.ToArray()), "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (_repo.ExistsEmail(alumno.Email, alumno.Id))
                {
                    MessageBox.Show("El email ya está registrado por otro alumno.", "Validación",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _repo.Update(alumno);
                CargarAlumnos();
                MessageBox.Show("Alumno modificado correctamente.", "OK",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo modificar el alumno: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            var sel = ObtenerSeleccionado();
            if (sel == null)
            {
                MessageBox.Show("Seleccioná un alumno de la lista.", "Atención",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirm = MessageBox.Show($"¿Eliminar a {sel.Apellido}, {sel.Nombre}?",
                "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                _repo.Delete(sel.Id);
                CargarAlumnos();
                LimpiarFormulario();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo eliminar el alumno: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            try
            {
                var q = txtBuscar.Text.Trim();
                if (string.IsNullOrEmpty(q))
                {
                    RefrescarGrid(_alumnos);
                }
                else
                {
                    var filtrados = _repo.Search(q);
                    RefrescarGrid(filtrados);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error en la búsqueda: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvAlumnos_SelectionChanged(object sender, EventArgs e)
        {
            var sel = ObtenerSeleccionado();
            if (sel == null) return;

            txtNombre.Text = sel.Nombre;
            txtApellido.Text = sel.Apellido;
            dtpFechaNac.Value = sel.FechaNacimiento == default(DateTime)
                ? DateTime.Today
                : sel.FechaNacimiento;
            txtEmail.Text = sel.Email;
            numAnioIngreso.Value = sel.AñoIngreso > 0 ? sel.AñoIngreso : DateTime.Today.Year;
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            LimpiarFormulario();
        }

        // ----------------- Helpers -----------------

        private Alumno ObtenerAlumnoDesdeFormulario()
        {
            var a = new Alumno();
            a.Nombre = txtNombre.Text;
            a.Apellido = txtApellido.Text;
            a.FechaNacimiento = dtpFechaNac.Value.Date;
            a.Email = txtEmail.Text;
            a.AñoIngreso = Convert.ToInt32(numAnioIngreso.Value);
            a.Normalizar();
            return a;
        }

        private Alumno ObtenerSeleccionado()
        {
            if (dgvAlumnos.CurrentRow == null) return null;
            return dgvAlumnos.CurrentRow.DataBoundItem as Alumno;
        }

        private void LimpiarFormulario()
        {
            txtNombre.Clear();
            txtApellido.Clear();
            txtEmail.Clear();
            dtpFechaNac.Value = DateTime.Today;
            numAnioIngreso.Value = DateTime.Today.Year;
            dgvAlumnos.ClearSelection();
            txtNombre.Focus();
        }
    }
}

