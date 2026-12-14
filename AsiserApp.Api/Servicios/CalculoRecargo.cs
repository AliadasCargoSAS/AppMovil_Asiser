using AsiserApp.Shared.Servicios;

namespace AsiserApp.Api.Servicios;

// Reglas de recargo de Aliadas Cargo. Los valores iniciales están en appsettings (sección Recargos);
// después Control los cambia desde la app y quedan en la tabla Ajustes (ver ReglasRecargos).
public class RecargosOptions
{
    public const string Seccion = "Recargos";

    // Hora local de Colombia (UTC-5, sin horario de verano).
    public int DesfaseUtcHoras { get; set; } = -5;

    // Horas extra de lunes a sábado: 4:00 a 7:00 am y 5:00 a 10:59 pm.
    public TimeOnly InicioExtraManana { get; set; } = new(4, 0);
    public TimeOnly FinExtraManana { get; set; } = new(7, 0);
    public TimeOnly InicioExtraTarde { get; set; } = new(17, 0);
    public TimeOnly FinExtraTarde { get; set; } = new(23, 0);

    // Nocturno: si el servicio trabaja después de las 11:00 pm (hasta las 4:00 am, donde vuelve a ser hora extra).
    public TimeOnly InicioNocturno { get; set; } = new(23, 0);
    public TimeOnly FinNocturno { get; set; } = new(4, 0);

    // Nocturno, dominical y festivo pagan un valor fijo por servicio, sin importar cuánto dure.
    public decimal ValorNocturno { get; set; } = 63000;
    public decimal ValorDominical { get; set; } = 63000;
    public decimal ValorFestivo { get; set; } = 63000;

    // Hora extra (regla de nómina): hora ordinaria = salario ÷ horas al mes; valor hora extra = hora ordinaria + porcentaje.
    // Ej.: salario 1.750.905 ÷ 210 = 8.338; 25 % = 2.084; hora extra diurna = 8.338 + 2.084 = 10.422.
    // 210 horas = jornada de 42 horas semanales vigente desde julio de 2026.
    public decimal HorasMes { get; set; } = 210;
    public decimal PorcentajeHoraExtra { get; set; } = 25;
}

// ValorFijo: nocturno, dominical y festivo pagan lo mismo a todos. La hora extra depende del salario de cada auxiliar.
public record ResultadoRecargo(ClaseRecargo Clase, decimal Horas, decimal? ValorFijo, decimal HorasMes, decimal Porcentaje)
{
    // Sin salario registrado no se puede calcular la hora extra. Se paga la hora ordinaria más el porcentaje.
    public decimal? ValorPara(decimal? salario) =>
        ValorFijo ?? (salario is { } s && HorasMes > 0 ? Math.Round(s / HorasMes * (1 + Porcentaje / 100m) * Horas, 0) : null);
}

// Horas que trabajó una persona en un servicio, separadas como las pide nómina.
// ExtraDiurnas: dentro de los horarios de hora extra (mañana y tarde). Nocturnas: dentro del horario nocturno.
public record DesgloseHoras(decimal Laboradas, decimal ExtraDiurnas, decimal Nocturnas);

// Un servicio genera un solo recargo, con esta prioridad:
// festivo, luego dominical, y si no, el de mayor valor entre nocturno y horas extra.
// Para comparar nocturno contra hora extra se usa el salario más alto del servicio, lo que favorece al auxiliar.
public class CalculoRecargo(AsiserApp.Api.Recargos.ReglasRecargos reglas)
{
    public ResultadoRecargo? Calcular(DateTimeOffset inicio, DateTimeOffset fin, decimal? salarioMayor = null)
    {
        if (fin <= inicio) return null;
        // Una sola lectura: si Control cambia las reglas en medio del cálculo, se usa una versión completa.
        var opciones = reglas.Actual;

        var desfase = TimeSpan.FromHours(opciones.DesfaseUtcHoras);
        var desde = inicio.ToOffset(desfase);
        var hasta = fin.ToOffset(desfase);

        int festivo = 0, domingo = 0, nocturno = 0, extra = 0;
        // Se recorre por minutos: los servicios duran horas, así que el costo es mínimo y el corte por día es exacto.
        for (var t = desde; t < hasta; t = t.AddMinutes(1))
        {
            var fecha = DateOnly.FromDateTime(t.DateTime);
            var hora = TimeOnly.FromDateTime(t.DateTime);

            if (FestivosColombia.Es(fecha)) festivo++;
            else if (fecha.DayOfWeek == DayOfWeek.Sunday) domingo++;
            else if (EnRango(hora, opciones.InicioNocturno, opciones.FinNocturno)) nocturno++;
            else if (EnRango(hora, opciones.InicioExtraManana, opciones.FinExtraManana)
                     || EnRango(hora, opciones.InicioExtraTarde, opciones.FinExtraTarde)) extra++;
        }

        if (festivo > 0) return Fijo(ClaseRecargo.Festivo, festivo, opciones.ValorFestivo, opciones);
        if (domingo > 0) return Fijo(ClaseRecargo.Dominical, domingo, opciones.ValorDominical, opciones);

        var horaExtra = new ResultadoRecargo(ClaseRecargo.HoraExtra, Horas(extra), null, opciones.HorasMes, opciones.PorcentajeHoraExtra);
        if (nocturno > 0 && (extra == 0 || opciones.ValorNocturno >= (horaExtra.ValorPara(salarioMayor) ?? 0)))
            return Fijo(ClaseRecargo.Nocturno, nocturno, opciones.ValorNocturno, opciones);
        return extra > 0 ? horaExtra : null;
    }

    // Cuenta minuto a minuto, en hora de Colombia, con los horarios vigentes.
    public DesgloseHoras Desglosar(DateTimeOffset inicio, DateTimeOffset fin)
    {
        if (fin <= inicio) return new(0, 0, 0);
        var opciones = reglas.Actual;
        var desfase = TimeSpan.FromHours(opciones.DesfaseUtcHoras);
        var hasta = fin.ToOffset(desfase);

        int total = 0, diurnas = 0, nocturnas = 0;
        for (var t = inicio.ToOffset(desfase); t < hasta; t = t.AddMinutes(1))
        {
            total++;
            var hora = TimeOnly.FromDateTime(t.DateTime);
            if (EnRango(hora, opciones.InicioNocturno, opciones.FinNocturno)) nocturnas++;
            else if (EnRango(hora, opciones.InicioExtraManana, opciones.FinExtraManana)
                     || EnRango(hora, opciones.InicioExtraTarde, opciones.FinExtraTarde)) diurnas++;
        }
        return new(Horas(total), Horas(diurnas), Horas(nocturnas));
    }

    // Valor de la hora ordinaria y de la hora extra diurna de un salario, con las reglas vigentes.
    public (decimal Ordinaria, decimal ExtraDiurna)? ValorHora(decimal? salario)
    {
        var o = reglas.Actual;
        if (salario is not { } s || o.HorasMes <= 0) return null;
        var ordinaria = s / o.HorasMes;
        return (Math.Round(ordinaria, 0), Math.Round(ordinaria * (1 + o.PorcentajeHoraExtra / 100m), 0));
    }

    private static ResultadoRecargo Fijo(ClaseRecargo clase, int minutos, decimal valor, RecargosOptions opciones) =>
        new(clase, Horas(minutos), valor, opciones.HorasMes, opciones.PorcentajeHoraExtra);

    private static decimal Horas(int minutos) => Math.Round(minutos / 60m, 2);

    private static bool EnRango(TimeOnly hora, TimeOnly inicio, TimeOnly fin) =>
        inicio <= fin ? hora >= inicio && hora < fin : hora >= inicio || hora < fin;
}

// Festivos de Colombia: fijos, trasladables al lunes (Ley Emiliani) y los que dependen de la Pascua.
public static class FestivosColombia
{
    private static readonly Dictionary<int, HashSet<DateOnly>> Cache = [];

    public static bool Es(DateOnly fecha)
    {
        lock (Cache)
        {
            if (!Cache.TryGetValue(fecha.Year, out var dias))
                Cache[fecha.Year] = dias = Calcular(fecha.Year);
            return dias.Contains(fecha);
        }
    }

    public static HashSet<DateOnly> Calcular(int anio)
    {
        var pascua = Pascua(anio);
        return
        [
            new(anio, 1, 1), new(anio, 5, 1), new(anio, 7, 20), new(anio, 8, 7), new(anio, 12, 8), new(anio, 12, 25),
            Lunes(new(anio, 1, 6)), Lunes(new(anio, 3, 19)), Lunes(new(anio, 6, 29)), Lunes(new(anio, 8, 15)),
            Lunes(new(anio, 10, 12)), Lunes(new(anio, 11, 1)), Lunes(new(anio, 11, 11)),
            pascua.AddDays(-3), pascua.AddDays(-2), // Jueves y Viernes Santo
            pascua.AddDays(43), pascua.AddDays(64), pascua.AddDays(71) // Ascensión, Corpus Christi, Sagrado Corazón
        ];
    }

    private static DateOnly Lunes(DateOnly fecha) =>
        fecha.AddDays(((int)DayOfWeek.Monday - (int)fecha.DayOfWeek + 7) % 7);

    // Algoritmo de Meeus/Jones/Butcher para el domingo de Pascua.
    private static DateOnly Pascua(int anio)
    {
        int a = anio % 19, b = anio / 100, c = anio % 100, d = b / 4, e = b % 4;
        int f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
        int mes = (h + l - 7 * m + 114) / 31, dia = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(anio, mes, dia);
    }
}
