using SGBU.Domain.Entidades;
using SGBU.Domain.Excepciones;
using SGBU.Domain.Repositorios;
using SGBU.Services.Seguridad;

namespace SGBU.Services.Configuracion;

// Reglas de la biblioteca que el administrador puede cambiar sin tocar el código:
// monto de la multa por día, tope de la multa y límites de cada rol.
// Se guardan en la base (tablas Parametros y Roles), así valen para todas las computadoras.
public class ServicioConfiguracion
{
    public const int MaximoPrestamosPorRol = 50;

    public const int MaximoDiasPrestamo = 90;

    private readonly IFabricaUnidadDeTrabajo fabrica;

    public ServicioConfiguracion(IFabricaUnidadDeTrabajo fabrica)
    {
        this.fabrica = fabrica;
    }

    public async Task<ParametrosMulta> ObtenerMultaAsync()
    {
        await using IUnidadDeTrabajo uow = await fabrica.CrearAsync();
        return await uow.Parametros.ObtenerMultaAsync();
    }

    public async Task<IReadOnlyList<Rol>> ListarRolesAsync()
    {
        await using IUnidadDeTrabajo uow = await fabrica.CrearAsync();
        return await uow.Usuarios.ListarRolesAsync();
    }

    public async Task GuardarMultaAsync(Sesion sesion, decimal montoPorDia, decimal tope)
    {
        RevisarPermiso(sesion);

        // El constructor valida los valores (lanza DatoInvalidoException si están mal).
        ParametrosMulta parametros = new ParametrosMulta(montoPorDia, tope);

        await using IUnidadDeTrabajo uow = await fabrica.CrearAsync();
        await uow.Parametros.GuardarMultaAsync(parametros);
        string detalle = "Multa por día ₡" + montoPorDia.ToString("N0") + ", tope ₡" + tope.ToString("N0");
        await uow.Auditoria.RegistrarAsync(new RegistroAuditoria(sesion.UsuarioId, "CONFIG_MULTA", "Parametros", null, detalle, DateTime.Now));
        await uow.ConfirmarAsync();
    }

    public async Task GuardarRolAsync(Sesion sesion, int rolId, int limitePrestamos, int diasPrestamo)
    {
        RevisarPermiso(sesion);

        if (limitePrestamos < 1 || limitePrestamos > MaximoPrestamosPorRol)
        {
            throw new DatoInvalidoException("El límite de préstamos debe estar entre 1 y " + MaximoPrestamosPorRol + ".");
        }

        if (diasPrestamo < 1 || diasPrestamo > MaximoDiasPrestamo)
        {
            throw new DatoInvalidoException("Los días de préstamo deben estar entre 1 y " + MaximoDiasPrestamo + ".");
        }

        await using IUnidadDeTrabajo uow = await fabrica.CrearAsync();
        IReadOnlyList<Rol> roles = await uow.Usuarios.ListarRolesAsync();
        Rol? actual = roles.FirstOrDefault(r => r.Id == rolId);
        if (actual == null)
        {
            throw new DatoInvalidoException("El rol no existe.");
        }

        Rol nuevo = new Rol(rolId, actual.Nombre, limitePrestamos, diasPrestamo);
        await uow.Usuarios.ActualizarRolAsync(nuevo);
        string detalle = actual.Nombre + ": " + limitePrestamos + " préstamos, " + diasPrestamo + " días";
        await uow.Auditoria.RegistrarAsync(new RegistroAuditoria(sesion.UsuarioId, "CONFIG_ROL", "Roles", rolId, detalle, DateTime.Now));
        await uow.ConfirmarAsync();
    }

    private static void RevisarPermiso(Sesion sesion)
    {
        if (!sesion.Puede(Permiso.Configurar))
        {
            throw new OperacionNoPermitidaException("Solo el administrador puede cambiar la configuración.");
        }
    }
}
