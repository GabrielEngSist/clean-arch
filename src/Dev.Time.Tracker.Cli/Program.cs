using System.Text.Json;
using Dev.Time.Tracker.Application;
using Dev.Time.Tracker.Application.CalculateHours;
using Dev.Time.Tracker.Contracts;
using Dev.Time.Tracker.Infrastructure;
using Dev.Time.Tracker.Domain.Ranking;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var jsonOpts = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = false
};

if (args.Any(a => a is "-h" or "--help"))
{
    PrintHelp();
    return 0;
}

Dictionary<string, string> argsMap;
try
{
    argsMap = ParseArgs(args);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    PrintHelp();
    return 1;
}

if (argsMap.TryGetValue("played-hours", out var playedHoursText) && !argsMap.ContainsKey("start"))
{
    try
    {
        var hours = double.Parse(playedHoursText, System.Globalization.CultureInfo.InvariantCulture);
        var xp = argsMap.TryGetValue("xp-per-hour", out var xpText)
            ? double.Parse(xpText, System.Globalization.CultureInfo.InvariantCulture)
            : RankingCalculator.DefaultXpPerHour;
        var n = argsMap.TryGetValue("ranking-n", out var nText)
            ? double.Parse(nText, System.Globalization.CultureInfo.InvariantCulture)
            : RankingCalculator.DefaultN;
        var p = argsMap.TryGetValue("ranking-p", out var pText)
            ? double.Parse(pText, System.Globalization.CultureInfo.InvariantCulture)
            : RankingCalculator.DefaultP;

        var ranking = RankingCalculator.Calculate(hours, xp, n, p, "horas jogadas");
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine(ranking.Report);
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
}

CalculateHoursRequest request;
try
{
    request = await LoadRequestAsync(args, jsonOpts, argsMap);
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    PrintHelp();
    return 1;
}

var builder = Host.CreateApplicationBuilder();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
using var host = builder.Build();

var handler = host.Services.GetRequiredService<ISender>();

try
{
    var query = Map(request);
    var result = await handler.Send(query);
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    Console.WriteLine(result.Report);
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static async Task<CalculateHoursRequest> LoadRequestAsync(
    string[] args,
    JsonSerializerOptions jsonOpts,
    Dictionary<string, string> map)
{
    CalculateHoursRequest request;

    if (map.TryGetValue("json", out var jsonPath))
    {
        var json = await File.ReadAllTextAsync(jsonPath);
        request = JsonSerializer.Deserialize<CalculateHoursRequest>(json, jsonOpts)
                  ?? throw new InvalidOperationException("Não foi possível ler o JSON informado.");
    }
    else
    {
        request = new CalculateHoursRequest();
    }

    if (map.TryGetValue("start", out var start))
    {
        request.StartDate = DateOnly.Parse(start);
    }

    if (map.TryGetValue("end", out var end))
    {
        request.EndDate = DateOnly.Parse(end);
    }

    if (map.TryGetValue("location", out var location))
    {
        request.Location = location;
    }

    if (map.TryGetValue("daily-hours", out var dailyHours))
    {
        request.DailyHours = decimal.Parse(dailyHours, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.TryGetValue("weekdays", out var weekdays))
    {
        request.Weekdays = weekdays;
    }

    if (map.TryGetValue("productivity", out var productivity))
    {
        request.ProductivityPercent = decimal.Parse(productivity, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.TryGetValue("primary-activity", out var primaryActivity))
    {
        request.PrimaryActivityPercent = decimal.Parse(primaryActivity, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.TryGetValue("overtime", out var overtime))
    {
        request.OvertimeHours = decimal.Parse(overtime, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.TryGetValue("overtime-period", out var overtimePeriod))
    {
        request.OvertimePeriodicity = overtimePeriod;
    }

    if (map.TryGetValue("vacation-days-per-year", out var vacationDaysPerYear))
    {
        request.VacationDaysPerYear = decimal.Parse(vacationDaysPerYear, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.TryGetValue("ranking-n", out var rankingN))
    {
        request.RankingN = decimal.Parse(rankingN, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.TryGetValue("ranking-p", out var rankingP))
    {
        request.RankingP = decimal.Parse(rankingP, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.TryGetValue("xp-per-hour", out var xpPerHour))
    {
        request.XpPerHour = decimal.Parse(xpPerHour, System.Globalization.CultureInfo.InvariantCulture);
    }

    if (map.ContainsKey("exclude-optional-holidays"))
    {
        request.IncludeOptionalHolidays = false;
    }

    if (map.TryGetValue("leave-periods", out var leaveDays))
    {
        request.LeavePeriods = leaveDays
            .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(ParsePeriod)
            .ToList();
    }

    if (map.TryGetValue("vacation-periods", out var vacationPeriods))
    {
        request.VacationPeriods = vacationPeriods
            .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(ParsePeriod)
            .ToList();
    }

    return request;
}

static PeriodRequest ParsePeriod(string text)
{
    var parts = text.Split(':', StringSplitOptions.TrimEntries);
    if (parts.Length < 2)
    {
        throw new ArgumentException($"Período inválido: '{text}'. Use AAAA-MM-DD:AAAA-MM-DD:motivo.");
    }

    return new PeriodRequest
    {
        Start = DateOnly.Parse(parts[0]),
        End = DateOnly.Parse(parts[1]),
        Reason = parts.Length > 2 ? parts[2] : null
    };
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length; i++)
    {
        var current = args[i];
        if (!current.StartsWith("--", StringComparison.Ordinal))
        {
            continue;
        }

        var name = current[2..];
        if (name is "exclude-optional-holidays" or "help")
        {
            map[name] = "true";
            continue;
        }

        if (i + 1 >= args.Length)
        {
            throw new ArgumentException($"A opção --{name} exige um valor.");
        }

        map[name] = args[++i];
    }

    return map;
}

static CalculateHoursQuery Map(CalculateHoursRequest request) => new()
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

static void PrintHelp()
{
    Console.WriteLine("""
        Dev.Time.Tracker — professional experience hours (.NET 10)

        Usage:
          dotnet run --project src/Dev.Time.Tracker.Cli -- [options]

        Options:
          --start YYYY-MM-DD
          --end YYYY-MM-DD
          --location "City, State, Country"
          --daily-hours 8
          --weekdays "mon,tue,wed,thu,fri"
          --productivity 70
          --primary-activity 80
          --overtime 2
          --overtime-period day|week|month
          --vacation-days-per-year 30
          --vacation-periods "2023-01-02:2023-01-31:vacation"
          --leave-periods "2022-03-01:2022-03-15:leave"
          --exclude-optional-holidays
          --ranking-n 10
          --ranking-p 2
          --xp-per-hour 100
          --played-hours 2500
          --json file.json

        Ranking only (no calendar):
          --played-hours 2500 --xp-per-hour 100 --ranking-n 10 --ranking-p 2

        Omitted variables are not invented: they appear in the report as pending
        items, with the corresponding parameterized formula.
        """);
}
