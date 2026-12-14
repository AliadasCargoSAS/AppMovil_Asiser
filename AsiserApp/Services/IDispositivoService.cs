using AsiserApp.Shared.Servicios;
using Microsoft.Extensions.Logging;

namespace AsiserApp.Services;

public interface IDispositivoService
{
    Task<Resultado<Ubicacion>> ObtenerUbicacionAsync();

    /// <summary>Toma o elige una foto. Devuelve null si la persona cancela.</summary>
    Task<byte[]?> ObtenerFotoAsync();

    Task AbrirMapaAsync(Ubicacion ubicacion, string nombre);
}

public class DispositivoService(ILogger<DispositivoService> logger) : IDispositivoService
{
    private static readonly TimeSpan EsperaGps = TimeSpan.FromSeconds(15);

    public async Task<Resultado<Ubicacion>> ObtenerUbicacionAsync()
    {
        // El GPS puede tardar varios segundos: el loader evita que toquen el botón otra vez mientras tanto.
        using var _ = EstadoCarga.Actual.Iniciar("Obteniendo tu ubicación…");
        try
        {
            if (await Permissions.RequestAsync<Permissions.LocationWhenInUse>() != PermissionStatus.Granted)
                return Resultado<Ubicacion>.Falla("Autoriza el acceso a la ubicación para continuar.");

            var posicion = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Medium, EsperaGps))
                ?? await Geolocation.Default.GetLastKnownLocationAsync();

            if (posicion is null)
                return Resultado<Ubicacion>.Falla("No pudimos obtener tu ubicación. Activa el GPS e intenta de nuevo.");

            if (posicion.IsFromMockProvider)
                return Resultado<Ubicacion>.Falla("Este celular está usando una ubicación simulada. Desactívala para continuar.");

            return Resultado<Ubicacion>.Ok(new Ubicacion(posicion.Latitude, posicion.Longitude));
        }
        catch (Exception ex) when (ex is FeatureNotEnabledException or FeatureNotSupportedException or PermissionException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "No se pudo leer la ubicación");
#if DEBUG && WINDOWS
            // Solo al desarrollar en un PC sin GPS: en los celulares la ubicación siempre es real.
            return Resultado<Ubicacion>.Ok(new Ubicacion(4.6097, -74.0817));
#else
            return Resultado<Ubicacion>.Falla("Activa el GPS del celular e intenta de nuevo.");
#endif
        }
    }

    public async Task<byte[]?> ObtenerFotoAsync()
    {
#if WINDOWS
        var foto = await MediaPicker.Default.PickPhotoAsync();
#else
        if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
            return null;

        var foto = await MediaPicker.Default.CapturePhotoAsync();
#endif
        if (foto is null)
            return null;

        await using var origen = await foto.OpenReadAsync();
        using var memoria = new MemoryStream();
        await origen.CopyToAsync(memoria);
        return memoria.ToArray();
    }

    public Task AbrirMapaAsync(Ubicacion ubicacion, string nombre) =>
        Map.Default.OpenAsync(ubicacion.Latitud, ubicacion.Longitud, new MapLaunchOptions { Name = nombre });
}
