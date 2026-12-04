using SGBU.Domain.Entidades;

namespace SGBU.Domain.Repositorios;

// Parámetros generales de la biblioteca que el administrador puede cambiar (tabla Parametros).
public interface IRepositorioParametros
{
    Task<ParametrosMulta> ObtenerMultaAsync();

    Task GuardarMultaAsync(ParametrosMulta parametros);
}
