# SGBU

Sistema de Gestión de Biblioteca Universitaria. Proyecto Programado de Programación IV, Grupo 3.

## Requisitos

- Windows 10 u 11 (la interfaz es WPF: no corre en Linux ni en Mac).
- Visual Studio 2026 con la carga "Desarrollo de escritorio de .NET" (incluye .NET 10) y, en "Componentes individuales", **SQL Server Express LocalDB**.
- Opcional: SQL Server 2022 Developer y SSMS. Si no, alcanza con LocalDB.

## Instalar

1. Descargue **`SGBU-Setup.exe`** de la versión **ultima** del repositorio (así, sin tilde; pestaña *Releases* en GitHub).
2. Ejecútelo y pulse **Instalar**. Instala dos cosas:
   - **SQL Server Express LocalDB**, la base de datos de Microsoft (si la computadora ya lo tiene, lo salta). Al instalar se aceptan los [términos de licencia de Microsoft SQL Server Express](https://www.microsoft.com/es-es/sql-server/sql-server-downloads).
   - **SGBU**, en *Archivos de programa\SGBU*, con acceso en el menú Inicio.
3. Abra **SGBU - Biblioteca Universitaria** desde el menú Inicio. La primera vez aparece *"Preparando la base de datos…"*: el programa crea la base y los datos de prueba solo. Luego entre con `admin@sgbu.ac.cr` / `Sgbu2026!`.

No hace falta .NET (va incluido) ni correr scripts. `SGBU-Instalador.msi` es solo la aplicación, para una computadora que ya tiene LocalDB.

## Cómo probarlo en Windows

En PowerShell:

```powershell
git clone https://github.com/EduardoMendezMora/sgbu.git
cd sgbu
git checkout develop

# 1. Crear la base con los datos de prueba (una sola vez; se puede repetir sin problema)
.\database\ejecutar.ps1                       # con LocalDB
# .\database\ejecutar.ps1 -Servidor localhost # si instaló SQL Server 2022 Developer

# 2. Abrir la aplicación
dotnet run --project src/SGBU.UI
```

O abrir `SGBU.slnx` en Visual Studio, elegir `SGBU.UI` como proyecto de inicio y pulsar F5.

Para entrar: usuario `admin@sgbu.ac.cr` (o el carné `ADM-001`) y contraseña `Sgbu2026!`.
Con `EST-1001` se entra como estudiante y el menú muestra menos opciones. Los demás usuarios de prueba están en `database/README.md`.

**Si usa SQL Server Developer en vez de LocalDB**, cree el archivo `src/SGBU.UI/appsettings.Local.json` (no se sube a GitHub) con:

```json
{ "ConnectionStrings": { "Sgbu": "Server=localhost;Database=SGBU;Integrated Security=True;TrustServerCertificate=True" } }
```

### Pruebas

```powershell
dotnet test tests/SGBU.Tests          # unitarias, no necesitan base
$env:SGBU_CONN = "Server=(localdb)\MSSQLLocalDB;Database=SGBU;Integrated Security=True;TrustServerCertificate=True"
dotnet test tests/SGBU.Data.Tests     # integración contra la base (sin SGBU_CONN se omiten)
```

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/SGBU.Domain` | Entidades y reglas del negocio. No depende de nadie. |
| `src/SGBU.Data` | Repositorios ADO.NET contra SQL Server. |
| `src/SGBU.Services` | Casos de uso. Solo conoce Domain. |
| `src/SGBU.UI` | Aplicación WPF con MVVM. |
| `tests/SGBU.Tests` | Pruebas unitarias (Domain y Services). |
| `tests/SGBU.Data.Tests` | Pruebas de integración contra SQL Server. |
| `tools/SGBU.Capturas` | Toma fotos de las pantallas en GitHub Actions (FlaUI). |
| `database` | Scripts SQL. |
| `instalador` | Proyecto WiX que arma el instalador MSI. |
| `docs` | Manuales y diagramas. |

## Flujo de trabajo con Git

- `main`: versiones entregables.
- `develop`: integración del trabajo del grupo.
- `feature/<nombre>`: una rama por tarea, que entra a `develop` mediante Pull Request.

Cada Pull Request se compila y se prueba automáticamente en GitHub Actions.

## Objetivo del sistema

El Sistema de Gestión de Biblioteca Universitaria (SGBU)
tiene como objetivo facilitar la administración de los
recursos bibliotecarios mediante una aplicación de
escritorio que permita organizar la información y
controlar el acceso de los usuarios según su rol.

## Tecnologías utilizadas

- C# y .NET 10: desarrollo de la aplicación.
- WPF: diseño de la interfaz gráfica.
- MVVM: organización de la interfaz y su lógica.
- SQL Server: almacenamiento de la información.
- ADO.NET: conexión con la base de datos.
- WiX: creación del instalador MSI.
- Git y GitHub: control de versiones y trabajo colaborativo.
- GitHub Actions: automatización de compilaciones y pruebas.
- BCrypt.Net: protección de contraseñas mediante hash.
- QuestPDF: generación de reportes en formato PDF.
- EPPlus: generación de reportes en formato Excel.
- LiveCharts2: creación y visualización de gráficos.
- CommunityToolkit.Mvvm: apoyo para la implementación del patrón MVVM.
- xUnit: realización de pruebas automatizadas.

## Documentación del proyecto

La documentación complementaria se encuentra disponible
en las siguientes carpetas y archivos:

- [Manuales y diagramas](docs/)
- [Base de datos](database/)
- [Información de la base de datos](database/README.md)
- [Instalador](instalador/)
- [Historial de cambios](CHANGELOG.md)

## Solución de problemas frecuentes

- **"No se pudo crear o abrir la base de datos" al abrir SGBU:** falta LocalDB. Instale con
  `SGBU-Setup.exe` (no con el `.msi` solo), o configure otra conexión en Configuración.

Lo siguiente solo hace falta si se instaló **sin** `SGBU-Setup.exe` o si quiere crear la base a mano:

- **LocalDB no instalado:** Si el comando `sqllocaldb` no se reconoce, instalar `SqlLocalDB.msi` de SQL Server Express desde PowerShell como administrador.

- **sqlcmd no instalado:** Ejecutar el siguiente comando en PowerShell:

  ```powershell
  winget install Microsoft.Sqlcmd
  ```

  Después de la instalación, cerrar y volver a abrir PowerShell.

- **Ruta de instalación con espacios:** Escribir la ruta entre comillas para evitar errores durante la ejecución.

  ```powershell
  powershell -ExecutionPolicy Bypass -File "C:\Program Files\SGBU\database\ejecutar.ps1"
  ```

- Si existe un error de conexión, comprobar que SQL Server o LocalDB esté disponible.

- Si no se puede iniciar sesión, verificar que las credenciales sean correctas (`admin@sgbu.ac.cr` / `Sgbu2026!`).

- Si las pruebas de integración se omiten, revisar la configuración de la variable `SGBU_CONN`.

## Recomendaciones de seguridad

Las credenciales proporcionadas son para pruebas.
No deben utilizarse como credenciales de producción.
Se recomienda mantener las configuraciones locales
y los datos sensibles fuera del repositorio.
