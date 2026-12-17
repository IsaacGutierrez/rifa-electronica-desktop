using System;
using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using System.Windows;

namespace TombolaElectronica
{
    public partial class ImportarEmpleados : Window
    {
        private readonly List<Empleados> filas;
        private readonly Dictionary<int, Empleados> anteriores;
        private readonly HashSet<int> ganadores;
        private readonly int bajas;

        public ImportarEmpleados(string ruta)
        {
            InitializeComponent();
            filas = ReporteAsistencia.Leer(ruta);
            using (var db = new TombolaDBEntities())
            {
                anteriores = db.Empleados.ToDictionary(e => e.Codigo);
                ganadores = new HashSet<int>(db.Ganadores.Select(g => g.Codigo));
            }
            Preparar(filas, anteriores, ganadores);
            int nuevos = filas.Count(e => !anteriores.ContainsKey(e.Codigo));
            bajas = anteriores.Count - (filas.Count - nuevos);
            Vista.ItemsSource = filas;
            Resumen.Text = string.Format("{0}  ·  Registros: {1}  ·  Nuevos: {2}  ·  Participan: {3}",
                System.IO.Path.GetFileName(ruta), filas.Count, nuevos, filas.Count(e => e.EstatusId == 0));
            Aviso.Text = string.Format("Se eliminarán {0} empleados ausentes del archivo. Se conservarán los premios y el historial de ganadores.", bajas);
        }

        internal static void Preparar(List<Empleados> filas, Dictionary<int, Empleados> anteriores, HashSet<int> ganadores)
        {
            foreach (var fila in filas)
            {
                Empleados anterior;
                if (anteriores.TryGetValue(fila.Codigo, out anterior))
                {
                    fila.Grupo = anterior.Grupo ?? fila.Grupo;
                    fila.Compania = anterior.Compania ?? fila.Compania;
                    if (anterior.EstatusId == 1 || anterior.EstatusId == 2)
                    {
                        fila.EstatusId = anterior.EstatusId;
                        fila.EstatusDescripcion = anterior.EstatusDescripcion;
                    }
                }
                if (ganadores.Contains(fila.Codigo))
                {
                    fila.EstatusId = 1;
                    fila.EstatusDescripcion = "Ganador";
                }
            }
        }

        private void Importar_Click(object sender, RoutedEventArgs e)
        {
            var pregunta = string.Format("¿Reemplazar la lista de {0} empleados por los {1} del archivo?\n\n{2}\nEsta acción no se puede deshacer.",
                anteriores.Count, filas.Count, Aviso.Text);
            if (MessageBox.Show(this, pregunta, "Reemplazar empleados", MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try
            {
                using (var db = new TombolaDBEntities())
                    Guardar(db, filas, anteriores, ganadores);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.GetBaseException().Message, "Error al importar empleados");
                return;
            }
            MessageBox.Show(this, "Lista actualizada. Participantes: " + filas.Count(f => f.EstatusId == 0), "Empleados");
            DialogResult = true;
        }

        private static bool SinCambios(Empleados a, Empleados b)
        {
            return a.Nombre == b.Nombre && a.Grupo == b.Grupo && a.Compania == b.Compania &&
                a.Departamento == b.Departamento && a.Localidad == b.Localidad && a.Puesto == b.Puesto &&
                a.EstatusId == b.EstatusId && a.EstatusDescripcion == b.EstatusDescripcion;
        }

        internal static void Guardar(TombolaDBEntities db, List<Empleados> filas,
            Dictionary<int, Empleados> anteriores, HashSet<int> ganadores)
        {
            using (var transaccion = new TransactionScope())
            {
                var actuales = db.Empleados.ToDictionary(e => e.Codigo);
                if (actuales.Count != anteriores.Count || !ganadores.SetEquals(db.Ganadores.Select(g => g.Codigo))
                    || actuales.Values.Any(e => !anteriores.ContainsKey(e.Codigo)
                        || !SinCambios(e, anteriores[e.Codigo])))
                    throw new InvalidOperationException("La lista cambió. Cierre la vista previa y vuelva a abrir el archivo.");

                db.Configuration.AutoDetectChangesEnabled = false;
                foreach (var fila in filas)
                {
                    Empleados empleado;
                    if (actuales.TryGetValue(fila.Codigo, out empleado))
                    {
                        db.Entry(empleado).CurrentValues.SetValues(fila);
                        actuales.Remove(fila.Codigo);
                    }
                    else db.Empleados.Add(fila);
                }
                foreach (var baja in actuales.Values) db.Empleados.Remove(baja);
                db.ChangeTracker.DetectChanges();
                db.SaveChanges();
                transaccion.Complete();
            }
        }
    }
}
