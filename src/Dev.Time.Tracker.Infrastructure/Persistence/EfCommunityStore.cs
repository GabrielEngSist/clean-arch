using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Dev.Time.Tracker.Infrastructure.Persistence;

public sealed class EfCommunityStore : ICommunityStore
{
    private readonly TrackerDbContext _db;

    public EfCommunityStore(TrackerDbContext db) => _db = db;

    public Task<GatheringType?> GetGatheringTypeAsync(Guid id, CancellationToken cancellationToken) =>
        _db.GatheringTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<GatheringType>> ListGatheringTypesAsync(Guid? serverId, CancellationToken cancellationToken) =>
        await _db.GatheringTypes.Where(x => x.ServerId == null || x.ServerId == serverId).ToListAsync(cancellationToken);

    public async Task SaveGatheringTypeAsync(GatheringType type, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.GatheringTypes, type, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Gathering?> GetGatheringAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Gatherings.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Gathering>> ListGatheringsAsync(Guid serverId, CancellationToken cancellationToken) =>
        await _db.Gatherings.Where(x => x.ServerId == serverId).ToListAsync(cancellationToken);

    public async Task SaveGatheringAsync(Gathering gathering, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.Gatherings, gathering, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<GatheringEnrollment?> GetEnrollmentAsync(Guid gatheringId, Guid heroId, CancellationToken cancellationToken) =>
        _db.GatheringEnrollments.FirstOrDefaultAsync(x => x.GatheringId == gatheringId && x.HeroId == heroId, cancellationToken);

    public async Task<IReadOnlyList<GatheringEnrollment>> ListEnrollmentsAsync(Guid gatheringId, CancellationToken cancellationToken) =>
        await _db.GatheringEnrollments.Where(x => x.GatheringId == gatheringId).ToListAsync(cancellationToken);

    public async Task SaveEnrollmentAsync(GatheringEnrollment enrollment, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.GatheringEnrollments, enrollment, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GatheringChallenge>> ListChallengesAsync(Guid gatheringId, CancellationToken cancellationToken) =>
        await _db.GatheringChallenges.Where(x => x.GatheringId == gatheringId).ToListAsync(cancellationToken);

    public async Task SaveChallengeAsync(GatheringChallenge challenge, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.GatheringChallenges, challenge, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<GatheringChallenge?> GetChallengeAsync(Guid id, CancellationToken cancellationToken) =>
        _db.GatheringChallenges.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<GatheringChallengeAnswer?> GetAnswerAsync(Guid challengeId, Guid heroId, CancellationToken cancellationToken) =>
        _db.GatheringChallengeAnswers.FirstOrDefaultAsync(x => x.ChallengeId == challengeId && x.HeroId == heroId, cancellationToken);

    public async Task SaveAnswerAsync(GatheringChallengeAnswer answer, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.GatheringChallengeAnswers, answer, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<ForumThread?> GetThreadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.ForumThreads.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ForumThread>> ListThreadsAsync(Guid serverId, CancellationToken cancellationToken) =>
        await _db.ForumThreads.Where(x => x.ServerId == serverId).ToListAsync(cancellationToken);

    public async Task SaveThreadAsync(ForumThread thread, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.ForumThreads, thread, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ForumPost>> ListPostsAsync(Guid threadId, CancellationToken cancellationToken) =>
        await _db.ForumPosts.Where(x => x.ThreadId == threadId).OrderBy(x => x.CreatedAt).ToListAsync(cancellationToken);

    public async Task SavePostAsync(ForumPost post, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.ForumPosts, post, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveSocialAsync(SocialNote note, CancellationToken cancellationToken)
    {
        await UpsertAsync(_db.SocialNotes, note, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SocialNote>> ListSocialAsync(Guid serverId, CancellationToken cancellationToken) =>
        await _db.SocialNotes.Where(x => x.ServerId == serverId).ToListAsync(cancellationToken);

    private static async Task UpsertAsync<T>(DbSet<T> set, T entity, CancellationToken cancellationToken) where T : class
    {
        var key = set.EntityType.FindPrimaryKey()?.Properties[0].PropertyInfo?.GetValue(entity);
        var tracked = key is null ? null : await set.FindAsync([key], cancellationToken);
        if (tracked is null)
        {
            set.Add(entity);
        }
        else
        {
            set.Entry(tracked).CurrentValues.SetValues(entity);
        }
    }
}
