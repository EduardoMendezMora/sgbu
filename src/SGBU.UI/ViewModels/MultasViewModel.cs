using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SGBU.Domain.Entidades;
using SGBU.Domain.Excepciones;
using SGBU.Domain.Repositorios;
using SGBU.Services.Multas;
using SGBU.Services.Seguridad;

namespace SGBU.UI.ViewModels;

// Pantalla del administrador: consulta de multas (por usuario, estado y fecha) y registro de pagos.
public partial class MultasViewModel : ObservableObject
{
    private readonly ServicioMultas servicio;
    private readonly Sesion sesion;

    [ObservableProperty]
    private string textoBuscar = string.Empty;

    [ObservableProperty]
    private Opcion? estadoSeleccionado;

    [ObservableProperty]
    private DateTime? desde;

    [ObservableProperty]
    private DateTime? hasta;

    [ObservableProperty]
    private MultaDetalle? multaSeleccionada;

    [ObservableProperty]
    private string total = string.Empty;

    [ObservableProperty]
    private string mensaje = string.Empty;

    public MultasViewModel(ServicioMultas servicio, Sesion sesion)
    {
        this.servicio = servicio;
        this.sesion = sesion;

        Estados = new List<Opcion>();
        Estados.Add(new Opcion("Pendiente", Textos.Texto("T_Pendientes")));
        Estados.Add(new Opcion("Pagada", Textos.Texto("T_Pagadas")));
        Estados.Add(new Opcion(string.Empty, Textos.Texto("T_Todas")));
        EstadoSeleccionado = Estados[0];

        BuscarCommand.Execute(null);
    }

    public List<Opcion> Estados { get; }

    public ObservableCollection<MultaDetalle> Multas { get; } = new ObservableCollection<MultaDetalle>();

    [RelayCommand]
    private async Task Buscar()
    {
        try
        {
            // "Todas" no filtra por estado (null).
            EstadoMulta? estado = null;
            if (EstadoSeleccionado != null && EstadoSeleccionado.Valor == "Pendiente")
            {
                estado = EstadoMulta.Pendiente;
            }
            else if (EstadoSeleccionado != null && EstadoSeleccionado.Valor == "Pagada")
            {
                estado = EstadoMulta.Pagada;
            }

            IReadOnlyList<MultaDetalle> lista = await servicio.BuscarAsync(sesion, TextoBuscar, estado, Desde, Hasta);
            Multas.Clear();
            foreach (MultaDetalle multa in lista)
            {
                Multas.Add(multa);
            }

            Total = "Total: ₡" + ServicioMultas.Total(lista).ToString("N0") + " (" + lista.Count + " multas)";
        }
        catch (ExcepcionDominio ex)
        {
            Mensaje = ex.Message;
        }
        catch (Exception)
        {
            Mensaje = "No se pudo cargar la lista de multas.";
        }
    }

    [RelayCommand]
    private async Task Pagar()
    {
        if (MultaSeleccionada == null)
        {
            Mensaje = "Seleccione una multa de la tabla.";
            return;
        }

        try
        {
            string nombre = MultaSeleccionada.Usuario;
            decimal monto = MultaSeleccionada.Monto;
            await servicio.PagarAsync(sesion, MultaSeleccionada.Id);
            Mensaje = "Pago de ₡" + monto.ToString("N0") + " registrado para " + nombre + ".";
            await Buscar();
        }
        catch (ExcepcionDominio ex)
        {
            Mensaje = ex.Message;
        }
        catch (Exception)
        {
            Mensaje = "No se pudo registrar el pago. Revise la conexión con la base de datos.";
        }
    }
}
