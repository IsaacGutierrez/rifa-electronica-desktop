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

namespace TombolaElectronica 
{
    /// <summary>
    /// Interaction logic for Premios.xaml
    /// </summary>
    public partial class FormularioPremios : Window
    {
        private void BtnClose_Click(object sender, System.Windows.RoutedEventArgs e) { Close(); }

        public FormularioPremios()
        {
            InitializeComponent();
        }

        private void Window_Loaded_1(object sender, RoutedEventArgs e)
        {

            TombolaElectronica.DataSet1 dataSet1 = ((TombolaElectronica.DataSet1)(this.FindResource("dataSet1")));
            // Load data into the table Premios. You can modify this code as needed.
            TombolaElectronica.DataSet1TableAdapters.PremiosTableAdapter dataSet1PremiosTableAdapter = new TombolaElectronica.DataSet1TableAdapters.PremiosTableAdapter();
            dataSet1PremiosTableAdapter.Fill(dataSet1.Premios);
            System.Windows.Data.CollectionViewSource premiosViewSource = ((System.Windows.Data.CollectionViewSource)(this.FindResource("premiosViewSource")));
            premiosViewSource.View.MoveCurrentToFirst();
        }

        private void button2_Click(object sender, RoutedEventArgs e)
        {
            TombolaElectronica.DataSet1 dataSet1 = ((TombolaElectronica.DataSet1)(this.FindResource("dataSet1")));
            TombolaElectronica.DataSet1TableAdapters.PremiosTableAdapter dataSet1PremiosTableAdapter = new TombolaElectronica.DataSet1TableAdapters.PremiosTableAdapter();
            dataSet1PremiosTableAdapter.Update(dataSet1);
        }
    }
}
