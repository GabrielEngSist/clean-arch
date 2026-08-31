using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Domain.Experience;
using Dev.Time.Tracker.Domain.Progression;
using MediatR;

namespace Dev.Time.Tracker.Application.Community;

public sealed record SendSocialCommand(
    Guid ActorHeroId,
    Guid ToHeroId,
    SocialKind Kind,
    string Message) : IRequest<SocialNote>;

public sealed class SendSocialHandler : IRequestHandler<SendSocialCommand, SocialNote>
{
    private readonly IWorldStore _world;
    private readonly IHeroStore _heroes;
    private readonly ICommunityStore _community;
    private readonly IXpLedger _ledger;
    private readonly IInventoryStore _inventory;

    public SendSocialHandler(IWorldStore world, IHeroStore heroes, ICommunityStore community, IXpLedger ledger, IInventoryStore inventory)
    {
        _world = world;
        _heroes = heroes;
        _community = community;
        _ledger = ledger;
        _inventory = inventory;
    }

    public async Task<SocialNote> Handle(SendSocialCommand request, CancellationToken cancellationToken)
    {
        if (request.ActorHeroId == request.ToHeroId)
        {
            throw new ArgumentException("Escolha outro herói.");
        }

        var (server, membership) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var targetMembership = await _world.GetMembershipAsync(request.ToHeroId, server.Id, cancellationToken)
                               ?? throw new ArgumentException("O herói alvo não está nesta empresa.");

        if ((request.Kind is SocialKind.Gift or SocialKind.Opinion) &&
            !CommunityAccess.CanModerate(server, membership, request.ActorHeroId))
        {
            throw new ForbiddenException("Presentes e pareceres do RH são dos moderadores.");
        }

        _ = targetMembership;

        var note = new SocialNote
        {
            Id = Guid.CreateVersion7(),
            ServerId = server.Id,
            FromHeroId = request.ActorHeroId,
            ToHeroId = request.ToHeroId,
            Kind = request.Kind,
            Message = request.Message.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _community.SaveSocialAsync(note, cancellationToken);

        var target = await _heroes.GetByIdAsync(request.ToHeroId, cancellationToken)
                     ?? throw new ArgumentException("Herói alvo não encontrado.");
        var giver = await _heroes.GetByIdAsync(request.ActorHeroId, cancellationToken)
                     ?? throw new ArgumentException("Herói não encontrado.");

        if (request.Kind is SocialKind.Tip or SocialKind.Feedback)
        {
            target.Attributes = target.Attributes.Add(new HeroAttributes(Charisma: 1));
            giver.Attributes = giver.Attributes.Add(new HeroAttributes(Charisma: 1));
            await _heroes.SaveAsync(target, cancellationToken);
            await _heroes.SaveAsync(giver, cancellationToken);
            await CommunityXp.AwardAsync(_ledger, request.ActorHeroId, XpSource.Social, 5, $"social:{note.Id}:from", "dica/feedback", cancellationToken);
            await CommunityXp.AwardAsync(_ledger, request.ToHeroId, XpSource.Social, 5, $"social:{note.Id}:to", "dica/feedback", cancellationToken);
        }

        if (request.Kind == SocialKind.Gift)
        {
            await _inventory.SaveAsync(new InventoryItem
            {
                Id = Guid.CreateVersion7(),
                HeroId = request.ToHeroId,
                Name = request.Message.Trim(),
                Kind = "gift",
                EarnedOn = DateOnly.FromDateTime(DateTime.UtcNow),
                Issuer = "RH",
                ReviewStatus = CertificateReviewStatus.Approved
            }, cancellationToken);
            await CommunityXp.AwardAsync(_ledger, request.ToHeroId, XpSource.Gift, 15, $"gift:{note.Id}", "presente do RH", cancellationToken);
        }

        return note;
    }
}

public sealed record ReviewCertificateCommand(Guid ActorHeroId, Guid ItemId, bool Approve) : IRequest<InventoryItem>;

public sealed class ReviewCertificateHandler : IRequestHandler<ReviewCertificateCommand, InventoryItem>
{
    private readonly IWorldStore _world;
    private readonly IInventoryStore _inventory;
    private readonly IHeroStore _heroes;

    public ReviewCertificateHandler(IWorldStore world, IInventoryStore inventory, IHeroStore heroes)
    {
        _world = world;
        _inventory = inventory;
        _heroes = heroes;
    }

    public async Task<InventoryItem> Handle(ReviewCertificateCommand request, CancellationToken cancellationToken)
    {
        var (server, membership) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var item = await _inventory.GetByIdAsync(request.ItemId, cancellationToken)
                    ?? throw new ArgumentException("Certificado não encontrado.");
        var ownerMembership = await _world.GetMembershipAsync(item.HeroId, server.Id, cancellationToken)
                               ?? throw new ArgumentException("O herói deste certificado não está no servidor.");

        if (item.ReviewStatus == CertificateReviewStatus.PendingLeader)
        {
            if (!CommunityAccess.CanLead(server, membership, request.ActorHeroId))
            {
                throw new ForbiddenException("Só líderes aceitam o certificado nesta etapa.");
            }

            if (membership.PartyId is not null && ownerMembership.PartyId != membership.PartyId &&
                membership.GuildId is not null && ownerMembership.GuildId != membership.GuildId &&
                server.OwnerHeroId != request.ActorHeroId)
            {
                throw new ForbiddenException("Aceite certificados da sua guild ou party.");
            }

            item.ReviewStatus = request.Approve ? CertificateReviewStatus.PendingHr : CertificateReviewStatus.Rejected;
            item.LeaderReviewedByHeroId = request.ActorHeroId;
            await _inventory.SaveAsync(item, cancellationToken);
            return item;
        }

        if (item.ReviewStatus == CertificateReviewStatus.PendingHr)
        {
            if (!CommunityAccess.CanModerate(server, membership, request.ActorHeroId))
            {
                throw new ForbiddenException("O RH revisa depois do líder.");
            }

            item.ReviewStatus = request.Approve ? CertificateReviewStatus.Approved : CertificateReviewStatus.Rejected;
            item.HrReviewedByHeroId = request.ActorHeroId;
            await _inventory.SaveAsync(item, cancellationToken);
            return item;
        }

        _ = _heroes;
        throw new ArgumentException("Este certificado já foi revisado.");
    }
}
