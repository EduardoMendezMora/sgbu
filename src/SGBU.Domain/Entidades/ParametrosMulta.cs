using SGBU.Domain.Excepciones;
using SGBU.Domain.Reglas;

namespace SGBU.Domain.Entidades;

/// <summary>
/// Cuánto se cobra por día de atraso y el tope de una multa. El administrador los cambia en
/// Configuración y se guardan en la tabla Parametros. sp_RegistrarDevolucion los lee de ahí.
/// El tope nunca puede pasar de ReglasBiblioteca.TopeMulta (₡2000, lo que dice el enunciado),
/// que también es el límite de la restricción CK_Multas_Monto en la base.
/// </summary>
public class ParametrosMulta
{
    public ParametrosMulta(decimal montoPorDia, decimal tope)
    {
        if (montoPorDia <= 0)
        {
            throw new DatoInvalidoException("El monto por día debe ser mayor que cero.");
        }

        if (tope < montoPorDia || tope > ReglasBiblioteca.TopeMulta)
        {
            throw new DatoInvalidoException("El tope debe estar entre el monto por día y ₡" + ReglasBiblioteca.TopeMulta.ToString("N0") + ".");
        }

        MontoPorDia = montoPorDia;
        Tope = tope;
    }

    public decimal MontoPorDia { get; }

    public decimal Tope { get; }

    /// <summary>Los valores del enunciado: ₡50 por día y tope de ₡2000.</summary>
    public static ParametrosMulta PorDefecto()
    {
        return new ParametrosMulta(ReglasBiblioteca.MultaPorDia, ReglasBiblioteca.TopeMulta);
    }
}
