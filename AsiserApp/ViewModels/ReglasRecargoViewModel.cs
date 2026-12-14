using System.Globalization;
using AsiserApp.Services;
using AsiserApp.Shared.Recargos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Control actualiza los valores y los horarios con los que se calcula el recargo de cada servicio.
public partial class ReglasRecargoViewModel(IServiciosApi api, INavigationService navegacion, IDialogService dialogos) : BaseViewModel
{
    private ReglasRecargo? _actuales;

    [ObservableProperty] private string valorNocturno = string.Empty;
    [ObservableProperty] private string valorDominical = string.Empty;
    [ObservableProperty] private string valorFestivo = string.Empty;
    [ObservableProperty] private string porcentajeHoraExtra = string.Empty;
    [ObservableProperty] private string horasMes = string.Empty;

    [ObservableProperty] private TimeSpan inicioNocturno;
    [ObservableProperty] private TimeSpan finNocturno;
    [ObservableProperty] private TimeSpan inicioExtraManana;
    [ObservableProperty] private TimeSpan finExtraManana;
    [ObservableProperty] private TimeSpan inicioExtraTarde;
    [ObservableProperty] private TimeSpan finExtraTarde;

    [ObservableProperty] private string? ultimaActualizacion;
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool cargado;

    [RelayCommand]
    private async Task CargarAsync()
    {
        Error = null;
        var resultado = await api.ObtenerReglasRecargoAsync();
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        Mostrar(resultado.Valor!);
        Cargado = true;
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (_actuales is null) return;
        Error = null;

        if (Numero(ValorNocturno) is not { } nocturno || Numero(ValorDominical) is not { } dominical || Numero(ValorFestivo) is not { } festivo)
        {
            Error = "Escribe los valores de nocturno, dominical y festivo, sin puntos.";
            return;
        }
        if (Numero(PorcentajeHoraExtra) is not { } porcentaje || Numero(HorasMes) is not { } horas)
        {
            Error = "Escribe el porcentaje de hora extra y las horas al mes.";
            return;
        }

        var reglas = new ReglasRecargo(
            Hora(InicioExtraManana), Hora(FinExtraManana), Hora(InicioExtraTarde), Hora(FinExtraTarde),
            Hora(InicioNocturno), Hora(FinNocturno), nocturno, dominical, festivo, horas, porcentaje);
        if (ReglasRecargoLimites.Validar(reglas) is { } invalido)
        {
            Error = invalido;
            return;
        }

        if (!await dialogos.ConfirmarAsync("Guardar reglas",
                "Las nuevas reglas aplican a los servicios que se cierren o aprueben desde ahora. Los ya aprobados no cambian.",
                "Guardar", "Volver"))
            return;

        var resultado = await api.GuardarReglasRecargoAsync(reglas);
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        Mostrar(resultado.Valor!);
        await dialogos.MostrarErrorAsync("Reglas guardadas", "Los recargos se calcularán con los nuevos valores.");
    }

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();

    private void Mostrar(ReglasRecargo r)
    {
        _actuales = r;
        ValorNocturno = r.ValorNocturno.ToString("0", CultureInfo.InvariantCulture);
        ValorDominical = r.ValorDominical.ToString("0", CultureInfo.InvariantCulture);
        ValorFestivo = r.ValorFestivo.ToString("0", CultureInfo.InvariantCulture);
        PorcentajeHoraExtra = r.PorcentajeHoraExtra.ToString("0.##", CultureInfo.InvariantCulture);
        HorasMes = r.HorasMes.ToString("0.##", CultureInfo.InvariantCulture);
        InicioNocturno = r.InicioNocturno.ToTimeSpan();
        FinNocturno = r.FinNocturno.ToTimeSpan();
        InicioExtraManana = r.InicioExtraManana.ToTimeSpan();
        FinExtraManana = r.FinExtraManana.ToTimeSpan();
        InicioExtraTarde = r.InicioExtraTarde.ToTimeSpan();
        FinExtraTarde = r.FinExtraTarde.ToTimeSpan();
        UltimaActualizacion = r.ActualizadoEn is { } cuando
            ? $"Última actualización: {r.ActualizadoPor ?? "—"}, {cuando.ToLocalTime():d MMM yyyy, h:mm tt}."
            : "Son los valores iniciales de la app; nadie los ha cambiado todavía.";
    }

    // Acepta "63.000", "63000" o "$63.000"; el porcentaje admite decimales con coma o punto.
    private static decimal? Numero(string texto)
    {
        var limpio = texto.Replace("$", "").Replace(" ", "").Trim();
        if (limpio.Count(c => c == '.') > 1 || (limpio.Contains('.') && limpio.Split('.')[^1].Length == 3))
            limpio = limpio.Replace(".", "");
        limpio = limpio.Replace(",", ".");
        return decimal.TryParse(limpio, NumberStyles.Number, CultureInfo.InvariantCulture, out var valor) ? valor : null;
    }

    private static TimeOnly Hora(TimeSpan t) => new(t.Hours, t.Minutes);
}
