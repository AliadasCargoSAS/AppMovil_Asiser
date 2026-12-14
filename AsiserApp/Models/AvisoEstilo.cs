using Microsoft.Maui.Controls.Shapes;

namespace AsiserApp.Models;

// Ícono y colores de un aviso según de qué se trata, para distinguirlos de un vistazo.
public sealed record AvisoEstilo(string Icono, string Color, string Fondo)
{
    public static AvisoEstilo De(string titulo)
    {
        var t = titulo.ToLowerInvariant();
        if (t.Contains("aprobado")) return new("IconoCheck", "SuccessText", "SuccessSoft");
        if (t.Contains("cancel") || t.Contains("fallido") || t.Contains("retiraron")) return new("IconoAlerta", "Error", "ErrorSoft");
        if (t.Contains("por aprobar")) return new("IconoReloj", "WarningText", "WarningSoft");
        if (t.Contains("programado") || t.Contains("program")) return new("IconoCalendario", "PrimaryDark", "PrimarySoft");
        if (t.Contains("registrado")) return new("IconoRegistro", "PrimaryDark", "PrimarySoft");
        return new("IconoCampana", "PrimaryDark", "PrimarySoft");
    }

    public Geometry Geometria => (Geometry)Application.Current!.Resources[Icono];
    public Color ColorIcono => (Color)Application.Current!.Resources[Color];
    public Color ColorFondo => (Color)Application.Current!.Resources[Fondo];
    public Brush BrochaIcono => new SolidColorBrush(ColorIcono);

    // "hace 5 min", "ayer 3:20 p. m.", "12 nov, 9:00 a. m."
    public static string Cuando(DateTimeOffset fecha)
    {
        var local = fecha.ToLocalTime();
        var pasado = DateTimeOffset.Now - local;
        if (pasado < TimeSpan.FromMinutes(1)) return "Ahora";
        if (pasado < TimeSpan.FromHours(1)) return $"Hace {(int)pasado.TotalMinutes} min";
        if (local.Date == DateTime.Today) return $"Hoy, {local:h:mm tt}";
        if (local.Date == DateTime.Today.AddDays(-1)) return $"Ayer, {local:h:mm tt}";
        return $"{local:d MMM, h:mm tt}";
    }
}
