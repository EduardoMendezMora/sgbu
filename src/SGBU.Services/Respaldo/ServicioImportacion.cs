using System.Data;
using System.Xml;
using SGBU.Domain.Entidades;
using SGBU.Domain.Excepciones;
using SGBU.Domain.Repositorios;
using SGBU.Services.Catalogo;
using SGBU.Services.Seguridad;

namespace SGBU.Services.Respaldo;

// Importa materiales y usuarios desde un XML (el mismo formato que genera el respaldo).
// Funciona en dos pasos:
//   1. Lee y valida TODO el archivo. Si hay un solo error, no se guarda nada.
//   2. Guarda en una sola transacción. Lo que ya existe (mismo ISBN o mismo carné) no se toca.
public class ServicioImportacion
{
    private readonly IFabricaUnidadDeTrabajo fabrica;
    private readonly IHasherContrasenas hasher;

    public ServicioImportacion(IFabricaUnidadDeTrabajo fabrica, IHasherContrasenas hasher)
    {
        this.fabrica = fabrica;
        this.hasher = hasher;
    }

    public async Task<ResultadoImportacion> ImportarXmlAsync(Sesion sesion, string ruta)
    {
        if (!sesion.Puede(Permiso.Configurar))
        {
            throw new OperacionNoPermitidaException("Solo el administrador puede importar datos.");
        }

        ResultadoImportacion resultado = new ResultadoImportacion();
        DataSet? datos = LeerArchivo(ruta, resultado);
        if (datos == null)
        {
            return resultado;
        }

        DataTable? tablaMateriales = datos.Tables["Material"];
        DataTable? tablaUsuarios = datos.Tables["Usuario"];
        if (tablaMateriales == null && tablaUsuarios == null)
        {
            resultado.Errores.Add("El archivo no tiene materiales ni usuarios (faltan los elementos <Material> y <Usuario>).");
            return resultado;
        }

        await using IUnidadDeTrabajo uow = await fabrica.CrearAsync();
        IReadOnlyList<Rol> roles = await uow.Usuarios.ListarRolesAsync();

        // Paso 1: convertir cada fila en un objeto de Domain (los constructores validan).
        List<Material> materiales = new List<Material>();
        if (tablaMateriales != null && RevisarColumnas(tablaMateriales, resultado, "Tipo", "Isbn", "Titulo", "Autor", "StockTotal"))
        {
            materiales = LeerMateriales(tablaMateriales, resultado);
        }

        List<Usuario> usuarios = new List<Usuario>();
        if (tablaUsuarios != null && RevisarColumnas(tablaUsuarios, resultado, "Carne", "Dni", "Nombre", "Apellidos", "Email", "Rol"))
        {
            usuarios = LeerUsuarios(tablaUsuarios, roles, resultado);
        }

        if (resultado.TieneErrores)
        {
            return resultado;
        }

        // Paso 2: guardar. Si algo falla en la base (por ejemplo un email repetido),
        // la transacción se revierte sola al salir sin ConfirmarAsync.
        try
        {
            await GuardarMateriales(uow, materiales, resultado);
            await GuardarUsuarios(uow, usuarios, resultado);
        }
        catch (DatoInvalidoException ex)
        {
            resultado.Errores.Add(ex.Message);
            resultado.MaterialesNuevos = 0;
            resultado.UsuariosNuevos = 0;
            return resultado;
        }

        string detalle = Path.GetFileName(ruta) + ": " + resultado.MaterialesNuevos + " materiales, " + resultado.UsuariosNuevos + " usuarios";
        await uow.Auditoria.RegistrarAsync(new RegistroAuditoria(sesion.UsuarioId, "IMPORTAR_XML", null, null, detalle, DateTime.Now));
        await uow.ConfirmarAsync();
        return resultado;
    }

    // Lee el XML. Si el archivo no existe o no es XML válido, anota el error y devuelve null.
    private static DataSet? LeerArchivo(string ruta, ResultadoImportacion resultado)
    {
        if (!File.Exists(ruta))
        {
            resultado.Errores.Add("No se encontró el archivo " + ruta);
            return null;
        }

        DataSet datos = new DataSet();
        try
        {
            datos.ReadXml(ruta);
        }
        catch (XmlException ex)
        {
            resultado.Errores.Add("El archivo no es un XML válido: " + ex.Message);
            return null;
        }
        catch (FormatException ex)
        {
            resultado.Errores.Add("Un dato no tiene el tipo que indica el esquema del XML: " + ex.Message);
            return null;
        }
        catch (DataException ex)
        {
            resultado.Errores.Add("La estructura del XML no es correcta: " + ex.Message);
            return null;
        }

        return datos;
    }

    private static bool RevisarColumnas(DataTable tabla, ResultadoImportacion resultado, params string[] columnas)
    {
        bool completa = true;
        foreach (string columna in columnas)
        {
            if (!tabla.Columns.Contains(columna))
            {
                resultado.Errores.Add("A los elementos <" + tabla.TableName + "> les falta el campo <" + columna + ">.");
                completa = false;
            }
        }

        return completa;
    }

    private static List<Material> LeerMateriales(DataTable tabla, ResultadoImportacion resultado)
    {
        List<Material> materiales = new List<Material>();
        List<string> isbnsVistos = new List<string>();

        for (int i = 0; i < tabla.Rows.Count; i++)
        {
            DataRow fila = tabla.Rows[i];
            string lugar = "Material " + (i + 1);
            try
            {
                FormularioMaterial datos = new FormularioMaterial();
                datos.Tipo = LeerTipo(Texto(fila, "Tipo"));
                datos.Isbn = Texto(fila, "Isbn") ?? string.Empty;
                datos.Titulo = Texto(fila, "Titulo") ?? string.Empty;
                datos.Autor = Texto(fila, "Autor") ?? string.Empty;
                datos.Editorial = Texto(fila, "Editorial");
                datos.Categoria = Texto(fila, "Categoria");
                datos.Ubicacion = Texto(fila, "Ubicacion");
                datos.StockTotal = Entero(fila, "StockTotal") ?? -1;
                datos.Edicion = Texto(fila, "Edicion");
                datos.NumeroVolumen = Texto(fila, "NumeroVolumen");
                datos.Periodicidad = Texto(fila, "Periodicidad");
                datos.Universidad = Texto(fila, "Universidad");
                datos.GradoAcademico = Texto(fila, "GradoAcademico");
                datos.Tutor = Texto(fila, "Tutor");

                int? anio = Entero(fila, "AnioPublicacion");
                if (anio != null)
                {
                    if (anio.Value < Material.AnioMinimo || anio.Value > 9999)
                    {
                        throw new DatoInvalidoException("El año de publicación " + anio.Value + " no es válido.");
                    }

                    datos.AnioPublicacion = (short)anio.Value;
                }

                // Al importar no hay préstamos de ese material: todos los ejemplares están disponibles.
                Material material = ServicioCatalogo.CrearMaterial(datos, datos.StockTotal);

                if (isbnsVistos.Contains(material.Isbn))
                {
                    resultado.Errores.Add(lugar + ": el ISBN " + material.Isbn + " está repetido en el archivo.");
                    continue;
                }

                isbnsVistos.Add(material.Isbn);
                materiales.Add(material);
            }
            catch (DatoInvalidoException ex)
            {
                resultado.Errores.Add(lugar + " (" + Texto(fila, "Isbn") + "): " + ex.Message);
            }
        }

        return materiales;
    }

    private static async Task GuardarMateriales(IUnidadDeTrabajo uow, List<Material> materiales, ResultadoImportacion resultado)
    {
        foreach (Material material in materiales)
        {
            Material? existente = await uow.Materiales.ObtenerPorIsbnAsync(material.Isbn);
            if (existente != null)
            {
                resultado.MaterialesExistentes++;
            }
            else
            {
                await uow.Materiales.AgregarAsync(material);
                resultado.MaterialesNuevos++;
            }
        }
    }

    private static async Task GuardarUsuarios(IUnidadDeTrabajo uow, List<Usuario> usuarios, ResultadoImportacion resultado)
    {
        foreach (Usuario usuario in usuarios)
        {
            Usuario? existente = await uow.Usuarios.ObtenerPorCarneAsync(usuario.Carne);
            if (existente != null)
            {
                resultado.UsuariosExistentes++;
            }
            else
            {
                await uow.Usuarios.AgregarAsync(usuario);
                resultado.UsuariosNuevos++;
            }
        }
    }

    private static TipoMaterial LeerTipo(string? texto)
    {
        switch (texto)
        {
            case "Libro":
                return TipoMaterial.Libro;
            case "Revista":
                return TipoMaterial.Revista;
            case "Tesis":
                return TipoMaterial.Tesis;
            default:
                throw new DatoInvalidoException("El tipo \"" + texto + "\" no es Libro, Revista ni Tesis.");
        }
    }

    // Devuelve el texto de una columna, o null si la columna no existe o viene vacía.
    private static string? Texto(DataRow fila, string columna)
    {
        if (!fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
        {
            return null;
        }

        string texto = Convert.ToString(fila[columna])!.Trim();
        return texto.Length == 0 ? null : texto;
    }

    private static int? Entero(DataRow fila, string columna)
    {
        string? texto = Texto(fila, columna);
        if (texto == null)
        {
            return null;
        }

        if (!int.TryParse(texto, out int numero))
        {
            throw new DatoInvalidoException("El campo " + columna + " debe ser un número entero (vino \"" + texto + "\").");
        }

        return numero;
    }

    private List<Usuario> LeerUsuarios(DataTable tabla, IReadOnlyList<Rol> roles, ResultadoImportacion resultado)
    {
        List<Usuario> usuarios = new List<Usuario>();
        List<string> carnesVistos = new List<string>();

        for (int i = 0; i < tabla.Rows.Count; i++)
        {
            DataRow fila = tabla.Rows[i];
            string lugar = "Usuario " + (i + 1) + " (" + Texto(fila, "Carne") + ")";

            string? nombreRol = Texto(fila, "Rol");
            Rol? rol = roles.FirstOrDefault(r => string.Equals(r.Nombre, nombreRol, StringComparison.OrdinalIgnoreCase));
            if (rol == null)
            {
                resultado.Errores.Add(lugar + ": el rol \"" + nombreRol + "\" no existe.");
                continue;
            }

            try
            {
                // El respaldo no trae contraseñas (por seguridad). Al usuario nuevo se le pone una
                // contraseña al azar y queda INACTIVO: el administrador le asigna una clave y lo activa
                // desde la pantalla Usuarios.
                string hash = hasher.Generar(Guid.NewGuid().ToString());
                Usuario usuario = new Usuario(
                    Texto(fila, "Carne") ?? string.Empty,
                    Texto(fila, "Dni") ?? string.Empty,
                    Texto(fila, "Nombre") ?? string.Empty,
                    Texto(fila, "Apellidos") ?? string.Empty,
                    Texto(fila, "Email") ?? string.Empty,
                    Texto(fila, "Telefono"),
                    rol,
                    hash);
                usuario.Desactivar();

                if (carnesVistos.Contains(usuario.Carne))
                {
                    resultado.Errores.Add(lugar + ": el carné está repetido en el archivo.");
                    continue;
                }

                carnesVistos.Add(usuario.Carne);
                usuarios.Add(usuario);
            }
            catch (DatoInvalidoException ex)
            {
                resultado.Errores.Add(lugar + ": " + ex.Message);
            }
        }

        return usuarios;
    }
}
