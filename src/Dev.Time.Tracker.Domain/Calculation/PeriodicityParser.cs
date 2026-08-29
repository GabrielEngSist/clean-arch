using Dev.Time.Tracker.Domain.Text;

namespace Dev.Time.Tracker.Domain.Calculation;

public static class PeriodicityParser
{
    public static OvertimePeriodicity? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Normalizer.RemoveAccents(value) switch
        {
            "dia" or "diario" or "diaria" or "day" or "daily" => OvertimePeriodicity.Day,
            "semana" or "semanal" or "week" or "weekly" => OvertimePeriodicity.Week,
            "mes" or "mensal" or "month" or "monthly" => OvertimePeriodicity.Month,
            _ => null
        };
    }
}
