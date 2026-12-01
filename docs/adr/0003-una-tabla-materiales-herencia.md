# ADR 0003: Una sola tabla Materiales para la herencia Libro/Revista/Tesis

**Estado:** aceptada.

## Contexto

El enunciado pide herencia entre Libro, Revista y Tesis. En C# es natural (una clase abstracta y tres hijas), pero hay que decidir cómo se guarda en la base.

## Decisión

Una tabla `Materiales` con una columna `Tipo` y las columnas propias de cada tipo, que pueden ser NULL. Es lo que se conoce como *Table per Hierarchy*.
- `CK_Materiales_CamposPorTipo` impide, por ejemplo, una revista con universidad.
- `RepositorioMateriales.LeerMaterial` mira `Tipo` y crea el objeto correcto.

## Alternativas consideradas

- *Una tabla por tipo (Libros, Revistas, Tesis):* cada préstamo tendría que apuntar a tres tablas distintas, y el catálogo necesitaría UNION.
- *Tabla base + tabla por tipo (Table per Type):* más JOIN en cada consulta.

## Consecuencias

- (+) Préstamos y reservas tienen una sola FK (`MaterialId`). El catálogo es un solo SELECT con paginación.
- (−) Columnas NULL que no aplican; se controlan con el CHECK.
