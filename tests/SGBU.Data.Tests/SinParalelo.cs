using Xunit;

// Todas las pruebas de integración usan la MISMA base de datos. Si xUnit las corre en paralelo,
// una transacción puede bloquear a otra (deadlock) y la prueba falla sin que el código tenga
// un error. Por eso aquí se corren una por una.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
