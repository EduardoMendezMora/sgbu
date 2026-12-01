using SGBU.Domain.Entidades;
using Xunit;

namespace SGBU.Data.Tests;

public class ParametrosTests
{
    [FactConBase]
    public async Task ObtenerMulta_TraeLosValoresIniciales()
    {
        await using var uow = await BaseDeDatos.AbrirAsync();

        var parametros = await uow.Parametros.ObtenerMultaAsync();

        Assert.Equal(50m, parametros.MontoPorDia);
        Assert.Equal(2000m, parametros.Tope);
    }

    [FactConBase]
    public async Task Devolver_UsaElMontoConfigurado()
    {
        // Se cambia la multa a ₡100 por día con tope ₡1000 (dentro de la transacción de la prueba).
        await using var uow = await BaseDeDatos.AbrirAsync();
        await uow.Parametros.GuardarMultaAsync(new ParametrosMulta(100m, 1000m));
        var daniela = (await uow.Usuarios.ObtenerPorCarneAsync("EST-1004"))!;
        var prestamo = (await uow.Prestamos.ListarActivosDeUsuarioAsync(daniela.Id))[0];

        var resultado = await uow.Prestamos.DevolverAsync(prestamo.Id, daniela.Id);

        // 13 días × ₡100 = ₡1300, pero el tope es ₡1000.
        Assert.Equal(13, resultado.DiasAtraso);
        Assert.Equal(1000m, resultado.Monto);
    }

    [FactConBase]
    public async Task ActualizarRol_CambiaLosLimites()
    {
        await using var uow = await BaseDeDatos.AbrirAsync();
        var estudiante = (await uow.Usuarios.ListarRolesAsync()).Single(r => r.Nombre == "Estudiante");

        await uow.Usuarios.ActualizarRolAsync(new Rol(estudiante.Id, estudiante.Nombre, 5, 10));

        var cambiado = (await uow.Usuarios.ListarRolesAsync()).Single(r => r.Nombre == "Estudiante");
        Assert.Equal(5, cambiado.LimitePrestamos);
        Assert.Equal(10, cambiado.DiasPrestamo);
    }
}
