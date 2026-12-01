using SGBU.Services.Reportes;
using SGBU.Services.Respaldo;
using SGBU.Services.Seguridad;
using Xunit;

namespace SGBU.Tests.Services;

public class ServicioRespaldoAutomaticoTests
{
    private static readonly Sesion Admin = new(1, "Ana Rojas", "Administrador", DateTime.Now);
    private static readonly Sesion Estudiante = new(4, "Carlos Jiménez", "Estudiante", DateTime.Now);

    [Fact]
    public async Task PrimeraVezDelDia_CreaElRespaldo_YLaSegundaNo()
    {
        var carpeta = CarpetaNueva();
        var servicio = new ServicioRespaldoAutomatico(new ServicioReportes(new FabricaFalsa()));
        var hoy = new DateTime(2026, 12, 1);

        var primera = await servicio.EjecutarSiTocaAsync(Admin, carpeta, hoy);
        var segunda = await servicio.EjecutarSiTocaAsync(Admin, carpeta, hoy);

        Assert.NotNull(primera);
        Assert.EndsWith("respaldo_2026-12-01.xml", primera);
        Assert.True(File.Exists(primera));
        Assert.Null(segunda);
        Directory.Delete(carpeta, true);
    }

    [Fact]
    public async Task SoloGuardaLosUltimosSiete()
    {
        var carpeta = CarpetaNueva();
        var servicio = new ServicioRespaldoAutomatico(new ServicioReportes(new FabricaFalsa()));

        for (int dia = 1; dia <= 10; dia++)
        {
            await servicio.EjecutarSiTocaAsync(Admin, carpeta, new DateTime(2026, 11, dia));
        }

        var archivos = Directory.GetFiles(carpeta).Select(Path.GetFileName).OrderBy(n => n).ToList();
        Assert.Equal(7, archivos.Count);
        Assert.Equal("respaldo_2026-11-04.xml", archivos[0]);
        Assert.Equal("respaldo_2026-11-10.xml", archivos[6]);
        Directory.Delete(carpeta, true);
    }

    [Fact]
    public async Task SiNoEsAdministrador_NoHaceNada()
    {
        var carpeta = CarpetaNueva();
        var servicio = new ServicioRespaldoAutomatico(new ServicioReportes(new FabricaFalsa()));

        Assert.Null(await servicio.EjecutarSiTocaAsync(Estudiante, carpeta, DateTime.Today));
        Assert.False(Directory.Exists(carpeta));
    }

    [Fact]
    public void CarpetaPorDefecto_EstaEnAppDataSgbu()
    {
        Assert.EndsWith(Path.Combine("SGBU", "Respaldos"), ServicioRespaldoAutomatico.CarpetaPorDefecto());
    }

    private static string CarpetaNueva() => Path.Combine(Path.GetTempPath(), "sgbu_respaldos_" + Guid.NewGuid());
}
