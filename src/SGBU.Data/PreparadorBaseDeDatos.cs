using System.Data;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SGBU.Data;

/// <summary>
/// Crea o actualiza la base SGBU sola cuando se abre la aplicación, así el usuario no tiene que
/// correr scripts. Usa los mismos archivos de database/ (van dentro de SGBU.Data.dll).
///
/// Cómo decide:
///   - Si la base no existe, corre todos los scripts (001 a 008...).
///   - Si existe, lee Parametros.VersionBase (el número del último script aplicado).
///     Si es menor que el último script que trae esta versión del programa, los vuelve a correr.
///     Se puede porque todos los scripts son idempotentes ("si no existe, créalo").
///   - Si está al día, no hace nada.
/// </summary>
public static class PreparadorBaseDeDatos
{
    private const string NombreBase = "SGBU";

    // Devuelve true si creó o actualizó la base; false si ya estaba al día.
    public static async Task<bool> PrepararAsync(string cadenaConexion)
    {
        List<Script> scripts = LeerScripts();
        int ultimoScript = scripts[scripts.Count - 1].Numero;

        // Se conecta a "master" porque la base SGBU puede no existir todavía.
        // La primera vez LocalDB tarda en arrancar: se da más tiempo que el normal.
        SqlConnectionStringBuilder datos = new SqlConnectionStringBuilder(cadenaConexion);
        datos.InitialCatalog = "master";
        datos.ConnectTimeout = 60;

        using SqlConnection conexion = new SqlConnection(datos.ConnectionString);
        await conexion.OpenAsync();

        int versionActual = await LeerVersionAsync(conexion);
        if (versionActual >= ultimoScript)
        {
            return false;
        }

        foreach (Script script in scripts)
        {
            foreach (string lote in DividirEnLotes(script.Texto))
            {
                using SqlCommand cmd = new SqlCommand(lote, conexion);
                cmd.CommandTimeout = 120;
                await cmd.ExecuteNonQueryAsync();
            }
        }

        return true;
    }

    /// <summary>
    /// Separa un script en lotes por cada línea "GO". GO no es SQL: lo entienden sqlcmd y
    /// SSMS para saber dónde cortar. Desde C# hay que mandar cada lote por separado.
    /// </summary>
    public static List<string> DividirEnLotes(string script)
    {
        string[] partes = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        List<string> lotes = new List<string>();
        foreach (string parte in partes)
        {
            if (!string.IsNullOrWhiteSpace(parte))
            {
                lotes.Add(parte.Trim());
            }
        }

        return lotes;
    }

    // 0 = la base no existe o es de antes de que existiera VersionBase.
    private static async Task<int> LeerVersionAsync(SqlConnection conexion)
    {
        string sql = "IF DB_ID(@Base) IS NULL OR OBJECT_ID(N'SGBU.dbo.Parametros', N'U') IS NULL SELECT 0 " +
                     "ELSE SELECT ISNULL((SELECT CAST(Valor AS INT) FROM SGBU.dbo.Parametros WHERE Clave = N'VersionBase'), 0)";
        using SqlCommand cmd = new SqlCommand(sql, conexion);
        cmd.Parameters.Add("@Base", SqlDbType.NVarChar, 128).Value = NombreBase;
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    // Los scripts guardados en la DLL, en orden (001, 002, ...).
    private static List<Script> LeerScripts()
    {
        Assembly ensamblado = typeof(PreparadorBaseDeDatos).Assembly;
        List<string> nombres = ensamblado.GetManifestResourceNames()
            .Where(n => n.StartsWith("Scripts.", StringComparison.Ordinal) && n.EndsWith(".sql", StringComparison.Ordinal))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();

        List<Script> scripts = new List<Script>();
        foreach (string nombre in nombres)
        {
            using Stream flujo = ensamblado.GetManifestResourceStream(nombre)!;
            using StreamReader lector = new StreamReader(flujo);
            int numero = int.Parse(nombre.Substring("Scripts.".Length, 3));
            scripts.Add(new Script(numero, lector.ReadToEnd()));
        }

        if (scripts.Count == 0)
        {
            throw new InvalidOperationException("La aplicación no trae los scripts de la base de datos.");
        }

        return scripts;
    }

    // Un script de la carpeta database: su número (001 = 1) y su texto.
    private class Script
    {
        public Script(int numero, string texto)
        {
            Numero = numero;
            Texto = texto;
        }

        public int Numero { get; }

        public string Texto { get; }
    }
}
