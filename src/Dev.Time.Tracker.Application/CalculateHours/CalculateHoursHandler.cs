using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Calculation;
using Dev.Time.Tracker.Domain.Calendar;
using Dev.Time.Tracker.Domain.WorkSchedule;
using Dev.Time.Tracker.Domain.Location;
using Dev.Time.Tracker.Domain.Ranking;
using MediatR;

namespace Dev.Time.Tracker.Application.CalculateHours;

public sealed class CalculateHoursHandler
    : IRequestHandler<CalculateHoursQuery, CalculationResult>
{
    private readonly IHolidayCatalog _holidayCatalog;

    public CalculateHoursHandler(IHolidayCatalog holidayCatalog)
    {
        _holidayCatalog = holidayCatalog;
    }

    public async Task<CalculationResult> Handle(
        CalculateHoursQuery request,
        CancellationToken cancellationToken)
    {
        var missing = new List<MissingVariable>();
        var warnings = new List<string>();

        if (request.StartDate is null)
        {
            throw new ArgumentException("A data inicial é obrigatória e não foi informada.");
        }

        if (request.EndDate is null)
        {
            throw new ArgumentException("A data final é obrigatória e não foi informada.");
        }

        if (request.EndDate < request.StartDate)
        {
            throw new ArgumentException("A data final deve ser maior ou igual à data inicial.");
        }

        if (request.DailyHours is < 0 or > 24)
        {
            throw new ArgumentException("A jornada diária deve estar entre 0 e 24 horas.");
        }

        if (request.ProductivityPercent is < 0 or > 100)
        {
            throw new ArgumentException("O percentual produtivo deve estar entre 0 e 100.");
        }

        if (request.PrimaryActivityPercent is < 0 or > 100)
        {
            throw new ArgumentException("O percentual da atividade principal deve estar entre 0 e 100.");
        }

        if (request.DailyHours is > 0 and < 1)
        {
            warnings.Add($"A jornada diária informada é {request.DailyHours} hora(s). Se pretendia outra unidade, corrija o valor; nenhum ajuste foi inventado.");
        }

        if (request.ProductivityPercent is > 0 and < 1)
        {
            warnings.Add($"O percentual produtivo informado é {request.ProductivityPercent}%. Valores entre 0 e 100 são interpretados como porcentagem (70 = 70%).");
        }

        if (request.PrimaryActivityPercent is > 0 and < 1)
        {
            warnings.Add($"O percentual da atividade principal informado é {request.PrimaryActivityPercent}%.");
        }

        var locationResult = WorkplaceParser.Parse(
            request.Location,
            request.City,
            request.State,
            request.Country);
        warnings.AddRange(locationResult.Warnings);

        var days = WeekdaysParser.Parse(request.Weekdays, request.WeekdayList);
        var periodicity = PeriodicityParser.Parse(request.OvertimePeriodicity);

        if (days is null)
        {
            missing.Add(new MissingVariable(
                "Dias da semana",
                "Não foram informados os dias normalmente trabalhados.",
                "Sem essa informação não é possível identificar os dias úteis reais. O total de dias úteis ficou zerado.",
                "Dias úteis = quantidade de datas em [início, fim] cuja weekday ∈ {dias da jornada}"));
        }

        if (request.DailyHours is null)
        {
            missing.Add(new MissingVariable(
                "Horas diárias",
                "A jornada normal de trabalho não foi informada.",
                "As horas normais, brutas, produtivas e da atividade principal não puderam ser fechadas.",
                "Horas normais = dias efetivamente trabalhados × HORAS_DIÁRIAS"));
        }

        if (locationResult.Workplace is null)
        {
            missing.Add(new MissingVariable(
                "Local de trabalho",
                "Cidade, estado e país não foram informados.",
                "Feriados nacionais, estaduais e municipais não foram descontados automaticamente.",
                "Informe o local no formato 'Cidade, Estado, País' ou os campos separados. Feriados extras podem ser enviados manualmente."));
        }

        if (request.ProductivityPercent is null)
        {
            missing.Add(new MissingVariable(
                "Percentual produtivo",
                "O percentual médio de tempo efetivamente produtivo não foi informado.",
                "O total de horas produtivas permanece em aberto.",
                "Horas produtivas = horas brutas × PERCENTUAL_PRODUTIVO / 100"));
        }

        if (request.PrimaryActivityPercent is null)
        {
            missing.Add(new MissingVariable(
                "Percentual da atividade principal",
                "O percentual dedicado diretamente à atividade principal não foi informado.",
                "O total de horas da atividade principal permanece em aberto.",
                "Horas da atividade principal = horas produtivas × PERCENTUAL_ATIVIDADE_PRINCIPAL / 100"));
        }

        if (request.OvertimeHours is null)
        {
            missing.Add(new MissingVariable(
                "Horas extras",
                "A média de horas extras não foi informada.",
                "O total de horas extras não foi calculado (nenhum zero foi inventado).",
                "Por dia: E × dias trabalhados. Por semana: E × (dias trabalhados ÷ dias na jornada). Por mês: E × fração real de meses do período."));
        }
        else if (periodicity is null)
        {
            missing.Add(new MissingVariable(
                "Periodicidade das horas extras",
                "A quantidade de horas extras foi informada, mas não se sabe se é por dia, semana ou mês.",
                "As horas extras não foram acumuladas.",
                "Informe DIA, SEMANA ou MÊS."));
        }

        if (request.VacationDaysPerYear is null && (request.VacationPeriods is null || request.VacationPeriods.Count == 0))
        {
            missing.Add(new MissingVariable(
                "Férias",
                "Não foram informados nem a cota anual de férias nem os períodos efetivamente gozados.",
                "Nenhum dia de férias foi descontado.",
                "Com cota anual: direito = soma, por ano civil, de (dias no trecho / dias do ano) × DIAS_DE_FÉRIAS, com ano completo = cota integral. Com datas: desconta-se cada dia da jornada dentro dos intervalos."));
        }

        var extraHolidays = (request.AdditionalHolidays ?? [])
            .Select(f => new Holiday(
                f.Date,
                string.IsNullOrWhiteSpace(f.Name) ? "Feriado informado" : f.Name,
                HolidayScope.UserProvided))
            .ToList();

        var holidayQuery = await _holidayCatalog.QueryAsync(
            locationResult.Workplace,
            request.StartDate.Value,
            request.EndDate.Value,
            request.IncludeOptionalHolidays,
            extraHolidays,
            cancellationToken);

        warnings.AddRange(holidayQuery.Warnings);

        if (locationResult.Workplace is not null && !holidayQuery.NationalHolidaysCovered)
        {
            missing.Add(new MissingVariable(
                "Feriados nacionais",
                $"Não foi possível obter feriados nacionais para {locationResult.Workplace.Country ?? locationResult.Workplace.CountryCode}.",
                "O desconto de feriados nacionais ficou incompleto.",
                "Informe feriados adicionais ou um país suportado."));
        }

        if (locationResult.Workplace is not null &&
            !string.IsNullOrWhiteSpace(locationResult.Workplace.State) &&
            !holidayQuery.StateHolidaysCovered)
        {
            missing.Add(new MissingVariable(
                "Feriados estaduais",
                $"Não há catálogo automático de feriados estaduais para {locationResult.Workplace.State}, {locationResult.Workplace.Country}.",
                "Feriados estaduais não foram descontados, salvo os informados manualmente.",
                "Envie additionalHolidays com as datas reais do estado."));
        }

        if (locationResult.Workplace is not null && string.IsNullOrWhiteSpace(locationResult.Workplace.City))
        {
            missing.Add(new MissingVariable(
                "Cidade",
                "O município do local de trabalho não foi informado.",
                "Feriados municipais não puderam ser aplicados.",
                "Informe a cidade ou as datas municipais em additionalHolidays."));
        }
        else if (locationResult.Workplace is not null &&
                 !string.IsNullOrWhiteSpace(locationResult.Workplace.City) &&
                 !holidayQuery.MunicipalHolidaysCovered)
        {
            missing.Add(new MissingVariable(
                "Feriados municipais",
                $"A cidade '{locationResult.Workplace.City}' não está no catálogo municipal embutido.",
                "Feriados municipais (aniversário da cidade, padroeiro etc.) não foram descontados automaticamente.",
                "Informe as datas municipais em additionalHolidays. Nenhuma data municipal foi inventada."));
        }

        var parameters = new CalculationParameters
        {
            StartDate = request.StartDate.Value,
            EndDate = request.EndDate.Value,
            Workplace = locationResult.Workplace,
            DailyHours = request.DailyHours,
            WorkDays = days,
            ProductivityPercent = request.ProductivityPercent,
            PrimaryActivityPercent = request.PrimaryActivityPercent,
            OvertimeHours = request.OvertimeHours,
            OvertimePeriodicity = periodicity,
            VacationDaysPerYear = request.VacationDaysPerYear,
            VacationPeriods = (request.VacationPeriods ?? [])
                .Select(p => new AbsencePeriod(p.Start, p.End, p.Reason))
                .ToList(),
            LeavePeriods = (request.LeavePeriods ?? [])
                .Select(p => new AbsencePeriod(p.Start, p.End, p.Reason))
                .ToList(),
            Holidays = holidayQuery.Holidays,
            MissingVariables = missing,
            Warnings = warnings
        };

        var result = HoursCalculator.Calculate(parameters);
        var ranking = TryCalculateRanking(result, request);
        if (ranking is null)
        {
            return result;
        }

        ranking = RankingAchievement.AttachDates(
            ranking,
            result.WorkedDates,
            result.Parameters.DailyHours,
            result.Parameters.StartDate);

        return result with
        {
            Ranking = ranking,
            Report = result.Report + Environment.NewLine + ranking.Report
        };
    }

    private static RankingResult? TryCalculateRanking(CalculationResult result, CalculateHoursQuery request)
    {
        decimal? hours;
        string source;
        if (result.Totals.TotalPrimaryActivityHours is not null)
        {
            hours = result.Totals.TotalPrimaryActivityHours;
            source = "horas da atividade principal";
        }
        else if (result.Totals.TotalProductiveHours is not null)
        {
            hours = result.Totals.TotalProductiveHours;
            source = "horas efetivamente produtivas";
        }
        else if (result.Totals.TotalGrossHours is not null)
        {
            hours = result.Totals.TotalGrossHours;
            source = "horas brutas trabalhadas";
        }
        else
        {
            return null;
        }

        var n = (double)(request.RankingN ?? (decimal)RankingCalculator.DefaultN);
        var p = (double)(request.RankingP ?? (decimal)RankingCalculator.DefaultP);
        var xp = (double)(request.XpPerHour ?? (decimal)RankingCalculator.DefaultXpPerHour);

        return RankingCalculator.Calculate((double)hours.Value, xp, n, p, source);
    }
}
