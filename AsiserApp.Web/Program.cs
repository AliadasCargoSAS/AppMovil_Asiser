using System.Globalization;
using AsiserApp.Web;
using AsiserApp.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Fechas, números y moneda como en Colombia.
var colombia = new CultureInfo("es-CO");
CultureInfo.DefaultThreadCurrentCulture = colombia;
CultureInfo.DefaultThreadCurrentUICulture = colombia;

// En el servidor la web y la API comparten dominio (https://aliadasasiser.tech/api/...).
// En desarrollo, wwwroot/appsettings.Development.json apunta a la API local.
var api = builder.Configuration["ApiUrl"] is { Length: > 0 } url ? url : builder.HostEnvironment.BaseAddress;

builder.Services.AddScoped<Sesion>();
builder.Services.AddScoped(sp => new HttpClient(new TokenHandler(sp.GetRequiredService<Sesion>()) { InnerHandler = new HttpClientHandler() })
{
    BaseAddress = new Uri(api),
    Timeout = TimeSpan.FromSeconds(30)
});
builder.Services.AddScoped<ApiCliente>();

var host = builder.Build();
await host.Services.GetRequiredService<Sesion>().CargarAsync();
await host.RunAsync();
