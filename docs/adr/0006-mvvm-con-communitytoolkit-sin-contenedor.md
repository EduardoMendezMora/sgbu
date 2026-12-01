# ADR 0006: MVVM con CommunityToolkit.Mvvm e inyección por constructor

**Estado:** aceptada.

## Contexto

El enunciado pide MVVM estricto, sin lógica de negocio en el code-behind. El grupo pidió código de nivel estudiante, fácil de explicar en la exposición.

## Decisión

- Los ViewModels usan `[ObservableProperty]` y `[RelayCommand]`, que generan `INotifyPropertyChanged` e `ICommand`.
- Las vistas solo tienen `Binding`. El code-behind queda vacío, salvo el `PasswordBox`, que WPF no permite enlazar por seguridad.
- Las dependencias se pasan **por constructor** y se crean a mano en `App.xaml.cs`, sin contenedor de inyección de dependencias.
- `ServicioVentanas` abre y cierra ventanas, para que los ViewModels no conozcan las vistas.

## Alternativas consideradas

- *Contenedor (`Microsoft.Extensions.DependencyInjection`):* es estándar, pero agrega "magia" difícil de explicar. Con 10 servicios, crearlos a mano se lee en una pantalla.
- *MVVM escrito a mano:* mucho código repetido.

## Consecuencias

- (+) Se ve exactamente quién recibe qué. Los ViewModels se podrían probar sin ventanas.
- (−) Al agregar un servicio hay que tocar `Servicios` y `App.xaml.cs`.
