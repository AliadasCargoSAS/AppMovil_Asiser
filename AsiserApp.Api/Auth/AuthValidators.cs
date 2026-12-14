using AsiserApp.Shared.Auth;
using FluentValidation;

namespace AsiserApp.Api.Auth;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Cedula).Custom((v, ctx) => Agregar(ctx, AuthReglas.ValidarCedula(v)));
        RuleFor(x => x.Clave).Custom((v, ctx) => Agregar(ctx, AuthReglas.ValidarClave(v)));
    }

    internal static void Agregar<T>(ValidationContext<T> ctx, string? error)
    {
        if (error is not null) ctx.AddFailure(error);
    }
}

public class RegistroRequestValidator : AbstractValidator<RegistroRequest>
{
    public RegistroRequestValidator()
    {
        RuleFor(x => x.Nombres).Custom((v, ctx) => LoginRequestValidator.Agregar(ctx, AuthReglas.ValidarNombres(v)));
        RuleFor(x => x.Cedula).Custom((v, ctx) => LoginRequestValidator.Agregar(ctx, AuthReglas.ValidarCedula(v)));
        RuleFor(x => x.Clave).Custom((v, ctx) => LoginRequestValidator.Agregar(ctx, AuthReglas.ValidarClave(v)));
    }
}
