# Casos de uso

SGBU — Sistema de Gestión de Biblioteca Universitaria.

## Actores

| Actor | Quién es | Qué puede hacer |
|---|---|---|
| **Administrador** | Personal de la biblioteca | Todo: catálogo, usuarios, préstamos, multas, reportes, respaldo, auditoría y configuración |
| **Profesor** | Docente de la universidad | Ver el catálogo, sus préstamos y los reportes; renovar sus préstamos |
| **Estudiante** | Estudiante matriculado | Ver el catálogo y sus préstamos y multas; renovar sus préstamos |
| **Sistema** | Tareas automáticas | Crear la base al instalar, generar multas al devolver tarde, respaldo diario |

Los permisos de cada rol están en `Sesion.Puede(...)` (`src/SGBU.Services/Seguridad/Sesion.cs`).

## Diagrama

```mermaid
flowchart LR
    Admin(["👤 Administrador"])
    Prof(["👤 Profesor"])
    Est(["👤 Estudiante"])
    Sis(["⚙ Sistema"])

    subgraph SGBU
        CU01["CU-01 Iniciar sesión"]
        CU02["CU-02 Buscar en el catálogo"]
        CU03["CU-03 Gestionar materiales"]
        CU04["CU-04 Gestionar usuarios"]
        CU05["CU-05 Registrar préstamo"]
        CU06["CU-06 Registrar devolución"]
        CU07["CU-07 Renovar préstamo"]
        CU08["CU-08 Consultar mis préstamos y multas"]
        CU09["CU-09 Consultar y pagar multas"]
        CU10["CU-10 Generar y exportar reportes"]
        CU11["CU-11 Respaldar e importar XML"]
        CU12["CU-12 Consultar auditoría"]
        CU13["CU-13 Configurar"]
        CU14["CU-14 Preparar la base de datos"]
        CU15["CU-15 Generar multa"]
    end

    Admin --- CU01 & CU02 & CU03 & CU04 & CU05 & CU06 & CU07 & CU09 & CU10 & CU11 & CU12 & CU13
    Prof --- CU01 & CU02 & CU07 & CU08 & CU10 & CU13
    Est --- CU01 & CU02 & CU07 & CU08 & CU13
    Sis --- CU14 & CU15
    CU06 -. "«include»" .-> CU15
```

## Descripción de cada caso

### CU-01 Iniciar sesión
- **Actores:** todos.
- **Flujo principal:**
  1. El usuario escribe su correo o su carné y la contraseña.
  2. El sistema busca al usuario y compara la contraseña con su hash BCrypt.
  3. Si coinciden y el usuario está activo, abre la ventana principal con el menú de su rol.
  4. Queda en la auditoría como `LOGIN`.
- **Alternos:**
  - Usuario inexistente o contraseña mala: se muestra *"Usuario o contraseña incorrectos."* (el mismo mensaje en los dos casos, para no revelar qué usuarios existen) y se audita `LOGIN_FALLIDO`.
  - Usuario inactivo (con la clave correcta): *"Su usuario está inactivo. Consulte con la biblioteca."*
  - Sin conexión a la base: *"No se pudo conectar con la base de datos."*

### CU-02 Buscar en el catálogo
- **Actores:** todos.
- **Flujo principal:** escribe parte del título, autor, ISBN o género, y si quiere elige el tipo (Libro, Revista o Tesis). El sistema muestra 10 resultados por página (paginación en el servidor) con la ubicación y los ejemplares disponibles.

### CU-03 Gestionar materiales
- **Actor:** Administrador.
- **Flujo principal:** elige *Nuevo* o una fila, completa el formulario (los campos cambian según el tipo) y guarda. Queda auditado (`MATERIAL_CREADO` o `MATERIAL_EDITADO`).
- **Reglas:**
  - ISBN-13 con dígito verificador válido y único.
  - Año entre 1450 y el año próximo.
  - Stock ≥ 0.
  - La tesis exige universidad.
  - Al editar, el total no puede quedar por debajo de los ejemplares prestados.
- **Alternos:** dato inválido → mensaje del dominio y no se guarda nada.

### CU-04 Gestionar usuarios
- **Actor:** Administrador.
- **Flujo principal:** crea o edita estudiantes, profesores y administradores, y los activa o desactiva.
- **Reglas:**
  - Email, DNI y teléfono validados con Regex.
  - Carné y email únicos.
  - Contraseña de al menos 8 caracteres, guardada con BCrypt. Al editar, si queda vacía se conserva la anterior.

### CU-05 Registrar préstamo
- **Actor:** Administrador.
- **Flujo principal:**
  1. Escribe el carné y el ISBN.
  2. El sistema valida: usuario activo, sin multas pendientes, por debajo del límite de su rol y con stock disponible.
  3. Llama a `sp_RegistrarPrestamo`, que resta el stock, crea el préstamo con el vencimiento según los días del rol y lo audita, todo en una transacción.
- **Alternos:** cada regla incumplida da su mensaje (por ejemplo *"El usuario tiene multas pendientes…"*). Si dos personas piden el último ejemplar a la vez, solo una lo obtiene.

### CU-06 Registrar devolución
- **Actor:** Administrador.
- **Flujo principal:** elige el préstamo y pulsa *Registrar devolución*. `sp_RegistrarDevolucion` marca la fecha, suma el ejemplar al stock y, si hubo atraso, **incluye CU-15**.

### CU-07 Renovar préstamo
- **Actores:** todos (el administrador cualquier préstamo; profesor y estudiante los suyos).
- **Reglas:** una sola vez, no vencido y sin reserva pendiente de otra persona. El vencimiento se extiende con los días del rol.

### CU-08 Consultar mis préstamos y multas
- **Actores:** Profesor, Estudiante (y Administrador para los suyos).
- **Flujo principal:** el usuario ve sus préstamos activos, las alertas de vencimiento (vencidos y los que vencen hoy o en 2 días) y sus multas pendientes con el total.

### CU-09 Consultar y pagar multas
- **Actor:** Administrador.
- **Flujo principal:** filtra por usuario, estado (pendiente, pagada o todas) y fechas. Elige una multa pendiente y registra el pago con `sp_PagarMulta`. El usuario queda desbloqueado si no debe otras.
- **Alternos:** multa ya pagada → *"La multa ya está pagada."*

### CU-10 Generar y exportar reportes
- **Actores:** Administrador, Profesor.
- **Flujo principal:** elige el reporte:
  - Top 10 más prestados, con gráfico de barras;
  - usuarios con multas;
  - stock crítico (3 o menos);
  - préstamos que vencen hoy.

  Lo exporta a **PDF** (QuestPDF) o **Excel** (EPPlus).

### CU-11 Respaldar e importar XML
- **Actor:** Administrador.
- **Respaldo:** guarda materiales, usuarios (sin contraseñas) y préstamos en XML con esquema.
- **Importar:**
  1. Lee un XML con el mismo formato.
  2. Valida la estructura y cada fila.
  3. Si hay un solo error **no guarda nada** y muestra dónde está.
  4. Si todo está bien, guarda en una transacción. No duplica lo que ya existe y los usuarios nuevos entran inactivos.

### CU-12 Consultar auditoría
- **Actor:** Administrador.
- **Flujo principal:** busca por texto y rango de fechas: quién hizo qué acción y cuándo, con paginación.

### CU-13 Configurar
- **Todos:** tema claro u oscuro, idioma ES/EN y tamaño de letra. Se guardan en esa computadora.
- **Administrador:**
  - conexión a la base, con botón de prueba;
  - respaldo automático diario;
  - **reglas de la biblioteca**: multa por día, tope y límites por rol. Se guardan en la base y se auditan.

### CU-14 Preparar la base de datos
- **Actor:** Sistema.
- **Flujo principal:** al abrir la aplicación, si la base no existe la crea con los scripts que trae adentro. Si es de una versión anterior (`Parametros.VersionBase`), la actualiza.
- **Alterno:** si falta SQL Server LocalDB, muestra cómo resolverlo.

### CU-15 Generar multa
- **Actor:** Sistema (dentro de CU-06).
- **Regla:** días de atraso × monto por día, con tope (₡50 y ₡2000 por defecto, configurables en CU-13). Mientras la multa esté pendiente, el usuario no puede pedir préstamos.
