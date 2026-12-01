using System.Data;
using SGBU.Domain.Entidades;
using SGBU.Domain.Excepciones;
using SGBU.Services.Respaldo;
using SGBU.Services.Seguridad;
using Xunit;

namespace SGBU.Tests.Services;

public class ServicioImportacionTests
{
    private const string Hash = "$2b$11$vjXiYk5DCKFhMyyikFj60.hwFToLc0LKwceoGPBPZZyC8F7QIm4Vy";

    private const string MaterialValido =
        "<Material><Tipo>Libro</Tipo><Isbn>9780201633610</Isbn><Titulo>Design Patterns</Titulo>" +
        "<Autor>Gamma</Autor><AnioPublicacion>1994</AnioPublicacion><StockTotal>4</StockTotal></Material>";

    private const string UsuarioValido =
        "<Usuario><Carne>EST-3001</Carne><Dni>111110111</Dni><Nombre>Sofía</Nombre><Apellidos>Arias</Apellidos>" +
        "<Email>sofia@estudiante.ac.cr</Email><Telefono>7000-3001</Telefono><Rol>Estudiante</Rol></Usuario>";

    private static readonly Sesion Admin = new(1, "Ana Rojas", "Administrador", DateTime.Now);
    private static readonly Sesion Profesor = new(2, "Ricardo Salas", "Profesor", DateTime.Now);

    [Fact]
    public async Task Importar_SoloElAdministradorPuede()
    {
        var (servicio, _) = Crear();
        var ruta = Archivo(MaterialValido);

        await Assert.ThrowsAsync<OperacionNoPermitidaException>(() => servicio.ImportarXmlAsync(Profesor, ruta));
        File.Delete(ruta);
    }

    [Fact]
    public async Task Importar_ArchivoValido_AgregaMaterialYUsuarioInactivo()
    {
        var (servicio, fabrica) = Crear();
        var ruta = Archivo(MaterialValido + UsuarioValido);

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.False(resultado.TieneErrores);
        Assert.Equal(1, resultado.MaterialesNuevos);
        Assert.Equal(1, resultado.UsuariosNuevos);

        var libro = fabrica.Materiales.Single(m => m.Isbn == "9780201633610");
        Assert.IsType<Libro>(libro);
        Assert.Equal(4, libro.StockDisponible);
        Assert.Equal((short)1994, libro.AnioPublicacion);

        // El respaldo no trae contraseñas: el usuario entra inactivo hasta que el admin le ponga clave.
        var usuario = fabrica.Usuarios.Single(u => u.Carne == "EST-3001");
        Assert.False(usuario.Activo);
        Assert.Equal("Estudiante", usuario.Rol.Nombre);

        Assert.Equal("IMPORTAR_XML", Assert.Single(fabrica.Auditoria).Accion);
        Assert.Equal(1, fabrica.Confirmaciones);
        File.Delete(ruta);
    }

    [Fact]
    public async Task Importar_LoQueYaExiste_NoSeDuplica()
    {
        var (servicio, fabrica) = Crear();
        var ruta = Archivo(
            "<Material><Tipo>Libro</Tipo><Isbn>9780132350884</Isbn><Titulo>Clean Code</Titulo><Autor>Martin</Autor><StockTotal>9</StockTotal></Material>" +
            "<Usuario><Carne>EST-1001</Carne><Dni>104440444</Dni><Nombre>Carlos</Nombre><Apellidos>Jiménez</Apellidos>" +
            "<Email>carlos@estudiante.ac.cr</Email><Rol>Estudiante</Rol></Usuario>");

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.Equal(1, resultado.MaterialesExistentes);
        Assert.Equal(1, resultado.UsuariosExistentes);
        Assert.Equal(0, resultado.MaterialesNuevos + resultado.UsuariosNuevos);
        Assert.Single(fabrica.Materiales);
        Assert.Equal(2, fabrica.Materiales[0].StockTotal); // no se sobrescribe
        File.Delete(ruta);
    }

    [Fact]
    public async Task Importar_ConUnErrorNoGuardaNada()
    {
        var (servicio, fabrica) = Crear();
        var isbnMalo = "<Material><Tipo>Libro</Tipo><Isbn>9780201633611</Isbn><Titulo>Malo</Titulo><Autor>X</Autor><StockTotal>1</StockTotal></Material>";
        var ruta = Archivo(MaterialValido + isbnMalo + UsuarioValido);

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.True(resultado.TieneErrores);
        Assert.Contains("Material 2", Assert.Single(resultado.Errores));
        Assert.Single(fabrica.Materiales);
        Assert.DoesNotContain(fabrica.Usuarios, u => u.Carne == "EST-3001");
        Assert.Equal(0, fabrica.Confirmaciones);
        File.Delete(ruta);
    }

    [Theory]
    [InlineData("<Material><Tipo>Disco</Tipo><Isbn>9780201633610</Isbn><Titulo>T</Titulo><Autor>A</Autor><StockTotal>1</StockTotal></Material>", "Disco")]
    [InlineData("<Material><Tipo>Libro</Tipo><Isbn>9780201633610</Isbn><Titulo>T</Titulo><Autor>A</Autor><StockTotal>-1</StockTotal></Material>", "stock")]
    [InlineData("<Material><Tipo>Libro</Tipo><Isbn>9780201633610</Isbn><Titulo>T</Titulo><Autor>A</Autor><StockTotal>dos</StockTotal></Material>", "entero")]
    [InlineData("<Material><Tipo>Libro</Tipo><Isbn>9780201633610</Isbn><Titulo>T</Titulo><Autor>A</Autor><AnioPublicacion>1200</AnioPublicacion><StockTotal>1</StockTotal></Material>", "año")]
    [InlineData("<Material><Tipo>Tesis</Tipo><Isbn>9780201633610</Isbn><Titulo>T</Titulo><Autor>A</Autor><StockTotal>1</StockTotal></Material>", "universidad")]
    [InlineData(MaterialValido + MaterialValido, "repetido")]
    [InlineData("<Usuario><Carne>EST-3001</Carne><Dni>111110111</Dni><Nombre>S</Nombre><Apellidos>A</Apellidos><Email>no-es-email</Email><Rol>Estudiante</Rol></Usuario>", "mail")]
    [InlineData("<Usuario><Carne>EST-3001</Carne><Dni>111110111</Dni><Nombre>S</Nombre><Apellidos>A</Apellidos><Email>s@a.cr</Email><Rol>Rector</Rol></Usuario>", "Rector")]
    public async Task Importar_DatoInvalido_DevuelveElErrorConSuUbicacion(string contenido, string textoEsperado)
    {
        var (servicio, fabrica) = Crear();
        var ruta = Archivo(contenido);

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.True(resultado.TieneErrores);
        Assert.Contains(resultado.Errores, e => e.Contains(textoEsperado, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, fabrica.Confirmaciones);
        File.Delete(ruta);
    }

    [Fact]
    public async Task Importar_XmlRoto_DevuelveError()
    {
        var (servicio, _) = Crear();
        var ruta = Path.Combine(Path.GetTempPath(), "sgbu_roto_" + Guid.NewGuid() + ".xml");
        File.WriteAllText(ruta, "<SGBU><Material><Isbn>123</Material>");

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.Contains("no es un XML válido", Assert.Single(resultado.Errores));
        File.Delete(ruta);
    }

    [Fact]
    public async Task Importar_SinMaterialesNiUsuarios_DevuelveError()
    {
        var (servicio, _) = Crear();
        var ruta = Archivo("<Otro><Dato>1</Dato></Otro>");

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.Contains("no tiene materiales ni usuarios", Assert.Single(resultado.Errores));
        File.Delete(ruta);
    }

    [Fact]
    public async Task Importar_FaltaUnCampoObligatorio_DevuelveError()
    {
        var (servicio, _) = Crear();
        var ruta = Archivo("<Material><Tipo>Libro</Tipo><Isbn>9780201633610</Isbn><Autor>A</Autor><StockTotal>1</StockTotal></Material>");

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.Contains("<Titulo>", Assert.Single(resultado.Errores));
        File.Delete(ruta);
    }

    [Fact]
    public async Task Importar_ArchivoQueNoExiste_DevuelveError()
    {
        var (servicio, _) = Crear();

        var resultado = await servicio.ImportarXmlAsync(Admin, "/no/existe/sgbu.xml");

        Assert.Contains("No se encontró", Assert.Single(resultado.Errores));
    }

    [Fact]
    public async Task Importar_ArchivoConEsquema_ComoElDelRespaldo()
    {
        // Ida y vuelta: un XML escrito igual que el respaldo (con esquema y columnas tipadas) se puede importar.
        var (servicio, fabrica) = Crear();
        var datos = new DataSet("SGBU");
        var materiales = datos.Tables.Add("Material");
        materiales.Columns.Add("Id", typeof(int));
        materiales.Columns.Add("Tipo");
        materiales.Columns.Add("Isbn");
        materiales.Columns.Add("Titulo");
        materiales.Columns.Add("Autor");
        materiales.Columns.Add("AnioPublicacion", typeof(short));
        materiales.Columns.Add("StockTotal", typeof(int));
        materiales.Columns.Add("StockDisponible", typeof(int));
        materiales.Columns.Add("Universidad");
        materiales.Rows.Add(7, "Tesis", "9788498745672", "Una tesis", "Autora", (short)2020, 2, 1, "UH");
        var ruta = Path.Combine(Path.GetTempPath(), "sgbu_esquema_" + Guid.NewGuid() + ".xml");
        datos.WriteXml(ruta, XmlWriteMode.WriteSchema);

        var resultado = await servicio.ImportarXmlAsync(Admin, ruta);

        Assert.False(resultado.TieneErrores);
        var tesis = Assert.IsType<Tesis>(fabrica.Materiales.Single(m => m.Isbn == "9788498745672"));
        Assert.Equal("UH", tesis.Universidad);
        Assert.Equal(2, tesis.StockDisponible);
        File.Delete(ruta);
    }

    [Fact]
    public void Resumen_DiceCuantosSeImportaron()
    {
        var resultado = new ResultadoImportacion { MaterialesNuevos = 2, MaterialesExistentes = 1, UsuariosNuevos = 3 };

        Assert.Equal("Materiales: 2 nuevos, 1 ya existían. Usuarios: 3 nuevos, 0 ya existían.", resultado.Resumen());

        resultado.Errores.Add("algo");
        Assert.StartsWith("No se importó nada", resultado.Resumen());
    }

    private static string Archivo(string contenido)
    {
        var ruta = Path.Combine(Path.GetTempPath(), "sgbu_importar_" + Guid.NewGuid() + ".xml");
        File.WriteAllText(ruta, "<SGBU>" + contenido + "</SGBU>");
        return ruta;
    }

    private static (ServicioImportacion Servicio, FabricaFalsa Fabrica) Crear()
    {
        var fabrica = new FabricaFalsa();
        fabrica.Roles.Add(new Rol(1, "Administrador", 10, 30));
        fabrica.Roles.Add(new Rol(2, "Profesor", 5, 14));
        fabrica.Roles.Add(new Rol(3, "Estudiante", 3, 7));
        fabrica.Usuarios.Add(new Usuario("EST-1001", "104440444", "Carlos", "Jiménez", "carlos@estudiante.ac.cr", null, fabrica.Roles[2], Hash) { Id = 4 });
        fabrica.Materiales.Add(new Libro(1, "9780132350884", "Clean Code", "Martin", 2, 2, null));
        return (new ServicioImportacion(fabrica, new HasherBCrypt()), fabrica);
    }
}
