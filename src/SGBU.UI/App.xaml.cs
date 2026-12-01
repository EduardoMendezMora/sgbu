using System.Windows;
using Microsoft.Extensions.Configuration;
using SGBU.Data;
using SGBU.Services.Auditoria;
using SGBU.Services.Catalogo;
using SGBU.Services.Configuracion;
using SGBU.Services.Multas;
using SGBU.Services.Prestamos;
using SGBU.Services.Reportes;
using SGBU.Services.Respaldo;
using SGBU.Services.Seguridad;
using SGBU.Services.Usuarios;
using SGBU.UI.Navegacion;

namespace SGBU.UI;

public partial class App : Application
{
    // "async void" solo se usa aquí: OnStartup es un evento de WPF y no puede devolver Task.
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Se lee la cadena de conexión de appsettings.json (o de appsettings.Local.json si existe).
        IConfiguration configuracion = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Local.json", optional: true)
            .Build();

        string? cadena = configuracion.GetConnectionString("Sgbu");
        if (string.IsNullOrWhiteSpace(cadena))
        {
            MessageBox.Show("Falta la cadena de conexión en appsettings.json.", "SGBU");
            Shutdown();
            return;
        }

        // Tema, idioma y letra guardados en esta computadora.
        // Si el administrador escribió otra conexión en Configuración, se usa esa.
        Preferencias preferencias = Preferencias.Cargar(Preferencias.RutaPorDefecto());
        Apariencia.Aplicar(preferencias);
        if (!string.IsNullOrWhiteSpace(preferencias.CadenaConexion))
        {
            cadena = preferencias.CadenaConexion;
        }

        // La primera vez crea la base (y si hay una versión nueva del programa, la actualiza).
        // Así el usuario solo instala y abre: no tiene que correr ningún script.
        if (!await PrepararBaseAsync(cadena))
        {
            Shutdown();
            return;
        }

        // Aquí se crean los objetos y se le pasa a cada uno lo que necesita.
        FabricaUnidadDeTrabajoSql fabrica = new FabricaUnidadDeTrabajoSql(cadena);
        HasherBCrypt hasher = new HasherBCrypt();
        ServicioReportes reportes = new ServicioReportes(fabrica);
        Servicios servicios = new Servicios(
            new ServicioAutenticacion(fabrica, hasher),
            new ServicioCatalogo(fabrica),
            new ServicioUsuarios(fabrica, hasher),
            new ServicioPrestamos(fabrica),
            new ServicioMultas(fabrica),
            reportes,
            new ServicioAuditoria(fabrica),
            new ServicioImportacion(fabrica, hasher),
            new ServicioConfiguracion(fabrica),
            new ServicioRespaldoAutomatico(reportes));

        ServicioVentanas ventanas = new ServicioVentanas(servicios);
        ventanas.MostrarLogin();
    }

    // Muestra una ventanita de "Preparando..." mientras crea o revisa la base.
    // Devuelve false si no se pudo (por ejemplo, si falta SQL Server LocalDB).
    private static async Task<bool> PrepararBaseAsync(string cadena)
    {
        Window espera = new Window();
        espera.Title = "SGBU";
        espera.Width = 380;
        espera.Height = 120;
        espera.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        espera.ResizeMode = ResizeMode.NoResize;
        espera.Content = new System.Windows.Controls.TextBlock
        {
            Text = Textos.Texto("T_PreparandoBase"),
            Margin = new Thickness(20),
            TextWrapping = TextWrapping.Wrap,
        };
        espera.Show();

        try
        {
            await PreparadorBaseDeDatos.PrepararAsync(cadena);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(Textos.Texto("T_ErrorBase") + Environment.NewLine + Environment.NewLine + ex.Message, "SGBU");
            return false;
        }
        finally
        {
            espera.Close();
        }
    }
}
