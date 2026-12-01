using System.Data;
using SGBU.Data;
using SGBU.Domain.Repositorios;
using SGBU.Services.Respaldo;
using SGBU.Services.Seguridad;
using Xunit;

namespace SGBU.Data.Tests;

// Ida y vuelta contra SQL Server: lo que exporta el respaldo se puede volver a importar.
public class ImportacionXmlTests
{
    private static readonly Sesion Admin = new(1, "Ana Rojas", "Administrador", DateTime.Now);

    [FactConBase]
    public async Task RespaldoExportado_SeImportaSinDuplicarNada()
    {
        await using var uow = await BaseDeDatos.AbrirAsync();
        var ruta = Path.Combine(Path.GetTempPath(), "sgbu_ida_vuelta_" + Guid.NewGuid() + ".xml");
        var datos = await uow.Reportes.DatosParaRespaldoAsync();
        datos.WriteXml(ruta, XmlWriteMode.WriteSchema);

        var servicio = new ServicioImportacion(new FabricaSinConfirmar(uow), new HasherBCrypt());
        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.False(resultado.TieneErrores, string.Join(" | ", resultado.Errores));
        Assert.Equal(14, resultado.MaterialesExistentes);
        Assert.Equal(8, resultado.UsuariosExistentes);
        Assert.Equal(0, resultado.MaterialesNuevos + resultado.UsuariosNuevos);
        File.Delete(ruta);
    }

    [FactConBase]
    public async Task MaterialNuevo_QuedaGuardadoEnLaBase()
    {
        await using var uow = await BaseDeDatos.AbrirAsync();
        var ruta = Path.Combine(Path.GetTempPath(), "sgbu_nuevo_" + Guid.NewGuid() + ".xml");
        var xml = "<SGBU><Material><Tipo>Revista</Tipo><Isbn>9780000000002</Isbn><Titulo>Revista importada</Titulo>" +
                  "<Autor>Comité</Autor><StockTotal>3</StockTotal><NumeroVolumen>12</NumeroVolumen></Material></SGBU>";
        File.WriteAllText(ruta, xml);

        var servicio = new ServicioImportacion(new FabricaSinConfirmar(uow), new HasherBCrypt());
        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.Equal(1, resultado.MaterialesNuevos);
        var guardado = await uow.Materiales.ObtenerPorIsbnAsync("9780000000002");
        Assert.NotNull(guardado);
        Assert.Equal("Revista importada", guardado.Titulo);
        File.Delete(ruta);
    }

    // Entrega siempre la misma unidad de trabajo de la prueba y NO confirma:
    // al terminar la prueba todo se revierte y la base queda igual.
    private sealed class FabricaSinConfirmar : IFabricaUnidadDeTrabajo
    {
        private readonly UnidadDeTrabajoSql uow;

        public FabricaSinConfirmar(UnidadDeTrabajoSql uow) => this.uow = uow;

        public Task<IUnidadDeTrabajo> CrearAsync() => Task.FromResult<IUnidadDeTrabajo>(new UnidadSinConfirmar(uow));
    }

    private sealed class UnidadSinConfirmar : IUnidadDeTrabajo
    {
        private readonly UnidadDeTrabajoSql real;

        public UnidadSinConfirmar(UnidadDeTrabajoSql real) => this.real = real;

        public IRepositorioMateriales Materiales => real.Materiales;

        public IRepositorioUsuarios Usuarios => real.Usuarios;

        public IRepositorioPrestamos Prestamos => real.Prestamos;

        public IRepositorioMultas Multas => real.Multas;

        public IRepositorioReservas Reservas => real.Reservas;

        public IRepositorioAuditoria Auditoria => real.Auditoria;

        public IRepositorioReportes Reportes => real.Reportes;

        public IRepositorioParametros Parametros => real.Parametros;

        public Task ConfirmarAsync() => Task.CompletedTask;

        public Task RevertirAsync() => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
