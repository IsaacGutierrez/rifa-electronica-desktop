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

        private readonly TombolaDBEntities _entity;
        private readonly Func<TombolaDBEntities> abrir;
        private readonly Func<string, MessageBoxResult> preguntar;
        System.Windows.Forms.Timer myTimer = new System.Windows.Forms.Timer();
        string[] _codigos, _nombres, _premio, _departamento;
        int[] _codPremio;
        //ConteoPremio _conteoPremio;
        int codigoGanador = 0;
        int codigoPremioGanado = 0;
        string nombreGanador = "";
        string premioGanado = "";
        int _grupo = 0;
        private readonly System.Diagnostics.Stopwatch reloj = new System.Diagnostics.Stopwatch();
        private int duracionMs;
        int selector;
        int contando = 0;


        private readonly bool porCategoria;
        private readonly Random azar = new Random();

        public FormularioRifa() : this(false) { }

        public FormularioRifa(bool porCategoria) : this(porCategoria, () => new TombolaDBEntities(),
            mensaje => MessageBox.Show(mensaje, "Confirmación", MessageBoxButton.YesNo)) { }

        internal FormularioRifa(bool porCategoria, Func<TombolaDBEntities> abrir, Func<string, MessageBoxResult> preguntar)
        {
            this.abrir = abrir;
            this.preguntar = preguntar;
            _entity = abrir();
            this.porCategoria = porCategoria;
            InitializeComponent();
            Closed += delegate { myTimer.Dispose(); _entity.Dispose(); };
            SetSpinning(false);
            //CuadroTombola.Visibility = System.Windows.Visibility.Hidden;
            myTimer.Tick += new EventHandler(timer1_Tick);
            LimpiarDatos();
            Certificado.IsChecked = true;
            if (porCategoria)
            {
                Title = "Rifa por categoría";
                txtRonda.Content = "Por categoría";
                txtArea.Visibility = Visibility.Collapsed;
                imgRegalo.IsHitTestVisible = false;
                imgRegalo.Cursor = Cursors.Arrow;
                imgRegalo.ToolTip = null;
                panelCategoria.Visibility = detalleCategoria.Visibility = Visibility.Visible;
                CargarCategorias();
            }
        }



        internal sealed class Categoria
        {
            public string Nombre { get; set; }
            public string Texto { get; set; }
            public int PremioId { get; set; }
        }

        internal static List<Categoria> Agrupar(IEnumerable<Premios> premios, out int pendientes)
        {
            var grupos = premios.GroupBy(p => (p.Descripcion ?? "").Trim(), StringComparer.CurrentCultureIgnoreCase)
                .Select(g => new {
                    Nombre = g.Key,
                    Total = g.Count(),
                    Pendientes = g.Where(p => (p.Estatus ?? "").Trim() == "0").Select(p => p.PremioId).ToList()
                }).OrderBy(g => g.Nombre).ToList();
            pendientes = grupos.Sum(g => g.Pendientes.Count);
            return grupos.Where(g => g.Pendientes.Count > 0).Select(g => new Categoria {
                Nombre = g.Nombre,
                PremioId = g.Pendientes.Min(),
                Texto = string.Format("{0}   (Pendientes: {1} de {2})",
                    g.Nombre == "" ? "Sin descripción" : g.Nombre, g.Pendientes.Count, g.Total)
            }).ToList();
        }

        private void CargarCategorias()
        {
            var anterior = categorias.SelectedValue as string;
            LimpiarDatos();
            categorias.ItemsSource = null;
            ActualizarCategoria();
            try
            {
                using (var db = abrir())
                {
                    var premios = db.Premios.ToList();
                    int pendientes;
                    categorias.ItemsSource = Agrupar(premios, out pendientes);
                    resumen.Text = string.Format("Categoría   ·   Pendientes: {0}   ·   Total de premios: {1}",
                        pendientes, premios.Count);
                    categorias.SelectedValue = anterior;
                    ActualizarCategoria();
                    if (categorias.Items.Count == 0)
                        detalleCategoria.Text = "No quedan premios pendientes.";
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error al cargar premios"); }
        }

        private void CategoriaChanged(object sender, SelectionChangedEventArgs e)
        {
            ActualizarCategoria();
        }

        private void ActualizarCategoria()
        {
            var categoria = categorias.SelectedItem as Categoria;
            string nombre = categoria == null ? null : categoria.Nombre;
            categorias.IsEnabled = contando == 0 && selector != 2 && categorias.Items.Count > 0;
            imageEmpleado.IsEnabled = categorias.IsEnabled && nombre != null;
            bt_OK.IsEnabled = bt_Anular.IsEnabled = selector == 2 && contando == 0;
            bt_Cancelar.IsEnabled = contando == 0;
            LabelPremio.Content = nombre == "" ? "Sin descripción" : nombre;
            detalleCategoria.Text = nombre == null ? "Seleccione una categoría" : "ID del premio: " + categoria.PremioId;
        }

        internal static IQueryable<Empleados> Participantes(IQueryable<Empleados> empleados)
        {
            return empleados.Where(e => e.EstatusId == 0);
        }

        private bool CargarEmpleados(TombolaDBEntities db)
        {
            var empleados = Participantes(db.Empleados)
                .Select(e => new { e.Codigo, e.Nombre, e.Departamento }).ToList();
            if (empleados.Count == 0)
            {
                MessageBox.Show("No quedan empleados disponibles.");
                return false;
            }
            _codigos = empleados.Select(e => e.Codigo.ToString()).ToArray();
            _nombres = empleados.Select(e => e.Nombre).ToArray();
            _departamento = empleados.Select(e => e.Departamento).ToArray();
            return true;
        }

        private bool PrepararCategoria()
        {
            try
            {
                using (var db = abrir())
                {
                    var categoria = categorias.SelectedItem as Categoria;
                    if (categoria == null) return false;
                    var premio = db.Premios.SingleOrDefault(p => p.PremioId == categoria.PremioId && p.Estatus.Trim() == "0");
                    if (premio == null || !string.Equals((premio.Descripcion ?? "").Trim(), categoria.Nombre,
                        StringComparison.CurrentCultureIgnoreCase))
                    {
                        MessageBox.Show("El premio seleccionado ya no está disponible. Revise el nuevo ID.");
                        CargarCategorias();
                        return false;
                    }
                    if (!CargarEmpleados(db)) return false;
                    codigoPremioGanado = premio.PremioId;
                    premioGanado = premio.Descripcion;
                    _grupo = premio.Grupo.GetValueOrDefault();
                    return true;
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Error al preparar el sorteo"); return false; }
        }

        private void LimpiarDatos()
        {
            selector = 0;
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
            using (TombolaDBEntities ms = abrir())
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
                if (selector == 2)
                {
                    if (preguntar("USTED TIENE UN PREMIO Y UN GANADOR SELECCIONADO, ESTA SEGURO QUE DESEA CANCELAR ESTE SORTEO ?") == MessageBoxResult.Yes)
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


        private int secuenciaSeleccionada;

        private void imgRegalo_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (porCategoria || contando != 0 || selector != 0 || !fillDatos()) return;
            IniciarSorteo(1);
        }

        private void IniciarSorteo(int tipo)
        {
            duracionMs = tipo == 2 ? Convert.ToInt32(VelocidadGanador.SelectedValue) : 5000;
            VelocidadGanador.IsEnabled = false;
            selector = tipo;
            contando = 1;
            if (porCategoria) ActualizarCategoria();
            myTimer.Interval = 50;
            txtTimer.Content = "100";
            SetSpinning(true);
            reloj.Restart();
            myTimer.Start();
        }

        internal static OrdenGruposPremios Siguiente(TombolaDBEntities db)
        {
            var sec = db.Secuencias.Find(1);
            return db.OrdenGruposPremios.Where(o => o.Id >= sec.Secuencia &&
                db.Premios.Any(p => p.Grupo == o.Grupo && p.Estatus.Trim() == "0"))
                .OrderBy(o => o.Id).FirstOrDefault();
        }

        private bool fillDatos()
        {
            using (var db = abrir())
            {
                // Category draws can exhaust a group before its scheduled turn.
                var orden = Siguiente(db);
                if (orden == null)
                {
                    MessageBox.Show("No quedan premios pendientes en las rondas.", "Aviso");
                    return false;
                }
                secuenciaSeleccionada = orden.Id;
                txtRonda.Content = "Ronda " + orden.Ronda;
                _grupo = orden.Grupo.Value;
                var premios = db.Premios.Where(p => p.Grupo == _grupo && p.Estatus.Trim() == "0").ToList();
                _codPremio = premios.Select(p => p.PremioId).ToArray();
                _premio = premios.Select(p => p.Descripcion).ToArray();
                return premios.Count > 0;
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            ActualizarSorteo(reloj.ElapsedMilliseconds);
        }

        internal void ActualizarSorteo(long transcurridoMs)
        {
            if (contando == 0) return;
            int ndx = 0;
            int ndx2 = 0;
            try
            {
                // Keep the 100-to-0 display independent of timer scheduling delays.
                txtTimer.Content = Math.Max(0, 100 - 100 * transcurridoMs / duracionMs).ToString();
                if (selector == 1)
                {


                    ndx = azar.Next(_premio.Length);
                    LabelPremio.Content = _premio[ndx];
                    codigoPremioGanado = _codPremio[ndx];
                    premioGanado = _premio[ndx];
                }

                if (selector == 2)
                {
                    //ndx = getAleatorio(grEmpleados.Items.Count - 1);
                    ndx2 = azar.Next(_codigos.Length);
                    LabelGanador.Content = _codigos[ndx2] + "  "+ _nombres[ndx2];
                    codigoGanador = int.Parse(_codigos[ndx2]);
                    nombreGanador =  _nombres[ndx2];
                }

                if (transcurridoMs >= duracionMs)
                {
                    myTimer.Stop();
                    reloj.Stop();
                    VelocidadGanador.IsEnabled = true;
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
                    if (porCategoria) ActualizarCategoria();
                    Celebrar(selector == 2);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void imageEmpleado_MouseDown(object sender, RoutedEventArgs e)
        {
            if (contando == 0)
            {
                if (selector == 1 || (porCategoria && categorias.SelectedIndex >= 0 && selector == 0))
                {
                    if (porCategoria)
                    {
                        if (!PrepararCategoria()) return;
                    }
                    else
                    {
                        using (var db = abrir())
                            if (!CargarEmpleados(db)) return;
                    }
                    IniciarSorteo(2);
                }
            }
        }


        private void bt_Anular_Click(object sender, RoutedEventArgs e)
        {
            GuardarResultado(false);
        }

        private void bt_OK_Click(object sender, RoutedEventArgs e)
        {
            GuardarResultado(true);
        }

        internal static bool Registrar(TombolaDBEntities db, int codigoGanador, int codigoPremioGanado,
            string premioGanado, bool confirmar, bool porCategoria, int secuenciaSeleccionada, out bool finRonda)
        {
            finRonda = false;
            using (var transaction = new System.Transactions.TransactionScope())
            {
                var emp = db.Empleados.SingleOrDefault(e => e.Codigo == codigoGanador && e.EstatusId == 0);
                var pre = db.Premios.SingleOrDefault(p => p.PremioId == codigoPremioGanado && p.Estatus.Trim() == "0");
                if (emp != null && pre != null && pre.Descripcion == premioGanado)
                {
                    emp.EstatusId = confirmar ? 1 : 2;
                    emp.EstatusDescripcion = confirmar ? "Ganador" : "Anulado";
                    if (confirmar)
                    {
                        // Keep the exact prize reference in the existing varchar(100) winner field.
                        string prefijo = string.Format("[ID {0}] ", pre.PremioId);
                        string referencia = prefijo + pre.Descripcion;
                        if (referencia.Length > 100)
                            referencia = referencia.Substring(0, 97) + "...";
                        db.Ganadores.Add(new Ganadores { Codigo = emp.Codigo, Nombre = emp.Nombre,
                            Premio = referencia, Grupo = pre.Grupo });
                        pre.Estatus = "1";
                        var conteo = db.ConteoPremios.SingleOrDefault(c => c.GrupoId == pre.Grupo);
                        if (conteo != null)
                        {
                            conteo.Ganado = (conteo.Ganado ?? 0) + 1;
                            conteo.Pendiente = db.Premios.Count(p => p.Grupo == pre.Grupo && p.Estatus.Trim() == "0") - 1;
                        }
                        if (!porCategoria)
                        {
                            var sec = db.Secuencias.Find(1);
                            sec.Secuencia = secuenciaSeleccionada + 1;
                            finRonda = sec.Secuencia == sec.Ronda;
                        }
                    }
                    db.SaveChanges();
                    transaction.Complete();
                    return true;
                }

            }
            return false;
        }

        private void GuardarResultado(bool confirmar)
        {
            if (contando != 0 || selector != 2) return;
            if (!confirmar && preguntar(
                "¿Desea anular el sorteo? El empleado quedará excluido y el premio seguirá disponible.") != MessageBoxResult.Yes) return;

            bool guardado = false;
            bool finRonda = false;
            try
            {
                using (var db = abrir())
                    guardado = Registrar(db, codigoGanador, codigoPremioGanado, premioGanado,
                        confirmar, porCategoria, secuenciaSeleccionada, out finRonda);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Error al guardar el sorteo");
                return;
            }

            if (!guardado) MessageBox.Show("El premio o el empleado ya no está disponible. Repita el sorteo.");
            if (guardado && confirmar && Certificado.IsChecked == true)
            {
                try { using (var doc = PreparePrintDocument()) doc.Print(); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Ganador guardado. Error de impresión"); }
            }
            if (porCategoria) CargarCategorias();
            else
            {
                LimpiarDatos();
                if (finRonda)
                {
                    MessageBox.Show("Ha terminado esta ronda de premios.", "Aviso");
                    Close();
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

