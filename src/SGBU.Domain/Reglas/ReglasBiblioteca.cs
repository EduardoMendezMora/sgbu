namespace SGBU.Domain.Reglas;

/// <summary>
/// Números del enunciado en un solo lugar. Si el profe cambia la multa o el tope, se cambia aquí.
/// </summary>
public static class ReglasBiblioteca
{
    /// <summary>Valor inicial del monto por día (se puede cambiar en Configuración).</summary>
    public const decimal MultaPorDia = 50m;

    /// <summary>Tope máximo de una multa (el que pide el enunciado). El tope configurado no puede pasarlo.</summary>
    public const decimal TopeMulta = 2000m;

    public const int StockCritico = 3;

    /// <summary>Se avisa cuando a un préstamo le quedan estos días o menos para vencer.</summary>
    public const int DiasAlertaVencimiento = 2;
}
