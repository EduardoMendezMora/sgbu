using Xunit;

namespace SGBU.E2E.Tests;

/// <summary>
/// Los flujos críticos que pide el enunciado: Login, Préstamos, Devoluciones y Reportes.
/// Cada prueba abre la aplicación de cero, la usa como una persona y la cierra.
/// Usan los datos de prueba de 005_datos_iniciales.sql (la base se crea de nuevo antes de correrlas).
/// </summary>
public class FlujosCriticosTests
{
    private const string Clave = "Sgbu2026!";

    [FactConApp]
    public void Login_ClaveIncorrecta_MuestraErrorYNoEntra()
    {
        using var app = new AppSgbu();

        app.Entrar("admin@sgbu.ac.cr", "clave-mala");

        Assert.Contains("incorrect", app.EsperarTexto("txtError"));
        Assert.Contains("Iniciar sesión", app.Ventana.Title);
    }

    [FactConApp]
    public void Login_Administrador_VeLasOchoOpciones()
    {
        using var app = new AppSgbu();

        app.Entrar("admin@sgbu.ac.cr", Clave);
        app.EsperarVentanaPrincipal();

        var opciones = app.OpcionesDelMenu();
        Assert.Equal(8, opciones.Count);
        Assert.Contains("Auditoría", opciones);
    }

    [FactConApp]
    public void Login_EstudianteConCarne_SoloVeTresOpciones()
    {
        using var app = new AppSgbu();

        app.Entrar("EST-1001", Clave);
        app.EsperarVentanaPrincipal();

        Assert.Equal(["Catálogo", "Mis préstamos", "Configuración"], app.OpcionesDelMenu());
    }

    [FactConApp]
    public void Prestamo_YDevolucionATiempo()
    {
        using var app = EntrarComoAdministrador();
        app.ElegirMenu("Préstamos y devoluciones");

        // José (EST-1003) pide "Cálculo de una variable" (hay 8 disponibles).
        app.Escribir("txtCarne", "EST-1003");
        app.Escribir("txtIsbn", "9789580001119");
        app.Pulsar("btnPrestar");

        Assert.StartsWith("Préstamo registrado", app.EsperarTexto("txtMensaje"));
        Assert.True(app.TablaContiene("tablaPrestamos", "Cálculo de una variable"));

        // Lo devuelve el mismo día: no hay multa.
        app.SeleccionarFilaCon("tablaPrestamos", "Cálculo de una variable");
        app.Pulsar("btnDevolver");

        Assert.True(EsperarMensaje(app, "Devuelto a tiempo."));
    }

    [FactConApp]
    public void Prestamo_UsuarioConMultaPendiente_SeRechaza()
    {
        using var app = EntrarComoAdministrador();
        app.ElegirMenu("Préstamos y devoluciones");

        // María (EST-1002) debe ₡400: no puede pedir préstamos.
        app.Escribir("txtCarne", "EST-1002");
        app.Escribir("txtIsbn", "9789580001119");
        app.Pulsar("btnPrestar");

        Assert.Contains("multa", app.EsperarTexto("txtMensaje"), StringComparison.OrdinalIgnoreCase);
    }

    [FactConApp]
    public void Devolucion_Atrasada_GeneraMultaQueApareceEnMultas()
    {
        using var app = EntrarComoAdministrador();
        app.ElegirMenu("Préstamos y devoluciones");

        // Luis (EST-1005) tiene "Redes de computadoras" vencido hace más de 40 días: multa con tope.
        app.SeleccionarFilaCon("tablaPrestamos", "Redes de computadoras");
        app.Pulsar("btnDevolver");

        string mensaje = app.EsperarTexto("txtMensaje");
        Assert.StartsWith("Devuelto con", mensaje);
        Assert.Contains("multa", mensaje);

        app.ElegirMenu("Multas");
        Assert.True(app.TablaContiene("tablaMultas", "EST-1005"));
    }

    [FactConApp]
    public void Reporte_Top10_MuestraLosMasPrestados()
    {
        using var app = EntrarComoAdministrador();

        app.ElegirMenu("Reportes");

        Assert.True(app.FilasDeLaTabla("tablaReporte") > 0);
        Assert.True(app.TablaContiene("tablaReporte", "Clean Code"));
    }

    private static AppSgbu EntrarComoAdministrador()
    {
        var app = new AppSgbu();
        app.Entrar("admin@sgbu.ac.cr", Clave);
        app.EsperarVentanaPrincipal();
        return app;
    }

    // El mensaje puede tardar un poco en cambiar después de pulsar el botón.
    private static bool EsperarMensaje(AppSgbu app, string esperado)
    {
        for (int intento = 0; intento < 20; intento++)
        {
            if (app.EsperarTexto("txtMensaje") == esperado)
            {
                return true;
            }

            Thread.Sleep(500);
        }

        return false;
    }
}
