using Xunit;

namespace SGBU.Data.Tests;

public class PreparadorBaseDeDatosTests
{
    [Fact]
    public void DividirEnLotes_CortaEnCadaGoYQuitaLosVacios()
    {
        var script = "USE SGBU;\nGO\nSELECT 1;\n  go  \n\nSELECT 2;\nGO\n";

        var lotes = PreparadorBaseDeDatos.DividirEnLotes(script);

        Assert.Equal(["USE SGBU;", "SELECT 1;", "SELECT 2;"], lotes);
    }

    [Fact]
    public void DividirEnLotes_NoCortaPalabrasQueContienenGo()
    {
        var script = "SELECT N'GOTO categoria' AS Texto; -- un comentario con GO adentro\nGO";

        var lotes = PreparadorBaseDeDatos.DividirEnLotes(script);

        Assert.Single(lotes);
    }

    [FactConBase]
    public async Task Preparar_ConLaBaseAlDia_NoHaceNada()
    {
        // La base de pruebas se creó con los scripts (que dejan VersionBase = 8).
        var cambio = await PreparadorBaseDeDatos.PrepararAsync(BaseDeDatos.Cadena!);

        Assert.False(cambio);
    }
}
