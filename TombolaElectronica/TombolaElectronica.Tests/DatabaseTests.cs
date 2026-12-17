using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Transactions;
using System.Collections.Generic;

namespace TombolaElectronica.Tests
{
    [TestClass, TestCategory("LocalDB")]
    public class DatabaseTests
    {
        // Never read connection strings from App.config or the user's environment.
        private const string Server = @"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;Pooling=False;";
        private static readonly string Name = "RaffleTest_" + Guid.NewGuid().ToString("N");
        private static bool created;

        private static void Execute(string sql, string catalog)
        {
            using (var cn = new SqlConnection(Server + "Initial Catalog=" + catalog))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private static TombolaDBEntities Open()
        {
            return new TombolaDBEntities("metadata=res://*/Model1.csdl|res://*/Model1.ssdl|res://*/Model1.msl;" +
                "provider=System.Data.SqlClient;provider connection string='" + Server + "Initial Catalog=" + Name + "'");
        }

        [ClassInitialize]
        public static void Create(TestContext context)
        {
            Execute("CREATE DATABASE [" + Name + "]", "master");
            created = true;
            Execute(@"
CREATE TABLE Empleados(Codigo int PRIMARY KEY,Nombre varchar(100),Grupo int,Compania varchar(100),
 Localidad varchar(100),Puesto varchar(100),Departamento varchar(100),EstatusId int,EstatusDescripcion varchar(100));
CREATE TABLE Ganadores(Codigo int PRIMARY KEY,Nombre varchar(100),Premio varchar(100),Grupo int);
CREATE TABLE Premios(PremioId int PRIMARY KEY,Descripcion varchar(150),Estatus varchar(10),Grupo int);
CREATE TABLE ConteoPremios(GrupoId int PRIMARY KEY,Ganado int,Pendiente int);
CREATE TABLE Secuencias(ID int PRIMARY KEY,Secuencia int,Ronda int);
CREATE TABLE OrdenGruposPremios(Id int PRIMARY KEY,Grupo int,Ronda int);", Name);
        }

        [ClassCleanup]
        public static void Drop()
        {
            if (created) Execute("DROP DATABASE [" + Name + "]", "master");
        }

        [TestInitialize]
        public void Seed()
        {
            Execute(@"
DELETE FROM Ganadores; DELETE FROM Empleados; DELETE FROM Premios;
DELETE FROM ConteoPremios; DELETE FROM Secuencias; DELETE FROM OrdenGruposPremios;
INSERT Empleados(Codigo,Nombre,EstatusId) VALUES(1,'Ana',0),(2,'Ana',0),(3,'Pedro',2);
INSERT Premios VALUES(10,'TV','0',1),(12,'TV','0',1),(15,'Radio','0',2);
INSERT ConteoPremios VALUES(1,0,2),(2,0,1);
INSERT Secuencias VALUES(1,1,3);
INSERT OrdenGruposPremios VALUES(1,1,1),(2,1,1),(3,2,2);", Name);
        }

        private static bool Draw(int employee=1, int prize=10, bool confirm=true, string description="TV")
        {
            using (var db = Open())
                return FormularioRifa.Registrar(db, employee, prize, description, confirm, true, 0, out _);
        }

        public TestContext TestContext { get; set; }

        [TestMethod, TestCategory("Simulation")]
        public void FullCategoryRaffleAwardsAll154PrizesExactlyOnce()
        {
            // Match the six prize ranges in Database/MockData_Rifa.sql without executing
            // its USE statement. Only the class's disposable LocalDB catalog is touched.
            const int employees = 1983;
            const int prizes = 154;
            const int seed = 1542026;
            Execute(@"
DELETE FROM Empleados; DELETE FROM Premios; DELETE FROM ConteoPremios;
WITH Numbers AS (
    SELECT 1 AS n UNION ALL SELECT n+1 FROM Numbers WHERE n<1983
)
INSERT Empleados(Codigo,Nombre,EstatusId,EstatusDescripcion)
SELECT n, CONCAT('Empleado ',n), 0, 'Participa' FROM Numbers OPTION (MAXRECURSION 2000);

INSERT Premios(PremioId,Descripcion,Estatus,Grupo)
SELECT Codigo, 'Premio en efectivo $' + CASE
    WHEN Codigo<=2 THEN '100,000.00' WHEN Codigo<=10 THEN '50,000.00'
    WHEN Codigo<=22 THEN '30,000.00' WHEN Codigo<=34 THEN '20,000.00'
    WHEN Codigo<=54 THEN '15,000.00' ELSE '10,000.00' END,
    '0', CASE WHEN Codigo<=10 THEN 1 ELSE 2 END
FROM Empleados WHERE Codigo<=154;
INSERT ConteoPremios VALUES(1,0,10),(2,0,144);
UPDATE Secuencias SET Ronda=11 WHERE ID=1;", Name);

            var random = new Random(seed);
            var pairs = new Dictionary<int,int>();
            var drawn = new HashSet<int>();
            Dictionary<int,Premios> inventory;
            using (var db = Open()) inventory = db.Premios.ToDictionary(p => p.PremioId);
            CollectionAssert.AreEquivalent(Enumerable.Range(1,prizes).ToArray(), inventory.Keys.ToArray());
            Assert.AreEqual(6, inventory.Values.Select(p => p.Descripcion).Distinct().Count());

            for (int i=0; i<prizes; i++)
            {
                int employee, id;
                using (var db = Open())
                {
                    var eligible = FormularioRifa.Participantes(db.Empleados)
                        .OrderBy(e => e.Codigo).Select(e => e.Codigo).ToArray();
                    var categories = FormularioRifa.Agrupar(db.Premios.ToList(), out int remaining);
                    Assert.AreEqual(employees-i, eligible.Length);
                    Assert.IsFalse(eligible.Any(pairs.ContainsKey), "A previous winner is still eligible.");
                    Assert.AreEqual(prizes-i, remaining);
                    Assert.IsTrue(categories.Count>0);
                    id = categories[random.Next(categories.Count)].PremioId;
                    employee = eligible[random.Next(eligible.Length)];
                }
                Assert.IsTrue(drawn.Add(id), $"Draw {i+1} repeated prize {id}");
                Assert.IsFalse(pairs.ContainsKey(employee), $"Draw {i+1} repeated employee {employee}");
                Assert.IsTrue(Draw(employee,id,true,inventory[id].Descripcion), $"Draw {i+1} failed");
                pairs.Add(employee,id);
            }

            // Audit persisted winners independently of the in-memory draw log.
            using (var db = Open())
            {
                var winners = db.Ganadores.ToList();
                Assert.AreEqual(prizes, winners.Count);
                Assert.AreEqual(prizes, winners.Select(w => w.Codigo).Distinct().Count());
                var ids = new HashSet<int>();
                foreach (var winner in winners)
                {
                    var match = System.Text.RegularExpressions.Regex.Match(winner.Premio, @"^\[ID (\d+)\] (.+)$");
                    Assert.IsTrue(match.Success, winner.Premio);
                    int id = int.Parse(match.Groups[1].Value);
                    Assert.IsTrue(ids.Add(id), $"Repeated prize ID {id} in Ganadores");
                    Assert.AreEqual(pairs[winner.Codigo], id);
                    Assert.AreEqual(inventory[id].Descripcion, match.Groups[2].Value);
                    Assert.AreEqual(inventory[id].Grupo, winner.Grupo);
                    Assert.AreEqual("Empleado " + winner.Codigo, winner.Nombre);
                }
                CollectionAssert.AreEquivalent(inventory.Keys.ToArray(), ids.ToArray());
                CollectionAssert.AreEquivalent(pairs.Keys.ToArray(),
                    db.Empleados.Where(e => e.EstatusId==1).Select(e => e.Codigo).ToArray());
                Assert.AreEqual(employees-prizes, FormularioRifa.Participantes(db.Empleados).Count());
                Assert.AreEqual(prizes, db.Premios.Count(p => p.Estatus=="1"));
                Assert.AreEqual(0, FormularioRifa.Agrupar(db.Premios.ToList(), out int pending).Count);
                Assert.AreEqual(0, pending);
                Assert.IsTrue(db.ConteoPremios.All(c => c.Pendiente==0));
                Assert.AreEqual(10, db.ConteoPremios.Find(1).Ganado);
                Assert.AreEqual(144, db.ConteoPremios.Find(2).Ganado);
                TestContext.WriteLine($"Seed {seed}. Saved {winners.Count} awards to {pairs.Count} distinct employees. " +
                    $"Verified {ids.Count} distinct prize IDs. Pending {pending}. Eligible employees {employees-prizes}.");
                foreach (var group in inventory.Values.GroupBy(p => p.Descripcion))
                    TestContext.WriteLine($"{group.Key}: {group.Count(p => ids.Contains(p.PremioId))} awarded.");
            }
        }

        [STATestMethod, TestCategory("WPF")]
        public void CategoryWindowLocksDrawAndAdvancesOnlyOnConfirmation()
        {
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.InitializeComponent();
            int prompts = 0;
            var window = new FormularioRifa(true, Open, message => {
                prompts++;
                return MessageBoxResult.No;
            });
            try
            {
                Assert.AreEqual("2500", window.VelocidadGanador.SelectedValue);
                foreach (var speed in new[] { new { Index=0, Ms=5000 }, new { Index=2, Ms=1000 } })
                {
                    var trial = new FormularioRifa(true, Open, message => MessageBoxResult.No);
                    try
                    {
                        trial.Certificado.IsChecked = false;
                        trial.VelocidadGanador.SelectedIndex = speed.Index;
                        trial.categorias.SelectedValue = "TV";
                        trial.imageEmpleado.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Assert.IsFalse(trial.VelocidadGanador.IsEnabled);
                        trial.ActualizarSorteo(speed.Ms - 1);
                        Assert.IsFalse(trial.bt_OK.IsEnabled);
                        trial.ActualizarSorteo(speed.Ms);
                        Assert.IsTrue(trial.bt_OK.IsEnabled);
                        Assert.IsTrue(trial.VelocidadGanador.IsEnabled);
                    }
                    finally { trial.Close(); }
                }
                window.Certificado.IsChecked = false;
                Assert.IsFalse(window.imageEmpleado.IsEnabled);
                Assert.IsFalse(window.bt_OK.IsEnabled);
                window.categorias.SelectedValue = "TV";
                Assert.IsTrue(window.imageEmpleado.IsEnabled);
                StringAssert.Contains(window.detalleCategoria.Text, "10");
                window.imageEmpleado.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.IsFalse(window.categorias.IsEnabled);
                Assert.IsFalse(window.bt_OK.IsEnabled);
                Assert.IsFalse(window.imageEmpleado.IsEnabled);
                Assert.IsFalse(window.VelocidadGanador.IsEnabled);
                window.ActualizarSorteo(1250);
                Assert.AreEqual("50", window.txtTimer.Content);
                window.ActualizarSorteo(2499);
                Assert.IsFalse(window.bt_OK.IsEnabled);
                window.ActualizarSorteo(2500);
                Assert.IsTrue(window.VelocidadGanador.IsEnabled);
                Assert.IsTrue(window.bt_OK.IsEnabled);
                StringAssert.Contains(window.detalleCategoria.Text, "10");
                window.bt_Anular.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                window.bt_Cancelar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.AreEqual(2, prompts);
                using (var db=Open()) Assert.IsFalse(db.Ganadores.Any());
                window.bt_OK.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.AreEqual(2, prompts);
                Assert.IsFalse(window.bt_OK.IsEnabled);
                Assert.IsTrue(window.categorias.IsEnabled);
                StringAssert.Contains(window.detalleCategoria.Text, "12");
                using (var db=Open()) Assert.AreEqual("[ID 10] TV", db.Ganadores.Single().Premio);
            }
            finally
            {
                window.Close();
                app.Shutdown();
            }
        }

        [TestMethod]
        public void LongDescriptionRetainsIdAndFitsWinnerColumn()
        {
            Execute("UPDATE Premios SET Descripcion=REPLICATE('Z',150) WHERE PremioId=10", Name);
            Assert.IsTrue(Draw(description:new string('Z',150)));
            using (var db=Open())
            {
                string text=db.Ganadores.Single().Premio;
                Assert.AreEqual(100,text.Length);
                StringAssert.StartsWith(text,"[ID 10] ");
                StringAssert.EndsWith(text,"...");
            }
        }

        [TestMethod]
        public void ConfirmTracksExactPairAndRefreshesPendingWithoutMovingRound()
        {
            Assert.IsTrue(Draw());
            using (var db = Open())
            {
                var winner = db.Ganadores.Single();
                Assert.AreEqual("Ana", winner.Nombre);
                Assert.AreEqual(1, winner.Codigo);
                Assert.AreEqual("[ID 10] TV", winner.Premio);
                Assert.AreEqual(1, db.Empleados.Find(1).EstatusId);
                Assert.AreEqual("1", db.Premios.Find(10).Estatus);
                Assert.AreEqual(1, db.ConteoPremios.Find(1).Ganado);
                Assert.AreEqual(1, db.ConteoPremios.Find(1).Pendiente);
                Assert.AreEqual(1, db.Secuencias.Find(1).Secuencia);
                Assert.AreEqual(12, FormularioRifa.Agrupar(db.Premios.ToList(), out _).Single(c => c.Nombre=="TV").PremioId);
                Assert.AreEqual(2, FormularioRifa.Participantes(db.Empleados).Single().Codigo);
            }
        }

        [TestMethod]
        [DataRow(1,12,"TV")]
        [DataRow(2,10,"TV")]
        [DataRow(2,12,"Changed")]
        [DataRow(3,12,"TV")]
        [DataRow(99,12,"TV")]
        [DataRow(2,99,"TV")]
        public void RejectStaleOrInvalidDraw(int employee, int prize, string label)
        {
            Assert.IsTrue(Draw());
            Assert.IsFalse(Draw(employee,prize,true,label));
            using (var db = Open())
            {
                Assert.AreEqual(1,db.Ganadores.Count());
                Assert.AreEqual(0,db.Empleados.Find(2).EstatusId);
                Assert.AreEqual("0",db.Premios.Find(12).Estatus);
            }
        }

        [TestMethod]
        public void AnnulExcludesOnlyEmployeeAndLeavesPrizeAvailable()
        {
            Assert.IsTrue(Draw(confirm:false));
            using (var db = Open())
            {
                Assert.AreEqual(2,db.Empleados.Find(1).EstatusId);
                Assert.AreEqual(0,db.Ganadores.Count());
                Assert.AreEqual(2,db.ConteoPremios.Find(1).Pendiente);
            }
            Assert.IsTrue(Draw(2));
        }

        [TestMethod]
        public void RoundDrawAdvancesAndDetectsBoundary()
        {
            using (var db = Open())
                Assert.IsTrue(FormularioRifa.Registrar(db,1,10,"TV",true,false,1,out bool end) && !end);
            using (var db = Open())
                Assert.IsTrue(FormularioRifa.Registrar(db,2,12,"TV",true,false,2,out bool last) && last);
            using (var db = Open()) Assert.AreEqual(3, db.Secuencias.Find(1).Secuencia);
        }

        [TestMethod]
        public void RoundSkipsExhaustedGroupsAndStopsWhenEmpty()
        {
            Assert.IsTrue(Draw());
            Assert.IsTrue(Draw(2,12));
            using (var db = Open()) Assert.AreEqual(3,FormularioRifa.Siguiente(db).Id);
            Execute("UPDATE Premios SET Estatus='1'",Name);
            using (var db = Open()) Assert.IsNull(FormularioRifa.Siguiente(db));
        }

        [TestMethod]
        public void DuplicateWinnerFailureRollsBackAllChanges()
        {
            Execute("INSERT Ganadores(Codigo) VALUES(1)",Name);
            Assert.ThrowsException<System.Data.Entity.Infrastructure.DbUpdateException>(() => Draw());
            using (var db = Open())
            {
                Assert.AreEqual("0",db.Premios.Find(10).Estatus);
                Assert.AreEqual(0,db.Empleados.Find(1).EstatusId);
                Assert.AreEqual(0,db.ConteoPremios.Find(1).Ganado);
            }
        }

        private static void Reset()
        {
            using (var tx = new TransactionScope())
            using (var db = Open())
            {
                db.Database.ExecuteSqlCommand(MainWindow.SqlReinicio);
                tx.Complete();
            }
        }

        [TestMethod]
        public void ResetRestoresAllCountersAndIsRepeatable()
        {
            Assert.IsTrue(Draw());
            Execute("DELETE ConteoPremios WHERE GrupoId=2; UPDATE Secuencias SET Secuencia=4,Ronda=4",Name);
            Reset();
            Reset();
            using (var db = Open())
            {
                Assert.IsFalse(db.Ganadores.Any());
                Assert.AreEqual(3,db.Empleados.Count(e=>e.EstatusId==0));
                Assert.AreEqual(3,db.Premios.Count(p=>p.Estatus=="0"));
                Assert.AreEqual(1,db.Secuencias.Find(1).Secuencia);
                Assert.AreEqual(3,db.Secuencias.Find(1).Ronda);
                Assert.AreEqual(2,db.ConteoPremios.Find(1).Pendiente);
                Assert.AreEqual(1,db.ConteoPremios.Find(2).Pendiente);
                Assert.AreEqual(0,db.ConteoPremios.Sum(c=>c.Ganado));
            }
        }

        [TestMethod]
        [DataRow("Secuencias")]
        [DataRow("OrdenGruposPremios")]
        public void IncompleteScheduleRollsBackReset(string table)
        {
            Assert.IsTrue(Draw());
            Execute("DELETE FROM "+table,Name);
            Assert.ThrowsException<SqlException>(()=>Reset());
            using (var db = Open())
            {
                Assert.AreEqual(1,db.Ganadores.Count());
                Assert.AreEqual(1,db.Empleados.Find(1).EstatusId);
                Assert.AreEqual("1",db.Premios.Find(10).Estatus);
            }
        }

        [TestMethod]
        public void RosterReplacementUpdatesAddsRemovesAndKeepsHistory()
        {
            Assert.IsTrue(Draw());
            Dictionary<int,Empleados> old;
            using (var db = Open()) old=db.Empleados.ToDictionary(e=>e.Codigo);
            var rows=new List<Empleados>{ new Empleados{Codigo=2,Nombre="Updated",EstatusId=0},
                new Empleados{Codigo=4,Nombre="New",EstatusId=3} };
            using (var db = Open()) ImportarEmpleados.Guardar(db,rows,old,new HashSet<int>{1});
            using (var db = Open())
            {
                Assert.AreEqual(2,db.Empleados.Count());
                Assert.AreEqual("Updated",db.Empleados.Find(2).Nombre);
                Assert.AreEqual(3,db.Empleados.Find(4).EstatusId);
                Assert.AreEqual(1,db.Ganadores.Single().Codigo);
                Assert.AreEqual("1",db.Premios.Find(10).Estatus);
            }
        }

        [TestMethod]
        public void StaleImportPreviewCannotOverwriteChanges()
        {
            Dictionary<int,Empleados> old;
            using (var db = Open()) old=db.Empleados.ToDictionary(e=>e.Codigo);
            Execute("UPDATE Empleados SET Nombre='Updated' WHERE Codigo=1",Name);
            using (var db = Open())
                Assert.ThrowsException<InvalidOperationException>(()=>ImportarEmpleados.Guardar(db,
                    new List<Empleados>{new Empleados{Codigo=8}},old,new HashSet<int>()));
            using (var db = Open()) Assert.AreEqual("Updated",db.Empleados.Find(1).Nombre);
        }
    }
}
