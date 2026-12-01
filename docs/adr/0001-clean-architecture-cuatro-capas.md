# ADR 0001: Clean Architecture en cuatro proyectos

**Estado:** aceptada.

## Contexto

El enunciado pide Clean Architecture (Domain, Data, Services, UI) con separación estricta de capas. Además, WPF no corre en Linux, y parte del grupo trabaja en un servidor Ubuntu: las reglas de negocio tienen que poder probarse sin la interfaz.

## Decisión

Cuatro proyectos en `src/`. Las dependencias solo apuntan hacia `SGBU.Domain`:
- **Domain:** entidades, reglas y excepciones, e interfaces de los repositorios. No referencia a nadie.
- **Data:** ADO.NET. Implementa las interfaces de Domain.
- **Services:** casos de uso. Usa solo las interfaces de Domain, nunca Data.
- **UI:** WPF/MVVM. En `App.xaml.cs` crea los objetos y se los pasa a los demás.

`ArquitecturaTests` falla si Domain referencia a otro proyecto o si Services referencia a Data o a UI.

## Alternativas consideradas

- *Un solo proyecto con carpetas:* más simple, pero nada impide que una vista llame a SQL directamente.
- *Tres capas (sin Services):* la lógica terminaría en los ViewModels.

## Consecuencias

- (+) Domain y Services se prueban en Linux con repositorios falsos en memoria (212 pruebas).
- (+) Cambiar SQL Server por otra base solo toca Data.
- (−) Más archivos y más pasos para agregar una función nueva.
