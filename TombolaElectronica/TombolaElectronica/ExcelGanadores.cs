using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Packaging;
using System.Xml.Linq;

namespace TombolaElectronica
{
    // SpreadsheetML via WindowsBase, so the raffle computer does not need Excel installed.
    internal static class ExcelGanadores
    {
        private static readonly XNamespace Xml = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string Tipo = "application/vnd.openxmlformats-officedocument.spreadsheetml.";

        internal static void Guardar(string ruta, IList<Ganadores> ganadores)
        {
            using (var buffer = new MemoryStream())
            {
                using (var libro = Package.Open(buffer, FileMode.Create, FileAccess.ReadWrite))
                {
                    var principal = libro.CreatePart(new Uri("/xl/workbook.xml", UriKind.Relative),
                        Tipo + "sheet.main+xml", CompressionOption.Normal);
                    libro.CreateRelationship(principal.Uri, TargetMode.Internal, Rel.NamespaceName + "/officeDocument");
                    var hoja = libro.CreatePart(new Uri("/xl/worksheets/sheet1.xml", UriKind.Relative),
                        Tipo + "worksheet+xml", CompressionOption.Normal);
                    var enlace = principal.CreateRelationship(new Uri("worksheets/sheet1.xml", UriKind.Relative),
                        TargetMode.Internal, Rel.NamespaceName + "/worksheet");

                    using (var salida = principal.GetStream())
                        new XElement(Xml + "workbook", new XElement(Xml + "sheets",
                            new XElement(Xml + "sheet", new XAttribute("name", "Ganadores"),
                                new XAttribute("sheetId", 1), new XAttribute(Rel + "id", enlace.Id)))).Save(salida);

                    var datos = new XElement(Xml + "sheetData",
                        Fila("Código", "Nombre", "Premio", "ID del premio", "Grupo"));
                    foreach (var ganador in ganadores)
                    {
                        string premio = ganador.Premio ?? "";
                        int fin = premio.IndexOf("] ", StringComparison.Ordinal);
                        int id;
                        string referencia = "";
                        if (fin > 4 && premio.StartsWith("[ID ", StringComparison.Ordinal)
                            && int.TryParse(premio.Substring(4, fin - 4), out id))
                        {
                            referencia = id.ToString();
                            premio = premio.Substring(fin + 2);
                        }
                        datos.Add(Fila(ganador.Codigo.ToString(), ganador.Nombre, premio, referencia, ganador.Grupo.ToString()));
                    }

                    var vista = new XElement(Xml + "sheetView", new XAttribute("workbookViewId", 0),
                        new XElement(Xml + "pane", new XAttribute("ySplit", 1), new XAttribute("topLeftCell", "A2"),
                            new XAttribute("activePane", "bottomLeft"), new XAttribute("state", "frozen")));
                    using (var salida = hoja.GetStream())
                        new XElement(Xml + "worksheet", new XElement(Xml + "sheetViews", vista),
                            new XElement(Xml + "cols", Columna(1, 18), Columna(2, 48), Columna(3, 55),
                                Columna(4, 21), Columna(5, 14)), datos,
                            new XElement(Xml + "autoFilter", new XAttribute("ref", "A1:E" + (ganadores.Count + 1)))).Save(salida);
                }
                File.WriteAllBytes(ruta, buffer.ToArray());
            }
        }

        private static XElement Columna(int indice, int ancho)
        {
            return new XElement(Xml + "col", new XAttribute("min", indice), new XAttribute("max", indice),
                new XAttribute("width", ancho), new XAttribute("customWidth", 1));
        }

        private static XElement Fila(params string[] valores)
        {
            var fila = new XElement(Xml + "row");
            // Inline text preserves identifiers and prevents names from being treated as formulas.
            foreach (string valor in valores)
                fila.Add(new XElement(Xml + "c", new XAttribute("t", "inlineStr"),
                    new XElement(Xml + "is", new XElement(Xml + "t", valor ?? ""))));
            return fila;
        }
    }
}
