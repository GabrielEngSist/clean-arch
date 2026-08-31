using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.World;

namespace Dev.Time.Tracker.Application.Community;

public static class CommunityAccess
{
    public static async Task<(GameServer Server, Membership Membership)> RequireMemberAsync(
        IWorldStore world,
        Guid heroId,
        CancellationToken cancellationToken)
    {
        var memberships = await world.ListMembershipsByHeroAsync(heroId, cancellationToken);
        var membership = (memberships is [var firstItem, ..] ? firstItem : default)
                          ?? throw new ForbiddenException("Entre em um servidor (empresa) para usar o dashboard.");
        var server = await world.GetServerAsync(membership.ServerId, cancellationToken)
                     ?? throw new ArgumentException("Servidor não encontrado.");
        return (server, membership);
    }

    public static bool CanLead(GameServer server, Membership membership, Guid heroId) =>
        server.OwnerHeroId == heroId || membership.IsGuildLeader || membership.IsPartyLeader;

    public static bool CanModerate(GameServer server, Membership membership, Guid heroId) =>
        server.OwnerHeroId == heroId || membership.IsModerator;
}