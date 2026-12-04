using System.Text.Json;

namespace SGBU.Services.Configuracion;

// Preferencias de ESTA computadora: tema, idioma, tamaño de letra, conexión a la base y
// respaldo automático. Se guardan en un archivo JSON en la carpeta del usuario de Windows
// (AppData\SGBU\configuracion.json). Lo que vale para todos (multas, límites) va en la base.
public class Preferencias
{
    public const int LetraNormal = 12;

    public const int LetraGrande = 14;

    public const int LetraMuyGrande = 16;

    public string Tema { get; set; } = "Claro";

    public string Idioma { get; set; } = "es";

    public int TamanoLetra { get; set; } = LetraNormal;

    // Vacía = se usa la de appsettings.json.
    public string CadenaConexion { get; set; } = string.Empty;

    public bool RespaldoAutomatico { get; set; } = true;

    public static string RutaPorDefecto()
    {
        string carpeta = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(carpeta, "SGBU", "configuracion.json");
    }

    public static Preferencias Cargar(string ruta)
    {
        Preferencias preferencias = new Preferencias();

        if (File.Exists(ruta))
        {
            try
            {
                Preferencias? leidas = JsonSerializer.Deserialize<Preferencias>(File.ReadAllText(ruta));
                if (leidas != null)
                {
                    preferencias = leidas;
                }
            }
            catch (JsonException)
            {
                // Si el archivo está dañado se usan los valores por defecto.
            }
        }

        // Solo se aceptan los valores conocidos.
        if (preferencias.Tema != "Claro" && preferencias.Tema != "Oscuro")
        {
            preferencias.Tema = "Claro";
        }

        if (preferencias.Idioma != "es" && preferencias.Idioma != "en")
        {
            preferencias.Idioma = "es";
        }

        if (preferencias.TamanoLetra != LetraNormal && preferencias.TamanoLetra != LetraGrande && preferencias.TamanoLetra != LetraMuyGrande)
        {
            preferencias.TamanoLetra = LetraNormal;
        }

        if (preferencias.CadenaConexion == null)
        {
            preferencias.CadenaConexion = string.Empty;
        }

        return preferencias;
    }

    public void Guardar(string ruta)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        File.WriteAllText(ruta, JsonSerializer.Serialize(this));
    }
}
