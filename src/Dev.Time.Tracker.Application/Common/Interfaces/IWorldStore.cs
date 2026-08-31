using Dev.Time.Tracker.Domain.World;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IWorldStore
{
    Task<GameServer?> GetServerAsync(Guid id, CancellationToken cancellationToken);
    Task<GameServer?> GetServerByInviteAsync(string inviteCode, CancellationToken cancellationToken);
    Task SaveServerAsync(GameServer server, CancellationToken cancellationToken);
    Task<Guild?> GetGuildAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Guild>> ListGuildsAsync(Guid serverId, CancellationToken cancellationToken);
    Task SaveGuildAsync(Guild guild, CancellationToken cancellationToken);
    Task<Party?> GetPartyAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Party>> ListPartiesAsync(Guid guildId, CancellationToken cancellationToken);
    Task SavePartyAsync(Party party, CancellationToken cancellationToken);
    Task<Membership?> GetMembershipAsync(Guid heroId, Guid serverId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Membership>> ListMembershipsByHeroAsync(Guid heroId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Membership>> ListPartyMembersAsync(Guid partyId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Membership>> ListMembershipsByServerAsync(Guid serverId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Membership>> ListLeadersOfAsync(Guid heroId, Guid serverId, CancellationToken cancellationToken);
    Task SaveMembershipAsync(Membership membership, CancellationToken cancellationToken);
}
