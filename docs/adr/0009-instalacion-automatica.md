# ADR 0009: Instalación automática: SGBU-Setup.exe y base creada por la aplicación

**Estado:** aceptada.

## Contexto

El enunciado pide un instalador MSI o ClickOnce con *configuración automática de dependencias y conexión inicial*. Al probar el primer instalador en una PC, hubo que instalar LocalDB y sqlcmd a mano y correr un script de PowerShell. Un usuario normal no hace eso.

## Decisión

- **`SGBU-Setup.exe`** es un bundle de WiX Burn (`instalador/Setup`) con dos pasos. Instala SQL Server Express LocalDB, que se salta si ya está y queda instalado aunque se quite SGBU. Después instala `SGBU-Instalador.msi`, que trae la aplicación con .NET incluido.
- **`PreparadorBaseDeDatos`** (Data): los scripts de `database/` van dentro de `SGBU.Data.dll`. Al abrir la aplicación:
  - si la base no existe, la crea;
  - si `Parametros.VersionBase` es menor que el último script, los vuelve a correr (son idempotentes).
  - Cada script nuevo debe actualizar `VersionBase`.

## Alternativas consideradas

- *ClickOnce:* no instala dependencias como LocalDB.
- *SQL Server Express completo:* pesa más y deja un servicio corriendo siempre.
- *Que el MSI ejecute los scripts:* el instalador corre como administrador. LocalDB crea la base a nombre de quien la usa, así que el usuario normal no la vería.

## Consecuencias

- (+) El usuario solo descarga, instala y abre.
- (+) Las actualizaciones de la base son automáticas.
- (+) En GitHub Actions se instala sin ventanas, se borra la base y las E2E corren sobre la aplicación instalada.
- (−) El instalador pesa unos 130 MB.
