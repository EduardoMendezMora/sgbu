using SGBU.Domain.Entidades;
using SGBU.Domain.Excepciones;
using SGBU.Services.Configuracion;
using SGBU.Services.Seguridad;
using Xunit;

namespace SGBU.Tests.Services;

public class ServicioConfiguracionTests
{
    private static readonly Sesion Admin = new(1, "Ana Rojas", "Administrador", DateTime.Now);
    private static readonly Sesion Profesor = new(2, "Ricardo Salas", "Profesor", DateTime.Now);

    [Fact]
    public async Task ObtenerMulta_SinCambios_DevuelveLosValoresDelEnunciado()
    {
        var (servicio, _) = Crear();

        var parametros = await servicio.ObtenerMultaAsync();

        Assert.Equal(50m, parametros.MontoPorDia);
        Assert.Equal(2000m, parametros.Tope);
    }

    [Fact]
    public async Task GuardarMulta_GuardaYAudita()
    {
        var (servicio, fabrica) = Crear();

        await servicio.GuardarMultaAsync(Admin, 100m, 1500m);

        Assert.Equal(100m, fabrica.ParametrosMulta.MontoPorDia);
        Assert.Equal(1500m, fabrica.ParametrosMulta.Tope);
        Assert.Equal("CONFIG_MULTA", Assert.Single(fabrica.Auditoria).Accion);
        Assert.Equal(1, fabrica.Confirmaciones);
    }

    [Theory]
    [InlineData(0, 2000)]
    [InlineData(100, 50)]
    [InlineData(50, 2500)]
    public async Task GuardarMulta_ValoresInvalidos_DaDatoInvalido(decimal porDia, decimal tope)
    {
        var (servicio, fabrica) = Crear();

        await Assert.ThrowsAsync<DatoInvalidoException>(() => servicio.GuardarMultaAsync(Admin, porDia, tope));
        Assert.Equal(0, fabrica.Confirmaciones);
    }

    [Fact]
    public async Task GuardarRol_CambiaLimitesYAudita()
    {
        var (servicio, fabrica) = Crear();

        await servicio.GuardarRolAsync(Admin, 3, 4, 10);

        var estudiante = fabrica.Roles.Single(r => r.Id == 3);
        Assert.Equal("Estudiante", estudiante.Nombre);
        Assert.Equal(4, estudiante.LimitePrestamos);
        Assert.Equal(10, estudiante.DiasPrestamo);
        Assert.Equal("CONFIG_ROL", Assert.Single(fabrica.Auditoria).Accion);
    }

    [Theory]
    [InlineData(3, 0, 7)]
    [InlineData(3, 51, 7)]
    [InlineData(3, 3, 0)]
    [InlineData(3, 3, 91)]
    [InlineData(99, 3, 7)]
    public async Task GuardarRol_ValoresInvalidos_DaDatoInvalido(int rolId, int limite, int dias)
    {
        var (servicio, _) = Crear();

        await Assert.ThrowsAsync<DatoInvalidoException>(() => servicio.GuardarRolAsync(Admin, rolId, limite, dias));
    }

    [Fact]
    public async Task SoloElAdministradorPuedeCambiarLaConfiguracion()
    {
        var (servicio, _) = Crear();

        await Assert.ThrowsAsync<OperacionNoPermitidaException>(() => servicio.GuardarMultaAsync(Profesor, 60m, 2000m));
        await Assert.ThrowsAsync<OperacionNoPermitidaException>(() => servicio.GuardarRolAsync(Profesor, 3, 5, 7));
    }

    [Fact]
    public async Task ListarRoles_DevuelveLosTres()
    {
        var (servicio, _) = Crear();

        Assert.Equal(3, (await servicio.ListarRolesAsync()).Count);
    }

    private static (ServicioConfiguracion Servicio, FabricaFalsa Fabrica) Crear()
    {
        var fabrica = new FabricaFalsa();
        fabrica.Roles.Add(new Rol(1, "Administrador", 10, 30));
        fabrica.Roles.Add(new Rol(2, "Profesor", 5, 14));
        fabrica.Roles.Add(new Rol(3, "Estudiante", 3, 7));
        return (new ServicioConfiguracion(fabrica), fabrica);
    }
}
