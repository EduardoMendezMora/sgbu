using Xunit;

// Esta línea va una sola vez en el proyecto: las pruebas abren la misma aplicación y
// usan la misma base, así que se corren una por una.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SGBU.E2E.Tests;

/// <summary>
/// Igual que [Fact], pero se omite si no está la variable SGBU_APP (la ruta de SGBU.UI.exe).
/// Así en Linux o en una PC sin la aplicación publicada las pruebas no fallan.
/// </summary>
public class FactConAppAttribute : FactAttribute
{
    public FactConAppAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SGBU_APP")))
        {
            Skip = "Sin SGBU_APP: no hay aplicación publicada para las pruebas E2E.";
        }
    }
}
