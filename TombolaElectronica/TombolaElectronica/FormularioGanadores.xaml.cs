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
using System.Windows.Shapes;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.Drawing;

namespace TombolaElectronica
{
    /// <summary>
    /// Interaction logic for FormularioGanadores.xaml
    /// </summary>
    /// 

    

    
    public partial class FormularioGanadores : Window
    {
        private void BtnClose_Click(object sender, System.Windows.RoutedEventArgs e) { Close(); }

        string codigo = string.Empty;
        string nombre = string.Empty;
        string premio = string.Empty;
        string localidad = string.Empty;

        public FormularioGanadores()
        {
            InitializeComponent();
        }

        private void Window_Loaded_1(object sender, RoutedEventArgs e)
        {

            using (var db = new TombolaDBEntities())
                ganadoresDataGrid.ItemsSource = db.Ganadores.OrderBy(g => g.Nombre).ThenBy(g => g.Codigo).ToList();
        }

        private void BuscarNombreChanged(object sender, TextChangedEventArgs e)
        {
            if (ganadoresDataGrid == null) return;
            string texto = buscarNombre.Text.Trim();
            ganadoresDataGrid.Items.Filter = item =>
                Coincide((Ganadores)item, texto);
        }

        internal static bool Coincide(Ganadores ganador, string texto)
        {
            return (ganador.Nombre ?? "").IndexOf(texto, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }


        private void ExportarExcel_Click(object sender, RoutedEventArgs e)
        {
            var filas = ganadoresDataGrid.Items.OfType<Ganadores>().ToList();
            if (filas.Count == 0)
            {
                MessageBox.Show("No hay ganadores visibles para exportar.", "Exportar a Excel");
                return;
            }

            var dialogo = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Exportar ganadores a Excel",
                Filter = "Libro de Excel (*.xlsx)|*.xlsx",
                DefaultExt = ".xlsx",
                FileName = "Ganadores_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")
            };
            if (dialogo.ShowDialog(this) != true) return;
            try
            {
                ExcelGanadores.Guardar(dialogo.FileName, filas);
                MessageBox.Show("Ganadores exportados: " + filas.Count, "Exportar a Excel");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "No se pudo guardar el archivo de Excel");
            }
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            var ganador = ganadoresDataGrid.SelectedItem as Ganadores;
            if (ganador == null)
            {
                MessageBox.Show("Seleccione un ganador para imprimir.");
                return;
            }
            codigo = ganador.Codigo.ToString();
            nombre = ganador.Nombre;
            premio = ganador.Premio ?? "";
            int finId = premio.IndexOf("] ", StringComparison.Ordinal);
            if (premio.StartsWith("[ID ", StringComparison.Ordinal) && finId > 4)
                premio = premio.Substring(finId + 2);
            localidad = "GRUPO RICA";

            System.Windows.Forms.PrintPreviewDialog PrintPreviewDialog1 = new System.Windows.Forms.PrintPreviewDialog();
            PrintPreviewDialog1.Document = PreparePrintDocument();
            PrintPreviewDialog1.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            PrintPreviewDialog1.ShowDialog();
        }


        PrintDocument PreparePrintDocument()
        {
            PrintDocument print_document = new PrintDocument();

            //PaperSize psize;
            print_document.PrintPage += new PrintPageEventHandler(Print_PrintPage);
            print_document.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("pz", 850, 1100);
            print_document.DefaultPageSettings.Landscape = true;
            //print_document.DefaultPageSettings.PaperSize = psize;
            return print_document;
        }


        // *************************************************************
        //   Impresion de factura 8.5 x 11
        // *************************************************************

        private void Print_PrintPage(object sender, PrintPageEventArgs e)
        {
            
            Graphics g = e.Graphics;
            using (System.Drawing.Image image = System.Drawing.Image.FromStream(System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Images/gruporica_logo_hd.png")).Stream))
            {
                CertificadoImpresion.Dibujar(g, image, codigo, nombre, premio);
            }
        }

    }
}
