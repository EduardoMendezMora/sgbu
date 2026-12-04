# ADR 0010: DataTable para los reportes

**Estado:** aceptada.

## Contexto

Hay cuatro reportes con columnas distintas. Cada uno se muestra en pantalla, se exporta a PDF (QuestPDF) y a Excel (EPPlus), y el Top 10 además tiene gráfico (LiveCharts2).

## Decisión

Cada consulta de reporte devuelve un `DataTable`, cargado con `DataTable.Load(reader)`:
- El `DataGrid` genera las columnas solo.
- El `Exportador` recorre columnas y filas igual para cualquier reporte.
- El respaldo XML usa un `DataSet` con `WriteXml` y la importación usa `ReadXml`.

## Alternativas consideradas

- *Una clase C# por reporte:* cuatro clases, cuatro tablas de pantalla y cuatro exportaciones casi iguales.

## Consecuencias

- (+) Agregar un reporte es escribir una consulta nueva.
- (−) Sin tipos fuertes: un error en el nombre de una columna aparece al ejecutar, no al compilar. Por eso cada reporte tiene su prueba de integración.
