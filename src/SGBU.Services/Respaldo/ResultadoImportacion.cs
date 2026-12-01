namespace SGBU.Services.Respaldo;

// Lo que pasó al importar un archivo XML. Si hay errores, no se guardó nada.
public class ResultadoImportacion
{
    public int MaterialesNuevos { get; set; }

    public int MaterialesExistentes { get; set; }

    public int UsuariosNuevos { get; set; }

    public int UsuariosExistentes { get; set; }

    public List<string> Errores { get; } = new List<string>();

    public bool TieneErrores => Errores.Count > 0;

    public string Resumen()
    {
        if (TieneErrores)
        {
            return "No se importó nada. Se encontraron " + Errores.Count + " errores en el archivo.";
        }

        return "Materiales: " + MaterialesNuevos + " nuevos, " + MaterialesExistentes + " ya existían. " +
               "Usuarios: " + UsuariosNuevos + " nuevos, " + UsuariosExistentes + " ya existían.";
    }
}
