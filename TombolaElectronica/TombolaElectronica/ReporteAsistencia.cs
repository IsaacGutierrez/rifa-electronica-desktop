using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace TombolaElectronica
{
    internal static class ReporteAsistencia
    {
        private static readonly XNamespace Hoja = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/";
        private static readonly string[] Campos = { "CODIGO", "EMPLEADO", "PUESTO", "DEPARTAMENTO", "CENTRO", "ASISTIO" };

        private static XElement LeerXml(PackagePart parte)
        {
            using (var stream = parte.GetStream())
            using (var lector = XmlReader.Create(stream, new XmlReaderSettings { MaxCharactersInDocument = 64000000 }))
                return XElement.Load(lector);
        }

        private static string Texto(XElement elemento)
        {
            return string.Concat(elemento.Descendants(Hoja + "t").Select(t => t.Value));
        }

        private static string Normalizar(string valor)
        {
            return valor.Trim().ToUpperInvariant().Replace('Ó', 'O').Replace('Í', 'I');
        }

        internal static List<Empleados> Leer(string ruta)
        {
            using (var archivo = File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var paquete = Package.Open(archivo, FileMode.Open, FileAccess.Read))
            {
                var libro = paquete.GetPart(new Uri("/xl/workbook.xml", UriKind.Relative));
                var palabras = libro.GetRelationshipsByType(Rel + "sharedStrings").FirstOrDefault();
                var textos = palabras == null ? new string[0] :
                    LeerXml(paquete.GetPart(PackUriHelper.ResolvePartUri(libro.Uri, palabras.TargetUri)))
                        .Elements(Hoja + "si").Select(Texto).ToArray();
                var hojas = LeerXml(libro).Descendants(Hoja + "sheet").ToList();
                var pestaña = hojas.FirstOrDefault(h => string.Equals((string)h.Attribute("name"),
                    "Asistencia", StringComparison.OrdinalIgnoreCase)) ?? hojas.First();
                var enlace = libro.GetRelationship((string)pestaña.Attribute(XName.Get("id", Rel.TrimEnd('/'))));
                var hoja = LeerXml(paquete.GetPart(PackUriHelper.ResolvePartUri(libro.Uri, enlace.TargetUri)));
                return LeerFilas(hoja.Element(Hoja + "sheetData").Elements(Hoja + "row"), textos);
            }
        }

        private static List<Empleados> LeerFilas(IEnumerable<XElement> filas, string[] textos)
        {
            var resultado = new List<Empleados>();
            var codigos = new HashSet<int>();
            Dictionary<string, string> columnas = null;
            foreach (var fila in filas)
            {
                var valores = new Dictionary<string, string>();
                foreach (var celda in fila.Elements(Hoja + "c"))
                {
                    string columna = new string(((string)celda.Attribute("r")).TakeWhile(char.IsLetter).ToArray());
                    string tipo = (string)celda.Attribute("t");
                    string valor = (string)celda.Element(Hoja + "v") ?? "";
                    if (tipo == "inlineStr") valor = Texto(celda);
                    if (tipo == "s") valor = textos[int.Parse(valor, CultureInfo.InvariantCulture)];
                    valores[columna] = valor.Trim();
                }
                if (valores.Values.All(string.IsNullOrEmpty)) continue;
                if (columnas == null)
                {
                    columnas = new Dictionary<string, string>();
                    foreach (var campo in Campos)
                    {
                        var coincidencias = valores.Where(v => Normalizar(v.Value) == campo).ToList();
                        if (coincidencias.Count != 1)
                            throw new InvalidDataException("Falta la columna " + campo + " o está repetida en la hoja seleccionada.");
                        columnas.Add(campo, coincidencias[0].Key);
                    }
                    continue;
                }

                string prefijo = "Fila " + (string)fila.Attribute("r") + ": ";
                Func<string, string> campoValor = campo => {
                    string valor;
                    if (!valores.TryGetValue(columnas[campo], out valor)) return "";
                    if (valor.Length > 100) throw new InvalidDataException(prefijo + campo + " supera los 100 caracteres.");
                    return valor;
                };
                int codigo;
                if (!int.TryParse(campoValor("CODIGO"), NumberStyles.None, CultureInfo.InvariantCulture, out codigo) || codigo <= 0)
                    throw new InvalidDataException(prefijo + "código de empleado inválido.");
                if (!codigos.Add(codigo)) throw new InvalidDataException(prefijo + "código repetido " + codigo);
                if (campoValor("EMPLEADO") == "") throw new InvalidDataException(prefijo + "falta el nombre del empleado.");
                string asistencia = Normalizar(campoValor("ASISTIO"));
                if (asistencia != "SI" && asistencia != "NO")
                    throw new InvalidDataException(prefijo + "Asistió debe indicar SI o NO.");
                resultado.Add(new Empleados {
                    Codigo = codigo, Nombre = campoValor("EMPLEADO"), Puesto = campoValor("PUESTO"),
                    Departamento = campoValor("DEPARTAMENTO"), Localidad = campoValor("CENTRO"),
                    Grupo = 1, Compania = "Grupo Rica", EstatusId = asistencia == "SI" ? 0 : 3,
                    EstatusDescripcion = asistencia == "SI" ? "Participa" : "No participa"
                });
            }
            if (resultado.Count == 0) throw new InvalidDataException("No se encontraron empleados en la hoja seleccionada.");
            return resultado;
        }
    }
}
