namespace AsiserApp.Api.Servicios;

// Guarda las fotos en disco con nombre generado; el nombre original del cliente nunca se usa como ruta.
public class FotosAlmacen(IConfiguration configuracion, IWebHostEnvironment entorno)
{
    private readonly string _carpeta = configuracion["Fotos:Carpeta"] ?? Path.Combine(entorno.ContentRootPath, "App_Data", "fotos");

    public async Task<string> GuardarAsync(byte[] contenido, string extension, CancellationToken ct)
    {
        Directory.CreateDirectory(_carpeta);
        var archivo = $"{Guid.NewGuid():N}{extension}";
        await File.WriteAllBytesAsync(Path.Combine(_carpeta, archivo), contenido, ct);
        return archivo;
    }

    public string Ruta(string archivo) => Path.Combine(_carpeta, archivo);

    public void Eliminar(string archivo) => File.Delete(Ruta(archivo));

    // El tipo se deduce de los primeros bytes, no de lo que declare el cliente.
    public static (string TipoContenido, string Extension)? DetectarImagen(ReadOnlySpan<byte> contenido)
    {
        if (contenido.StartsWith<byte>([0xFF, 0xD8, 0xFF])) return ("image/jpeg", ".jpg");
        if (contenido.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47])) return ("image/png", ".png");
        return null;
    }
}
