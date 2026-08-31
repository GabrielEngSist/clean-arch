using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.World;

using MediatR;

namespace Dev.Time.Tracker.Application.Integrations;

public sealed record CreateIntegrationCommand(
    Guid ActorHeroId,
    Guid ServerId,
    string Name,
    string SourceSlug,
    Guid? GuildId,
    Guid? PartyId) : IRequest<CreatedIntegration>;

public sealed record CreatedIntegration(Integration Integration, string ApiKey);

public sealed class CreateIntegrationHandler : IRequestHandler<CreateIntegrationCommand, CreatedIntegration>
{
    private readonly IIntegrationStore _integrations;
    private readonly IWorldStore _world;

    public CreateIntegrationHandler(IIntegrationStore integrations, IWorldStore world)
    {
        _integrations = integrations;
        _world = world;
    }

    public async Task<CreatedIntegration> Handle(CreateIntegrationCommand request, CancellationToken cancellationToken)
    {
        await IntegrationAccess.EnsureCanManageAsync(
            _world,
            request.ActorHeroId,
            request.ServerId,
            request.GuildId,
            request.PartyId,
            cancellationToken);

        var slug = request.SourceSlug.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException("Nome e sourceSlug são obrigatórios.");
        }

        var existing = await _integrations.GetByServerAndSlugAsync(request.ServerId, slug, cancellationToken);
        if (existing is not null && existing.RevokedAt is null)
        {
            throw new ArgumentException($"Já existe integração '{slug}' neste servidor.");
        }

        var (plaintext, prefix, hash) = ApiKeyFactory.Issue();
        if (existing is not null)
        {
            existing.Name = request.Name.Trim();
            existing.GuildId = request.GuildId;
            existing.PartyId = request.PartyId;
            existing.KeyPrefix = prefix;
            existing.KeyHash = hash;
            existing.Secret = plaintext;
            existing.RevokedAt = null;
            await _integrations.SaveAsync(existing, cancellationToken);
            return new CreatedIntegration(existing, plaintext);
        }

        var integration = new Integration
        {
            Id = Guid.CreateVersion7(),
            ServerId = request.ServerId,
            GuildId = request.GuildId,
            PartyId = request.PartyId,
            Name = request.Name.Trim(),
            SourceSlug = slug,
            KeyPrefix = prefix,
            KeyHash = hash,
            Secret = plaintext,
            CreatedByHeroId = request.ActorHeroId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _integrations.SaveAsync(integration, cancellationToken);
        return new CreatedIntegration(integration, plaintext);
    }
}

public sealed record ListIntegrationsQuery(Guid ActorHeroId, Guid ServerId) : IRequest<IReadOnlyList<Integration>>;

public sealed class ListIntegrationsHandler : IRequestHandler<ListIntegrationsQuery, IReadOnlyList<Integration>>
{
    private readonly IIntegrationStore _integrations;
    private readonly IWorldStore _world;

    public ListIntegrationsHandler(IIntegrationStore integrations, IWorldStore world)
    {
        _integrations = integrations;
        _world = world;
    }

    public async Task<IReadOnlyList<Integration>> Handle(ListIntegrationsQuery request, CancellationToken cancellationToken)
    {
        _ = await _world.GetMembershipAsync(request.ActorHeroId, request.ServerId, cancellationToken)
            ?? throw new ForbiddenException("Você não pertence a este servidor.");
        return await _integrations.ListByServerAsync(request.ServerId, cancellationToken);
    }
}

public sealed record RevokeIntegrationCommand(Guid ActorHeroId, Guid IntegrationId) : IRequest<Unit>;

public sealed class RevokeIntegrationHandler : IRequestHandler<RevokeIntegrationCommand, Unit>
{
    private readonly IIntegrationStore _integrations;
    private readonly IWorldStore _world;

    public RevokeIntegrationHandler(IIntegrationStore integrations, IWorldStore world)
    {
        _integrations = integrations;
        _world = world;
    }

    public async Task<Unit> Handle(RevokeIntegrationCommand request, CancellationToken cancellationToken)
    {
        var integration = await _integrations.GetByIdAsync(request.IntegrationId, cancellationToken)
                          ?? throw new ArgumentException("Integração não encontrada.");
        await IntegrationAccess.EnsureCanManageAsync(
            _world,
            request.ActorHeroId,
            integration.ServerId,
            integration.GuildId,
            integration.PartyId,
            cancellationToken);
        if (integration.RevokedAt is null)
        {
            integration.RevokedAt = DateTimeOffset.UtcNow;
            await _integrations.SaveAsync(integration, cancellationToken);
        }

        return Unit.Value;
    }
}