using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace TombolaElectronica
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private void BtnClose_Click(object sender, System.Windows.RoutedEventArgs e) { Close(); }

        public MainWindow()
        {
            InitializeComponent();
        }

        private void image9_MouseDown(object sender, MouseButtonEventArgs e)
        {
            FormularioPremios premi = new FormularioPremios();
            premi.ShowDialog();
        }

        private void image8_MouseDown(object sender, MouseButtonEventArgs e)
        {
            FormularioEmpleados emple = new FormularioEmpleados();
            emple.ShowDialog();
        }

        private void image2_MouseDown(object sender, MouseButtonEventArgs e)
        {
            FormularioRifa rifa = new FormularioRifa();
            rifa.ShowDialog();
        }

        private void image1_MouseDown(object sender, MouseButtonEventArgs e)
        {
            FormularioRifa rifa = new FormularioRifa();
            rifa.ShowDialog();
        }

        private void Image_MouseDown_1(object sender, MouseButtonEventArgs e)
        {
            FormularioGanadores pre = new FormularioGanadores();
            pre.ShowDialog();
        }

        private void ImportarEmpleados_Click(object sender, RoutedEventArgs e)
        {
            var archivo = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Seleccionar reporte de asistencia",
                Filter = "Reporte de asistencia (*.xlsx)|*.xlsx"
            };
            if (archivo.ShowDialog(this) != true) return;
            try
            {
                new ImportarEmpleados(archivo.FileName) { Owner = this }.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.GetBaseException().Message, "No se pudo abrir el reporte");
            }
        }

        private void ReiniciarRifa_Click(object sender, RoutedEventArgs e)
        {
            const string aviso = "¿Desea reiniciar la rifa?\n\n" +
                "Se eliminarán todos los ganadores. Todos los empleados, incluidos los anulados, " +
                "volverán a participar. Se restablecerán los premios, los conteos y la primera ronda.\n\n" +
                "Esta acción no se puede deshacer. Si necesita conservar la lista, expórtela a Excel antes de continuar.";
            if (MessageBox.Show(this, aviso, "Reiniciar rifa", MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

            try
            {
                using (var transaccion = new System.Transactions.TransactionScope())
                using (var db = new TombolaDBEntities())
                {
                    db.Database.ExecuteSqlCommand(SqlReinicio);
                    transaccion.Complete();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.GetBaseException().Message, "Error al reiniciar la rifa",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(this, "La rifa está lista para comenzar.", "Reiniciar rifa");
        }

        internal const string SqlReinicio = @"
SET NOCOUNT ON;
DELETE FROM dbo.Ganadores;
UPDATE dbo.Empleados SET EstatusId = 0, EstatusDescripcion = 'Participa';
UPDATE dbo.Premios SET Estatus = '0';

UPDATE c SET Ganado = 0,
    Pendiente = (SELECT COUNT(*) FROM dbo.Premios p WHERE p.Grupo = c.GrupoId)
FROM dbo.ConteoPremios c;

INSERT INTO dbo.ConteoPremios (GrupoId, Ganado, Pendiente)
SELECT p.Grupo, 0, COUNT(*) FROM dbo.Premios p
WHERE p.Grupo IS NOT NULL AND NOT EXISTS
    (SELECT 1 FROM dbo.ConteoPremios c WHERE c.GrupoId = p.Grupo)
GROUP BY p.Grupo;

-- Ronda stores the sequence at which the first round ends.
DECLARE @inicio int, @limite int;
SELECT TOP (1) @inicio = primero.Id,
    @limite = COALESCE((SELECT MIN(o.Id) FROM dbo.OrdenGruposPremios o
                        WHERE o.Ronda <> primero.Ronda),
                       (SELECT MAX(Id) + 1 FROM dbo.OrdenGruposPremios))
FROM dbo.OrdenGruposPremios primero ORDER BY primero.Id;

IF @inicio IS NULL
    THROW 50001, 'No hay rondas configuradas. Revise el orden de premios.', 1;

UPDATE dbo.Secuencias SET Secuencia = @inicio, Ronda = @limite WHERE ID = 1;
IF @@ROWCOUNT <> 1
    THROW 50002, 'No se encontró la secuencia de la rifa.', 1;";

        private void RifaCategoria_Click(object sender, RoutedEventArgs e)
        {
            new FormularioRifa(true) { Owner = this }.ShowDialog();
        }
    }
}
