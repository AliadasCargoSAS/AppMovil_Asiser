using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Usuarios;
using FluentValidation;

namespace AsiserApp.Api.Usuarios;

public class CrearUsuarioValidator : AbstractValidator<CrearUsuarioRequest>
{
    public CrearUsuarioValidator()
    {
        RuleFor(x => x.Nombres).Custom((v, c) => { if (AuthReglas.ValidarNombres(v) is { } e) c.AddFailure(e); });
        RuleFor(x => x.Cedula).Custom((v, c) => { if (AuthReglas.ValidarCedula(v) is { } e) c.AddFailure(e); });
        RuleFor(x => x.Clave).Custom((v, c) => { if (AuthReglas.ValidarClave(v) is { } e) c.AddFailure(e); });
        RuleFor(x => x.Rol).IsInEnum().WithMessage("Selecciona un rol.");
        RuleFor(x => x).Custom((x, c) => DatosLaborales.Validar(x.Rol, x.FechaIngreso, x.Salario, x.SedeId, c));
        RuleFor(x => x.Area).MaximumLength(UsuarioReglas.TextoCortoMaxLongitud);
        RuleFor(x => x.Cargo).MaximumLength(UsuarioReglas.TextoCortoMaxLongitud);
        RuleFor(x => x.Ciudad).MaximumLength(UsuarioReglas.TextoCortoMaxLongitud);
    }
}

public class ActualizarUsuarioValidator : AbstractValidator<ActualizarUsuarioRequest>
{
    public ActualizarUsuarioValidator()
    {
        RuleFor(x => x.Nombres).Custom((v, c) => { if (AuthReglas.ValidarNombres(v) is { } e) c.AddFailure(e); });
        RuleFor(x => x.Rol).IsInEnum().WithMessage("Selecciona un rol.");
        RuleFor(x => x.Clave!).Custom((v, c) => { if (AuthReglas.ValidarClave(v) is { } e) c.AddFailure(e); })
            .When(x => !string.IsNullOrEmpty(x.Clave));
        RuleFor(x => x).Custom((x, c) => DatosLaborales.Validar(x.Rol, x.FechaIngreso, x.Salario, x.SedeId, c));
        RuleFor(x => x.Area).MaximumLength(UsuarioReglas.TextoCortoMaxLongitud);
        RuleFor(x => x.Cargo).MaximumLength(UsuarioReglas.TextoCortoMaxLongitud);
        RuleFor(x => x.Ciudad).MaximumLength(UsuarioReglas.TextoCortoMaxLongitud);
        RuleFor(x => x.Cedula!).Custom((v, c) => { if (AuthReglas.ValidarCedula(v.Trim()) is { } e) c.AddFailure(e); })
            .When(x => !string.IsNullOrWhiteSpace(x.Cedula));
    }
}

// El operativo necesita sede. Fecha de ingreso y salario se validan si vienen; que sean obligatorios
// lo decide el endpoint, porque solo quien maneja la nómina los puede poner.
internal static class DatosLaborales
{
    public static void Validar<T>(Rol rol, DateOnly? ingreso, decimal? salario, int? sedeId, ValidationContext<T> c)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        if (ingreso is not null && UsuarioReglas.ValidarFechaIngreso(ingreso, hoy) is { } e1) c.AddFailure("FechaIngreso", e1);
        if (salario is not null && UsuarioReglas.ValidarSalario(salario) is { } e2) c.AddFailure("Salario", e2);
        if (rol == Rol.Operativo && UsuarioReglas.ValidarSede(sedeId) is { } e3) c.AddFailure("SedeId", e3);
    }
}
