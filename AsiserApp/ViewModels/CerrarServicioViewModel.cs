using System.Collections.ObjectModel;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Formulario por pasos con el que el auxiliar cierra el servicio; la ubicación se captura al confirmar.
public partial class CerrarServicioViewModel(
    IServiciosApi api,
    IDispositivoService dispositivo,
    INavigationService navegacion,
    IDialogService dialogos) : BaseViewModel, IQueryAttributable
{
    private const int UltimoPaso = 3;
    private static readonly string[] Titulos = ["Actividades", "Recargo", "Registro fotográfico", "Confirmar"];
    private static readonly string[] Descripciones =
    [
        "Cuenta qué se hizo durante el servicio.",
        "Indica si el servicio fue con recargo. La app calcula cuál le corresponde.",
        $"Agrega hasta {ServicioReglas.FotosMaximas} fotos como evidencia.",
        "Revisa el cierre antes de confirmar."
    ];

    private int _id;
    private bool _cargado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsPaso0), nameof(EsPaso1), nameof(EsPaso2), nameof(EsPaso3), nameof(PasoTitulo), nameof(PasoNombre), nameof(PasoDescripcion), nameof(TextoSiguiente), nameof(PuedeVolverPaso))]
    private int paso;

    [ObservableProperty] private string actividades = string.Empty;
    [ObservableProperty] private string comentarios = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RecargoTexto))]
    private bool generaRecargo;

    // Cálculo informativo: como si se cerrara en este momento.
    [ObservableProperty] private string? estimadoClase;
    [ObservableProperty] private string? estimadoValor;
    [ObservableProperty] private string? estimadoDetalle;
    [ObservableProperty] private bool tieneEstimado;


    [ObservableProperty] private string? errorActividades;
    [ObservableProperty] private string? errorComentarios;
    [ObservableProperty] private string? errorRecargo;
    [ObservableProperty] private string? errorFotos;
    [ObservableProperty] private string? error;
    [ObservableProperty] private string fotosTexto = "Aún no hay fotos.";
    [ObservableProperty] private bool puedeAgregarFoto = true;

    public ObservableCollection<FotoItem> Fotos { get; } = [];

    // Foto abierta en pantalla completa.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayFotoAmpliada))]
    private FotoItem? fotoAmpliada;

    public bool HayFotoAmpliada => FotoAmpliada is not null;

    [RelayCommand]
    private void AmpliarFoto(FotoItem foto) => FotoAmpliada = foto;

    [RelayCommand]
    private void CerrarFoto() => FotoAmpliada = null;

    public bool EsPaso0 => Paso == 0;
    public bool EsPaso1 => Paso == 1;
    public bool EsPaso2 => Paso == 2;
    public bool EsPaso3 => Paso == 3;
    public bool PuedeVolverPaso => Paso > 0;
    public string PasoTitulo => $"Paso {Paso + 1} de {Titulos.Length}";
    public string PasoNombre => Titulos[Paso];
    public string PasoDescripcion => Descripciones[Paso];
    public string RecargoTexto => GeneraRecargo ? "Con recargo, se calcula al cerrar" : "Sin recargo";
    public string TextoSiguiente => Paso == UltimoPaso ? "Cerrar servicio" : "Siguiente";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id))
            _id = Convert.ToInt32(id);
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        if (_cargado) return;

        var servicio = await api.ObtenerAsync(_id);
        if (!servicio.Exito)
        {
            Error = servicio.Error;
            return;
        }

        _cargado = true;
        var s = servicio.Valor!;

        // Servicio reabierto: se parte de lo que ya se había registrado para corregirlo.
        if (!string.IsNullOrEmpty(s.Actividades)) Actividades = s.Actividades;
        if (!string.IsNullOrEmpty(s.Comentarios)) Comentarios = s.Comentarios;
        if (s.GeneraRecargo is { } recargo) GeneraRecargo = recargo;

        // Las fotos subidas en un intento anterior siguen contando.
        foreach (var foto in s.Fotos)
        {
            var descarga = await api.DescargarFotoAsync(_id, foto);
            if (descarga.Exito)
                Fotos.Add(new FotoItem(descarga.Valor!, Fotos.Count, foto));
        }
        ActualizarFotos();
    }

    [RelayCommand]
    private async Task AgregarFotoAsync()
    {
        ErrorFotos = null;
        if (!PuedeAgregarFoto)
        {
            ErrorFotos = $"Solo se permiten {ServicioReglas.FotosMaximas} fotos.";
            return;
        }
        var contenido = await dispositivo.ObtenerFotoAsync();
        if (contenido is null) return;

        var resultado = await api.SubirFotoAsync(_id, contenido);
        if (!resultado.Exito)
        {
            ErrorFotos = resultado.Error;
            return;
        }

        Fotos.Add(new FotoItem(contenido, Fotos.Count, resultado.Valor));
        ActualizarFotos();
    }

    [RelayCommand]
    private async Task QuitarFotoAsync(FotoItem foto)
    {
        if (foto.Id is not { } fotoId) return;
        if (!await dialogos.ConfirmarAsync("Quitar foto", "¿Quitar esta foto del registro fotográfico?", "Quitar", "Cancelar"))
            return;

        ErrorFotos = null;
        var resultado = await api.EliminarFotoAsync(_id, fotoId);
        if (!resultado.Exito)
        {
            ErrorFotos = resultado.Error;
            return;
        }

        // Se vuelven a numerar para que queden en las dos columnas.
        var restantes = Fotos.Where(f => f != foto).ToList();
        Fotos.Clear();
        foreach (var f in restantes)
            Fotos.Add(f with { Indice = Fotos.Count });
        ActualizarFotos();
    }

    private void ActualizarFotos()
    {
        FotosTexto = Fotos.Count == 0 ? $"Aún no hay fotos. Puedes subir hasta {ServicioReglas.FotosMaximas}."
            : $"{Fotos.Count} de {ServicioReglas.FotosMaximas} fotos cargadas.";
        PuedeAgregarFoto = Fotos.Count < ServicioReglas.FotosMaximas;
    }

    partial void OnPasoChanged(int value)
    {
        if (value == 1) _ = EstimarRecargoAsync();
    }

    partial void OnGeneraRecargoChanged(bool value)
    {
        if (value) _ = EstimarRecargoAsync();
        else TieneEstimado = false;
    }

    // Solo informativo: el valor definitivo se calcula al cerrar y coordinación lo revisa al aprobar.
    private async Task EstimarRecargoAsync()
    {
        if (!GeneraRecargo) return;
        var resultado = await api.EstimarRecargoAsync(_id);
        if (!resultado.Exito || !GeneraRecargo)
        {
            TieneEstimado = false;
            return;
        }

        var e = resultado.Valor!;
        var desde = e.Desde.ToLocalTime();
        var hasta = e.Hasta.ToLocalTime();
        var horario = desde.Date == hasta.Date ? $"{desde:h:mm tt} a {hasta:h:mm tt}" : $"{desde:ddd d, h:mm tt} a {hasta:ddd d, h:mm tt}";

        if (e.Clase is not { } clase)
        {
            EstimadoClase = "Por ahora no aplica recargo";
            EstimadoValor = Moneda.Texto(0);
            EstimadoDetalle = $"De {horario} no hay horas extra, nocturno, domingo ni festivo.";
        }
        else
        {
            EstimadoClase = clase == ClaseRecargo.HoraExtra ? $"{clase.Nombre()} · {e.Horas:0.##} h" : clase.Nombre();
            EstimadoValor = e.Valor is { } v ? Moneda.Texto(v) : "—";
            EstimadoDetalle = clase switch
            {
                ClaseRecargo.HoraExtra when e.Valor is null => $"De {horario}. El valor depende del salario de cada auxiliar.",
                ClaseRecargo.HoraExtra => $"De {horario}. {e.Horas:0.##} h extra según el valor de tu hora.",
                _ => $"De {horario}. Valor fijo por servicio, sin importar cuánto dure."
            };
        }
        TieneEstimado = true;
    }

    [RelayCommand]
    private Task VolverAsync()
    {
        if (Paso > 0)
        {
            Paso--;
            return Task.CompletedTask;
        }

        return navegacion.VolverAsync();
    }

    [RelayCommand]
    private async Task SiguienteAsync()
    {
        if (!ValidarPaso()) return;

        if (Paso < UltimoPaso)
        {
            Paso++;
            return;
        }

        await CerrarAsync();
    }

    private bool ValidarPaso()
    {
        switch (Paso)
        {
            case 0:
                ErrorActividades = ServicioReglas.ValidarTexto(Actividades, "las actividades desempeñadas");
                ErrorComentarios = ServicioReglas.ValidarTexto(Comentarios, "los comentarios");
                return ErrorActividades is null && ErrorComentarios is null;
            case 2:
                ErrorFotos = Fotos.Count == 0 ? "Agrega al menos una foto." : null;
                return ErrorFotos is null;
            default:
                return true;
        }
    }

    private async Task CerrarAsync()
    {
        Error = null;
        var ubicacion = await dispositivo.ObtenerUbicacionAsync();
        if (!ubicacion.Exito)
        {
            Error = ubicacion.Error;
            return;
        }

        var resultado = await api.CerrarAsync(_id, new CerrarServicioRequest(
            Actividades.Trim(), Comentarios.Trim(), GeneraRecargo, ubicacion.Valor!));

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await navegacion.VolverAsync();
    }
}
