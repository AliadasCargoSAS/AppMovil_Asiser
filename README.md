# AppMovil_Asiser

App interna de **Aliadas Cargo S.A.S.** para asignar auxiliares a los servicios, controlar su inicio y cierre, calcular recargos (horas extra, nocturno, dominical y festivo) y descargar los informes para nómina.

## Proyectos

| Carpeta | Qué es |
|---|---|
| `AsiserApp` | App en .NET MAUI (XAML + MVVM con CommunityToolkit.Mvvm). Android es la plataforma principal; también compila para Windows. |
| `AsiserApp.Api` | API REST en ASP.NET Core 9 con Entity Framework Core y MariaDB (Pomelo). |
| `AsiserApp.Web` | Versión web en Blazor WebAssembly (`https://aliadasasiser.tech`). Usa la misma API, el mismo inicio de sesión y `AsiserApp.Shared`. |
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

## Producción

- API: `https://aliadasasiser.tech` (VPS de Hostinger, Ubuntu 24.04, Nginx + Let's Encrypt).
- La API corre como servicio `asiser` (systemd); los secretos están en `/etc/asiser/asiser.env` del servidor.
- Base de datos MariaDB 11.8 en el mismo VPS; respaldo diario de la base y las fotos en `/var/backups/asiser` (14 días).

Para publicar una nueva versión de la API:

```powershell
dotnet publish AsiserApp.Api/AsiserApp.Api.csproj -c Release -r linux-x64 --self-contained false -o publicar-api
```

Copiar el contenido de `publicar-api` a `/var/www/asiser` en el servidor y reiniciar con `systemctl restart asiser`. Las migraciones pendientes se aplican al iniciar.

Para publicar la versión web:

```powershell
dotnet publish AsiserApp.Web/AsiserApp.Web.csproj -c Release -o publicar-web
```

Copiar el contenido de `publicar-web/wwwroot` a `/var/www/asiser-web` en el servidor. Nginx sirve la web en la raíz del dominio y la API en `/api`; no hace falta reiniciar nada.

En desarrollo, la web apunta a la API local (`wwwroot/appsettings.Development.json`).

## Generar el APK

El APK se firma con la llave de Aliadas Cargo, que **no** está en el repositorio (se guarda aparte, con respaldo). Todas las versiones deben firmarse con la misma llave o Android no deja actualizar la app.

```powershell
.\scripts\publicar-apk.ps1 -Version 14
```

El script pide la contraseña de la llave (o la toma de la variable `ASISER_FIRMA_CLAVE`) y deja el instalador en `instaladores/AliadasCargo.apk`. En Release la app apunta a `https://aliadasasiser.tech/` y solo permite HTTPS. Cada versión nueva necesita un número de versión mayor al anterior.

## Pendiente para producción

- Copias de seguridad fuera del VPS (backups de Hostinger o almacenamiento externo).
- Versión web: hoy tiene inicio de sesión, menú por rol y Servicios (lista y detalle, solo consulta). Faltan las demás pantallas y las acciones (programar, aprobar, etc.).
