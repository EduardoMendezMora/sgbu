using System.Text.RegularExpressions;
using Xunit;

namespace SGBU.Tests;

// Revisa los archivos de textos (Idiomas/es.xaml y en.xaml) sin abrir la aplicación:
// una clave repetida hace que el programa se cierre al iniciar, y una clave que falta en
// un idioma deja la pantalla con el nombre de la clave en vez del texto.
public class IdiomasTests
{
    [Theory]
    [InlineData("es")]
    [InlineData("en")]
    public void NingunaClaveEstaRepetida(string idioma)
    {
        var claves = LeerClaves(idioma);

        var repetidas = claves.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.Empty(repetidas);
    }

    [Fact]
    public void EspanolEInglesTienenLasMismasClaves()
    {
        var espanol = LeerClaves("es").ToHashSet();
        var ingles = LeerClaves("en").ToHashSet();

        Assert.Empty(espanol.Except(ingles));
        Assert.Empty(ingles.Except(espanol));
    }

    private static List<string> LeerClaves(string idioma)
    {
        var texto = File.ReadAllText(Path.Combine(CarpetaIdiomas(), idioma + ".xaml"));
        return Regex.Matches(texto, "x:Key=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
    }

    // Sube desde la carpeta bin hasta encontrar src/SGBU.UI/Idiomas.
    private static string CarpetaIdiomas()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta != null)
        {
            var buscada = Path.Combine(carpeta.FullName, "src", "SGBU.UI", "Idiomas");
            if (Directory.Exists(buscada))
            {
                return buscada;
            }

            carpeta = carpeta.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró src/SGBU.UI/Idiomas.");
    }
}
