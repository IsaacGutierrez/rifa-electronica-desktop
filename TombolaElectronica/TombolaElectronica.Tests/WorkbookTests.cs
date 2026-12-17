using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Xml.Linq;

namespace TombolaElectronica.Tests
{
    [TestClass, TestCategory("Excel")]
    public class WorkbookTests
    {
        private static readonly XNamespace X = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string Type = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
        private readonly string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".xlsx");

        [TestCleanup]
        public void Cleanup() => File.Delete(path);

        private static void Write(PackagePart part, XElement element)
        {
            using (var stream = part.GetStream(FileMode.Create)) element.Save(stream);
        }

        private static XElement Row(int index, params string[] cells)
        {
            return new XElement(X+"row", new XAttribute("r",index), cells.Select((v,i) =>
                new XElement(X+"c",new XAttribute("r",((char)('A'+i)).ToString()+index),
                    new XAttribute("t","inlineStr"),new XElement(X+"is",new XElement(X+"t",v)))));
        }

        private void Report(string code="7", string name="José & Ana", string attendance="Sí",
            bool duplicate=false, string heading="EMPLEADO", bool empty=false, bool shared=false)
        {
            using (var book=Package.Open(path,FileMode.Create))
            {
                var main=book.CreatePart(new Uri("/xl/workbook.xml",UriKind.Relative),Type+"sheet.main+xml");
                book.CreateRelationship(main.Uri,TargetMode.Internal,R.NamespaceName+"/officeDocument");
                var sheets=new XElement(X+"sheets");
                for(int n=1;n<=2;n++)
                {
                    var sheet=book.CreatePart(new Uri("/xl/worksheets/sheet"+n+".xml",UriKind.Relative),Type+"worksheet+xml");
                    var link=main.CreateRelationship(sheet.Uri,TargetMode.Internal,R.NamespaceName+"/worksheet");
                    sheets.Add(new XElement(X+"sheet",new XAttribute("name",n==1?"Sheet1":"Asistencia"),
                        new XAttribute("sheetId",n),new XAttribute(R+"id",link.Id)));
                    var data=new XElement(X+"sheetData");
                    if(n==2)
                    {
                        data.Add(Row(1,"CENTRO","Asistió","CÓDIGO","PUESTO",heading,"DEPARTAMENTO","LECTORA"));
                        if(!empty)
                        {
                            var row=Row(2,"Duarte",attendance,code,"Analista",name,"Ventas","123");
                            if(shared)
                            {
                                var strings=book.CreatePart(new Uri("/xl/sharedStrings.xml",UriKind.Relative),Type+"sharedStrings+xml");
                                main.CreateRelationship(strings.Uri,TargetMode.Internal,R.NamespaceName+"/sharedStrings");
                                Write(strings,new XElement(X+"sst",new XElement(X+"si",new XElement(X+"t",name))));
                                var employee=row.Elements().ElementAt(4);
                                employee.SetAttributeValue("t","s");
                                employee.ReplaceNodes(new XElement(X+"v",0));
                                var number=row.Elements().ElementAt(2);
                                number.SetAttributeValue("t","n");
                                number.ReplaceNodes(new XElement(X+"v",code));
                            }
                            data.Add(row);
                            data.Add(Row(3,"",""));
                            if(duplicate) data.Add(Row(4,"Duarte","SI",code,"Analista","Otro","Ventas"));
                        }
                    }
                    Write(sheet,new XElement(X+"worksheet",data));
                }
                Write(main,new XElement(X+"workbook",sheets));
            }
        }

        [TestMethod]
        [DataRow(true,"SI",0)]
        [DataRow(false,"Sí",0)]
        [DataRow(false,"no",3)]
        public void MapsAttendanceByHeadingAndUsesNamedSheet(bool shared,string attendance,int status)
        {
            Report(attendance:attendance,shared:shared);
            var e=ReporteAsistencia.Leer(path).Single();
            Assert.AreEqual(7,e.Codigo);
            Assert.AreEqual("José & Ana",e.Nombre);
            Assert.AreEqual("Duarte",e.Localidad);
            Assert.AreEqual("Analista",e.Puesto);
            Assert.AreEqual("Ventas",e.Departamento);
            Assert.AreEqual("Grupo Rica",e.Compania);
            Assert.AreEqual(1,e.Grupo);
            Assert.AreEqual(status,e.EstatusId);
        }

        [TestMethod]
        [DataRow("0","Ana","SI")]
        [DataRow("-1","Ana","SI")]
        [DataRow("X","Ana","SI")]
        [DataRow("2147483648","Ana","SI")]
        [DataRow("7","  ","SI")]
        [DataRow("7","Ana","")]
        [DataRow("7","Ana","maybe")]
        public void RejectsInvalidRowsWithRowNumber(string code,string name,string attendance)
        {
            Report(code,name,attendance);
            StringAssert.Contains(Assert.ThrowsException<InvalidDataException>(()=>ReporteAsistencia.Leer(path)).Message,"Fila 2");
        }

        [TestMethod]
        [DataRow("duplicate")]
        [DataRow("missing header")]
        [DataRow("repeated header")]
        [DataRow("empty")]
        [DataRow("too long")]
        public void RejectsUnsafeReplacement(string problem)
        {
            Report(duplicate:problem=="duplicate",empty:problem=="empty",
                heading:problem=="missing header"?"OTHER":problem=="repeated header"?"CENTRO":"EMPLEADO",
                name:problem=="too long"?new string('A',101):"Ana");
            Assert.ThrowsException<InvalidDataException>(()=>ReporteAsistencia.Leer(path));
        }

        [TestMethod]
        public void ExportPreservesOrderEscapesTextSeparatesIdAndSupportsLegacyPrizes()
        {
            ExcelGanadores.Guardar(path,new[] {
                new Ganadores { Codigo=22, Nombre="=1+1", Premio="[ID 45] TV & audio", Grupo=2 },
                new Ganadores { Codigo=11, Nombre="José", Premio="Radio" }
            });
            using(var book=Package.Open(path,FileMode.Open,FileAccess.Read))
            using(var stream=book.GetPart(new Uri("/xl/worksheets/sheet1.xml",UriKind.Relative)).GetStream())
            {
                var xml=XElement.Load(stream);
                var rows=xml.Descendants(X+"row").Select(r=>r.Elements(X+"c").Select(c=>c.Value).ToArray()).ToArray();
                CollectionAssert.AreEqual(new[]{"Código","Nombre","Premio","ID del premio","Grupo"},rows[0]);
                CollectionAssert.AreEqual(new[]{"22","=1+1","TV & audio","45","2"},rows[1]);
                CollectionAssert.AreEqual(new[]{"11","José","Radio","",""},rows[2]);
                Assert.IsFalse(xml.Descendants(X+"f").Any());
                Assert.AreEqual("A1:E3",(string)xml.Element(X+"autoFilter").Attribute("ref"));
            }
        }
    }
}
