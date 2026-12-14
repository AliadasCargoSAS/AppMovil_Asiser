namespace AsiserApp.Shared.Auth;

/// <summary>
/// Reglas de validación compartidas entre la app y la API para que ambas validen igual.
/// </summary>
public static class AuthReglas
{
    public const int CedulaMinLongitud = 6;
    public const int CedulaMaxLongitud = 10;
    public const int ClaveMinLongitud = 6;
    public const int ClaveMaxLongitud = 64;
    public const int NombresMinLongitud = 3;
    public const int NombresMaxLongitud = 100;

    // Personal cargado sin cédula: queda inactivo hasta que el administrador ponga la real.
    public const string PrefijoCedulaProvisional = "99000";

    public static bool EsCedulaProvisional(string? cedula) => cedula?.StartsWith(PrefijoCedulaProvisional, StringComparison.Ordinal) == true;

    public static string? ValidarCedula(string? cedula)
    {
        if (string.IsNullOrWhiteSpace(cedula))
            return "Ingresa tu número de cédula.";
        if (!cedula.All(char.IsAsciiDigit))
            return "La cédula solo debe tener números.";
        if (cedula.Length is < CedulaMinLongitud or > CedulaMaxLongitud)
            return $"La cédula debe tener entre {CedulaMinLongitud} y {CedulaMaxLongitud} dígitos.";
        return null;
    }

    public static string? ValidarClave(string? clave)
    {
        if (string.IsNullOrEmpty(clave))
            return "Ingresa tu clave.";
        if (clave.Length is < ClaveMinLongitud or > ClaveMaxLongitud)
            return $"La clave debe tener entre {ClaveMinLongitud} y {ClaveMaxLongitud} caracteres.";
        return null;
    }

    public static string? ValidarNombres(string? nombres)
    {
        var limpio = nombres?.Trim();
        if (string.IsNullOrEmpty(limpio))
            return "Ingresa tus nombres.";
        if (limpio.Length is < NombresMinLongitud or > NombresMaxLongitud)
            return $"Los nombres deben tener entre {NombresMinLongitud} y {NombresMaxLongitud} caracteres.";
        return null;
    }
}
