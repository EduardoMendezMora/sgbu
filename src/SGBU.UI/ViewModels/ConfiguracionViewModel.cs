using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SGBU.Data;
using SGBU.Domain.Entidades;
using SGBU.Domain.Excepciones;
using SGBU.Domain.Repositorios;
using SGBU.Services.Configuracion;
using SGBU.Services.Seguridad;
using SGBU.UI.Navegacion;

namespace SGBU.UI.ViewModels;

// Pantalla Configuración.
// - Todos: tema, idioma y tamaño de letra (se guardan en esta computadora).
// - Administrador: conexión a la base y respaldo automático (esta computadora) y
//   reglas de la biblioteca: multa y límites por rol (se guardan en la base, valen para todos).
public partial class ConfiguracionViewModel : ObservableObject
{
    private readonly Sesion sesion;
    private readonly IServicioVentanas ventanas;
    private readonly ServicioConfiguracion servicio;

    [ObservableProperty]
    private Opcion? temaSeleccionado;

    [ObservableProperty]
    private Opcion? idiomaSeleccionado;

    [ObservableProperty]
    private Opcion? letraSeleccionada;

    [ObservableProperty]
    private string cadenaConexion = string.Empty;

    [ObservableProperty]
    private bool respaldoAutomatico;

    [ObservableProperty]
    private string multaPorDia = string.Empty;

    [ObservableProperty]
    private string topeMulta = string.Empty;

    [ObservableProperty]
    private string mensaje = string.Empty;

    public ConfiguracionViewModel(Sesion sesion, IServicioVentanas ventanas, ServicioConfiguracion servicio)
    {
        this.sesion = sesion;
        this.ventanas = ventanas;
        this.servicio = servicio;
        EsAdministrador = sesion.Puede(Permiso.Configurar);

        Temas = new List<Opcion>();
        Temas.Add(new Opcion("Claro", Textos.Texto("T_Claro")));
        Temas.Add(new Opcion("Oscuro", Textos.Texto("T_Oscuro")));

        Idiomas = new List<Opcion>();
        Idiomas.Add(new Opcion("es", "Español"));
        Idiomas.Add(new Opcion("en", "English"));

        Letras = new List<Opcion>();
        Letras.Add(new Opcion(Preferencias.LetraNormal.ToString(), Textos.Texto("T_LetraNormal")));
        Letras.Add(new Opcion(Preferencias.LetraGrande.ToString(), Textos.Texto("T_LetraGrande")));
        Letras.Add(new Opcion(Preferencias.LetraMuyGrande.ToString(), Textos.Texto("T_LetraMuyGrande")));

        // Se marcan los valores que están guardados.
        Preferencias actuales = Preferencias.Cargar(Preferencias.RutaPorDefecto());
        TemaSeleccionado = Temas.Find(t => t.Valor == actuales.Tema);
        IdiomaSeleccionado = Idiomas.Find(i => i.Valor == actuales.Idioma);
        LetraSeleccionada = Letras.Find(l => l.Valor == actuales.TamanoLetra.ToString());
        CadenaConexion = actuales.CadenaConexion;
        RespaldoAutomatico = actuales.RespaldoAutomatico;

        if (EsAdministrador)
        {
            CargarReglasCommand.Execute(null);
        }
    }

    public List<Opcion> Temas { get; }

    public List<Opcion> Idiomas { get; }

    public List<Opcion> Letras { get; }

    public bool EsAdministrador { get; }

    public ObservableCollection<FilaRol> Roles { get; } = new ObservableCollection<FilaRol>();

    [RelayCommand]
    private void Guardar()
    {
        Preferencias anteriores = Preferencias.Cargar(Preferencias.RutaPorDefecto());

        Preferencias preferencias = new Preferencias();
        preferencias.Tema = TemaSeleccionado?.Valor ?? "Claro";
        preferencias.Idioma = IdiomaSeleccionado?.Valor ?? "es";
        preferencias.TamanoLetra = int.Parse(LetraSeleccionada?.Valor ?? Preferencias.LetraNormal.ToString());

        // La conexión y el respaldo solo los cambia el administrador.
        preferencias.CadenaConexion = EsAdministrador ? CadenaConexion.Trim() : anteriores.CadenaConexion;
        preferencias.RespaldoAutomatico = EsAdministrador ? RespaldoAutomatico : anteriores.RespaldoAutomatico;
        preferencias.Guardar(Preferencias.RutaPorDefecto());

        // Se cargan los nuevos colores, textos y letra, y se vuelve a abrir la ventana para verlos.
        // La conexión nueva se usa al volver a abrir el programa.
        Apariencia.Aplicar(preferencias);
        ventanas.MostrarPrincipal(sesion);
    }

    [RelayCommand]
    private async Task ProbarConexion()
    {
        if (string.IsNullOrWhiteSpace(CadenaConexion))
        {
            Mensaje = "Escriba una cadena de conexión (vacía = la de appsettings.json).";
            return;
        }

        try
        {
            // Se abre una conexión de prueba y se cierra enseguida (sin guardar nada).
            FabricaUnidadDeTrabajoSql prueba = new FabricaUnidadDeTrabajoSql(CadenaConexion.Trim());
            await using IUnidadDeTrabajo uow = await prueba.CrearAsync();
            Mensaje = "Conexión correcta. Guarde y vuelva a abrir el programa para usarla.";
        }
        catch (Exception ex)
        {
            Mensaje = "No se pudo conectar: " + ex.Message;
        }
    }

    [RelayCommand]
    private async Task CargarReglas()
    {
        try
        {
            ParametrosMulta multa = await servicio.ObtenerMultaAsync();
            MultaPorDia = multa.MontoPorDia.ToString("0");
            TopeMulta = multa.Tope.ToString("0");

            IReadOnlyList<Rol> roles = await servicio.ListarRolesAsync();
            Roles.Clear();
            foreach (Rol rol in roles)
            {
                FilaRol fila = new FilaRol();
                fila.Id = rol.Id;
                fila.Nombre = rol.Nombre;
                fila.LimitePrestamos = rol.LimitePrestamos;
                fila.DiasPrestamo = rol.DiasPrestamo;
                Roles.Add(fila);
            }
        }
        catch (Exception)
        {
            Mensaje = "No se pudieron cargar las reglas de la biblioteca.";
        }
    }

    [RelayCommand]
    private async Task GuardarReglas()
    {
        if (!decimal.TryParse(MultaPorDia, out decimal porDia) || !decimal.TryParse(TopeMulta, out decimal tope))
        {
            Mensaje = "La multa por día y el tope deben ser números.";
            return;
        }

        try
        {
            await servicio.GuardarMultaAsync(sesion, porDia, tope);
            foreach (FilaRol fila in Roles)
            {
                await servicio.GuardarRolAsync(sesion, fila.Id, fila.LimitePrestamos, fila.DiasPrestamo);
            }

            Mensaje = "Reglas guardadas. Se aplican desde el próximo préstamo o devolución.";
        }
        catch (ExcepcionDominio ex)
        {
            Mensaje = ex.Message;
        }
        catch (Exception)
        {
            Mensaje = "No se pudieron guardar las reglas. Revise la conexión con la base de datos.";
        }
    }
}
