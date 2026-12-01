# ADR 0008: Configuración: por computadora (JSON) y de la biblioteca (base de datos)

**Estado:** aceptada.

## Contexto

El enunciado pide configurar tema, idioma, conexión, respaldo automático, parámetros de multas y límites de préstamos. Algunas cosas son gusto de cada persona y otras son reglas que deben ser iguales para todos.

## Decisión

- **Por computadora** (`%AppData%\SGBU\configuracion.json`, clase `Preferencias`): tema, idioma, tamaño de letra, cadena de conexión y respaldo automático.
- **De la biblioteca** (tablas `Parametros` y `Roles`): multa por día, tope y límites por rol. Solo los cambia el administrador y queda auditado.
- `sp_RegistrarDevolucion` lee los parámetros directamente.

## Alternativas consideradas

- *Todo en `appsettings.json`:* está en *Archivos de programa*, donde un usuario normal no puede escribir, y cada computadora podría cobrar multas distintas.
- *Todo en la base:* el tema de una persona cambiaría el de todos.

## Consecuencias

- (+) Las reglas son las mismas en todas las computadoras.
- (+) El tope nunca pasa de ₡2000; lo cuidan `ParametrosMulta` y el CHECK de la tabla `Multas`.
- (−) Hay dos lugares que revisar al buscar "dónde se guarda X".
