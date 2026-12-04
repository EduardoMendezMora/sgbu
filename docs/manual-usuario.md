# Manual de usuario

SGBU — Sistema de Gestión de Biblioteca Universitaria. Grupo 3, Programación IV.

## 0. Instalación

1. Descargue **SGBU-Setup.exe** (versión *ultima* en la pestaña *Releases* del repositorio).
2. Ejecútelo y pulse **Instalar**. Si Windows pregunta si permite cambios, responda **Sí**: el
   instalador agrega SQL Server Express LocalDB (la base de datos) y el programa SGBU.
3. Abra **SGBU - Biblioteca Universitaria** desde el menú Inicio. La primera vez verá
   *"Preparando la base de datos…"* unos segundos: el programa crea la base solo.

Para desinstalar: *Configuración de Windows → Aplicaciones → SGBU → Desinstalar*.

## 1. Iniciar sesión

Escriba su **email o su carné** y su **contraseña**, y pulse **Ingresar** (o Enter).

![Login](imagenes/01_login.png)

Si el usuario o la contraseña están mal, aparece un mensaje en rojo. Por seguridad el mensaje es
el mismo en los dos casos, así nadie puede averiguar qué correos están registrados.

![Login con error](imagenes/02_login_error.png)

Usuarios de prueba (contraseña `Sgbu2026!`): `ADM-001` (administrador), `PRF-001` y `PRF-002`
(profesores), `EST-1001` a `EST-1005` (estudiantes).

## 2. Ventana principal

Arriba aparece su nombre, su rol y el botón **Cerrar sesión**. A la izquierda está el menú: cada
rol ve solo las opciones que puede usar.

| Opción | Administrador | Profesor | Estudiante |
|---|:-:|:-:|:-:|
| Catálogo | consulta y edita | consulta | consulta |
| Mis préstamos | ✓ | ✓ | ✓ |
| Préstamos y devoluciones | ✓ | | |
| Usuarios | ✓ | | |
| Multas | ✓ | | |
| Reportes | ✓ | ✓ | |
| Auditoría | ✓ | | |
| Configuración | ✓ | ✓ | ✓ |

## 3. Catálogo

Escriba parte del título, autor, ISBN o género, elija el tipo si quiere y pulse **Buscar**. Se muestran
10 materiales por página; use **Anterior** y **Siguiente** para moverse. La tabla muestra el
género y la **ubicación** de cada material (por ejemplo *Estante A-1*), para saber dónde buscarlo.

![Catálogo](imagenes/03_catalogo_admin.png)

**Administrador:** al hacer clic en una fila, sus datos pasan al formulario de la derecha para
editarlos. **Nuevo** limpia el formulario para agregar otro. Los campos cambian según el tipo
(edición para libros; número y periodicidad para revistas; universidad, grado y tutor para tesis).
El ISBN debe ser un ISBN-13 válido y el año de publicación debe estar entre 1450 y el año próximo.

![Editar material](imagenes/04_catalogo_editar.png)

## 4. Usuarios (administrador)

Igual que el catálogo: buscar, elegir una fila para editar o **Nuevo** para agregar. El email, el
DNI (cédula o DIMEX) y el teléfono se validan. La contraseña debe tener al menos 8 caracteres; al
editar, si se deja vacía se conserva la anterior. Desmarque **Activo** para que el usuario ya no
pueda entrar.

![Usuarios](imagenes/05_usuarios.png)

## 5. Préstamos y devoluciones (administrador)

**Prestar:** escriba el carné del usuario y el ISBN del material, y pulse **Prestar**. El sistema
revisa que el usuario esté activo, que no tenga multas pendientes, que no haya llegado al límite
de su rol y que haya un ejemplar disponible. El vencimiento depende del rol (estudiante 7 días,
profesor 14, administrador 30).

![Préstamo registrado](imagenes/07_prestamo_registrado.png)

**Devolver:** elija el préstamo en la tabla y pulse **Registrar devolución**. Si llega tarde, se
crea la multa sola: ₡50 por día de atraso, con un máximo de ₡2000.

![Devolución con multa](imagenes/08_devolucion_con_multa.png)

**Renovar:** elija el préstamo y pulse **Renovar**. Se puede una sola vez, no si ya venció y no si
otra persona reservó el material.

**Alertas:** debajo de la búsqueda aparece un aviso con los préstamos vencidos y los que vencen
hoy o en los próximos 2 días.

## 6. Mis préstamos (todos)

Cada usuario ve sus préstamos activos y puede renovarlos. Arriba aparece un aviso si tiene
préstamos vencidos o que vencen pronto (hoy o en los próximos 2 días). Abajo aparecen sus multas pendientes;
mientras tenga multas no puede pedir préstamos.

![Mis préstamos y multas](imagenes/16_mis_prestamos_y_multas.png)

## 7. Multas (administrador)

Consulta de multas con el total. Se puede filtrar por **usuario** (carné o nombre), **estado**
(pendientes, pagadas o todas) y **fechas** (desde / hasta, según el día en que se generó la
multa). Para cobrar, elija una multa pendiente y pulse **Registrar pago**.

![Multas](imagenes/09_multas.png)

## 8. Reportes (administrador y profesor)

Elija el reporte en la lista: Top 10 más prestados (con gráfico), usuarios con multas, stock
crítico (3 ejemplares o menos) o préstamos que vencen hoy. **Exportar a PDF** y **Exportar a
Excel** guardan el reporte en un archivo.

![Reporte Top 10](imagenes/11_reporte_top10_con_grafico.png)

**Respaldo XML** (solo administrador) guarda materiales, usuarios (sin contraseñas) y préstamos
en un archivo XML.

**Importar XML** (solo administrador) carga materiales y usuarios desde un archivo XML con el
mismo formato del respaldo:

- Primero se revisa **todo** el archivo (ISBN-13, tipo, stock, año, email, DNI, teléfono y rol).
  Si hay un solo error, **no se guarda nada** y la pantalla muestra en qué material o usuario está.
- Lo que ya existe (mismo ISBN o mismo carné) no se modifica ni se duplica.
- Los usuarios nuevos quedan **inactivos** y con una contraseña al azar, porque el respaldo no
  trae contraseñas. Para habilitarlos, edítelos en **Usuarios**: escriba una contraseña y marque
  *Activo*.

Ejemplo mínimo de archivo:

```xml
<SGBU>
  <Material>
    <Tipo>Libro</Tipo><Isbn>9780201633610</Isbn><Titulo>Design Patterns</Titulo>
    <Autor>Gamma</Autor><AnioPublicacion>1994</AnioPublicacion><StockTotal>4</StockTotal>
  </Material>
  <Usuario>
    <Carne>EST-3001</Carne><Dni>111110111</Dni><Nombre>Sofía</Nombre><Apellidos>Arias</Apellidos>
    <Email>sofia@estudiante.ac.cr</Email><Telefono>7000-3001</Telefono><Rol>Estudiante</Rol>
  </Usuario>
</SGBU>
```

## 9. Auditoría (administrador)

Muestra quién hizo qué y cuándo. Se puede filtrar por acción o usuario y por fechas.

![Auditoría](imagenes/14_auditoria.png)

## 10. Configuración (todos)

Elija tema **claro u oscuro**, idioma **español o inglés** y **tamaño de letra** (normal, grande
o muy grande), y pulse **Guardar y aplicar**. Esto queda guardado en esa computadora.

**Administrador**, además:

- **Conexión a la base:** si la base está en otro servidor, escriba la cadena de conexión, pulse
  **Probar conexión** y luego **Guardar y aplicar**. Se usa la próxima vez que abra el programa.
  Vacía = la de `appsettings.json`.
- **Respaldo automático diario:** si está marcado, la primera vez que un administrador entra cada
  día se guarda un respaldo XML en `%AppData%\SGBU\Respaldos`. Se conservan los últimos 7.
- **Reglas de la biblioteca** (valen para todas las computadoras porque se guardan en la base):
  multa por día de atraso, tope de la multa (máximo ₡2000) y, por cada rol, el máximo de
  préstamos a la vez y los días de préstamo. Pulse **Guardar reglas**. Se aplican desde el
  siguiente préstamo o devolución; los préstamos que ya existen no cambian.

![Tema oscuro en inglés](imagenes/18_tema_oscuro_ingles.png)
