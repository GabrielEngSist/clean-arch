using Dev.Time.Tracker.Domain.Quests;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface IQuestStore
{
    Task<QuestType?> GetTypeBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<QuestType>> ListTypesAsync(CancellationToken cancellationToken);
    Task SaveTypeAsync(QuestType questType, CancellationToken cancellationToken);
    Task<Quest?> GetByExternalAsync(string source, string externalId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Quest>> ListChildrenAsync(Guid parentQuestId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Quest>> ListOpenAsync(Guid heroId, Guid? partyId, CancellationToken cancellationToken);
    Task SaveQuestAsync(Quest quest, CancellationToken cancellationToken);
}
