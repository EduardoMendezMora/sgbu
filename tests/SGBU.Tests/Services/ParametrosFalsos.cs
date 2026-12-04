using SGBU.Domain.Entidades;
using SGBU.Domain.Repositorios;

namespace SGBU.Tests.Services;

internal class ParametrosFalsos : IRepositorioParametros
{
    private readonly FabricaFalsa datos;

    public ParametrosFalsos(FabricaFalsa datos) => this.datos = datos;

    public Task<ParametrosMulta> ObtenerMultaAsync() => Task.FromResult(datos.ParametrosMulta);

    public Task GuardarMultaAsync(ParametrosMulta parametros)
    {
        datos.ParametrosMulta = parametros;
        return Task.CompletedTask;
    }
}
