using SGBU.Domain.Entidades;
using SGBU.Domain.Repositorios;

namespace SGBU.Tests.Services;

// "Base de datos" en memoria para probar los servicios sin SQL Server.
internal class FabricaFalsa : IFabricaUnidadDeTrabajo
{
    public List<Usuario> Usuarios { get; } = new List<Usuario>();

    public List<Rol> Roles { get; } = new List<Rol>();

    public List<Material> Materiales { get; } = new List<Material>();

    public List<RegistroAuditoria> Auditoria { get; } = new List<RegistroAuditoria>();

    public List<Prestamo> Prestamos { get; } = new List<Prestamo>();

    public List<int> UsuariosConMulta { get; } = new List<int>();

    public List<Multa> Multas { get; } = new List<Multa>();

    public List<int> MaterialesReservados { get; } = new List<int>();

    public List<string> LlamadasProcedimientos { get; } = new List<string>();

    public int Confirmaciones { get; set; }

    public ParametrosMulta ParametrosMulta { get; set; } = ParametrosMulta.PorDefecto();

    public Task<IUnidadDeTrabajo> CrearAsync()
    {
        return Task.FromResult<IUnidadDeTrabajo>(new UnidadFalsa(this));
    }
}
