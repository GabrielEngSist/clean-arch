using Dev.Time.Tracker.Application.CalculateHours;
using Dev.Time.Tracker.Contracts;
using Dev.Time.Tracker.Domain.Calculation;
using MediatR;

namespace Dev.Time.Tracker.Api;

public static class CalculationEndpoints
{
    public static WebApplication MapCalculationEndpoints(this WebApplication app)
    {
        app.MapGet("/api/health", () => Results.Ok(new { status = "ok", version = "2.0", runtime = ".NET 10", product = "Dev Tracker RPG" }));

        app.MapPost("/api/calculate-hours", CalculateAsync)
            .WithName("CalculateHours")
            .WithSummary("Calculates professional experience hours using a real calendar.");

        return app;
    }

    private static async Task<IResult> CalculateAsync(
        CalculateHoursRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = Map(request);
            var result = await sender.Send(query, cancellationToken);
            return Results.Ok(MapResponse(result));
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    public static CalculateHoursQuery Map(CalculateHoursRequest request) => new()
    {
        StartDate = request.StartDate,
        EndDate = request.EndDate,
        Location = request.Location,
        City = request.City,
        State = request.State,
        Country = request.Country,
        DailyHours = request.DailyHours,
        Weekdays = request.Weekdays,
        WeekdayList = request.WeekdayList,
        ProductivityPercent = request.ProductivityPercent,
        PrimaryActivityPercent = request.PrimaryActivityPercent,
        OvertimeHours = request.OvertimeHours,
        OvertimePeriodicity = request.OvertimePeriodicity,
        VacationDaysPerYear = request.VacationDaysPerYear,
        VacationPeriods = request.VacationPeriods?
            .Select(p => new PeriodInput { Start = p.Start, End = p.End, Reason = p.Reason })
            .ToList(),
        LeavePeriods = request.LeavePeriods?
            .Select(p => new PeriodInput { Start = p.Start, End = p.End, Reason = p.Reason })
            .ToList(),
        IncludeOptionalHolidays = request.IncludeOptionalHolidays,
        AdditionalHolidays = request.AdditionalHolidays?
            .Select(f => new HolidayInput { Date = f.Date, Name = f.Name })
            .ToList(),
        RankingN = request.RankingN,
        RankingP = request.RankingP,
        XpPerHour = request.XpPerHour
    };

    private static object MapResponse(CalculationResult result) => new
    {
        missingVariables = result.MissingVariables.Select(v => new
        {
            v.Name,
            v.Description,
            v.Impact,
            v.ParameterizedFormula
        }),
        warnings = result.Warnings,
        steps = result.Steps.Select(e => new
        {
            e.Number,
            e.Title,
            e.Description,
            e.Value,
            e.Unit,
            e.Details
        }),
        byYear = result.ByYear,
        holidays = result.Holidays.Select(f => new
        {
            date = f.Date,
            f.Name,
            scope = f.Scope.ToString(),
            f.FellOnWorkday,
            f.Optional
        }),
        totals = new
        {
            result.Totals.TotalCalendarDays,
            result.Totals.TotalPossibleWorkdays,
            result.Totals.TotalDaysActuallyWorked,
            result.Totals.TotalRegularHours,
            result.Totals.TotalOvertimeHours,
            result.Totals.TotalGrossHours,
            result.Totals.TotalProductiveHours,
            result.Totals.TotalPrimaryActivityHours
        },
        vacation = new
        {
            result.VacationByEstimate,
            result.ProportionalCalendarVacationDays,
            result.EstimatedWorkdayVacationDays
        },
        ranking = result.Ranking is null ? null : RankingResponse.From(result.Ranking),
        report = result.Report
    };
}
