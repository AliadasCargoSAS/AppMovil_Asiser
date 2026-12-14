namespace AsiserApp.Services;

// Guarda el último error que cerró la app para mostrarlo al abrirla de nuevo.
// Sirve para diagnosticar en celulares de prueba sin conectarlos al PC.
public static class RegistroFallas
{
    private static string Archivo => Path.Combine(FileSystem.AppDataDirectory, "ultimo_error.txt");

    public static void Iniciar()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Guardar(e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Guardar(e.Exception);
            e.SetObserved();
        };
    }

    public static void Guardar(Exception? ex)
    {
        if (ex is null) return;
        try
        {
            File.WriteAllText(Archivo, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\n{ex}");
        }
        catch
        {
            // Si ni siquiera se puede escribir el archivo, no hay nada más que hacer.
        }
    }

    /// <summary>Devuelve el último error guardado y lo borra, o null si no hay.</summary>
    public static string? TomarUltimo()
    {
        try
        {
            if (!File.Exists(Archivo)) return null;
            var texto = File.ReadAllText(Archivo);
            File.Delete(Archivo);
            return texto.Length > 1500 ? texto[..1500] : texto;
        }
        catch
        {
            return null;
        }
    }
}
