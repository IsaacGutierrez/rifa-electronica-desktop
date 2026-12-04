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
using TombolaData;

namespace TombolaElectronica
{
    /// <summary>
    /// Interaction logic for Empleados.xaml
    /// </summary>
    public partial class FormularioEmpleados : Window
    {
        private void BtnClose_Click(object sender, System.Windows.RoutedEventArgs e) { Close(); }

        public FormularioEmpleados()
        {
            InitializeComponent();
        }

        private void Window_Loaded_1(object sender, RoutedEventArgs e)
        {

            TombolaElectronica.DataSet1 dataSet1 = ((TombolaElectronica.DataSet1)(this.FindResource("dataSet1")));
            // Load data into the table Empleados. You can modify this code as needed.
            TombolaElectronica.DataSet1TableAdapters.EmpleadosTableAdapter dataSet1EmpleadosTableAdapter = new TombolaElectronica.DataSet1TableAdapters.EmpleadosTableAdapter();
            dataSet1EmpleadosTableAdapter.Fill(dataSet1.Empleados);
            System.Windows.Data.CollectionViewSource empleadosViewSource = ((System.Windows.Data.CollectionViewSource)(this.FindResource("empleadosViewSource")));
            empleadosViewSource.View.MoveCurrentToFirst();
        }
         
        private void button1_Click(object sender, RoutedEventArgs e)
        {
            TombolaElectronica.DataSet1 dataSet1 = ((TombolaElectronica.DataSet1)(this.FindResource("dataSet1")));
            TombolaElectronica.DataSet1TableAdapters.EmpleadosTableAdapter dataSet1EmpleadosTableAdapter = new TombolaElectronica.DataSet1TableAdapters.EmpleadosTableAdapter();
            dataSet1EmpleadosTableAdapter.Update(dataSet1);

            //using (TombolaDBEntities sm = new TombolaDBEntities())
            //{
            //    int cambio = 0;
            //    int co = Convert.ToInt32(codigoTextBox.Text);
            //    Empleados emp = new Empleados();
            //    emp = sm.Empleados.FirstOrDefault(o => o.Codigo == co);
            //    if (emp.Grupo != Convert.ToInt16(grupoTextBox.Text))
            //    {
            //        emp.Grupo = Convert.ToInt16(grupoTextBox.Text);
            //        cambio = 1;
            //    }
            //    if (emp.EstatusId != Convert.ToInt16(estatusIdTextBox.Text))
            //    {
            //        emp.EstatusId = Convert.ToInt16(estatusIdTextBox.Text);
            //        emp.EstatusDescripcion = estatusDescripcionTextBox.Text;
            //        cambio = 1;
            //    }
            //    if (cambio == 1)
            //    {
            //        sm.SaveChanges();
            //        MessageBox.Show("El registro fue actualizado.", "Información");
            //        RifaCemex.dbRifaCemexEntities2 dbRifaCemexEntities2 = new RifaCemex.dbRifaCemexEntities2();
            //        System.Windows.Data.CollectionViewSource empleadosViewSource = ((System.Windows.Data.CollectionViewSource)(this.FindResource("empleadosViewSource")));
            //        System.Data.Objects.ObjectQuery<RifaCemex.Empleado> empleadosQuery = this.GetEmpleadosQuery(dbRifaCemexEntities2);
            //        empleadosViewSource.Source = empleadosQuery.Execute(System.Data.Objects.MergeOption.AppendOnly);
            //    }
            //}
        }

        private void estatusDescripcionTextBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            switch (estatusDescripcionTextBox.SelectedIndex)
            {
                case 0:
                    {
                        estatusIdTextBox.Text = "0";
                    } break;
                case 1:
                    {
                        estatusIdTextBox.Text = "3";
                    } break;
            }
        }
    }
}
