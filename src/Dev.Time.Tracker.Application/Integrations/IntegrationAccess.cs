using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.World;

namespace Dev.Time.Tracker.Application.Integrations;

public static class IntegrationAccess
{
    public static async Task EnsureCanManageAsync(
        IWorldStore world,
        Guid actorHeroId,
        Guid serverId,
        Guid? guildId,
        Guid? partyId,
        CancellationToken cancellationToken)
    {
        if (guildId is not null && partyId is not null)
        {
            throw new ArgumentException("Escolha guild ou party, não os dois.");
        }

        var server = await world.GetServerAsync(serverId, cancellationToken)
                     ?? throw new ArgumentException("Servidor não encontrado.");
        var membership = await world.GetMembershipAsync(actorHeroId, serverId, cancellationToken)
                         ?? throw new ForbiddenException("Você não pertence a este servidor.");

        if (server.OwnerHeroId == actorHeroId)
        {
            await EnsureScopeExistsAsync(world, serverId, guildId, partyId, cancellationToken);
            return;
        }

        if (partyId is not null)
        {
            var party = await world.GetPartyAsync(partyId.Value, cancellationToken)
                        ?? throw new ArgumentException("Party não encontrada.");
            var guild = await world.GetGuildAsync(party.GuildId, cancellationToken)
                        ?? throw new ArgumentException("Guild da party não encontrada.");
            if (guild.ServerId != serverId)
            {
                throw new ArgumentException("Party não pertence a este servidor.");
            }

            if (membership.PartyId == party.Id && membership.IsPartyLeader)
            {
                return;
            }

            if (membership.GuildId == guild.Id && membership.IsGuildLeader)
            {
                return;
            }

            throw new ForbiddenException("Só o líder da party, da guild ou o dono podem criar esta integração.");
        }

        if (guildId is not null)
        {
            var guild = await world.GetGuildAsync(guildId.Value, cancellationToken)
                        ?? throw new ArgumentException("Guild não encontrada.");
            if (guild.ServerId != serverId)
            {
                throw new ArgumentException("Guild não pertence a este servidor.");
            }

            if (membership.GuildId == guild.Id && membership.IsGuildLeader)
            {
                return;
            }

            throw new ForbiddenException("Só o líder da guild ou o dono podem criar esta integração.");
        }

        throw new ForbiddenException("Só o dono do servidor pode criar integração no nível da empresa.");
    }

    public static async Task EnsureScopeExistsAsync(
        IWorldStore world,
        Guid serverId,
        Guid? guildId,
        Guid? partyId,
        CancellationToken cancellationToken)
    {
        if (partyId is not null)
        {
            var party = await world.GetPartyAsync(partyId.Value, cancellationToken)
                        ?? throw new ArgumentException("Party não encontrada.");
            var guild = await world.GetGuildAsync(party.GuildId, cancellationToken)
                        ?? throw new ArgumentException("Guild da party não encontrada.");
            if (guild.ServerId != serverId)
            {
                throw new ArgumentException("Party não pertence a este servidor.");
            }
        }

        if (guildId is not null)
        {
            var guild = await world.GetGuildAsync(guildId.Value, cancellationToken)
                        ?? throw new ArgumentException("Guild não encontrada.");
            if (guild.ServerId != serverId)
            {
                throw new ArgumentException("Guild não pertence a este servidor.");
            }
        }
    }

    public static bool HeroInScope(Membership membership, Integration integration)
    {
        if (membership.ServerId != integration.ServerId)
        {
            return false;
        }

        if (integration.PartyId is not null)
        {
            return membership.PartyId == integration.PartyId;
        }

        if (integration.GuildId is not null)
        {
            return membership.GuildId == integration.GuildId;
        }

        return true;
    }
}
