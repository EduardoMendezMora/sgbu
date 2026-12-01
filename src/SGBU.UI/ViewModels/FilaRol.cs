namespace SGBU.UI.ViewModels;

// Una fila de la tabla "Límites por rol" en Configuración (se edita directo en la tabla).
public class FilaRol
{
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public int LimitePrestamos { get; set; }

    public int DiasPrestamo { get; set; }
}
