using System.Windows;
using SGBU.Services.Configuracion;

namespace SGBU.UI;

// Cambia el tema (colores) y el idioma (textos) de toda la aplicación.
// Son dos diccionarios de recursos que se cargan en App.xaml: Temas/... y Idiomas/...
public static class Apariencia
{
    // Tamaño de letra elegido. ServicioVentanas se lo pone a cada ventana nueva,
    // y todos los controles de adentro lo heredan.
    public static int TamanoLetra { get; private set; } = Preferencias.LetraNormal;

    public static void Aplicar(Preferencias preferencias)
    {
        TamanoLetra = preferencias.TamanoLetra;

        ResourceDictionary tema = new ResourceDictionary();
        tema.Source = new Uri("pack://application:,,,/Temas/" + preferencias.Tema + ".xaml");

        ResourceDictionary idioma = new ResourceDictionary();
        idioma.Source = new Uri("pack://application:,,,/Idiomas/" + preferencias.Idioma + ".xaml");

        Application.Current.Resources.MergedDictionaries.Clear();
        Application.Current.Resources.MergedDictionaries.Add(tema);
        Application.Current.Resources.MergedDictionaries.Add(idioma);
    }
}
