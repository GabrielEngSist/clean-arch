using HorasExperiencia.Domain.Texto;

namespace HorasExperiencia.Domain.Calculo;

public static class PeriodicidadeParser
{
    public static PeriodicidadeHorasExtras? Interpretar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        return Normalizador.SemAcentos(valor) switch
        {
            "dia" or "diario" or "diaria" or "day" or "daily" => PeriodicidadeHorasExtras.Dia,
            "semana" or "semanal" or "week" or "weekly" => PeriodicidadeHorasExtras.Semana,
            "mes" or "mensal" or "month" or "monthly" => PeriodicidadeHorasExtras.Mes,
            _ => null
        };
    }
}
