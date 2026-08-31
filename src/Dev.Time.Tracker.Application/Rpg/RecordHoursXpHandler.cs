using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Application.Ingestion;
using Dev.Time.Tracker.Domain.Experience;

using MediatR;

namespace Dev.Time.Tracker.Application.Rpg;

public sealed record RecordHoursXpCommand(
    Guid HeroId,
    DateOnly Start,
    DateOnly End,
    double Hours,
    double? XpPerHour) : IRequest<HoursXpAward>;

public sealed record HoursXpAward(double TotalXp, string Title, bool Duplicate);

public sealed class RecordHoursXpHandler : IRequestHandler<RecordHoursXpCommand, HoursXpAward>
{
    private readonly IHeroStore _heroes;
    private readonly IXpLedger _ledger;
    private readonly IHoursXpCalculator _calculator;

    public RecordHoursXpHandler(IHeroStore heroes, IXpLedger ledger, IHoursXpCalculator calculator)
    {
        _heroes = heroes;
        _ledger = ledger;
        _calculator = calculator;
    }

    public async Task<HoursXpAward> Handle(RecordHoursXpCommand request, CancellationToken cancellationToken)
    {
        var hero = await _heroes.GetByIdAsync(request.HeroId, cancellationToken)
                   ?? throw new ArgumentException("Herói não encontrado.");
        if (request.Hours < 0)
        {
            throw new ArgumentException("As horas não podem ser negativas.");
        }

        var computed = _calculator.Calculate(request.Hours, request.XpPerHour);
        var key = $"hours:{hero.Id:N}:{request.Start:yyyyMMdd}:{request.End:yyyyMMdd}";
        if (await _ledger.ExistsAsync(key, cancellationToken))
        {
            return new HoursXpAward(computed.TotalXp, computed.Title, true);
        }

        await _ledger.AppendAsync(new XpEntry
        {
            Id = Guid.CreateVersion7(),
            HeroId = hero.Id,
            Source = XpSource.Hours,
            Amount = computed.TotalXp,
            IdempotencyKey = key,
            RecordedAt = DateTimeOffset.UtcNow,
            Note = $"horas {request.Start:yyyy-MM-dd}–{request.End:yyyy-MM-dd}"
        }, cancellationToken);

        return new HoursXpAward(computed.TotalXp, computed.Title, false);
    }
}