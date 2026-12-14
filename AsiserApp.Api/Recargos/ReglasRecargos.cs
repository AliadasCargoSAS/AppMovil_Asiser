using System.Text.Json;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Api.Servicios;
using AsiserApp.Shared.Recargos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AsiserApp.Api.Recargos;

// Reglas de recargo vigentes en memoria. Arrancan con appsettings (sección Recargos) y, si Control ya las cambió,
// con lo guardado en la tabla Ajustes. Al guardar se reemplazan para todas las peticiones siguientes.
public sealed class ReglasRecargos(IOptions<RecargosOptions> inicial)
{
    public const string Clave = "Recargos";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private volatile RecargosOptions _actual = inicial.Value;

    public RecargosOptions Actual => _actual;

    public async Task CargarAsync(AppDbContext db, CancellationToken ct = default)
    {
        var ajuste = await db.Set<Ajuste>().AsNoTracking().SingleOrDefaultAsync(a => a.Clave == Clave, ct);
        if (ajuste is not null && JsonSerializer.Deserialize<RecargosOptions>(ajuste.Valor, Json) is { } guardadas)
            _actual = guardadas;
    }

    public async Task<ReglasRecargo> ObtenerAsync(AppDbContext db, CancellationToken ct)
    {
        var ajuste = await db.Set<Ajuste>().AsNoTracking().SingleOrDefaultAsync(a => a.Clave == Clave, ct);
        var quien = ajuste?.ActualizadoPorId is { } id
            ? await db.Usuarios.Where(u => u.Id == id).Select(u => u.Nombres).SingleOrDefaultAsync(ct)
            : null;
        return ADto(_actual, quien, ajuste?.ActualizadoEn);
    }

    public async Task GuardarAsync(AppDbContext db, ReglasRecargo reglas, int usuarioId, DateTimeOffset ahora, CancellationToken ct)
    {
        var nuevas = new RecargosOptions
        {
            DesfaseUtcHoras = _actual.DesfaseUtcHoras,
            InicioExtraManana = reglas.InicioExtraManana,
            FinExtraManana = reglas.FinExtraManana,
            InicioExtraTarde = reglas.InicioExtraTarde,
            FinExtraTarde = reglas.FinExtraTarde,
            InicioNocturno = reglas.InicioNocturno,
            FinNocturno = reglas.FinNocturno,
            ValorNocturno = Math.Round(reglas.ValorNocturno, 0),
            ValorDominical = Math.Round(reglas.ValorDominical, 0),
            ValorFestivo = Math.Round(reglas.ValorFestivo, 0),
            HorasMes = reglas.HorasMes,
            PorcentajeHoraExtra = reglas.PorcentajeHoraExtra
        };

        var ajuste = await db.Set<Ajuste>().SingleOrDefaultAsync(a => a.Clave == Clave, ct);
        if (ajuste is null)
        {
            ajuste = new Ajuste { Clave = Clave };
            db.Add(ajuste);
        }
        ajuste.Valor = JsonSerializer.Serialize(nuevas, Json);
        ajuste.ActualizadoPorId = usuarioId;
        ajuste.ActualizadoEn = ahora;
        await db.SaveChangesAsync(ct);

        _actual = nuevas;
    }

    private static ReglasRecargo ADto(RecargosOptions o, string? quien, DateTimeOffset? cuando) => new(
        o.InicioExtraManana, o.FinExtraManana, o.InicioExtraTarde, o.FinExtraTarde, o.InicioNocturno, o.FinNocturno,
        o.ValorNocturno, o.ValorDominical, o.ValorFestivo, o.HorasMes, o.PorcentajeHoraExtra, quien, cuando);
}
