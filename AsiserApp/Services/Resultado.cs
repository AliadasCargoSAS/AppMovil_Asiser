namespace AsiserApp.Services;

public sealed record Resultado<T>(T? Valor, string? Error)
{
    public bool Exito => Error is null;

    public static Resultado<T> Ok(T valor) => new(valor, null);
    public static Resultado<T> Falla(string error) => new(default, error);
}
