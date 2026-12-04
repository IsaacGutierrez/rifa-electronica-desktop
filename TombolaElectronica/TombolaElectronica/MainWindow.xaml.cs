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
    }
}
