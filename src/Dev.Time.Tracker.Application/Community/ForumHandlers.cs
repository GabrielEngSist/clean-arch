using Dev.Time.Tracker.Application.Common;
using Dev.Time.Tracker.Application.Common.Interfaces;
using Dev.Time.Tracker.Domain.Community;
using Dev.Time.Tracker.Domain.Experience;
using MediatR;

namespace Dev.Time.Tracker.Application.Community;

public sealed record CreateForumThreadCommand(
    Guid ActorHeroId,
    ForumThreadKind Kind,
    string Title,
    string Body,
    Guid? RelatedQuestId) : IRequest<ForumThread>;

public sealed class CreateForumThreadHandler : IRequestHandler<CreateForumThreadCommand, ForumThread>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;

    public CreateForumThreadHandler(IWorldStore world, ICommunityStore community)
    {
        _world = world;
        _community = community;
    }

    public async Task<ForumThread> Handle(CreateForumThreadCommand request, CancellationToken cancellationToken)
    {
        var (server, _) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var thread = new ForumThread
        {
            Id = Guid.CreateVersion7(),
            ServerId = server.Id,
            Kind = request.Kind,
            Title = request.Title.Trim(),
            Body = request.Body.Trim(),
            CreatedByHeroId = request.ActorHeroId,
            RelatedQuestId = request.RelatedQuestId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _community.SaveThreadAsync(thread, cancellationToken);
        return thread;
    }
}

public sealed record ReplyForumCommand(Guid ActorHeroId, Guid ThreadId, string Body) : IRequest<ForumPost>;

public sealed class ReplyForumHandler : IRequestHandler<ReplyForumCommand, ForumPost>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;
    private readonly IXpLedger _ledger;

    public ReplyForumHandler(IWorldStore world, ICommunityStore community, IXpLedger ledger)
    {
        _world = world;
        _community = community;
        _ledger = ledger;
    }

    public async Task<ForumPost> Handle(ReplyForumCommand request, CancellationToken cancellationToken)
    {
        var (server, _) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var thread = await _community.GetThreadAsync(request.ThreadId, cancellationToken)
                       ?? throw new ArgumentException("Tópico não encontrado.");
        if (thread.ServerId != server.Id)
        {
            throw new ForbiddenException("Tópico de outro servidor.");
        }

        var post = new ForumPost
        {
            Id = Guid.CreateVersion7(),
            ThreadId = thread.Id,
            HeroId = request.ActorHeroId,
            Body = request.Body.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _community.SavePostAsync(post, cancellationToken);

        var discussXp = thread.Kind == ForumThreadKind.Challenge ? 12 : 8;
        await CommunityXp.AwardAsync(
            _ledger,
            request.ActorHeroId,
            XpSource.Forum,
            discussXp,
            $"forum-discuss:{thread.Id}:{request.ActorHeroId}",
            thread.Title,
            cancellationToken);
        return post;
    }
}

public sealed record SolveForumCommand(Guid ActorHeroId, Guid ThreadId) : IRequest<ForumThread>;

public sealed class SolveForumHandler : IRequestHandler<SolveForumCommand, ForumThread>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;
    private readonly IXpLedger _ledger;

    public SolveForumHandler(IWorldStore world, ICommunityStore community, IXpLedger ledger)
    {
        _world = world;
        _community = community;
        _ledger = ledger;
    }

    public async Task<ForumThread> Handle(SolveForumCommand request, CancellationToken cancellationToken)
    {
        var (server, membership) = await CommunityAccess.RequireMemberAsync(_world, request.ActorHeroId, cancellationToken);
        var thread = await _community.GetThreadAsync(request.ThreadId, cancellationToken)
                       ?? throw new ArgumentException("Tópico não encontrado.");
        if (thread.ServerId != server.Id)
        {
            throw new ForbiddenException("Tópico de outro servidor.");
        }

        if (thread.Status == ForumThreadStatus.Solved)
        {
            return thread;
        }

        var posts = await _community.ListPostsAsync(thread.Id, cancellationToken);
        var solverId = posts.LastOrDefault()?.HeroId ?? request.ActorHeroId;
        if (thread.CreatedByHeroId != request.ActorHeroId &&
            solverId != request.ActorHeroId &&
            !CommunityAccess.CanModerate(server, membership, request.ActorHeroId))
        {
            throw new ForbiddenException("Quem abriu o tópico, o RH ou quem respondeu pode marcar como resolvido.");
        }

        thread.Status = ForumThreadStatus.Solved;
        thread.SolvedByHeroId = solverId;
        await _community.SaveThreadAsync(thread, cancellationToken);

        var solveXp = thread.Kind == ForumThreadKind.Challenge ? 80 : 40;
        await CommunityXp.AwardAsync(
            _ledger,
            solverId,
            XpSource.Challenge,
            solveXp,
            $"forum-solve:{thread.Id}",
            thread.Title,
            cancellationToken);
        return thread;
    }
}

public sealed record GetForumThreadQuery(Guid HeroId, Guid ThreadId) : IRequest<ForumThreadDetail?>;

public sealed record ForumThreadDetail(ForumThread Thread, IReadOnlyList<ForumPost> Posts);

public sealed class GetForumThreadHandler : IRequestHandler<GetForumThreadQuery, ForumThreadDetail?>
{
    private readonly IWorldStore _world;
    private readonly ICommunityStore _community;

    public GetForumThreadHandler(IWorldStore world, ICommunityStore community)
    {
        _world = world;
        _community = community;
    }

    public async Task<ForumThreadDetail?> Handle(GetForumThreadQuery request, CancellationToken cancellationToken)
    {
        var (server, _) = await CommunityAccess.RequireMemberAsync(_world, request.HeroId, cancellationToken);
        var thread = await _community.GetThreadAsync(request.ThreadId, cancellationToken);
        if (thread is null || thread.ServerId != server.Id)
        {
            return null;
        }

        var posts = await _community.ListPostsAsync(thread.Id, cancellationToken);
        return new ForumThreadDetail(thread, posts);
    }
}
