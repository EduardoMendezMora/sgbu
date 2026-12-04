# ADR 0007: FlaUI para las pruebas E2E en lugar de Playwright

**Estado:** aceptada.

## Contexto

El enunciado nombra a Playwright para las pruebas E2E. Playwright automatiza **navegadores web**, y SGBU es una aplicación de escritorio WPF.

## Decisión

Se usa **FlaUI**, que hace lo mismo para Windows a través de *UI Automation*, la tecnología de accesibilidad de Windows:
- `tests/SGBU.E2E.Tests` abre `SGBU.UI.exe`, busca los controles por su `x:Name`, escribe, pulsa y lee la pantalla.
- Prueba los flujos críticos: login, préstamo, devolución con y sin multa, rechazo por multa y reporte.
- Corre en GitHub Actions sobre la aplicación **instalada** con `SGBU-Setup.exe`.
- El mismo motor toma las capturas de los manuales (`tools/SGBU.Capturas`).

## Alternativas consideradas

- *Playwright:* no puede controlar ventanas WPF.
- *WinAppDriver:* Microsoft lo dejó sin mantenimiento.
- *Solo pruebas manuales:* no se repiten solas en cada cambio.

## Consecuencias

- (+) Las 7 pruebas corren en cada cambio y detectaron errores reales antes de unir.
- (−) Solo corren en Windows (en Linux se omiten).
- Pendiente: confirmar con el docente que acepta FlaUI.
