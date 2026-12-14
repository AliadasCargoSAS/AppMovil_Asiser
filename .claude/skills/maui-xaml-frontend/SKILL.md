---
name: maui-xaml-frontend
description: Usar al crear o modificar pantallas, ViewModels, navegación o servicios en apps .NET MAUI con XAML y MVVM (CommunityToolkit.Mvvm).
---

# Frontend .NET MAUI con XAML + MVVM

Guía para construir apps móviles corporativas en .NET MAUI con código limpio, mantenible y rápido.

## Stack obligatorio

- .NET MAUI con XAML (no Blazor Hybrid, no C# Markup salvo que se pida).
- Patrón MVVM con **CommunityToolkit.Mvvm** (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`).
- **CommunityToolkit.Maui** para conversores, behaviors y popups.
- Inyección de dependencias nativa en `MauiProgram.cs`.
- Navegación con **Shell**.
- HTTP con `HttpClient` tipado vía `IHttpClientFactory` o **Refit**.
- Persistencia local con **SQLite** (`sqlite-net-pcl`) y `SecureStorage` para tokens.

## Estructura de carpetas

```
MiApp.Mobile/
├── Views/            → Páginas XAML (sufijo Page: LoginPage.xaml)
├── ViewModels/       → Un ViewModel por página (LoginViewModel.cs)
├── Controls/         → Controles reutilizables (ContentView)
├── Services/         → Interfaces + implementaciones (IAuthService, AuthService)
├── Models/           → Modelos de UI (los DTOs van en MiApp.Core)
├── Converters/
├── Resources/
│   ├── Styles/Colors.xaml
│   └── Styles/Styles.xaml
└── MauiProgram.cs
```

## Reglas de MVVM

1. **Cero lógica en el code-behind.** El `.xaml.cs` solo recibe el ViewModel por constructor y asigna `BindingContext`.
2. Toda página declara `x:DataType` para usar **compiled bindings** (más rápidos y con errores en compilación).
3. Los ViewModels nunca referencian tipos de UI (`Page`, `Color`, `Shell`). La navegación y los diálogos pasan por servicios (`INavigationService`, `IDialogService`).
4. Hereda de un `BaseViewModel` con `IsBusy`, `Title` y manejo de errores común.
5. Los comandos async usan `[RelayCommand]` sobre métodos `async Task`; el toolkit evita la doble ejecución.

```csharp
public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool isBusy;

    [ObservableProperty]
    private string title = string.Empty;

    public bool IsNotBusy => !IsBusy;

    protected async Task RunSafeAsync(Func<Task> action, IDialogService dialogs)
    {
        if (IsBusy) return;
        try
        {
            IsBusy = true;
            await action();
        }
        catch (Exception ex)
        {
            await dialogs.ShowErrorAsync("Ocurrió un error", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
```

## Inyección de dependencias

- Registra todas las páginas y ViewModels en `MauiProgram.cs`.
- Páginas y ViewModels de detalle: `AddTransient`. Servicios sin estado o con caché: `AddSingleton`.
- Organiza los registros en métodos de extensión: `builder.Services.AddViews().AddViewModels().AddAppServices();`.

## Navegación con Shell

- Registra rutas en `AppShell.xaml.cs`: `Routing.RegisterRoute(nameof(DetallePage), typeof(DetallePage));`.
- Pasa parámetros con `IQueryAttributable` o `[QueryProperty]`, nunca con variables estáticas.
- Para objetos complejos usa `ShellNavigationQueryParameters`.

## Rendimiento

- Usa `CollectionView` (nunca `ListView`) y define `ItemTemplate` simples.
- Evita anidar `StackLayout` dentro de `StackLayout`; prefiere `Grid` con filas y columnas.
- No uses `AndExpand` (obsoleto); usa `Grid` con `*` para repartir espacio.
- Carga los datos en `OnAppearing` o en un comando de carga, no en el constructor.
- Imágenes: usa SVG en `Resources/Images` (MAUI las convierte a PNG por densidad).
- Compila en Release con `TrimMode` y AOT solo después de probar la app.

## Estilos y recursos

- Nunca colores, tamaños ni márgenes "quemados" en las páginas. Todo sale de `Colors.xaml` y `Styles.xaml`.
- Usa `StaticResource` para valores fijos y `AppThemeBinding` para modo claro/oscuro.
- Crea estilos con `x:Key` para variantes (`PrimaryButton`, `SecondaryButton`, `TitleLabel`).

## Estados de cada pantalla

Toda pantalla que carga datos debe manejar cuatro estados: **cargando**, **con datos**, **vacía** y **error**. Usa `ActivityIndicator` o skeletons, `CollectionView.EmptyView` y un mensaje de error con botón "Reintentar".

## Conectividad y offline

- Verifica `Connectivity.Current.NetworkAccess` antes de llamar a la API.
- Si la app debe funcionar sin conexión: guarda en SQLite y sincroniza al recuperar la red.

## Seguridad

- Tokens y credenciales en `SecureStorage`, nunca en `Preferences` ni en archivos.
- No registres en logs datos personales ni tokens.
- Las URLs de la API van en configuración por entorno (Debug/Release), no quemadas en el código.

## Checklist antes de entregar código

- [ ] La página tiene `x:DataType` y no tiene lógica en el code-behind.
- [ ] Página y ViewModel registrados en DI y la ruta registrada en Shell.
- [ ] Sin colores ni tamaños quemados.
- [ ] Estados de cargando, vacío y error manejados.
- [ ] Comandos async sin `async void` (excepto eventos de UI inevitables).
- [ ] Probado en Android y en Windows.
