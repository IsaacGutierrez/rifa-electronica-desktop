using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

[assembly: DoNotParallelize]

namespace TombolaElectronica.Tests
{
    [TestClass, TestCategory("Unit")]
    public class RaffleTests
    {
        [TestMethod]
        public void CategoriesNormalizeNamesCountAllAndOfferLowestPendingId()
        {
            var groups = FormularioRifa.Agrupar(new[] {
                new Premios { PremioId=9, Descripcion=" TV ", Estatus="0 " },
                new Premios { PremioId=2, Descripcion="tv", Estatus="0" },
                new Premios { PremioId=1, Descripcion="TV", Estatus="1" },
                new Premios { PremioId=3, Descripcion="Radio", Estatus="1" }
            }, out int count);
            Assert.AreEqual(2, count);
            Assert.AreEqual(2, groups.Single().PremioId);
            StringAssert.Contains(groups.Single().Texto, "2 de 3");
        }

        [TestMethod]
        public void EmptyInventoryHasNoSelection()
        {
            Assert.AreEqual(0, FormularioRifa.Agrupar(new Premios[0], out int count).Count);
            Assert.AreEqual(0, count);
        }

        [TestMethod]
        public void UncategorizedPrizesHaveAFallbackLabel()
        {
            var group = FormularioRifa.Agrupar(new[] { new Premios { Estatus="0" } }, out _).Single();
            StringAssert.Contains(group.Texto, "Sin descripción");
        }

        [TestMethod]
        public void OnlyParticipatingEmployeesCanBeDrawn()
        {
            var employees = new int?[] {0,1,2,3,null}.Select(s => new Empleados { EstatusId=s });
            Assert.AreEqual(0, FormularioRifa.Participantes(employees.AsQueryable()).Single().EstatusId);
        }

        [TestMethod]
        public void NoEligibleEmployeesGivesEmptyPool()
        {
            Assert.IsFalse(FormularioRifa.Participantes(new[] { new Empleados { EstatusId=1 } }.AsQueryable()).Any());
        }

        [TestMethod]
        [DataRow(0, 3)]
        [DataRow(1, 1)]
        [DataRow(2, 2)]
        [DataRow(3, 3)]
        public void ImportPreservesAssignmentsAndProtectedStates(int original, int expected)
        {
            var row = new Empleados { Codigo=7, Grupo=1, EstatusId=3 };
            var old = new Empleados { Codigo=7, Grupo=4, Compania="ABC", EstatusId=original };
            ImportarEmpleados.Preparar(new List<Empleados>{row}, new Dictionary<int, Empleados>{{7,old}}, new HashSet<int>());
            Assert.AreEqual(expected, row.EstatusId);
            Assert.AreEqual(4, row.Grupo);
            Assert.AreEqual("ABC", row.Compania);
        }

        [TestMethod]
        public void ReturningWinnerCannotReenterThroughImport()
        {
            var row = new Empleados { Codigo=8, EstatusId=0 };
            ImportarEmpleados.Preparar(new List<Empleados>{row}, new Dictionary<int, Empleados>(), new HashSet<int>{8});
            Assert.AreEqual(1, row.EstatusId);
            Assert.AreEqual("Ganador", row.EstatusDescripcion);
        }

        [TestMethod]
        public void NameSearchKeepsDistinctEmployeesAndIgnoresCase()
        {
            var people = new[] { new Ganadores { Nombre="ANA", Codigo=1 }, new Ganadores { Nombre="Ana", Codigo=2 }, new Ganadores() };
            CollectionAssert.AreEqual(new[] {1,2}, people.Where(p => FormularioGanadores.Coincide(p,"an")).Select(p => p.Codigo).ToArray());
            Assert.IsTrue(people.All(p => FormularioGanadores.Coincide(p,"")));
        }

        [TestMethod]
        public void CertificateRendersOffscreenWithoutPrinter()
        {
            using (var page = new Bitmap(1100,850))
            using (var logo = new Bitmap(64,64))
            using (var graphics = Graphics.FromImage(page))
            {
                CertificadoImpresion.Dibujar(graphics, logo, 123, "María García", "TV");
                Assert.IsTrue(page.GetPixel(120,400).A > 0);
                Assert.IsTrue(page.GetPixel(700,400).A > 0);
            }
        }
    }
}
