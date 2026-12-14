---
name: dotnet-api-backend
description: Usar al crear o modificar el backend ASP.NET Core (API REST, Entity Framework, autenticación, validación) que consume la app móvil MAUI.
---

# Backend ASP.NET Core para la app móvil

Guía para construir una API segura, clara y fácil de mantener que sirva a la app móvil corporativa.

## Stack

- ASP.NET Core Web API (versión LTS más reciente instalada).
- **Entity Framework Core** con SQL Server (o el motor que use la empresa).
- Autenticación con **JWT Bearer**; si la empresa usa Microsoft 365, **Microsoft Entra ID** con `Microsoft.Identity.Web`.
- Validación con **FluentValidation**.
- Mapeo manual o con **Mapster** (evitar AutoMapper para mapeos simples).
- Logging estructurado con **Serilog**.
- Documentación con OpenAPI (Swagger / Scalar) solo en Development.

## Arquitectura (capas)

```
MiApp.Api/             → Endpoints, middlewares, configuración, Program.cs
MiApp.Application/     → Casos de uso, servicios, validadores, DTOs, interfaces
MiApp.Domain/          → Entidades y reglas de negocio puras (sin dependencias)
MiApp.Infrastructure/  → EF Core (DbContext, migraciones), repositorios, servicios externos
MiApp.Core/            → (opcional) DTOs compartidos con la app móvil
```

Regla de dependencias: `Api → Application → Domain`, e `Infrastructure → Application/Domain`. El dominio no conoce a nadie.

Para APIs pequeñas está bien simplificar a `Api + Infrastructure + Core`; no sobre-diseñes.

## Endpoints

- Usa rutas en plural y versionadas: `/api/v1/clientes`, `/api/v1/clientes/{id}`.
- Verbos correctos: `GET` leer, `POST` crear, `PUT` reemplazar, `PATCH` actualizar parcial, `DELETE` eliminar.
- Códigos HTTP correctos: `200`, `201` (con `Location`), `204`, `400`, `401`, `403`, `404`, `409`, `500`.
- Los errores siempre como **ProblemDetails** (`AddProblemDetails()` + manejador global de excepciones).
- Nunca expongas entidades de EF directamente: siempre DTOs de entrada (`CrearClienteRequest`) y salida (`ClienteResponse`).
- Listados siempre **paginados** (`page`, `pageSize`, con un máximo) y con filtros opcionales.

```csharp
app.MapGroup("/api/v1/clientes")
   .RequireAuthorization()
   .MapClientesEndpoints();
```

## Entity Framework Core

- Una configuración por entidad con `IEntityTypeConfiguration<T>`.
- Usa `AsNoTracking()` en consultas de solo lectura.
- Proyecta a DTOs con `Select` en vez de traer entidades completas.
- Todo es **async** (`ToListAsync`, `SaveChangesAsync`) y recibe `CancellationToken`.
- Migraciones con nombre descriptivo: `dotnet ef migrations add AgregarTablaPedidos`.
- Nunca concatenes SQL con datos del usuario; si usas SQL crudo, usa `FromSql` con parámetros.

## Seguridad

- HTTPS obligatorio; en producción, HSTS.
- Secretos fuera del código: User Secrets en desarrollo, Azure Key Vault o variables de entorno en producción.
- Tokens con expiración corta y **refresh tokens** para la app móvil.
- Autorización por políticas o roles (`[Authorize(Policy = "Supervisor")]`), validando también que el usuario solo acceda a sus propios datos.
- **Rate limiting** en endpoints sensibles (login).
- CORS solo si hay clientes web; la app móvil no lo necesita.
- No devuelvas trazas de excepción al cliente.

## Validación

- Valida en la API aunque la app ya valide: el cliente nunca es confiable.
- Un validador de FluentValidation por request; los errores vuelven como `400` con `ValidationProblemDetails`.

## Logging y observabilidad

- Logs estructurados: `logger.LogInformation("Pedido {PedidoId} creado por {UsuarioId}", id, userId);`
- Nunca registres contraseñas, tokens ni datos personales sensibles.
- Expón `/health` con `AddHealthChecks()` (incluye la base de datos).

## Rendimiento

- `CancellationToken` en todos los endpoints y consultas.
- Caché (`IMemoryCache` u `OutputCache`) para catálogos que cambian poco.
- Compresión de respuestas habilitada.
- Evita el problema N+1: usa `Include` o proyecciones.

## Pruebas

- Pruebas unitarias de la capa Application con **xUnit** y **NSubstitute**.
- Pruebas de integración con `WebApplicationFactory` y una base de datos de prueba (Testcontainers o SQLite en memoria).

## Checklist antes de entregar código

- [ ] El endpoint usa DTOs, no entidades.
- [ ] Valida la entrada y devuelve ProblemDetails en errores.
- [ ] Requiere autorización (salvo login y health).
- [ ] Consultas async, con `CancellationToken` y `AsNoTracking` donde aplica.
- [ ] Listados paginados.
- [ ] Sin secretos ni cadenas de conexión en el código.
- [ ] Tiene al menos una prueba del caso principal.
