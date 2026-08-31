using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Domain.Experience;
using MediatR;

namespace Dev.Time.Tracker.Application.Community;

public sealed record CreateGatheringTypeCommand(
    Guid ActorHeroId,
    string Slug,
    string Name,
    GatheringKind Kind,
    double AttendanceXp,
    double OrganizerXp) : IRequest<GatheringType>;

public sealed class CreateGatheringTypeHandler : IRequestHandler<CreateGatheringTypeCommand, GatheringType>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;

    public CreateGatheringTypeHandler(IWorldStore world, ICommunityStore community)
    {
        _world = world;
        _community = community;
    }

    public async Task<GatheringType> Handle(CreateGatheringTypeCommand request, CancellationToken cancellationToken)
    {
        var (server, membership) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        if (!CommunityAccess.CanModerate(server, membership, request.ActorHeroId))
        {
            throw new ForbiddenException("Só RH/moderadores cadastram tipos de evento.");
        }

        var type = new GatheringType
        {
            Id = Guid.CreateVersion7(),
            ServerId = server.Id,
            Slug = request.Slug.Trim().ToLowerInvariant(),
            Name = request.Name.Trim(),
            Kind = request.Kind,
            AttendanceXp = Math.Max(1, request.AttendanceXp),
            OrganizerXp = Math.Max(1, request.OrganizerXp)
        };
        await _community.SaveGatheringTypeAsync(type, cancellationToken);
        return type;
    }
}

public sealed record CreateGatheringCommand(
    Guid ActorHeroId,
    Guid TypeId,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    IReadOnlyList<string>? Challenges,
    double ExtraXp) : IRequest<Gathering>;

public sealed class CreateGatheringHandler : IRequestHandler<CreateGatheringCommand, Gathering>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;

    public CreateGatheringHandler(IWorldStore world, ICommunityStore community)
    {
        _world = world;
        _community = community;
    }

    public async Task<Gathering> Handle(CreateGatheringCommand request, CancellationToken cancellationToken)
    {
        var (server, _) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var type = await _community.GetGatheringTypeAsync(request.TypeId, cancellationToken)
                   ?? throw new ArgumentException("Tipo de evento não encontrado.");
        if (type.ServerId is not null && type.ServerId != server.Id)
        {
            throw new ArgumentException("Tipo de evento de outro servidor.");
        }

        var gathering = new Gathering
        {
            Id = Guid.CreateVersion7(),
            ServerId = server.Id,
            TypeId = type.Id,
            Title = request.Title.Trim(),
            Description = request.Description,
            StartsAt = request.StartsAt,
            CreatedByHeroId = request.ActorHeroId
        };
        await _community.SaveGatheringAsync(gathering, cancellationToken);
        await _community.SaveEnrollmentAsync(new GatheringEnrollment
        {
            Id = Guid.CreateVersion7(),
            GatheringId = gathering.Id,
            HeroId = request.ActorHeroId,
            Role = GatheringRole.Organizer
        }, cancellationToken);

        foreach (var prompt in request.Challenges ?? [])
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                continue;
            }

            await _community.SaveChallengeAsync(new GatheringChallenge
            {
                Id = Guid.CreateVersion7(),
                GatheringId = gathering.Id,
                Prompt = prompt.Trim(),
                ExtraXp = Math.Max(5, request.ExtraXp)
            }, cancellationToken);
        }

        return gathering;
    }
}

public sealed record JoinGatheringCommand(Guid ActorHeroId, Guid GatheringId) : IRequest<GatheringEnrollment>;

public sealed class JoinGatheringHandler : IRequestHandler<JoinGatheringCommand, GatheringEnrollment>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;

    public JoinGatheringHandler(IWorldStore world, ICommunityStore community)
    {
        _world = world;
        _community = community;
    }

    public async Task<GatheringEnrollment> Handle(JoinGatheringCommand request, CancellationToken cancellationToken)
    {
        var (server, _) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var gathering = await _community.GetGatheringAsync(request.GatheringId, cancellationToken)
                         ?? throw new ArgumentException("Evento não encontrado.");
        if (gathering.ServerId != server.Id)
        {
            throw new ForbiddenException("Evento de outro servidor.");
        }

        if (gathering.Status != GatheringStatus.Open)
        {
            throw new ArgumentException("Evento já encerrado.");
        }

        var existing = await _community.GetEnrollmentAsync(gathering.Id, request.ActorHeroId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var enrollment = new GatheringEnrollment
        {
            Id = Guid.CreateVersion7(),
            GatheringId = gathering.Id,
            HeroId = request.ActorHeroId,
            Role = GatheringRole.Attendee
        };
        await _community.SaveEnrollmentAsync(enrollment, cancellationToken);
        return enrollment;
    }
}

public sealed record RateGatheringCommand(Guid ActorHeroId, Guid GatheringId, int Rating) : IRequest<Unit>;

public sealed class RateGatheringHandler : IRequestHandler<RateGatheringCommand, Unit>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;

    public RateGatheringHandler(IWorldStore world, ICommunityStore community)
    {
        _world = world;
        _community = community;
    }

    public async Task<Unit> Handle(RateGatheringCommand request, CancellationToken cancellationToken)
    {
        await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var enrollment = await _community.GetEnrollmentAsync(request.GatheringId, request.ActorHeroId, cancellationToken)
                         ?? throw new ArgumentException("Participe do evento antes de avaliar.");
        enrollment.Rating = Math.Clamp(request.Rating, 1, 5);
        await _community.SaveEnrollmentAsync(enrollment, cancellationToken);
        return Unit.Value;
    }
}

public sealed record AnswerGatheringChallengeCommand(Guid ActorHeroId, Guid ChallengeId, string Body) : IRequest<Unit>;

public sealed class AnswerGatheringChallengeHandler : IRequestHandler<AnswerGatheringChallengeCommand, Unit>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;
    private readonly IXpLedger _ledger;

    public AnswerGatheringChallengeHandler(IWorldStore world, ICommunityStore community, IXpLedger ledger)
    {
        _world = world;
        _community = community;
        _ledger = ledger;
    }

    public async Task<Unit> Handle(AnswerGatheringChallengeCommand request, CancellationToken cancellationToken)
    {
        await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var challenge = await _community.GetChallengeAsync(request.ChallengeId, cancellationToken)
                        ?? throw new ArgumentException("Desafio não encontrado.");
        var enrollment = await _community.GetEnrollmentAsync(challenge.GatheringId, request.ActorHeroId, cancellationToken)
                          ?? throw new ArgumentException("Participe do evento para responder o desafio.");
        _ = enrollment;

        var existing = await _community.GetAnswerAsync(challenge.Id, request.ActorHeroId, cancellationToken);
        if (existing is not null)
        {
            return Unit.Value;
        }

        await _community.SaveAnswerAsync(new GatheringChallengeAnswer
        {
            Id = Guid.CreateVersion7(),
            ChallengeId = challenge.Id,
            HeroId = request.ActorHeroId,
            Body = request.Body.Trim(),
            Awarded = true
        }, cancellationToken);
        await CommunityXp.AwardAsync(
            _ledger,
            request.ActorHeroId,
            XpSource.Challenge,
            challenge.ExtraXp,
            $"gathering-challenge:{challenge.Id}:{request.ActorHeroId}",
            "desafio do evento",
            cancellationToken);
        return Unit.Value;
    }
}

public sealed record SettleGatheringCommand(Guid ActorHeroId, Guid GatheringId) : IRequest<Gathering>;

public sealed class SettleGatheringHandler : IRequestHandler<SettleGatheringCommand, Gathering>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;
    private readonly IXpLedger _ledger;

    public SettleGatheringHandler(IWorldStore world, ICommunityStore community, IXpLedger ledger)
    {
        _world = world;
        _community = community;
        _ledger = ledger;
    }

    public async Task<Gathering> Handle(SettleGatheringCommand request, CancellationToken cancellationToken)
    {
        var (server, membership) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var gathering = await _community.GetGatheringAsync(request.GatheringId, cancellationToken)
                        ?? throw new ArgumentException("Evento não encontrado.");
        if (gathering.ServerId != server.Id)
        {
            throw new ForbiddenException("Evento de outro servidor.");
        }

        if (gathering.CreatedByHeroId != request.ActorHeroId &&
            !CommunityAccess.CanModerate(server, membership, request.ActorHeroId))
        {
            throw new ForbiddenException("Só o organizador ou o RH encerram o evento.");
        }

        if (gathering.Status == GatheringStatus.Settled)
        {
            return gathering;
        }

        var type = await _community.GetGatheringTypeAsync(gathering.TypeId, cancellationToken)
                     ?? throw new InvalidOperationException("Tipo de evento ausente.");
        var enrollments = await _community.ListEnrollmentsAsync(gathering.Id, cancellationToken);
        var ratings = enrollments.Where(x => x.Rating is >= 1 and <= 5).Select(x => x.Rating!.Value).ToList();
        var average = ratings.Count == 0 ? 3d : ratings.Average();
        var organizerXp = Math.Round(type.OrganizerXp * (average / 5d), 2);

        foreach (var enrollment in enrollments)
        {
            await CommunityXp.AwardAsync(
                _ledger,
                enrollment.HeroId,
                XpSource.Gathering,
                type.AttendanceXp,
                $"gathering-attend:{gathering.Id}:{enrollment.HeroId}",
                gathering.Title,
                cancellationToken);
            if (enrollment.Role == GatheringRole.Organizer)
            {
                await CommunityXp.AwardAsync(
                    _ledger,
                    enrollment.HeroId,
                    XpSource.Gathering,
                    organizerXp,
                    $"gathering-host:{gathering.Id}:{enrollment.HeroId}",
                    $"organização ({average:0.0}/5)",
                    cancellationToken);
            }
        }

        gathering.Status = GatheringStatus.Settled;
        gathering.SettledAt = DateTimeOffset.UtcNow;
        await _community.SaveGatheringAsync(gathering, cancellationToken);
        return gathering;
    }
}
