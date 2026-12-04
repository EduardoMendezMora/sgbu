# Changelog

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/).

## [Sin publicar]

### Agregado
- Importar materiales y usuarios desde XML (pantalla Reportes, solo administrador), con
  validación de estructura y de cada dato; si hay un error no se guarda nada.
- Validación del año de publicación (entre 1450 y el año siguiente al actual).
- Catálogo: ubicación de cada material y búsqueda por género (`007_ubicacion.sql`).
- Alertas de préstamos vencidos y por vencer (hoy o en 2 días) en "Préstamos" y "Mis préstamos".
- Multas: consulta por usuario, estado (pendiente, pagada o todas) y rango de fechas.
- Documentación: casos de uso, diagramas UML (Mermaid), stored procedures y 10 ADR.
- Instalación automática: `SGBU-Setup.exe` instala LocalDB y SGBU; la aplicación crea o
  actualiza la base sola al abrirse (`PreparadorBaseDeDatos`, `Parametros.VersionBase`).
- Pruebas E2E con FlaUI (`tests/SGBU.E2E.Tests`): login, préstamo, devolución con y sin
  multa, préstamo rechazado por multa y reporte; corren en GitHub Actions.
- Configuración: tamaño de letra; conexión a la base con botón para probarla; respaldo
  automático diario (últimos 7); multa por día, tope y límites por rol editables
  (`008_parametros.sql`, `sp_RegistrarDevolucion` lee la tabla `Parametros`).

## [1.0.0] - 2026-11-21

### Agregado
- Base de datos: tablas Roles, Usuarios, Materiales (libro, revista y tesis en una tabla),
  Prestamos, Multas, Reservas y Auditoria, con restricciones, índices y datos de prueba.
- Domain: entidades con herencia, validación de ISBN-13, email, DNI y teléfono con Regex,
  excepciones propias e interfaces de repositorio.
- Data: repositorios con ADO.NET y Unit of Work con transacciones.
- Login con BCrypt y permisos por rol (Administrador, Profesor, Estudiante).
- Catálogo y Usuarios: búsqueda, paginación en el servidor y formularios con validación.
- Préstamos, devoluciones y renovaciones con stored procedures.
- Multas automáticas (₡50 por día, máximo ₡2000) y registro de pagos.
- Reportes: Top 10, usuarios con multas, stock crítico y vencidos hoy; exportación a PDF y
  Excel; gráfico de barras; respaldo en XML.
- Configuración de tema (claro/oscuro) e idioma (español/inglés) y pantalla de auditoría.
- Instalador MSI.
- Pruebas unitarias, de integración, en SQL y capturas E2E con FlaUI; CI en GitHub Actions.
