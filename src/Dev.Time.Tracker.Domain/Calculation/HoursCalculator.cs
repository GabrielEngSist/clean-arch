using System.Globalization;
using System.Text;

using Dev.Time.Tracker.Domain.Calendar;
using Dev.Time.Tracker.Domain.WorkSchedule;

namespace Dev.Time.Tracker.Domain.Calculation;

public static class HoursCalculator
{
    public static CalculationResult Calculate(CalculationParameters parameters)
    {
        if (parameters.EndDate < parameters.StartDate)
        {
            throw new ArgumentException("A data final deve ser maior ou igual à data inicial.");
        }

        var warnings = parameters.Warnings.ToList();
        var holidaysByDate = GroupHolidays(parameters.Holidays);
        var reportHolidays = new List<DeductedHoliday>();
        var listedHolidays = new HashSet<(DateOnly, string)>();

        var calendarDays = parameters.EndDate.DayNumber - parameters.StartDate.DayNumber + 1;
        var possibleWorkdays = 0;
        var nationalHolidaysOnWorkdays = 0;
        var stateHolidaysOnWorkdays = 0;
        var municipalHolidaysOnWorkdays = 0;
        var optionalHolidaysOnWorkdays = 0;
        var userHolidaysOnWorkdays = 0;
        var explicitVacationDays = 0;
        var leaveDays = 0;
        var grossWorkedDays = 0;
        var workedDates = new List<DateOnly>();

        var byYear = new Dictionary<int, YearAccumulator>();

        for (var date = parameters.StartDate; date <= parameters.EndDate; date = date.AddDays(1))
        {
            var year = GetOrCreateYear(byYear, date.Year);
            year.CalendarDays++;

            var isWorkday = parameters.WorkDays is { Count: > 0 } &&
                                 parameters.WorkDays.Contains(date.DayOfWeek);

            if (!isWorkday)
            {
                continue;
            }

            possibleWorkdays++;
            year.PossibleWorkdays++;

            var holidaysOnDate = holidaysByDate.GetValueOrDefault(date) ?? [];
            foreach (var holiday in holidaysOnDate)
            {
                if (listedHolidays.Add((holiday.Date, holiday.Name)))
                {
                    reportHolidays.Add(new DeductedHoliday(
                        holiday.Date,
                        holiday.Name,
                        holiday.Scope,
                        FellOnWorkday: true,
                        holiday.Optional));
                }
            }

            var applicableHoliday = holidaysOnDate.FirstOrDefault();
            var onVacation = parameters.VacationPeriods.Any(p => p.Contains(date));
            var onLeave = parameters.LeavePeriods.Any(p => p.Contains(date));

            if (applicableHoliday is not null)
            {
                year.HolidaysOnWorkdays++;
                switch (applicableHoliday.Scope)
                {
                    case HolidayScope.National:
                        nationalHolidaysOnWorkdays++;
                        break;
                    case HolidayScope.State:
                        stateHolidaysOnWorkdays++;
                        break;
                    case HolidayScope.Municipal:
                        municipalHolidaysOnWorkdays++;
                        break;
                    case HolidayScope.Optional:
                        optionalHolidaysOnWorkdays++;
                        break;
                    case HolidayScope.UserProvided:
                        userHolidaysOnWorkdays++;
                        break;
                }

                continue;
            }

            if (onVacation)
            {
                explicitVacationDays++;
                year.VacationDays++;
                continue;
            }

            if (onLeave)
            {
                leaveDays++;
                year.LeaveDays++;
                continue;
            }

            grossWorkedDays++;
            year.WorkedDays++;
            workedDates.Add(date);
        }

        foreach (var holiday in parameters.Holidays)
        {
            var fellOnWorkdayFlag = parameters.WorkDays is { Count: > 0 } &&
                                parameters.WorkDays.Contains(holiday.Date.DayOfWeek) &&
                                holiday.Date >= parameters.StartDate &&
                                holiday.Date <= parameters.EndDate;

            if (!fellOnWorkdayFlag && listedHolidays.Add((holiday.Date, holiday.Name)))
            {
                reportHolidays.Add(new DeductedHoliday(
                    holiday.Date,
                    holiday.Name,
                    holiday.Scope,
                    FellOnWorkday: false,
                    holiday.Optional));
            }
        }

        var vacationByEstimate = parameters.VacationPeriods.Count == 0 && parameters.VacationDaysPerYear is > 0;
        decimal calendarVacationDays = 0;
        decimal estimatedWorkdayVacationDays = 0;
        var workedDays = grossWorkedDays;

        if (vacationByEstimate)
        {
            calendarVacationDays = CalculateProportionalVacation(
                parameters.StartDate,
                parameters.EndDate,
                parameters.VacationDaysPerYear!.Value);

            var weekFactor = parameters.WorkDays is { Count: > 0 }
                ? parameters.WorkDays.Count / 7m
                : 0m;

            estimatedWorkdayVacationDays = decimal.Round(calendarVacationDays * weekFactor, 4, MidpointRounding.AwayFromZero);
            var deduction = Math.Min(grossWorkedDays, (int)decimal.Round(estimatedWorkdayVacationDays, 0, MidpointRounding.AwayFromZero));
            workedDays = grossWorkedDays - deduction;
            if (deduction > 0)
            {
                workedDates.RemoveRange(workedDates.Count - deduction, deduction);
            }

            warnings.Add(
                "As férias foram descontadas de forma proporcional, porque não foram informadas as datas em que efetivamente ocorreram. " +
                "O desconto converte os dias corridos de direito em dias da jornada (dias de férias × dias trabalhados na semana ÷ 7) e remove esse total dos dias úteis restantes após feriados e afastamentos.");
        }
        else if (parameters.VacationPeriods.Count > 0 && parameters.VacationDaysPerYear is not null)
        {
            calendarVacationDays = CalculateProportionalVacation(
                parameters.StartDate,
                parameters.EndDate,
                parameters.VacationDaysPerYear.Value);

            warnings.Add(
                $"Foram usadas as datas explícitas de férias ({explicitVacationDays} dia(s) úteis). " +
                $"O direito proporcional no intervalo seria de {calendarVacationDays:0.##} dia(s) corridos; a diferença não foi inventada nem ajustada automaticamente.");
        }

        var monthFraction = MonthFraction(parameters.StartDate, parameters.EndDate);
        var weekFraction = parameters.WorkDays is { Count: > 0 }
            ? workedDays / (decimal)parameters.WorkDays.Count
            : 0m;

        decimal? regularHours = parameters.DailyHours is null
            ? null
            : decimal.Round(workedDays * parameters.DailyHours.Value, 4, MidpointRounding.AwayFromZero);

        decimal? overtimeHours = CalculateOvertimeHours(
            parameters,
            workedDays,
            weekFraction,
            monthFraction,
            warnings);

        decimal? grossHours = regularHours is null
            ? null
            : decimal.Round(regularHours.Value + (overtimeHours ?? 0), 4, MidpointRounding.AwayFromZero);

        decimal? productiveHours = grossHours is null || parameters.ProductivityPercent is null
            ? null
            : decimal.Round(grossHours.Value * (parameters.ProductivityPercent.Value / 100m), 4, MidpointRounding.AwayFromZero);

        decimal? primaryActivityHours = productiveHours is null || parameters.PrimaryActivityPercent is null
            ? null
            : decimal.Round(productiveHours.Value * (parameters.PrimaryActivityPercent.Value / 100m), 4, MidpointRounding.AwayFromZero);

        foreach (var year in byYear.Values)
        {
            year.RegularHours = parameters.DailyHours is null
                ? null
                : decimal.Round(year.WorkedDays * parameters.DailyHours.Value, 4, MidpointRounding.AwayFromZero);
        }

        var totals = new CalculationTotals(
            calendarDays,
            possibleWorkdays,
            workedDays,
            regularHours,
            overtimeHours,
            grossHours,
            productiveHours,
            primaryActivityHours);

        var steps = BuildSteps(
            parameters,
            totals,
            nationalHolidaysOnWorkdays,
            stateHolidaysOnWorkdays,
            municipalHolidaysOnWorkdays,
            optionalHolidaysOnWorkdays,
            userHolidaysOnWorkdays,
            explicitVacationDays,
            calendarVacationDays,
            estimatedWorkdayVacationDays,
            vacationByEstimate,
            leaveDays,
            grossWorkedDays,
            weekFraction,
            monthFraction);

        var result = new CalculationResult
        {
            Parameters = parameters,
            Totals = totals,
            Steps = steps,
            ByYear = byYear.Values
                .OrderBy(a => a.Year)
                .Select(a => new AnnualSummary(a.Year, a.CalendarDays, a.PossibleWorkdays, a.HolidaysOnWorkdays, a.VacationDays, a.LeaveDays, a.WorkedDays, a.RegularHours))
                .ToList(),
            Holidays = reportHolidays.OrderBy(f => f.Date).ThenBy(f => f.Name).ToList(),
            MissingVariables = parameters.MissingVariables,
            Warnings = warnings,
            Report = string.Empty,
            ProportionalCalendarVacationDays = calendarVacationDays,
            EstimatedWorkdayVacationDays = estimatedWorkdayVacationDays,
            VacationByEstimate = vacationByEstimate,
            MonthFraction = monthFraction,
            WorkedWeekFraction = weekFraction,
            WorkedDates = workedDates
        };

        return result with { Report = GenerateReport(result) };
    }

    public static decimal CalculateProportionalVacation(DateOnly start, DateOnly end, decimal daysPerYear)
    {
        decimal total = 0;
        for (var year = start.Year; year <= end.Year; year++)
        {
            var yearStart = new DateOnly(year, 1, 1);
            var yearEnd = new DateOnly(year, 12, 31);
            var rangeStart = start > yearStart ? start : yearStart;
            var rangeEnd = end < yearEnd ? end : yearEnd;
            var daysInRange = rangeEnd.DayNumber - rangeStart.DayNumber + 1;
            var daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;

            total += daysInRange == daysInYear
                ? daysPerYear
                : daysPerYear * daysInRange / daysInYear;
        }

        return decimal.Round(total, 4, MidpointRounding.AwayFromZero);
    }

    public static decimal MonthFraction(DateOnly start, DateOnly end)
    {
        decimal fraction = 0;
        var cursor = new DateOnly(start.Year, start.Month, 1);
        var limit = new DateOnly(end.Year, end.Month, 1);

        while (cursor <= limit)
        {
            var monthStart = cursor;
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var rangeStart = start > monthStart ? start : monthStart;
            var rangeEnd = end < monthEnd ? end : monthEnd;
            var daysInMonth = DateTime.DaysInMonth(cursor.Year, cursor.Month);
            var daysInRange = rangeEnd.DayNumber - rangeStart.DayNumber + 1;
            fraction += daysInRange / (decimal)daysInMonth;
            cursor = cursor.AddMonths(1);
        }

        return decimal.Round(fraction, 4, MidpointRounding.AwayFromZero);
    }

    private static decimal? CalculateOvertimeHours(
        CalculationParameters parameters,
        int workedDays,
        decimal weekFraction,
        decimal monthFraction,
        List<string> warnings)
    {
        if (parameters.OvertimeHours is null)
        {
            return null;
        }

        if (parameters.OvertimePeriodicity is null)
        {
            warnings.Add("As horas extras foram informadas, mas a periodicidade (dia, semana ou mês) não. O valor não foi inventado.");
            return null;
        }

        var amount = parameters.OvertimeHours.Value;
        var raw = parameters.OvertimePeriodicity switch
        {
            OvertimePeriodicity.Day => amount * workedDays,
            OvertimePeriodicity.Week => amount * weekFraction,
            OvertimePeriodicity.Month => amount * monthFraction,
            _ => 0m
        };

        return decimal.Round(raw, 4, MidpointRounding.AwayFromZero);
    }

    private static Dictionary<DateOnly, List<Holiday>> GroupHolidays(IReadOnlyList<Holiday> holidays)
    {
        var map = new Dictionary<DateOnly, List<Holiday>>();
        foreach (var holiday in holidays.OrderBy(f => GetPriority(f.Scope)))
        {
            if (!map.TryGetValue(holiday.Date, out var list))
            {
                list = [];
                map[holiday.Date] = list;
            }

            list.Add(holiday);
        }

        return map;
    }

    private static int GetPriority(HolidayScope scope) => scope switch
    {
        HolidayScope.National => 0,
        HolidayScope.State => 1,
        HolidayScope.Municipal => 2,
        HolidayScope.UserProvided => 3,
        HolidayScope.Optional => 4,
        _ => 5
    };

    private static YearAccumulator GetOrCreateYear(Dictionary<int, YearAccumulator> map, int year)
    {
        if (!map.TryGetValue(year, out var acc))
        {
            acc = new YearAccumulator { Year = year };
            map[year] = acc;
        }

        return acc;
    }

    private static List<CalculationStep> BuildSteps(
        CalculationParameters parameters,
        CalculationTotals totals,
        int national,
        int state,
        int municipal,
        int optionalHolidays,
        int userHolidays,
        int explicitVacationDays,
        decimal calendarVacationDays,
        decimal estimatedWorkdayVacationDays,
        bool vacationByEstimate,
        int leaveDays,
        int workedDaysBeforeEstimatedVacation,
        decimal weekFraction,
        decimal monthFraction)
    {
        var workDaysDescription = parameters.WorkDays is { Count: > 0 }
            ? WeekdaysParser.Describe(parameters.WorkDays)
            : "não informados";

        var steps = new List<CalculationStep>
        {
            new(
                1,
                "Dias corridos no período",
                "Contagem inclusiva de todos os dias do calendário entre a data inicial e a data final, sem usar médias anuais.",
                totals.TotalCalendarDays,
                "dias",
                [
                    $"Início: {parameters.StartDate:dd/MM/yyyy}",
                    $"Fim: {parameters.EndDate:dd/MM/yyyy}",
                    $"Fórmula: data final − data inicial + 1 = {totals.TotalCalendarDays}"
                ]),
            new(
                2,
                "Dias úteis reais da jornada",
                "Dias cuja weekday coincide com os dias normalmente trabalhados, percorridos dia a dia.",
                totals.TotalPossibleWorkdays,
                "dias",
                [
                    $"Jornada: {workDaysDescription}",
                    $"Total de dias úteis possíveis no período: {totals.TotalPossibleWorkdays}"
                ]),
            new(
                3,
                "Feriados nacionais em dias úteis",
                "Feriados nacionais que caíram em dia da jornada. Feriados em fins de semana (ou fora da jornada) não reduzem o total de dias úteis.",
                national,
                "dias",
                [
                    $"Feriados nacionais descontados em dia útil: {national}"
                ]),
            new(
                4,
                "Feriados estaduais e municipais em dias úteis",
                "Feriados da UF e do município informados, apenas quando coincidem com um dia da jornada e ainda não tinham sido descontados como feriado nacional.",
                state + municipal + userHolidays,
                "dias",
                [
                    $"Estaduais em dia útil: {state}",
                    $"Municipais em dia útil: {municipal}",
                    $"Informados pelo usuário em dia útil: {userHolidays}"
                ]),
            new(
                5,
                "Férias no intervalo",
                vacationByEstimate
                    ? "Direito de férias proporcional/completo no intervalo, convertido em dias da jornada por falta de datas específicas."
                    : "Dias da jornada que caíram dentro dos períodos de férias informados.",
                vacationByEstimate ? estimatedWorkdayVacationDays : explicitVacationDays,
                vacationByEstimate ? "dias úteis estimados" : "dias úteis",
                vacationByEstimate
                    ?
                    [
                        $"Direito em dias corridos no intervalo: {calendarVacationDays:0.####}",
                        $"Conversão para dias da jornada: {estimatedWorkdayVacationDays:0.####}",
                        "Anos completos recebem a cota integral; o restante é proporcional aos dias corridos daquele ano."
                    ]
                    :
                    [
                        $"Dias úteis em férias (datas explícitas): {explicitVacationDays}",
                        parameters.VacationDaysPerYear is null
                            ? "Cota anual de férias não informada; apenas as datas explícitas foram usadas."
                            : $"Cota anual informada: {parameters.VacationDaysPerYear} dia(s)/ano (referência, sem ajuste automático)."
                    ]),
            new(
                6,
                "Afastamentos e ausências",
                "Licenças, atestados e outros períodos sem trabalho informados, descontados apenas nos dias da jornada e sem duplicar feriado ou férias já removidos.",
                leaveDays,
                "dias",
                [
                    $"Dias úteis em afastamento: {leaveDays}",
                    parameters.LeavePeriods.Count == 0
                        ? "Nenhum período de afastamento informado."
                        : $"{parameters.LeavePeriods.Count} período(s) informado(s)."
                ]),
            new(
                7,
                "Horas normais de trabalho",
                "Dias efetivamente trabalhados × jornada diária.",
                totals.TotalRegularHours,
                "horas",
                [
                    $"Dias trabalhados após descontos: {totals.TotalDaysActuallyWorked}" +
                    (vacationByEstimate ? $" (antes da estimativa de férias: {workedDaysBeforeEstimatedVacation})" : string.Empty),
                    parameters.DailyHours is null
                        ? "Horas normais = D × H, com H = horas diárias (não informado)."
                        : $"Horas diárias: {parameters.DailyHours}",
                    optionalHolidays > 0
                        ? $"Pontos facultativos descontados em dia útil (Carnaval, Corpus Christi etc.): {optionalHolidays}"
                        : "Nenhum ponto facultativo descontado em dia útil."
                ]),
            new(
                8,
                "Horas extras",
                "Acumuladas à parte, conforme a periodicidade informada, sobre o tempo efetivamente trabalhado ou sobre a fração real de semanas/meses do período.",
                totals.TotalOvertimeHours,
                "horas",
                [
                    parameters.OvertimeHours is null
                        ? "Horas extras não informadas. Fórmula: E_dia × dias trabalhados, ou E_semana × (dias trabalhados ÷ dias na jornada semanal), ou E_mês × fração real de meses."
                        : $"Quantidade informada: {parameters.OvertimeHours} hora(s) por {parameters.OvertimePeriodicity?.ToString().ToLowerInvariant() ?? "periodicity não informada"}",
                    $"Fração de semanas trabalhadas: {weekFraction:0.####}",
                    $"Fração real de meses no período: {monthFraction:0.####}"
                ]),
            new(
                9,
                "Horas efetivamente produtivas",
                "Horas brutas × percentual produtivo, descontando pausas, reuniões improdutivas, interrupções e distrações.",
                totals.TotalProductiveHours,
                "horas",
                [
                    parameters.ProductivityPercent is null
                        ? "Horas produtivas = horas brutas × P / 100, com P não informado."
                        : $"Percentual produtivo: {parameters.ProductivityPercent}%",
                    totals.TotalGrossHours is null
                        ? "Horas brutas ainda não calculáveis."
                        : $"Horas brutas (normais + extras): {totals.TotalGrossHours:0.####}"
                ]),
            new(
                10,
                "Horas da atividade principal",
                "Aplicado sobre as horas produtivas: tempo dedicado diretamente à atividade principal.",
                totals.TotalPrimaryActivityHours,
                "horas",
                [
                    parameters.PrimaryActivityPercent is null
                        ? "Horas da atividade principal = horas produtivas × A / 100, com A não informado."
                        : $"Percentual da atividade principal: {parameters.PrimaryActivityPercent}%"
                ])
        };

        return steps;
    }

    private static string GenerateReport(CalculationResult result)
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        var text = new StringBuilder();
        var p = result.Parameters;
        var t = result.Totals;

        text.AppendLine("RELATÓRIO DE HORAS DE EXPERIÊNCIA PROFISSIONAL");
        text.AppendLine(new string('=', 64));
        text.AppendLine();
        text.AppendLine("Parâmetros");
        text.AppendLine($"- Período: {p.StartDate:dd/MM/yyyy} a {p.EndDate:dd/MM/yyyy}");
        text.AppendLine($"- Local: {DescribeLocation(p)}");
        text.AppendLine($"- Jornada: {(p.DailyHours?.ToString("0.##", culture) ?? "[não informado]")} h/dia");
        text.AppendLine($"- Dias trabalhados: {(p.WorkDays is { Count: > 0 } ? WeekdaysParser.Describe(p.WorkDays) : "[não informado]")}");
        text.AppendLine($"- Tempo produtivo: {(p.ProductivityPercent?.ToString("0.##", culture) ?? "[não informado]")}%");
        text.AppendLine($"- Atividade principal: {(p.PrimaryActivityPercent?.ToString("0.##", culture) ?? "[não informado]")}%");
        text.AppendLine($"- Horas extras: {DescribeOvertime(p, culture)}");
        text.AppendLine($"- Férias: {DescribeVacation(p, result, culture)}");
        text.AppendLine($"- Afastamentos: {(p.LeavePeriods.Count == 0 ? "nenhum informado" : string.Join("; ", p.LeavePeriods.Select(a => $"{a.Start:dd/MM/yyyy}–{a.End:dd/MM/yyyy} ({a.Reason ?? "sem motivo"})")))}");
        text.AppendLine();

        if (result.MissingVariables.Count > 0)
        {
            text.AppendLine("Variáveis não informadas (nenhum valor foi inventado)");
            foreach (var v in result.MissingVariables)
            {
                text.AppendLine($"- {v.Name}: {v.Description}");
                if (!string.IsNullOrWhiteSpace(v.Impact))
                {
                    text.AppendLine($"  Impacto: {v.Impact}");
                }

                if (!string.IsNullOrWhiteSpace(v.ParameterizedFormula))
                {
                    text.AppendLine($"  Fórmula: {v.ParameterizedFormula}");
                }
            }

            text.AppendLine();
        }

        if (result.Warnings.Count > 0)
        {
            text.AppendLine("Avisos");
            foreach (var warning in result.Warnings)
            {
                text.AppendLine($"- {warning}");
            }

            text.AppendLine();
        }

        text.AppendLine("Etapas do cálculo");
        foreach (var step in result.Steps)
        {
            var value = step.Value is null ? "não calculado" : step.Value.Value.ToString("N4", culture);
            text.AppendLine($"{step.Number}. {step.Title}: {value} {step.Unit}".Trim());
            text.AppendLine($"   {step.Description}");
            foreach (var detail in step.Details)
            {
                text.AppendLine($"   - {detail}");
            }
        }

        text.AppendLine();
        text.AppendLine("Resumo por ano civil");
        foreach (var year in result.ByYear)
        {
            text.AppendLine(
                $"- {year.Year}: {year.CalendarDays} corridos, {year.PossibleWorkdays} úteis possíveis, " +
                $"{year.HolidaysOnWorkdays} feriados em dia útil, {year.VacationDays} férias (datas), " +
                $"{year.LeaveDays} afastamentos, {year.WorkedDays} trabalhados" +
                (year.RegularHours is null ? string.Empty : $", {year.RegularHours.Value.ToString("N2", culture)} h normais"));
        }

        var holidaysOnWorkdays = result.Holidays.Where(f => f.FellOnWorkday).ToList();
        if (holidaysOnWorkdays.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("Feriados que caíram em dia da jornada");
            foreach (var holiday in holidaysOnWorkdays)
            {
                var kind = holiday.Optional ? "facultativo" : holiday.Scope.ToString().ToLowerInvariant();
                text.AppendLine($"- {holiday.Date:dd/MM/yyyy} — {holiday.Name} ({kind})");
            }
        }

        text.AppendLine();
        text.AppendLine("Totais");
        text.AppendLine(new string('-', 64));
        text.AppendLine($"Total de dias úteis possíveis no período: {t.TotalPossibleWorkdays}");
        text.AppendLine($"Total de dias efetivamente trabalhados: {t.TotalDaysActuallyWorked}");
        text.AppendLine($"Total de horas normais trabalhadas: {FormatNullable(t.TotalRegularHours, culture)}");
        text.AppendLine($"Total de horas extras: {FormatNullable(t.TotalOvertimeHours, culture)}");
        text.AppendLine($"Total de horas brutas trabalhadas: {FormatNullable(t.TotalGrossHours, culture)}");
        text.AppendLine($"Total de horas efetivamente produtivas: {FormatNullable(t.TotalProductiveHours, culture)}");
        text.AppendLine($"Total de horas dedicadas diretamente à atividade principal: {FormatNullable(t.TotalPrimaryActivityHours, culture)}");

        return text.ToString();
    }

    private static string FormatNullable(decimal? value, CultureInfo culture)
        => value is null ? "não calculado (variável ausente)" : value.Value.ToString("N4", culture);

    private static string DescribeLocation(CalculationParameters p)
    {
        if (p.Workplace is null)
        {
            return "[não informado]";
        }

        var parts = new[] { p.Workplace.City, p.Workplace.State, p.Workplace.Country }
            .Where(x => !string.IsNullOrWhiteSpace(x));
        return string.Join(", ", parts);
    }

    private static string DescribeOvertime(CalculationParameters p, CultureInfo culture)
    {
        if (p.OvertimeHours is null)
        {
            return "[não informado]";
        }

        var period = p.OvertimePeriodicity switch
        {
            OvertimePeriodicity.Day => "dia",
            OvertimePeriodicity.Week => "semana",
            OvertimePeriodicity.Month => "mês",
            _ => "[periodicidade não informada]"
        };

        return $"{p.OvertimeHours.Value.ToString("0.##", culture)} h / {period}";
    }

    private static string DescribeVacation(CalculationParameters p, CalculationResult r, CultureInfo culture)
    {
        var parts = new List<string>();
        if (p.VacationDaysPerYear is not null)
        {
            parts.Add($"{p.VacationDaysPerYear.Value.ToString("0.##", culture)} dia(s)/ano");
        }

        if (p.VacationPeriods.Count > 0)
        {
            parts.Add(string.Join("; ", p.VacationPeriods.Select(a => $"{a.Start:dd/MM/yyyy}–{a.End:dd/MM/yyyy}")));
        }

        if (r.VacationByEstimate)
        {
            parts.Add($"estimativa proporcional de {r.ProportionalCalendarVacationDays.ToString("0.##", culture)} dia(s) corridos");
        }

        return parts.Count == 0 ? "[não informado]" : string.Join(" | ", parts);
    }

    private sealed class YearAccumulator
    {
        public int Year { get; init; }
        public int CalendarDays { get; set; }
        public int PossibleWorkdays { get; set; }
        public int HolidaysOnWorkdays { get; set; }
        public int VacationDays { get; set; }
        public int LeaveDays { get; set; }
        public int WorkedDays { get; set; }
        public decimal? RegularHours { get; set; }
    }
}