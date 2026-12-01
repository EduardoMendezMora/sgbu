# ADR 0002: ADO.NET directo con Repository y Unit of Work

**Estado:** aceptada.

## Contexto

El enunciado prohíbe los ORM (Entity Framework, Dapper) y pide consultas parametrizadas, `SqlDataReader`, `SqlTransaction`, Repository y Unit of Work.

## Decisión

- Un repositorio por tabla principal, con SQL escrito a mano y `cmd.Parameters.Add("@X", SqlDbType...)`.
- `UnidadDeTrabajoSql` abre **una conexión y una transacción** y se la pasa a todos los repositorios.
- `ConfirmarAsync` hace *commit*. Si no se llama, `DisposeAsync` hace *rollback*.
- Los servicios usan `await using IUnidadDeTrabajo uow = await fabrica.CrearAsync();`.

## Alternativas consideradas

- *Una conexión por repositorio:* no se podría hacer una operación de varias tablas en una sola transacción.
- *Transacción solo en los stored procedures:* no cubriría operaciones como "guardar material + auditoría".

## Consecuencias

- (+) Todo o nada: si falla la auditoría, tampoco se guarda el cambio.
- (+) Las pruebas de integración abren una unidad, prueban y no confirman: la base queda igual.
- (−) Hay que escribir el mapeo de cada columna a mano (`(int)reader["Id"]`).
