using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.Tools;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;

namespace SGBU.E2E.Tests;

/// <summary>
/// Abre SGBU.UI.exe y ofrece acciones simples para las pruebas: entrar, elegir un menú,
/// escribir en una caja, pulsar un botón y leer un texto de la pantalla.
/// Los controles se buscan por su x:Name (en UI Automation se llama AutomationId).
/// </summary>
public sealed class AppSgbu : IDisposable
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(20);

    private readonly Application app;
    private readonly UIA3Automation automatizacion = new UIA3Automation();

    public AppSgbu()
    {
        DejarPreferenciasPorDefecto();
        app = Application.Launch(Environment.GetEnvironmentVariable("SGBU_APP")!);

        // La primera vez la aplicación crea la base (ventana "Preparando..."): se espera el login.
        Ventana = EsperarVentana("Iniciar sesión", TimeSpan.FromSeconds(120));
    }

    // La ventana que está abierta ahora (login o principal).
    public Window Ventana { get; private set; }

    public void Entrar(string usuario, string clave)
    {
        Escribir("txtUsuario", usuario);
        Escribir("txtContrasena", clave);
        Pulsar("btnIngresar");
    }

    // Espera a que se abra la ventana principal (su título dice "Biblioteca Universitaria").
    public void EsperarVentanaPrincipal()
    {
        Ventana = EsperarVentana("Biblioteca Universitaria", Espera);
    }

    public List<string> OpcionesDelMenu()
    {
        AutomationElement menu = Buscar("lstMenu");
        return menu.FindAllChildren().Select(item => item.Name).ToList();
    }

    public void ElegirMenu(string opcion)
    {
        AutomationElement menu = Buscar("lstMenu");
        AutomationElement item = menu.FindFirstDescendant(cf => cf.ByName(opcion))
            ?? throw new InvalidOperationException("No está la opción de menú: " + opcion);
        item.AsListBoxItem().Select();
        Thread.Sleep(1500);
    }

    public void Escribir(string nombre, string texto)
    {
        AutomationElement caja = Buscar(nombre);
        caja.Focus();
        Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);
        Keyboard.Type(VirtualKeyShort.DELETE);
        Keyboard.Type(texto);
    }

    public void Pulsar(string nombre)
    {
        Buscar(nombre).AsButton().Invoke();
    }

    // Espera hasta que el texto (un TextBlock) tenga algo escrito y lo devuelve.
    public string EsperarTexto(string nombre)
    {
        string? texto = Retry.WhileNull(
            () =>
            {
                string valor = Buscar(nombre).Name;
                return string.IsNullOrWhiteSpace(valor) ? null : valor;
            },
            Espera).Result;
        return texto ?? string.Empty;
    }

    // ¿Alguna celda de la tabla tiene este texto? Espera un poco porque la tabla se llena sola.
    public bool TablaContiene(string nombreTabla, string texto)
    {
        return Retry.WhileFalse(
            () => Buscar(nombreTabla).FindFirstDescendant(cf => cf.ByName(texto)) != null,
            TimeSpan.FromSeconds(10)).Result;
    }

    public int FilasDeLaTabla(string nombreTabla)
    {
        Retry.WhileFalse(() => Buscar(nombreTabla).AsGrid().RowCount > 0, TimeSpan.FromSeconds(10));
        return Buscar(nombreTabla).AsGrid().RowCount;
    }

    // Selecciona la fila que tiene una celda con ese texto.
    public void SeleccionarFilaCon(string nombreTabla, string texto)
    {
        AutomationElement celda = Buscar(nombreTabla).FindFirstDescendant(cf => cf.ByName(texto))
            ?? throw new InvalidOperationException("No hay ninguna fila con: " + texto);

        AutomationElement? fila = celda;
        while (fila != null && fila.ControlType != ControlType.DataItem)
        {
            fila = fila.Parent;
        }

        if (fila == null)
        {
            throw new InvalidOperationException("No se encontró la fila de: " + texto);
        }

        fila.Patterns.SelectionItem.Pattern.Select();
        Thread.Sleep(500);
    }

    public void Dispose()
    {
        app.Close();
        app.Dispose();
        automatizacion.Dispose();
    }

    // Las capturas cambian el tema y el idioma; aquí se vuelve a claro, español y letra normal,
    // y se apaga el respaldo automático para que la prueba no escriba archivos.
    private static void DejarPreferenciasPorDefecto()
    {
        string carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SGBU");
        Directory.CreateDirectory(carpeta);
        File.WriteAllText(
            Path.Combine(carpeta, "configuracion.json"),
            "{ \"Tema\": \"Claro\", \"Idioma\": \"es\", \"TamanoLetra\": 12, \"CadenaConexion\": \"\", \"RespaldoAutomatico\": false }");
    }

    private Window EsperarVentana(string parteDelTitulo, TimeSpan tiempo)
    {
        Window? ventana = Retry.WhileNull(
            () => app.GetAllTopLevelWindows(automatizacion).FirstOrDefault(w => w.Title.Contains(parteDelTitulo) && w.IsAvailable),
            tiempo).Result;
        return ventana ?? throw new InvalidOperationException("No apareció la ventana: " + parteDelTitulo);
    }

    private AutomationElement Buscar(string nombre)
    {
        AutomationElement? elemento = Retry.WhileNull(
            () => Ventana.FindFirstDescendant(cf => cf.ByAutomationId(nombre)),
            Espera).Result;
        return elemento ?? throw new InvalidOperationException("No se encontró el control: " + nombre);
    }
}
