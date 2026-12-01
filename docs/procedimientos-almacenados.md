# Stored procedures

Están en [`database/006_procedimientos.sql`](../database/006_procedimientos.sql). Se usan para las
**operaciones críticas**, las que cambian varias tablas a la vez y no pueden quedar a medias.

## Ideas comunes a los cuatro

- **Transacción:** si el procedimiento se llama desde C#, ya hay una transacción abierta
  (`@@TRANCOUNT > 0`, la de `UnidadDeTrabajoSql`) y la usa. Si se llama solo (por ejemplo desde
  SSMS), abre la suya, con `COMMIT` al final y `ROLLBACK` en el `CATCH`.
- **Errores con número propio:** cada regla incumplida hace `THROW 5000x, 'mensaje', 1`. En C#,
  el repositorio atrapa `SqlException` con `Number > 50000` y la convierte en una excepción del
  dominio con el mismo mensaje. La pantalla lo muestra tal cual.
- **Auditoría:** cada procedimiento deja su registro en `Auditoria` dentro de la misma transacción.
- **Parámetros:** desde C# siempre con `SqlParameter` tipado (`cmd.Parameters.Add("@X", SqlDbType.Int)`), nunca concatenando texto.

| Rango | Procedimiento |
|---|---|
| 50001–50005 | `sp_RegistrarPrestamo` |
| 50011–50012 | `sp_RegistrarDevolucion` |
| 50021–50025 | `sp_RenovarPrestamo` |
| 50031–50032 | `sp_PagarMulta` |

---

## sp_RegistrarPrestamo

Presta un ejemplar a un usuario.

| Parámetro | Tipo | Dirección | Descripción |
|---|---|---|---|
| `@UsuarioId` | INT | entrada | Quién se lleva el material |
| `@MaterialId` | INT | entrada | Qué material |
| `@RegistradoPorId` | INT | entrada | El administrador que lo registra (para la auditoría) |
| `@PrestamoId` | INT | **salida** | Id del préstamo creado |

**Validaciones (en orden):**

| Código | Mensaje | Cuándo |
|---|---|---|
| 50001 | El usuario no existe. | No hay usuario con ese Id |
| 50002 | El usuario está inactivo. | `Usuarios.Activo = 0` |
| 50003 | El usuario tiene multas pendientes… | Tiene alguna multa `Pendiente` |
| 50004 | El usuario ya tiene el máximo de préstamos… | Préstamos activos ≥ `Roles.LimitePrestamos` |
| 50005 | No hay ejemplares disponibles… | El `UPDATE` del stock no afectó filas |

**Qué cambia:**
1. `Materiales.StockDisponible - 1` con `WHERE StockDisponible > 0`.
2. `INSERT` en `Prestamos`, con vencimiento = hoy + `Roles.DiasPrestamo`.
3. `INSERT` en `Auditoria` (`PRESTAMO`).

**Concurrencia:** el `UPDATE ... WHERE StockDisponible > 0` es la clave. Si dos personas piden el
último ejemplar al mismo tiempo, SQL Server bloquea la fila: el primero lo deja en 0 y al segundo
el `UPDATE` no le cambia ninguna fila, así que recibe el error 50005. Nunca queda stock negativo.

**Desde C#:** `RepositorioPrestamos.RegistrarAsync` ← `ServicioPrestamos.RegistrarAsync`. El servicio
también revisa las reglas en Domain antes (`Usuario.ValidarPuedePrestar`), para dar el mensaje sin
ir a la base. El procedimiento las vuelve a revisar porque es la última defensa.

```sql
DECLARE @id INT;
EXEC dbo.sp_RegistrarPrestamo @UsuarioId = 4, @MaterialId = 6, @RegistradoPorId = 1, @PrestamoId = @id OUTPUT;
SELECT @id;
```

---

## sp_RegistrarDevolucion

Registra la devolución y, si llegó tarde, genera la multa.

| Parámetro | Tipo | Dirección | Descripción |
|---|---|---|---|
| `@PrestamoId` | INT | entrada | Préstamo que se devuelve |
| `@RegistradoPorId` | INT | entrada | Quién lo registra |
| `@DiasAtraso` | INT | **salida** | Días de atraso (0 si llegó a tiempo) |
| `@Monto` | DECIMAL(10,2) | **salida** | Monto de la multa (0 si no hay) |

| Código | Mensaje |
|---|---|
| 50011 | El préstamo no existe. |
| 50012 | Este préstamo ya fue devuelto. |

**Cálculo de la multa:**
- `días = hoy − FechaVencimiento` (si da negativo, 0).
- `monto = días × MultaPorDia`, con un máximo de `TopeMulta`.
- Los dos valores se leen de la tabla `Parametros` ([008](../database/008_parametros.sql)), que el administrador cambia en Configuración. Si no existen se usan ₡50 y ₡2000, los del enunciado.

**Qué cambia:**
1. `Prestamos.FechaDevolucion = ahora`.
2. `Materiales.StockDisponible + 1`.
3. Si hay atraso, `INSERT` en `Multas` (estado `Pendiente`).
4. `Auditoria` (`DEVOLUCION`, con el detalle de la multa).

**Desde C#:** `RepositorioPrestamos.DevolverAsync` lee los dos parámetros de salida y devuelve un
`ResultadoDevolucion`. La pantalla muestra *"Devuelto con N días de atraso. Se generó una multa de ₡X."*

---

## sp_RenovarPrestamo

Extiende el vencimiento una sola vez.

| Parámetro | Tipo | Descripción |
|---|---|---|
| `@PrestamoId` | INT | Préstamo a renovar |
| `@RegistradoPorId` | INT | Quién renueva |

| Código | Mensaje |
|---|---|
| 50021 | El préstamo no existe. |
| 50022 | No se puede renovar: el préstamo ya fue devuelto. |
| 50023 | No se puede renovar: el préstamo ya se renovó una vez. |
| 50024 | No se puede renovar: el préstamo está vencido. |
| 50025 | No se puede renovar: otro usuario reservó este material. |

**Qué cambia:**
1. `FechaVencimiento + Roles.DiasPrestamo` y `Renovado = 1`.
2. `Auditoria` (`RENOVACION`).

No abre transacción propia porque son un solo `UPDATE` y un `INSERT`. Desde C# van dentro de la
transacción de la unidad de trabajo.

**Desde C#:** `ServicioPrestamos.RenovarAsync` revisa además que un estudiante o profesor solo
renueve **sus** préstamos.

---

## sp_PagarMulta

| Parámetro | Tipo | Descripción |
|---|---|---|
| `@MultaId` | INT | Multa que se paga |
| `@RegistradoPorId` | INT | Quién registra el pago |

| Código | Mensaje |
|---|---|
| 50031 | La multa no existe. |
| 50032 | La multa ya está pagada. |

**Qué cambia:**
1. `Multas.Estado = 'Pagada'` y `FechaPago = ahora`. La restricción `CK_Multas_Pago` exige que una multa pagada tenga fecha y una pendiente no.
2. `Auditoria` (`PAGO_MULTA`, con el monto).

Si el usuario no tiene otras multas pendientes, desde ese momento puede volver a pedir préstamos.

---

## Cómo se prueban

- **SQL:** `database/pruebas/verificar_restricciones.sql`, 6 pruebas de procedimientos:
  - prestar baja el stock;
  - sin stock no presta;
  - con multa no presta;
  - devolver atrasado genera multa;
  - con reserva no renueva;
  - pagar desbloquea y no deja pagar dos veces.
- **C# contra SQL Server:** `tests/SGBU.Data.Tests/ProcedimientosTests.cs`, `MultasPagoTests.cs` y `ParametrosTests.cs`. Este último comprueba que la multa usa el monto configurado.
- **E2E:** `tests/SGBU.E2E.Tests`. Hace el préstamo y la devolución desde la pantalla.
