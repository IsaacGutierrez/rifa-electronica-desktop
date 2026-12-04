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

            TombolaElectronica.DataSet1 dataSet1 = ((TombolaElectronica.DataSet1)(this.FindResource("dataSet1")));
            // Load data into the table Ganadores. You can modify this code as needed.
            TombolaElectronica.DataSet1TableAdapters.GanadoresTableAdapter dataSet1GanadoresTableAdapter = new TombolaElectronica.DataSet1TableAdapters.GanadoresTableAdapter();
            dataSet1GanadoresTableAdapter.Fill(dataSet1.Ganadores);
            System.Windows.Data.CollectionViewSource ganadoresViewSource = ((System.Windows.Data.CollectionViewSource)(this.FindResource("ganadoresViewSource")));
            ganadoresViewSource.View.MoveCurrentToFirst();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            object item = ganadoresDataGrid.SelectedItem;
            codigo = (ganadoresDataGrid.SelectedCells[0].Column.GetCellContent(item) as TextBlock).Text;
            nombre = (ganadoresDataGrid.SelectedCells[1].Column.GetCellContent(item) as TextBlock).Text;
            premio = (ganadoresDataGrid.SelectedCells[2].Column.GetCellContent(item) as TextBlock).Text;
            string grupo = (ganadoresDataGrid.SelectedCells[3].Column.GetCellContent(item) as TextBlock).Text;
            //MessageBox.Show(codigo+nombre+premio+grupo);

            switch (int.Parse(grupo))
            {
                case 1: localidad = "GRUPO RICA"; break;
                case 2: localidad = "GRUPO RICA"; break;
                case 3: localidad = "GRUPO RICA"; break;
            }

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
