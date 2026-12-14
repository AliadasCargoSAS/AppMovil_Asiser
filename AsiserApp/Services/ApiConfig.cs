namespace AsiserApp.Services;

/// <summary>
/// Dirección de la API por entorno. En Debug apunta a la API local; en Release, al servidor de la empresa.
/// </summary>
public static class ApiConfig
{
    // Si el APK se compiló con -p:ApiUrl=..., esa dirección manda sobre las de abajo.
    private static readonly Uri? Compilada = typeof(ApiConfig).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
        .OfType<System.Reflection.AssemblyMetadataAttribute>()
        .Where(a => a.Key == "ApiUrl" && Uri.IsWellFormedUriString(a.Value, UriKind.Absolute))
        .Select(a => new Uri(a.Value!))
        .FirstOrDefault();

    public static Uri BaseUrl => Compilada ?? PorEntorno;

#if DEBUG
    // El emulador de Android llega al localhost del PC por 10.0.2.2.
    // En un celular físico, cambia esto por la IP del PC en la red (ej. http://192.168.1.50:5054/).
    private static Uri PorEntorno { get; } = DeviceInfo.Platform == DevicePlatform.Android
        ? new Uri("http://10.0.2.2:5054/")
        : new Uri("http://localhost:5054/");
#else
    // Servidor de producción (VPS de Hostinger, Nginx + Let's Encrypt).
    private static Uri PorEntorno { get; } = new Uri("https://aliadasasiser.tech/");
#endif

    public static TimeSpan Timeout { get; } = TimeSpan.FromSeconds(20);
}
