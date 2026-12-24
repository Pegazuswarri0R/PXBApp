namespace PXB.Web.Models;

public sealed record CommunityStats(
    string Members,
    string Messages,
    string Topics,
    string Online
);

public sealed record FeaturedTopic(
    string Title,
    string Summary,
    string Url,
    string ImageUrl,
    string Author,
    string AuthorAvatar,
    string Meta
);

public sealed record GamePassItem(
    string Title,
    string ImageUrl,
    string StoreUrl
);

public sealed record UpcomingGame(
    long Id,
    string Name,
    string Cover,
    string ReleaseDay,
    string ReleaseMonth,
    string FullDate,
    List<string> Platforms,
    List<string> Genres,
    string Url
);

public sealed record TopicSummary(
    string Id,
    string Title,
    string Url,
    string UnreadUrl,
    string Prefix,
    string PrefixStyle,
    string Author,
    string AuthorAvatar,
    string Replies,
    string LastAuthor,
    string LastTime,
    bool IsSticky,
    bool IsLocked,
    string ForumName
);

public sealed record HomeData(
    FeaturedTopic? Featured,
    List<GamePassItem> GamePass,
    List<UpcomingGame> UpcomingGames,
    List<TopicSummary> LatestTopics,
    CommunityStats Stats,
    DateTimeOffset FetchedAt
);

public sealed record ForumCategory(
    string Id,
    string Name,
    string Description,
    string Url,
    string ThreadsCount,
    string MessagesCount,
    string LastPostTitle,
    string LastPostAuthor,
    string LastPostTime,
    string LastPostUrl,
    string Accent
);

public sealed record ForumPage(
    string Title,
    string Path,
    string OfficialUrl,
    int CurrentPage,
    int TotalPages,
    List<TopicSummary> StickyTopics,
    List<TopicSummary> Topics,
    DateTimeOffset FetchedAt
);

public sealed record PostItem(
    string PostId,
    string Number,
    string Author,
    string AuthorUrl,
    string AuthorAvatar,
    string AuthorTitle,
    string AuthorBanner,
    bool IsOnline,
    string Gamertag,
    string Gamerscore,
    string DateText,
    string DateIso,
    string ContentHtml,
    string ReactionsText,
    string OfficialPostUrl
);

public sealed record ThreadPage(
    string Title,
    string ForumName,
    string ForumPath,
    string ThreadPath,
    string OfficialUrl,
    int CurrentPage,
    int TotalPages,
    string MetacriticHtml,
    List<PostItem> Posts,
    DateTimeOffset FetchedAt
);
