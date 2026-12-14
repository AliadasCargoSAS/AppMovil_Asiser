using System.Text;
using System.Threading.RateLimiting;
using AsiserApp.Api.Auth;
using AsiserApp.Api.Catalogos;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Api.Informes;
using AsiserApp.Api.Notificaciones;
using AsiserApp.Api.Recargos;
using AsiserApp.Api.Servicios;
using AsiserApp.Api.Usuarios;
using FluentValidation;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);

// MariaDB (en el VPS, junto a la API). La cadena de conexión va en User Secrets (desarrollo) o variables de entorno (producción), nunca en appsettings.
var conexion = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:Default.");
var versionMySql = builder.Configuration["MySql:Version"] is { Length: > 0 } version
    ? ServerVersion.Parse(version)
    : ServerVersion.AutoDetect(conexion);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(conexion, versionMySql, mysql => mysql.EnableRetryOnFailure(3)));

builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<SesionActual>();
builder.Services.AddSingleton<FotosAlmacen>();

builder.Services.AddOptions<RecargosOptions>().Bind(builder.Configuration.GetSection(RecargosOptions.Seccion));
builder.Services.AddSingleton<ReglasRecargos>();
builder.Services.AddSingleton<CalculoRecargo>();

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.Seccion))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Emisor,
            ValidAudience = jwt.Audiencia,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Clave)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// Limita intentos de login/registro por IP para frenar ataques de fuerza bruta.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.PoliticaLimite, http =>
        RateLimitPartition.GetFixedWindowLimiter(
            IpCliente(http),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

// En el VPS la API corre detrás de Nginx: la IP real y el esquema (https) llegan en X-Forwarded-*.
// Solo se aceptan desde el propio servidor (loopback, valor por defecto de KnownProxies).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// En desarrollo siempre; en el servidor solo si se activa BaseDatos:MigrarAlIniciar (variable BaseDatos__MigrarAlIniciar).
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("BaseDatos:MigrarAlIniciar"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Reglas de recargo que Control haya cambiado desde la app.
using (var scope = app.Services.CreateScope())
    await app.Services.GetRequiredService<ReglasRecargos>().CargarAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapGroup("/api/v1/auth").MapAuthEndpoints();
app.MapGroup("/api/v1/catalogos").RequireAuthorization().ConSesion().MapCatalogosEndpoints();
app.MapGroup("/api/v1/servicios").RequireAuthorization().ConSesion().MapServiciosEndpoints();
app.MapGroup("/api/v1/usuarios").RequireAuthorization().ConSesion().MapUsuariosEndpoints();
app.MapGroup("/api/v1/notificaciones").RequireAuthorization().ConSesion().MapNotificacionesEndpoints();
app.MapGroup("/api/v1/recargos").RequireAuthorization().ConSesion().MapRecargosEndpoints();
app.MapGroup("/api/v1/informes").RequireAuthorization().ConSesion().Requiere(AsiserApp.Shared.Auth.Permiso.DescargarInformes).MapInformesEndpoints();
app.MapGroup("/api/v1/recargos-completos").RequireAuthorization().ConSesion().Requiere(AsiserApp.Shared.Auth.Permiso.VerRecargosCompletos).MapRecargosCompletosEndpoints();

app.Run();

// Detrás del túnel de Cloudflare todas las peticiones llegan desde este mismo PC; la IP real del celular viene en
// CF-Connecting-IP. Solo se confía en ese encabezado si la conexión es local, para que nadie lo falsifique desde fuera.
static string IpCliente(HttpContext http)
{
    var remota = http.Connection.RemoteIpAddress;
    if (remota is not null && System.Net.IPAddress.IsLoopback(remota)
        && http.Request.Headers.TryGetValue("CF-Connecting-IP", out var real) && !string.IsNullOrWhiteSpace(real))
        return real.ToString();
    return remota?.ToString() ?? "desconocida";
}
