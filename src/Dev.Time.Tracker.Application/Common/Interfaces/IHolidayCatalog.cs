using Dev.Time.Tracker.Domain.Calendar;
using Dev.Time.Tracker.Domain.Location;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public sealed record HolidayQueryResult(
    IReadOnlyList<Holiday> Holidays,
    IReadOnlyList<string> Warnings,
    bool NationalHolidaysCovered,
    bool StateHolidaysCovered,
    bool MunicipalHolidaysCovered);

public interface IHolidayCatalog
{
    Task<HolidayQueryResult> QueryAsync(
        Workplace? workplace,
        DateOnly start,
        DateOnly end,
        bool includeOptionalHolidays,
        IReadOnlyList<Holiday> extras,
        CancellationToken cancellationToken);
}
