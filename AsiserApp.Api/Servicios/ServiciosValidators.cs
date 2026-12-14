using AsiserApp.Shared.Servicios;
using FluentValidation;

namespace AsiserApp.Api.Servicios;

public class CrearServicioValidator : AbstractValidator<CrearServicioRequest>
{
    public CrearServicioValidator()
    {
        RuleFor(x => x.ClienteId).GreaterThan(0).WithMessage("Selecciona el cliente.");
        RuleFor(x => x.CiudadId).GreaterThan(0).WithMessage("Selecciona la ciudad.");
        RuleFor(x => x.TipoDocumentoId).GreaterThan(0).WithMessage("Selecciona el tipo de documento.");
        RuleFor(x => x.OrdenServicio).Custom((valor, c) =>
        {
            if (ServicioReglas.ValidarOrdenServicio(valor) is { } error) c.AddFailure(error);
        });
        RuleFor(x => x).Custom((x, c) =>
        {
            if (ServicioReglas.ValidarHorario(x.InicioProgramado, x.FinProgramado) is { } error)
                c.AddFailure(nameof(x.FinProgramado), error);
        });
        RuleFor(x => x.AuxiliaresRequeridos).Custom((valor, c) =>
        {
            if (ServicioReglas.ValidarRequeridos(valor) is { } error) c.AddFailure(error);
        });
        RuleFor(x => x.AuxiliarIds).NotNull().Must(a => a is null || a.Count <= ServicioReglas.AuxiliaresMaximos);
        RuleFor(x => x.Ubicacion).Must(ServicioReglas.UbicacionValida).When(x => x.Ubicacion is not null)
            .WithMessage("No se recibió una ubicación válida.");
    }
}

public class ConfirmarServicioValidator : AbstractValidator<ConfirmarServicioRequest>
{
    public ConfirmarServicioValidator() =>
        RuleFor(x => x.Ubicacion).Must(ServicioReglas.UbicacionValida).WithMessage("No se recibió una ubicación válida.");
}

public class IniciarServicioValidator : AbstractValidator<IniciarServicioRequest>
{
    public IniciarServicioValidator() =>
        RuleFor(x => x.Ubicacion).Must(ServicioReglas.UbicacionValida).WithMessage("No se recibió una ubicación válida.");
}

public class ProgramacionValidator : AbstractValidator<ProgramacionRequest>
{
    public ProgramacionValidator()
    {
        RuleFor(x => x).Custom((x, c) =>
        {
            if (ServicioReglas.ValidarHorario(x.InicioProgramado, x.FinProgramado) is { } error)
                c.AddFailure(nameof(x.FinProgramado), error);
        });
        RuleFor(x => x.AuxiliaresRequeridos).Custom((valor, c) =>
        {
            if (ServicioReglas.ValidarRequeridos(valor) is { } error) c.AddFailure(error);
        });
        RuleFor(x => x.AuxiliarIds).NotNull().Must(a => a is null || a.Count <= ServicioReglas.AuxiliaresMaximos);
    }
}

public class CerrarServicioValidator : AbstractValidator<CerrarServicioRequest>
{
    public CerrarServicioValidator()
    {
        RuleFor(x => x.Actividades).Custom((valor, c) =>
        {
            if (ServicioReglas.ValidarTexto(valor, "las actividades desempeñadas") is { } error) c.AddFailure(error);
        });
        RuleFor(x => x.Comentarios).Custom((valor, c) =>
        {
            if (ServicioReglas.ValidarTexto(valor, "los comentarios") is { } error) c.AddFailure(error);
        });
        RuleFor(x => x.Ubicacion).Must(ServicioReglas.UbicacionValida).WithMessage("No se recibió una ubicación válida.");
    }
}

public class CorregirCierreValidator : AbstractValidator<CorregirCierreRequest>
{
    public CorregirCierreValidator()
    {
        RuleFor(x => x.Actividades).Custom((valor, c) =>
        {
            if (ServicioReglas.ValidarTexto(valor, "las actividades desempeñadas") is { } error) c.AddFailure(error);
        });
        RuleFor(x => x.Comentarios).Custom((valor, c) =>
        {
            if (ServicioReglas.ValidarTexto(valor, "los comentarios") is { } error) c.AddFailure(error);
        });
        RuleFor(x => x).Custom((x, c) =>
        {
            if (ServicioReglas.ValidarHorario(x.InicioReal, x.FinReal) is { } error)
                c.AddFailure(nameof(x.FinReal), error);
            else if (x.FinReal - x.InicioReal > TimeSpan.FromDays(3))
                c.AddFailure(nameof(x.FinReal), "Revisa las horas: el servicio no puede durar más de 3 días.");
        });
    }
}

public class ReabrirServicioValidator : AbstractValidator<ReabrirServicioRequest>
{
    public ReabrirServicioValidator() =>
        RuleFor(x => x.Motivo).NotEmpty().WithMessage("Escribe por qué se reabre.")
            .MaximumLength(ServicioReglas.MotivoMaxLongitud).WithMessage($"Máximo {ServicioReglas.MotivoMaxLongitud} caracteres.");
}

public class CancelarServicioValidator : AbstractValidator<CancelarServicioRequest>
{
    public CancelarServicioValidator() =>
        RuleFor(x => x.Motivo).NotEmpty().WithMessage("Escribe el motivo.")
            .MaximumLength(ServicioReglas.MotivoMaxLongitud).WithMessage($"Máximo {ServicioReglas.MotivoMaxLongitud} caracteres.");
}

public class FallidoValidator : AbstractValidator<FallidoRequest>
{
    public FallidoValidator()
    {
        RuleFor(x => x.Motivo).NotEmpty().WithMessage("Escribe por qué no se pudo hacer.")
            .MaximumLength(ServicioReglas.MotivoMaxLongitud).WithMessage($"Máximo {ServicioReglas.MotivoMaxLongitud} caracteres.");
        RuleFor(x => x.Ubicacion).Must(ServicioReglas.UbicacionValida).WithMessage("No se recibió una ubicación válida.");
    }
}

public class CrearClienteValidator : AbstractValidator<CrearClienteRequest>
{
    public CrearClienteValidator()
    {
        RuleFor(x => x.Nit).Custom((v, c) => { if (ServicioReglas.ValidarNit(v) is { } e) c.AddFailure(e); });
        RuleFor(x => x.Nombre).Custom((v, c) => { if (ServicioReglas.ValidarNombreCatalogo(v) is { } e) c.AddFailure(e); });
    }
}

public class ActualizarClienteValidator : AbstractValidator<ActualizarClienteRequest>
{
    public ActualizarClienteValidator()
    {
        RuleFor(x => x.Nit).Custom((v, c) => { if (ServicioReglas.ValidarNit(v) is { } e) c.AddFailure(e); });
        RuleFor(x => x.Nombre).Custom((v, c) => { if (ServicioReglas.ValidarNombreCatalogo(v) is { } e) c.AddFailure(e); });
    }
}

public class CrearSedeValidator : AbstractValidator<CrearSedeRequest>
{
    public CrearSedeValidator() =>
        RuleFor(x => x.Nombre).Custom((v, c) => { if (ServicioReglas.ValidarNombreCatalogo(v) is { } e) c.AddFailure(e); });
}
