using SGBU.Domain.Entidades;
using SGBU.Domain.Excepciones;
using Xunit;

namespace SGBU.Data.Tests;

public class MultasPagoTests
{
    [FactConBase]
    public async Task ListarPendientesDetalle_TraeLaMultaDelSeedConElTitulo()
    {
        await using var uow = await BaseDeDatos.AbrirAsync();

        var multas = await uow.Multas.ListarDetalleAsync("María", null, EstadoMulta.Pendiente, null, null);

        var multa = Assert.Single(multas);
        Assert.Equal("EST-1002", multa.Carne);
        Assert.Equal("Clean Code", multa.Titulo);
        Assert.Equal(400m, multa.Monto);
    }

    [FactConBase]
    public async Task Pagar_DesbloqueaYNoPermiteSegundoPago()
    {
        await using var uow = await BaseDeDatos.AbrirAsync();
        var maria = (await uow.Usuarios.ObtenerPorCarneAsync("EST-1002"))!;
        var multa = (await uow.Multas.ListarDetalleAsync(null, maria.Id, EstadoMulta.Pendiente, null, null))[0];

        await uow.Multas.PagarAsync(multa.Id, maria.Id);

        Assert.False(await uow.Multas.TieneMultasPendientesAsync(maria.Id));
        Assert.NotNull((await uow.Multas.ObtenerPorIdAsync(multa.Id))!.FechaPago);
        await Assert.ThrowsAsync<OperacionNoPermitidaException>(() => uow.Multas.PagarAsync(multa.Id, maria.Id));

        // Después del pago aparece en el filtro "Pagada" con su fecha de pago.
        var pagada = Assert.Single(await uow.Multas.ListarDetalleAsync("EST-1002", null, EstadoMulta.Pagada, null, null));
        Assert.Equal("Pagada", pagada.Estado);
        Assert.NotNull(pagada.FechaPago);
    }

    [FactConBase]
    public async Task ListarDetalle_FiltraPorFechas()
    {
        await using var uow = await BaseDeDatos.AbrirAsync();

        var fecha = Assert.Single(await uow.Multas.ListarDetalleAsync(null, null, null, null, null)).FechaGeneracion;

        var eseDia = await uow.Multas.ListarDetalleAsync(null, null, null, fecha, fecha);
        var unAnioAntes = await uow.Multas.ListarDetalleAsync(null, null, null, fecha.AddYears(-1), fecha.AddYears(-1));

        Assert.Single(eseDia);
        Assert.Empty(unAnioAntes);
    }
}
