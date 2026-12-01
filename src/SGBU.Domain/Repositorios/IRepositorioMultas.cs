using SGBU.Domain.Entidades;

namespace SGBU.Domain.Repositorios;

public interface IRepositorioMultas
{
    Task<Multa?> ObtenerPorIdAsync(int id);

    Task<bool> TieneMultasPendientesAsync(int usuarioId);

    Task<IReadOnlyList<Multa>> ListarPendientesDeUsuarioAsync(int usuarioId);

    // Multas con usuario y material. Cada filtro en null significa "no filtrar por eso":
    // texto (carné o nombre), usuario, estado y rango de fechas de generación.
    Task<IReadOnlyList<MultaDetalle>> ListarDetalleAsync(string? texto, int? usuarioId, EstadoMulta? estado, DateTime? desde, DateTime? hasta);

    Task<int> AgregarAsync(Multa multa);

    Task ActualizarAsync(Multa multa);

    // Llama a sp_PagarMulta.
    Task PagarAsync(int multaId, int registradoPorId);
}
