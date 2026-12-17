# Pruebas de Tómbola Electrónica

En Visual Studio, abra TombolaElectronica.sln, restaure los paquetes NuGet y elija **Prueba → Explorador de pruebas → Ejecutar todas**. Se requiere .NET Framework 4.8, las herramientas de escritorio de Visual Studio y SQL Server Express LocalDB con la instancia MSSQLLocalDB.

Desde Developer PowerShell para Visual Studio, en el directorio de la solución, ejecute

```powershell
msbuild TombolaElectronica.sln /restore /p:Configuration=Release
dotnet vstest TombolaElectronica.Tests/bin/Release/net48/TombolaElectronica.Tests.dll
```

Para ejecutar solo las pruebas sin SQL, agregue `--TestCaseFilter:"TestCategory!=LocalDB"` al comando de VSTest.

- **Unit** cubre categorías, elegibilidad, asistencia, búsqueda y dibujo del certificado en memoria.
- **Excel** crea archivos temporales con datos ficticios y comprueba la lectura, validación y exportación.
- **LocalDB** crea una base RaffleTest con un identificador aleatorio y datos ficticios. La elimina al finalizar. No usa la conexión de la aplicación.
- **WPF** forma parte de LocalDB y ejecuta una rifa sin mostrar ventanas ni enviar documentos a la impresora.

El esquema de prueba está en DatabaseTests.cs. Manténgalo alineado con Model1.edmx. Las pruebas no verifican la calidad visual, la impresión física ni el acceso al servidor de producción.
