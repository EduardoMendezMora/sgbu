using SGBU.Services.Reportes;
using SGBU.Services.Seguridad;

namespace SGBU.Services.Respaldo;

// Respaldo automático: una vez al día, cuando entra un administrador, se guarda un XML
// en la carpeta de respaldos. Se conservan los últimos 7 y los más viejos se borran.
public class ServicioRespaldoAutomatico
{
    public const int RespaldosQueSeGuardan = 7;

    private readonly ServicioReportes reportes;

    public ServicioRespaldoAutomatico(ServicioReportes reportes)
    {
        this.reportes = reportes;
    }

    public static string CarpetaPorDefecto()
    {
        string carpeta = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(carpeta, "SGBU", "Respaldos");
    }

    // Devuelve la ruta del respaldo creado, o null si hoy ya se hizo o el usuario no es administrador.
    public async Task<string?> EjecutarSiTocaAsync(Sesion sesion, string carpeta, DateTime hoy)
    {
        if (!sesion.Puede(Permiso.Configurar))
        {
            return null;
        }

        Directory.CreateDirectory(carpeta);
        string ruta = Path.Combine(carpeta, "respaldo_" + hoy.ToString("yyyy-MM-dd") + ".xml");
        if (File.Exists(ruta))
        {
            return null;
        }

        await reportes.ExportarRespaldoXmlAsync(sesion, ruta);
        BorrarViejos(carpeta);
        return ruta;
    }

    // Los nombres llevan la fecha (año-mes-día), así que ordenados por nombre quedan por fecha.
    private static void BorrarViejos(string carpeta)
    {
        List<string> archivos = Directory.GetFiles(carpeta, "respaldo_*.xml").ToList();
        archivos.Sort();

        while (archivos.Count > RespaldosQueSeGuardan)
        {
            File.Delete(archivos[0]);
            archivos.RemoveAt(0);
        }
    }
}
