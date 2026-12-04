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
    /// Interaction logic for FormularioRifa.xaml
    /// </summary>
    public partial class FormularioRifa : Window
    {
        private void BtnClose_Click(object sender, System.Windows.RoutedEventArgs e) { Close(); }

        TombolaDBEntities _entity = new TombolaDBEntities();
        static System.Windows.Forms.Timer myTimer = new System.Windows.Forms.Timer();
        static string[] _codigos, _nombres, _premio, _departamento;
        static int[] _codPremio;
        //static ConteoPremio _conteoPremio;
        int codigoGanador = 0;
        int codigoPremioGanado = 0;
        string nombreGanador = "";
        string premioGanado = "";
        static int _grupo = 0;
        static int cont;
        static int selector;
        static int contando = 0;
        static bool rodaigual = true;
        int cambioRoda = 0;

        public FormularioRifa()
        {
            InitializeComponent();
            SetSpinning(false);
            //CuadroTombola.Visibility = System.Windows.Visibility.Hidden;
            myTimer.Tick += new EventHandler(timer1_Tick);
            LimpiarDatos();
            Certificado.IsChecked = true;
        }


        private void LimpiarDatos()
        {
            codigoGanador = 0;
            codigoPremioGanado = 0;
            nombreGanador = "";
            premioGanado = "";
            //_grupo = 0;
            LabelPremio.Content = string.Empty;
            LabelGanador.Content = LabelGanadorDepartamento.Content = string.Empty;
            txtArea.Content = string.Empty;
        }

        private void border1_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var grPremios = _entity.Premios.Where(o => o.Grupo == 1 && o.Estatus.Trim() == "0").ToList();
            if (grPremios.Count == 0)
            {
                MessageBox.Show("El grupo de : GRUPO RICA   \nya no tiene mas premios", "Aviso");
            }
            else
            {
                FormRifa("GRUPO RICA", 1);
            }
        }

        private void border2_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var grPremios = _entity.Premios.Where(o => o.Grupo == 2 && o.Estatus.Trim() == "0").ToList();
            if (grPremios.Count == 0)
            {
                MessageBox.Show("El grupo de : GRUPO RICA   \nya no tiene mas premios", "Aviso");
            }
            else
            {
                FormRifa("PID", 2);
            }
        }

        private void border4_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var grPremios = _entity.Premios.Where(o => o.Grupo == 3 && o.Estatus.Trim() == "0").ToList();
            if (grPremios.Count == 0)
            {
                MessageBox.Show("El grupo de : GRUPO RICA   \nya no tiene mas premios", "Aviso");
            }
            else
            {
                FormRifa("ZILI", 3);
            }
        }
        private void FormRifa(string areaW, int grp)
        {
            LimpiarDatos();
            fillDatos();
            CuadroTombola.Visibility = System.Windows.Visibility.Visible;
            txtArea.Content = areaW;
            LabelPremio.Content = LabelGanador.Content = "";
            _grupo = grp;
            using (TombolaDBEntities ms = new TombolaDBEntities())
            {
                var grEmpleados = ms.Empleados.Where(o => o.Grupo == grp && o.EstatusId == 0).ToList();
                _codigos = new string[grEmpleados.Count];
                _nombres = new string[grEmpleados.Count];
                _departamento = new string[grEmpleados.Count];
                int x = 0;
                foreach (var cod in ms.Empleados.Where(o => o.Grupo == grp && o.EstatusId == 0))
                {
                    _codigos[x] = cod.Codigo.ToString();
                    _nombres[x] = cod.Nombre;
                    _departamento[x] = cod.Departamento;
                    x++;
                }
            }
        }

        

        private void bt_Cancelar_Click(object sender, RoutedEventArgs e)
        {
            if (contando == 0)
            {
                if (LabelPremio.Content != string.Empty && LabelGanador.Content != string.Empty)
                {
                    if (MessageBox.Show("USTED TIENE UN PREMIO Y UN GANADOR SELECCIONADO, ESTA SEGURO QUE DESEA CANCELAR ESTE SORTEO ?", "Confirmación", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        myTimer.Stop();
                        Close();
                        //CuadroTombola.Visibility = System.Windows.Visibility.Hidden;

                        ////LimpiarDatos();
                        //fillDatos();
                    }
                }
                else
                {
                    myTimer.Stop();
                    Close();
                    //CuadroTombola.Visibility = System.Windows.Visibility.Hidden;
                    //fillDatos();
                }
            }
        }

        private void imgRegalo_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var sec = _entity.Secuencias.Find(1);
            var g = (int)sec.Secuencia;
            var r = (int)sec.Ronda;
            var orden = _entity.OrdenGruposPremios.Find(g);
            if (orden == null)
            {
                // No draw defined for this sequence: nothing left to raffle.
                MessageBox.Show("No hay mas premios", "Aviso");
                Close();
                return;
            }
            // The next draw may not exist (last prize of the last round).
            var siguiente = _entity.OrdenGruposPremios.Find(orden.Id + 1);
            int? proximaRonda = siguiente == null ? null : siguiente.Ronda;
            if (proximaRonda == null || proximaRonda != r)
            {
                rodaigual = false;
                if (proximaRonda.HasValue)
                    cambioRoda = proximaRonda.Value;
            }
            _grupo = (int) orden.Grupo;
            var grPremios = _entity.Premios.Where(o => o.Grupo == _grupo && o.Estatus.Trim() == "0").ToList();
            //if (grPremios.Count == 0)
            //{
            //    MessageBox.Show("Ho hay mas premios", "Aviso");
            //    CuadroTombola.Visibility = System.Windows.Visibility.Hidden;
            //    Close();
            //    return;
            //}

            if (contando == 0)
            {
                if (LabelPremio.Content == string.Empty && LabelGanador.Content == string.Empty)
                {
                    fillDatos();
                    cont = 100;
                    selector = 1;
                    myTimer.Interval = 50;
                    txtTimer.Content = cont.ToString();
                    SetSpinning(true);
                    myTimer.Start();
                }
            }
        }


        
        private void fillDatos()
        {
            using (TombolaDBEntities ms = new TombolaDBEntities())
            {
                var sec = ms.Secuencias.Find(1);
                // Secuencia is the next draw (1-based): only when it goes past the last prize are there none left.
                if (sec.Secuencia > ms.Premios.Count())
                {
                    MessageBox.Show("No hay mas premios", "Aviso");
                    CuadroTombola.Visibility = System.Windows.Visibility.Hidden;
                    Close();
                    return;
                }
                var g  = (int)sec.Secuencia;
                var rond = sec.Ronda;
                var orden = ms.OrdenGruposPremios.Find(g);
                //var proximaRonda = ms.OrdenGruposPremios.Find(g + 1).Ronda;
                //var ordenRonda = orden.Ronda;
                txtRonda.Content = "Ronda " + orden.Ronda.ToString();
                //var nextRonda = ms.OrdenGruposPremios.Find(g+1).Ronda;
                //if (orden.Ronda != proximaRonda)
                //{
                //    rodaigual = false;
                //}
                _grupo = (int) orden.Grupo;
                var grPremios = ms.Premios.Where(o => o.Grupo == _grupo && o.Estatus.Trim() == "0").ToList();
                //if (grPremios.Count == 0)
                
                var grEmpleados = ms.Empleados.Where(o => o.EstatusId == 0 && o.Grupo == _grupo).ToList();
                _codigos = new string[grEmpleados.Count];
                _nombres = new string[grEmpleados.Count];
                _departamento = new string[grEmpleados.Count];
                _codPremio = new int[grPremios.Count];
                _premio = new string[grPremios.Count];

                int x = 0;
                foreach (var cod in ms.Empleados.Where(o => o.Grupo == _grupo && o.EstatusId == 0))
                {
                    _codigos[x] = cod.Codigo.ToString();
                    _nombres[x] = cod.Nombre;
                    _departamento[x] = cod.Departamento;
                    x++;
                }

                x = 0;
                foreach (var cod in ms.Premios.Where(o => o.Grupo == _grupo && o.Estatus.Trim() == "0").ToList())
                {
                    _codPremio[x] = cod.PremioId;
                    _premio[x] = cod.Descripcion;
                    x++;
                }
            }
        }


        //static Random _r = new Random();
        private int getAleatorio(int limite)
        {
            Random _r = new Random();
            int n = _r.Next(limite+1);
            return n;
        }


        private void timer1_Tick(object sender, EventArgs e)
        {
            int ndx = 0;
            int ndx2 = 0;
            contando = 1;
            try
            {
                txtTimer.Content = cont.ToString();
                cont--;
                if (selector == 1)
                {

                    //ndx = getAleatorio(grPremios.Items.Count - 1);
                    ndx = getAleatorio(_entity.Premios.Where(o => o.Grupo == _grupo && o.Estatus == "0").Count() - 1);
                    LabelPremio.Content = _premio[ndx];
                    codigoPremioGanado = Convert.ToInt16(_codPremio[ndx]);
                    premioGanado = _premio[ndx];
                }

                if (selector == 2)
                {
                    //ndx = getAleatorio(grEmpleados.Items.Count - 1);
                    ndx2 = getAleatorio(_entity.Empleados.Where(o => o.Grupo == _grupo && o.EstatusId == 0).Count() - 1);
                    LabelGanador.Content = _codigos[ndx2] + "  "+ _nombres[ndx2];
                    codigoGanador = int.Parse(_codigos[ndx2]);
                    nombreGanador =  _nombres[ndx2];
                }

                if (cont < 0)
                {
                    myTimer.Stop();
                    txtTimer.Content = "";
                    SetSpinning(false);
                    if (selector == 2)
                    {
                        LabelGanador.Content = _codigos[ndx2] + "  " + _nombres[ndx2];
                        codigoGanador = int.Parse(_codigos[ndx2]);
                        nombreGanador = _nombres[ndx2];
                        LabelGanadorDepartamento.Content = _departamento[ndx2];
                        switch (_grupo)
                        {
                            case 1: txtArea.Content = "GRUPO RICA"; break;
                            case 2: txtArea.Content = "GRUPO RICA"; break;
                            case 3: txtArea.Content = "GRUPO RICA"; break;
                        }
                    }
                    contando = 0;
                    Celebrar(selector == 2);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void imageEmpleado_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (contando == 0)
            {
                if (LabelPremio.Content != string.Empty && LabelGanador.Content == string.Empty)
                {
                    fillDatos();
                    cont = 100;
                    selector = 2;
                    myTimer.Interval = 50;
                    txtTimer.Content = cont.ToString();
                    SetSpinning(true);
                    myTimer.Start();
                }
            }
        }

        private void bt_Anular_Click(object sender, RoutedEventArgs e)
        {
            if (contando == 0)
            {
                if (LabelPremio.Content != string.Empty && LabelGanador.Content != string.Empty)
                {
                    if (MessageBox.Show("ESTA SEGURO QUE DESEA ANULAR ESTE SORTEO ?", "Confirmación", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        using (TombolaDBEntities sm = new TombolaDBEntities())
                        {
                            Empleados emp = new Empleados();
                            emp = sm.Empleados.FirstOrDefault(o => o.Codigo == codigoGanador);
                            emp.EstatusId = 2;
                            emp.EstatusDescripcion = "Anudado";
                            sm.SaveChanges();
                            LimpiarDatos();
                            fillDatos();
                        }
                    }
                }
            }
        }

        private void bt_OK_Click(object sender, RoutedEventArgs e)
        {
            if (contando == 0)
            {
                if (LabelPremio.Content != string.Empty && LabelGanador.Content != string.Empty)
                {
                    if (MessageBox.Show("DESEA GUARDAR EL GANADOR ?", "Confirmación", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        using (TombolaDBEntities sm = new TombolaDBEntities())
                        {
                            Ganadores winer = new Ganadores();
                            winer.Codigo = codigoGanador;
                            winer.Nombre = nombreGanador;
                            winer.Premio = premioGanado;
                            winer.Grupo = _grupo;
                            sm.Ganadores.Add(winer);
                            //sm.SaveChanges();

                            Empleados emp = new Empleados();
                            emp = sm.Empleados.FirstOrDefault(o => o.Codigo == codigoGanador);
                            emp.EstatusId = 1;
                            emp.EstatusDescripcion = "Ganador";
                            //sm.SaveChanges();

                            Premios pre = new Premios();
                            pre = sm.Premios.FirstOrDefault(o => o.PremioId == codigoPremioGanado);
                            pre.Estatus = "1";

                            ConteoPremios conteo = new ConteoPremios();
                            conteo = sm.ConteoPremios.FirstOrDefault(o => o.GrupoId == _grupo);
                            conteo.Ganado += 1;
                            conteo.Pendiente -= 1;

                            var S = sm.Secuencias.Find(1);
                            S.Secuencia += 1;
                            
                            sm.SaveChanges();
                           
                            // Activar impresion Directa

                            //System.Threading.Thread.Sleep(5000);
                            
                            if (Certificado.IsChecked == true)
                            {
                                try
                                {
                                    PrintDocument print_document;
                                    print_document = PreparePrintDocument();
                                    print_document.Print();
                                }
                                catch (Exception ex) { }
                            }
                            //System.Threading.Thread.Sleep(500);

                            var verRonda = sm.Secuencias.Find(1);
                            if (S.Secuencia == verRonda.Ronda)
                            {
                                //rodaigual = false;
                                //S.Ronda += 1;
                                MessageBox.Show("Ha terminado esta ronda de premios.", "Aviso");
                                Close();
                            }

                            LimpiarDatos();
                            fillDatos();
                            
                            //if (conteo.Pendiente == 0)
                            //{
                            //    MessageBox.Show("El grupo de : " + txtArea.Content + "   \nya no tiene mas premios", "Aviso");
                            //    CuadroTombola.Visibility = System.Windows.Visibility.Hidden;
                            //}
                        }
                    }
                }
            }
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
            string localid=string.Empty;
            switch (_grupo)
            {
                case 1: localid = "GRUPO RICA"; break;
                case 2: localid = "GRUPO RICA"; break;
                case 3: localid = "GRUPO RICA"; break;
            }

            Graphics g = e.Graphics;
            using (System.Drawing.Image image = System.Drawing.Image.FromStream(System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Images/gruporica_logo_hd.png")).Stream))
            {
                CertificadoImpresion.Dibujar(g, image, codigoGanador, nombreGanador, premioGanado);
            }
        }


    }
}

