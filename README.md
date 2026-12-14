# AppMovil_Asiser

App interna de **Aliadas Cargo S.A.S.** para asignar auxiliares a los servicios, controlar su inicio y cierre, calcular recargos (horas extra, nocturno, dominical y festivo) y descargar los informes para nómina.

## Proyectos

| Carpeta | Qué es |
|---|---|
| `AsiserApp` | App en .NET MAUI (XAML + MVVM con CommunityToolkit.Mvvm). Android es la plataforma principal; también compila para Windows. |
| `AsiserApp.Api` | API REST en ASP.NET Core 9 con Entity Framework Core y MariaDB (Pomelo). |
| `AsiserApp.Shared` | DTOs, permisos por rol y reglas compartidas entre la app y la API. |

## Funciones principales

- **Servicios:** programar, asignar auxiliares, marcar inicio (del servicio y de cada persona), cerrar con fotos y actividades, aprobar y reabrir.
- **Recargos:** se calculan al cerrar, por persona y desde su propio inicio. Un servicio genera un solo recargo con esta prioridad: festivo, dominical, y luego el mayor entre nocturno y horas extra.
  - Hora ordinaria = salario ÷ horas al mes (210, jornada de 42 h semanales).
  - Hora extra diurna = hora ordinaria + 25 %.
  - Nocturno, dominical y festivo: valor fijo por servicio.
  - Los horarios, valores y porcentajes se cambian desde la app en **Reglas de recargo**.
- **Informes en Excel:** servicios y recargos para nómina.
- **Recargos completos** (solo Superadministrador): cada recargo y taxi por persona, con horas laboradas, horas extra diurnas y nocturnas, y descarga mensual en Excel.

## Roles

| Rol | Alcance |
|---|---|
| Superadministrador | Todo, incluidos los recargos completos. |
| Control | Aprueba servicios, reglas de recargo e informes. |
| Planeación | Programa servicios y asigna auxiliares. |
| Operativo | Ve sus servicios, marca su inicio y cierra. |

La matriz exacta está en `AsiserApp.Shared/Auth/Permisos.cs` y la usan tanto la API como la app.

## Requisitos

- .NET SDK 9 (ver `global.json`) con la carga de trabajo MAUI: `dotnet workload install maui`
- MariaDB 11
- Android SDK para generar el APK

## Configurar la API

Los secretos **nunca** van en `appsettings.json` ni en el repositorio. En desarrollo se guardan con User Secrets:

```powershell
cd AsiserApp.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=...;Port=3306;Database=...;User=...;Password=..."
dotnet user-secrets set "Jwt:Clave" "<clave aleatoria de al menos 32 caracteres>"
```

En el servidor se usan variables de entorno: `ConnectionStrings__Default` y `Jwt__Clave`. Opcional: `Fotos__Carpeta` para guardar las fotos fuera de la carpeta de la app (por defecto `App_Data/fotos`).

## Ejecutar en desarrollo

```powershell
cd AsiserApp.Api
dotnet run --launch-profile http
```

La API queda en `http://localhost:5054` y en Development aplica las migraciones pendientes al iniciar.

Nueva migración (con la API detenida):

```powershell
cd AsiserApp.Api
dotnet ef migrations add NombreDelCambio -o Infrastructure/Migrations
```

## Generar el APK

La dirección de la API se fija al compilar con `ApiUrl`:

```powershell
dotnet publish AsiserApp/AsiserApp.csproj -f net9.0-android -c Release -p:ApiUrl=https://tu-dominio/ -p:ApplicationVersion=1
```

El APK queda en `AsiserApp/bin/Release/net9.0-android/publish/`. Los instaladores no se suben al repositorio.

## Pendiente para producción

- Desplegar la API en el VPS (Nginx + HTTPS con Let's Encrypt, secretos en variables de entorno, copias de seguridad de la base de datos y de las fotos).
- APK final apuntando al dominio y firmado con el keystore de la empresa (el keystore nunca va al repositorio).
- Versión web para usar desde el navegador.
