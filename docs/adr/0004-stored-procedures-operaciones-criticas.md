# ADR 0004: Stored procedures para prestar, devolver, renovar y pagar

**Estado:** aceptada.

## Contexto

Estas cuatro operaciones cambian varias tablas (stock, préstamo, multa, auditoría) y tienen un caso difícil: dos personas pidiendo el último ejemplar al mismo tiempo. El enunciado pide stored procedures para operaciones críticas.

## Decisión

Cuatro procedimientos (`database/006_procedimientos.sql`):
- Validan las reglas y avisan con `THROW 5000x`.
- Restan el stock con `UPDATE ... WHERE StockDisponible > 0`, para que el último ejemplar no se preste dos veces.
- Usan la transacción de C# si existe; si no, abren la suya.

Las reglas también están en Domain, para dar el mensaje sin ir a la base. El procedimiento es la última defensa.

## Alternativas consideradas

- *Todo en C#:* habría que bloquear la fila del material desde C# (`UPDLOCK`), más difícil de explicar y de probar.
- *Solo en el procedimiento, sin validar en Domain:* las pruebas unitarias no podrían cubrir las reglas.

## Consecuencias

- (+) Atómico y seguro ante concurrencia.
- (+) Se prueba en SQL (`verificar_restricciones.sql`) y desde C#.
- (−) La regla está escrita en dos lugares; las pruebas cuidan que digan lo mismo.
