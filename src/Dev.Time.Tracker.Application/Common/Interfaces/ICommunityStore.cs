using Dev.Time.Tracker.Domain.Community;

namespace Dev.Time.Tracker.Application.Common.Interfaces;

public interface ICommunityStore
{
    Task<GatheringType?> GetGatheringTypeAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<GatheringType>> ListGatheringTypesAsync(Guid? serverId, CancellationToken cancellationToken);
    Task SaveGatheringTypeAsync(GatheringType type, CancellationToken cancellationToken);

    Task<Gathering?> GetGatheringAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Gathering>> ListGatheringsAsync(Guid serverId, CancellationToken cancellationToken);
    Task SaveGatheringAsync(Gathering gathering, CancellationToken cancellationToken);

    Task<GatheringEnrollment?> GetEnrollmentAsync(Guid gatheringId, Guid heroId, CancellationToken cancellationToken);
    Task<IReadOnlyList<GatheringEnrollment>> ListEnrollmentsAsync(Guid gatheringId, CancellationToken cancellationToken);
    Task SaveEnrollmentAsync(GatheringEnrollment enrollment, CancellationToken cancellationToken);

    Task<IReadOnlyList<GatheringChallenge>> ListChallengesAsync(Guid gatheringId, CancellationToken cancellationToken);
    Task SaveChallengeAsync(GatheringChallenge challenge, CancellationToken cancellationToken);
    Task<GatheringChallenge?> GetChallengeAsync(Guid id, CancellationToken cancellationToken);
    Task<GatheringChallengeAnswer?> GetAnswerAsync(Guid challengeId, Guid heroId, CancellationToken cancellationToken);
    Task SaveAnswerAsync(GatheringChallengeAnswer answer, CancellationToken cancellationToken);

    Task<ForumThread?> GetThreadAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ForumThread>> ListThreadsAsync(Guid serverId, CancellationToken cancellationToken);
    Task SaveThreadAsync(ForumThread thread, CancellationToken cancellationToken);
    Task<IReadOnlyList<ForumPost>> ListPostsAsync(Guid threadId, CancellationToken cancellationToken);
    Task SavePostAsync(ForumPost post, CancellationToken cancellationToken);

    Task SaveSocialAsync(SocialNote note, CancellationToken cancellationToken);
    Task<IReadOnlyList<SocialNote>> ListSocialAsync(Guid serverId, CancellationToken cancellationToken);
}
