# Diagramas UML

Los diagramas están escritos en [Mermaid](https://mermaid.js.org/): GitHub los dibuja solos al abrir este archivo.

## 1. Paquetes (Clean Architecture)

Las flechas indican "usa a". Todas apuntan hacia **Domain**, que no depende de nadie.
`tests/SGBU.Tests/ArquitecturaTests.cs` falla si alguien rompe esta regla.

```mermaid
flowchart TB
    UI["<b>SGBU.UI</b> (WPF)<br/>Views · ViewModels (MVVM)<br/>App.xaml.cs arma las dependencias"]
    Services["<b>SGBU.Services</b><br/>Casos de uso: ServicioPrestamos, ServicioMultas,<br/>ServicioReportes, ServicioImportacion…"]
    Data["<b>SGBU.Data</b> (ADO.NET)<br/>Repositorios · UnidadDeTrabajoSql<br/>PreparadorBaseDeDatos"]
    Domain["<b>SGBU.Domain</b><br/>Entidades · Reglas · Excepciones<br/>Interfaces de repositorio"]
    BD[("SQL Server<br/>tablas + stored procedures")]

    UI --> Services
    UI --> Data
    Services --> Domain
    Data --> Domain
    Data --> BD
```

- **UI** solo conoce a Data en `App.xaml.cs`, donde crea `FabricaUnidadDeTrabajoSql` y se la pasa a los servicios (inyección de dependencias por constructor). También la usa el botón *Probar conexión*.
- **Services** trabaja con `IFabricaUnidadDeTrabajo` (una interfaz de Domain). Por eso en las pruebas se le pasa una fábrica falsa en memoria.

## 2. Clases del dominio

```mermaid
classDiagram
    direction LR

    class Material {
        <<abstract>>
        +int Id
        +TipoMaterial Tipo*
        +string Isbn
        +string Titulo
        +string Autor
        +string? Editorial
        +short? AnioPublicacion
        +string? Categoria
        +string? Ubicacion
        +bool Activo
        +int StockTotal
        +int StockDisponible
        +bool EsStockCritico
        +string Detalle*
        +Prestar()
        +Devolver()
    }
    class Libro {
        +string? Edicion
        +string Detalle
    }
    class Revista {
        +string? NumeroVolumen
        +string? Periodicidad
        +string Detalle
    }
    class Tesis {
        +string Universidad
        +string? GradoAcademico
        +string? Tutor
        +string Detalle
    }
    Material <|-- Libro
    Material <|-- Revista
    Material <|-- Tesis

    class Rol {
        +int Id
        +string Nombre
        +int LimitePrestamos
        +int DiasPrestamo
    }
    class Usuario {
        +int Id
        +string Carne
        +string Dni
        +string Nombre
        +string Apellidos
        +string Email
        +string? Telefono
        +string PasswordHash
        +bool Activo
        +ValidarPuedePrestar(int activos, bool tieneMultas)
        +Activar()
        +Desactivar()
    }
    Usuario "*" --> "1" Rol

    class Prestamo {
        +int Id
        +int UsuarioId
        +int MaterialId
        +DateTime FechaPrestamo
        +DateOnly FechaVencimiento
        +DateTime? FechaDevolucion
        +bool Renovado
        +bool EstaActivo
        +Crear(usuarioId, materialId, Rol, ahora)$ Prestamo
        +DiasAtraso(DateOnly) int
        +Devolver(ahora) int
        +Renovar(Rol, bool reservado, ahora)
    }
    class Multa {
        +int Id
        +int PrestamoId
        +int UsuarioId
        +int DiasAtraso
        +decimal Monto
        +EstadoMulta Estado
        +DateTime? FechaPago
        +CalcularMonto(int dias)$ decimal
        +Generar(Prestamo, fecha)$ Multa?
        +Pagar(ahora)
    }
    class Reserva {
        +int Id
        +int UsuarioId
        +int MaterialId
        +EstadoReserva Estado
        +Atender()
        +Cancelar()
    }
    class ParametrosMulta {
        +decimal MontoPorDia
        +decimal Tope
        +PorDefecto()$ ParametrosMulta
    }
    class RegistroAuditoria {
        +long Id
        +int? UsuarioId
        +string Accion
        +string? Entidad
        +int? EntidadId
        +string? Detalle
        +DateTime Fecha
    }

    Usuario "1" --> "*" Prestamo
    Material "1" --> "*" Prestamo
    Prestamo "1" --> "0..1" Multa
    Usuario "1" --> "*" Reserva
    Material "1" --> "*" Reserva
```

- **Herencia y polimorfismo:** `Material` es abstracta; `Libro`, `Revista` y `Tesis` implementan `Tipo` y `Detalle` a su manera.
- **Encapsulamiento:** el stock y el estado tienen `private set` y solo cambian con métodos que revisan las reglas (`Prestar`, `Pagar`…).
- **Excepciones propias** (todas heredan de `ExcepcionDominio`):
  - `DatoInvalidoException`
  - `CredencialesInvalidasException`
  - `MultasPendientesException`
  - `LimitePrestamosException`
  - `StockInsuficienteException`
  - `RenovacionNoPermitidaException`
  - `OperacionNoPermitidaException`

## 3. Repositorios y Unit of Work

```mermaid
classDiagram
    direction LR
    class IFabricaUnidadDeTrabajo {
        <<interface>>
        +CrearAsync() IUnidadDeTrabajo
    }
    class IUnidadDeTrabajo {
        <<interface>>
        +Materiales
        +Usuarios
        +Prestamos
        +Multas
        +Reservas
        +Auditoria
        +Reportes
        +Parametros
        +ConfirmarAsync()
        +RevertirAsync()
    }
    class UnidadDeTrabajoSql {
        -SqlConnection conexion
        -SqlTransaction transaccion
        +AbrirAsync(cadena)$
    }
    class RepositorioPrestamos {
        +RegistrarAsync() llama sp_RegistrarPrestamo
        +DevolverAsync() llama sp_RegistrarDevolucion
        +RenovarAsync() llama sp_RenovarPrestamo
    }
    IFabricaUnidadDeTrabajo ..> IUnidadDeTrabajo : crea
    IUnidadDeTrabajo <|.. UnidadDeTrabajoSql
    UnidadDeTrabajoSql *-- RepositorioPrestamos
    UnidadDeTrabajoSql *-- RepositorioMateriales
    UnidadDeTrabajoSql *-- RepositorioUsuarios
    UnidadDeTrabajoSql *-- RepositorioMultas
```

Todos los repositorios de una unidad comparten **una conexión y una transacción**. Si no se llama a `ConfirmarAsync`, al cerrar se hace *rollback*.

## 4. Secuencia: iniciar sesión

```mermaid
sequenceDiagram
    actor U as Usuario
    participant V as LoginViewModel
    participant S as ServicioAutenticacion
    participant R as RepositorioUsuarios
    participant H as HasherBCrypt
    participant A as RepositorioAuditoria

    U->>V: correo/carné + contraseña, Ingresar
    V->>S: IniciarSesionAsync(usuario, clave)
    S->>R: ObtenerPorEmailAsync / ObtenerPorCarneAsync
    R-->>S: Usuario (o null)
    S->>H: Verificar(clave, PasswordHash)
    alt correcto y activo
        S->>A: Registrar LOGIN
        S-->>V: Sesion (id, nombre, rol)
        V->>U: abre la ventana principal (menú según el rol)
    else incorrecto
        S->>A: Registrar LOGIN_FALLIDO
        S-->>V: CredencialesInvalidasException
        V->>U: "Usuario o contraseña incorrectos."
    end
```

## 5. Secuencia: registrar un préstamo

```mermaid
sequenceDiagram
    actor A as Administrador
    participant VM as PrestamosViewModel
    participant S as ServicioPrestamos
    participant D as Usuario / Material (Domain)
    participant R as RepositorioPrestamos
    participant BD as sp_RegistrarPrestamo

    A->>VM: carné + ISBN, Prestar
    VM->>S: RegistrarAsync(sesion, carne, isbn)
    S->>S: buscar usuario y material, contar préstamos y multas
    S->>D: ValidarPuedePrestar(activos, tieneMultas)
    D-->>S: ok (o excepción del dominio)
    S->>R: RegistrarAsync(usuarioId, materialId, registradoPor)
    R->>BD: EXEC (misma transacción)
    BD->>BD: revisa reglas, UPDATE stock WHERE StockDisponible > 0,<br/>INSERT préstamo, INSERT auditoría
    BD-->>R: @PrestamoId (o THROW 5000x)
    R-->>S: id (THROW se convierte en OperacionNoPermitidaException)
    S->>S: ConfirmarAsync (commit)
    S-->>VM: Prestamo
    VM->>A: "Préstamo registrado. Vence el …"
```

## 6. Secuencia: devolución con multa

```mermaid
sequenceDiagram
    actor A as Administrador
    participant VM as PrestamosViewModel
    participant S as ServicioPrestamos
    participant BD as sp_RegistrarDevolucion
    participant P as Parametros

    A->>VM: elige préstamo, Registrar devolución
    VM->>S: DevolverAsync(sesion, prestamoId)
    S->>BD: EXEC
    BD->>P: lee MultaPorDia y TopeMulta
    BD->>BD: días = hoy - vencimiento<br/>monto = min(días × porDía, tope)
    BD->>BD: UPDATE préstamo y stock, INSERT multa (si hay atraso), auditoría
    BD-->>S: @DiasAtraso, @Monto
    S-->>VM: ResultadoDevolucion
    VM->>A: "Devuelto con 13 días de atraso. Se generó una multa de ₡650."
```

## 7. Estados

```mermaid
stateDiagram-v2
    direction LR
    state "Préstamo" as P {
        [*] --> Activo : sp_RegistrarPrestamo
        Activo --> Renovado : Renovar (1 vez, no vencido, sin reserva)
        Activo --> Devuelto : Devolver
        Renovado --> Devuelto : Devolver
        Devuelto --> [*]
    }
    state "Multa" as M {
        [*] --> Pendiente : devolución atrasada
        Pendiente --> Pagada : sp_PagarMulta
        Pagada --> [*]
    }
```

## 8. Modelo entidad-relación

El detalle de cada columna está en el [diccionario de datos](diccionario-datos.md).

```mermaid
erDiagram
    Roles ||--o{ Usuarios : "tiene"
    Usuarios ||--o{ Prestamos : "pide"
    Materiales ||--o{ Prestamos : "se presta en"
    Prestamos ||--o| Multas : "genera"
    Usuarios ||--o{ Multas : "debe"
    Usuarios ||--o{ Reservas : "hace"
    Materiales ||--o{ Reservas : "se reserva en"

    Roles {
        int Id PK
        nvarchar Nombre
        int LimitePrestamos
        int DiasPrestamo
    }
    Usuarios {
        int Id PK
        nvarchar Carne UK
        nvarchar Email UK
        int RolId FK
        char PasswordHash
        bit Activo
    }
    Materiales {
        int Id PK
        nvarchar Tipo
        char Isbn UK
        nvarchar Titulo
        nvarchar Categoria
        nvarchar Ubicacion
        int StockTotal
        int StockDisponible
    }
    Prestamos {
        int Id PK
        int UsuarioId FK
        int MaterialId FK
        date FechaVencimiento
        datetime2 FechaDevolucion
        bit Renovado
    }
    Multas {
        int Id PK
        int PrestamoId FK
        int UsuarioId FK
        decimal Monto
        nvarchar Estado
    }
    Reservas {
        int Id PK
        int UsuarioId FK
        int MaterialId FK
        nvarchar Estado
    }
    Auditoria {
        bigint Id PK
        int UsuarioId
        nvarchar Accion
        datetime2 Fecha
    }
    Parametros {
        nvarchar Clave PK
        decimal Valor
    }
```

## 9. Despliegue

```mermaid
flowchart LR
    subgraph PC["Computadora con Windows 10/11"]
        Setup["SGBU-Setup.exe"] -->|instala| LDB[("SQL Server Express LocalDB<br/>(localdb)\MSSQLLocalDB")]
        Setup -->|instala| App["Archivos de programa\SGBU<br/>SGBU.UI.exe (+ .NET incluido)"]
        App -->|"al abrir: PreparadorBaseDeDatos<br/>crea / actualiza la base SGBU"| LDB
        App --- Pref["%AppData%\SGBU<br/>configuracion.json · Respaldos\*.xml"]
    end
    GH["GitHub Actions<br/>(compila, prueba, arma el instalador)"] -->|"Releases: ultima"| Setup
```
