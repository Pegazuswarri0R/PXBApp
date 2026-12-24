using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Microsoft.Extensions.Caching.Memory;
using PXB.Web.Models;

namespace PXB.Web.Services;

public sealed class PxbService
{
    public const string BaseUrl = "https://www.portalxbox.com.br";
    private readonly IHttpClientFactory _httpFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<PxbService> _logger;

    public PxbService(IHttpClientFactory httpFactory, IMemoryCache cache, ILogger<PxbService> logger)
    {
        _httpFactory = httpFactory;
        _cache = cache;
        _logger = logger;
    }

    private HttpClient CreateClient() => _httpFactory.CreateClient("PXB");

    public static string NormalizeUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return BaseUrl;
        raw = WebUtility.HtmlDecode(raw).Trim();
        if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return raw;
        if (raw.StartsWith("//"))
            return "https:" + raw;
        if (raw.StartsWith('/'))
            return BaseUrl + raw;
        return BaseUrl + "/" + raw;
    }

    public static string ToRelativePxbPath(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "/comunidade/";
        raw = WebUtility.HtmlDecode(raw).Trim();
        if (raw.StartsWith(BaseUrl, StringComparison.OrdinalIgnoreCase))
            raw = raw[BaseUrl.Length..];
        if (!raw.StartsWith('/'))
            raw = "/" + raw;
        return raw;
    }

    public static bool IsAllowedPxbPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        if (path.Contains("..", StringComparison.Ordinal)) return false;
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return Uri.TryCreate(path, UriKind.Absolute, out var uri) &&
                   uri.Host.EndsWith("portalxbox.com.br", StringComparison.OrdinalIgnoreCase);
        }
        return path.StartsWith('/');
    }

    private static string CleanText(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;
        return Regex.Replace(WebUtility.HtmlDecode(s), @"\s+", " ").Trim();
    }

    private async Task<string> FetchStringAsync(string relativeOrAbsoluteUrl, CancellationToken ct)
    {
        var url = NormalizeUrl(relativeOrAbsoluteUrl);
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            !uri.Host.EndsWith("portalxbox.com.br", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("URL não permitida.");
        }

        using var client = CreateClient();
        using var resp = await client.GetAsync(uri, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadAsStringAsync(ct);
    }

    public async Task<HomeData> GetHomeAsync(bool refresh, CancellationToken ct)
    {
        const string cacheKey = "pxb:home";
        if (!refresh && _cache.TryGetValue(cacheKey, out HomeData? cached) && cached is not null)
            return cached;

        var htmlTask = FetchStringAsync("/", ct);
        var upcomingTask = FetchUpcomingGamesAsync(ct);

        await Task.WhenAll(htmlTask, upcomingTask);

        var doc = new HtmlDocument();
        doc.LoadHtml(htmlTask.Result);

        // Featured topic
        FeaturedTopic? featured = null;
        var featNode = doc.DocumentNode.SelectSingleNode("//a[contains(@class,'featured-card')]");
        if (featNode is not null)
        {
            var bgStyle = featNode.SelectSingleNode(".//div[contains(@class,'featured-card-bg')]")?.GetAttributeValue("style", "") ?? "";
            var imgMatch = Regex.Match(bgStyle, @"url\(['""]?([^'""\)]+)['""]?\)");
            var featImg = imgMatch.Success ? NormalizeUrl(imgMatch.Groups[1].Value) : "";
            var featTitle = CleanText(featNode.SelectSingleNode(".//div[contains(@class,'featured-card-title')]")?.InnerText);
            var featSummary = CleanText(featNode.SelectSingleNode(".//div[contains(@class,'featured-card-summary')]")?.InnerText);
            var featAuthor = CleanText(featNode.SelectSingleNode(".//span[contains(@class,'featured-card-author')]")?.InnerText);
            var featDate = CleanText(featNode.SelectSingleNode(".//span[contains(@class,'featured-card-date')]")?.InnerText);
            var featAvatar = NormalizeUrl(featNode.SelectSingleNode(".//div[contains(@class,'featured-card-avatar')]//img")?.GetAttributeValue("src", ""));
            var featHref = ToRelativePxbPath(featNode.GetAttributeValue("href", "/comunidade/"));

            featured = new FeaturedTopic(featTitle, featSummary, featHref, featImg, featAuthor, featAvatar, featDate);
        }

        // Game Pass items
        var gamePass = new List<GamePassItem>();
        var gpNodes = doc.DocumentNode.SelectNodes("//div[contains(@class,'gamepass-scroll')]//a[contains(@class,'gp-card')]");
        if (gpNodes is not null)
        {
            foreach (var node in gpNodes.Take(24))
            {
                var title = CleanText(node.SelectSingleNode(".//div[contains(@class,'gp-card-title')]")?.InnerText);
                var img = node.SelectSingleNode(".//img")?.GetAttributeValue("src", "") ?? "";
                var href = node.GetAttributeValue("href", "");
                if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(img))
                    gamePass.Add(new GamePassItem(title, NormalizeUrl(img), NormalizeUrl(href)));
            }
        }

        // Latest discussions
        var topics = new List<TopicSummary>();
        var topicNodes = doc.DocumentNode.SelectNodes("//a[contains(@class,'topic-row')]");
        if (topicNodes is not null)
        {
            foreach (var row in topicNodes)
            {
                var href = ToRelativePxbPath(row.GetAttributeValue("href", ""));
                var title = CleanText(row.SelectSingleNode(".//span[contains(@class,'topic-title')]")?.InnerText);
                var avatar = row.SelectSingleNode(".//div[contains(@class,'topic-avatar')]//img")?.GetAttributeValue("src", "");
                var metaSpans = row.SelectNodes(".//div[contains(@class,'topic-meta')]/span");
                var author = metaSpans is { Count: > 0 } ? CleanText(metaSpans[0].InnerText) : "";
                var time = metaSpans is { Count: > 1 } ? CleanText(metaSpans[1].InnerText).TrimStart('·', ' ') : "";
                var statVal = CleanText(row.SelectSingleNode(".//div[contains(@class,'topic-stat-val')]")?.InnerText);
                var idMatch = Regex.Match(href, @"threads/(?:[^/]*\.)?(\d+)");
                var id = idMatch.Success ? idMatch.Groups[1].Value : Guid.NewGuid().ToString("N")[..8];

                topics.Add(new TopicSummary(
                    Id: id,
                    Title: title,
                    Url: StripUnreadSuffix(href),
                    UnreadUrl: href,
                    Prefix: "",
                    PrefixStyle: "",
                    Author: author,
                    AuthorAvatar: string.IsNullOrWhiteSpace(avatar) ? "" : NormalizeUrl(avatar),
                    Replies: statVal,
                    LastAuthor: author,
                    LastTime: time,
                    IsSticky: false,
                    IsLocked: false,
                    ForumName: "Fórum PXB"
                ));
            }
        }

        // Community stats
        var statNodes = doc.DocumentNode.SelectNodes("//div[contains(@class,'stats-bar')]//div[@class='stat']");
        string members = "20.400+", messages = "1.05M+", topicsCount = "40.400+", online = "—";
        if (statNodes is { Count: >= 4 })
        {
            members = CleanText(statNodes[0].SelectSingleNode(".//span[contains(@class,'stat-value')]")?.InnerText);
            messages = CleanText(statNodes[1].SelectSingleNode(".//span[contains(@class,'stat-value')]")?.InnerText);
            topicsCount = CleanText(statNodes[2].SelectSingleNode(".//span[contains(@class,'stat-value')]")?.InnerText);
            online = CleanText(statNodes[3].SelectSingleNode(".//span[contains(@class,'stat-value')]")?.InnerText);
        }

        var result = new HomeData(
            Featured: featured,
            GamePass: gamePass,
            UpcomingGames: upcomingTask.Result,
            LatestTopics: topics,
            Stats: new CommunityStats(members, messages, topicsCount, online),
            FetchedAt: DateTimeOffset.Now
        );

        _cache.Set(cacheKey, result, TimeSpan.FromSeconds(90));
        return result;
    }

    private async Task<List<UpcomingGame>> FetchUpcomingGamesAsync(CancellationToken ct)
    {
        var list = new List<UpcomingGame>();
        try
        {
            var json = await FetchStringAsync("/jogos/igdb_proxy.php?mode=upcoming", ct);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return list;

            foreach (var el in doc.RootElement.EnumerateArray().Take(16))
            {
                var id = el.TryGetProperty("id", out var idProp) && idProp.TryGetInt64(out var parsedId) ? parsedId : 0;
                var name = el.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                var cover = el.TryGetProperty("cover", out var c) ? c.GetString() ?? "" : "";
                var day = el.TryGetProperty("release_day", out var d) ? d.GetString() ?? "TBD" : "TBD";
                var month = el.TryGetProperty("release_month", out var m) ? m.GetString() ?? "" : "";
                var fullDate = el.TryGetProperty("full_date", out var fd) ? fd.GetString() ?? "" : "";

                var platforms = new List<string>();
                if (el.TryGetProperty("platforms", out var plats) && plats.ValueKind == JsonValueKind.Array)
                {
                    foreach (var p in plats.EnumerateArray())
                        if (p.GetString() is { Length: > 0 } ps) platforms.Add(ps);
                }

                var genres = new List<string>();
                if (el.TryGetProperty("genres", out var gens) && gens.ValueKind == JsonValueKind.Array)
                {
                    foreach (var g in gens.EnumerateArray())
                        if (g.GetString() is { Length: > 0 } gs) genres.Add(gs);
                }

                if (!string.IsNullOrWhiteSpace(name))
                {
                    list.Add(new UpcomingGame(id, name, cover, day, month, fullDate, platforms, genres, $"{BaseUrl}/jogos/jogo.php?id={id}"));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao carregar próximos lançamentos do PXB.");
        }
        return list;
    }

    public async Task<List<ForumCategory>> GetForumsAsync(bool refresh, CancellationToken ct)
    {
        const string cacheKey = "pxb:forums";
        if (!refresh && _cache.TryGetValue(cacheKey, out List<ForumCategory>? cached) && cached is not null)
            return cached;

        var html = await FetchStringAsync("/comunidade/", ct);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var categories = new List<ForumCategory>();
        var nodes = doc.DocumentNode.SelectNodes("//div[contains(@class,'node--forum')]");
        if (nodes is not null)
        {
            foreach (var node in nodes)
            {
                var titleLink = node.SelectSingleNode(".//h3[contains(@class,'node-title')]//a");
                if (titleLink is null) continue;

                var name = CleanText(titleLink.InnerText);
                var href = ToRelativePxbPath(titleLink.GetAttributeValue("href", ""));
                var desc = CleanText(node.SelectSingleNode(".//div[contains(@class,'node-description')]")?.InnerText);

                var cls = node.GetAttributeValue("class", "");
                var idMatch = Regex.Match(cls, @"node--id(\d+)");
                var id = idMatch.Success ? idMatch.Groups[1].Value : name.ToLowerInvariant();

                var pairs = node.SelectNodes(".//div[contains(@class,'node-stats')]//dl");
                var threadsCount = pairs is { Count: > 0 } ? CleanText(pairs[0].SelectSingleNode(".//dd")?.InnerText) : "—";
                var messagesCount = pairs is { Count: > 1 } ? CleanText(pairs[1].SelectSingleNode(".//dd")?.InnerText) : "—";

                var lastTitleNode = node.SelectSingleNode(".//a[contains(@class,'node-extra-title')]");
                var lastTitle = CleanText(lastTitleNode?.InnerText);
                var lastUrl = lastTitleNode is not null ? ToRelativePxbPath(lastTitleNode.GetAttributeValue("href", "")) : "";
                var lastAuthor = CleanText(node.SelectSingleNode(".//li[contains(@class,'node-extra-user')]")?.InnerText);
                var lastTime = CleanText(node.SelectSingleNode(".//time")?.InnerText);

                var accent = name.ToUpperInvariant() switch
                {
                    var n when n.Contains("PLAYSTATION") => "#0070D1",
                    var n when n.Contains("NINTENDO") => "#E60012",
                    var n when n.Contains("BOTECO") => "#F59E0B",
                    var n when n.Contains("AJUDA") || n.Contains("DÚVIDA") => "#38BDF8",
                    var n when n.Contains("APOIO") || n.Contains("NOVIDADES") => "#A855F7",
                    _ => "#3CAD08"
                };

                categories.Add(new ForumCategory(
                    Id: id,
                    Name: name,
                    Description: desc,
                    Url: href,
                    ThreadsCount: threadsCount,
                    MessagesCount: messagesCount,
                    LastPostTitle: lastTitle,
                    LastPostAuthor: lastAuthor,
                    LastPostTime: lastTime,
                    LastPostUrl: lastUrl,
                    Accent: accent
                ));
            }
        }

        _cache.Set(cacheKey, categories, TimeSpan.FromMinutes(2));
        return categories;
    }

    public async Task<ForumPage> GetForumThreadsAsync(string path, int page, bool refresh, CancellationToken ct)
    {
        if (!IsAllowedPxbPath(path))
            throw new InvalidOperationException("Caminho de fórum inválido.");

        var normalizedPath = ToRelativePxbPath(path);
        var pagedPath = BuildPagedPath(normalizedPath, page);
        var cacheKey = $"pxb:forum:{pagedPath}";

        if (!refresh && _cache.TryGetValue(cacheKey, out ForumPage? cached) && cached is not null)
            return cached;

        var html = await FetchStringAsync(pagedPath, ct);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var title = CleanText(doc.DocumentNode.SelectSingleNode("//h1[contains(@class,'p-title-value')]")?.InnerText);
        if (string.IsNullOrWhiteSpace(title))
            title = normalizedPath.Contains("whats-new", StringComparison.OrdinalIgnoreCase) ? "Novos Posts" : "Fórum PXB";

        var (currentPage, totalPages) = ExtractPagination(doc, page);

        var sticky = new List<TopicSummary>();
        var normal = new List<TopicSummary>();

        var rows = doc.DocumentNode.SelectNodes("//div[contains(@class,'structItem--thread')]");
        if (rows is not null)
        {
            foreach (var row in rows)
            {
                var topic = ParseTopicRow(row, title);
                if (topic is null) continue;
                if (topic.IsSticky) sticky.Add(topic);
                else normal.Add(topic);
            }
        }

        var result = new ForumPage(
            Title: title,
            Path: StripPageSuffix(normalizedPath),
            OfficialUrl: NormalizeUrl(pagedPath),
            CurrentPage: currentPage,
            TotalPages: totalPages,
            StickyTopics: sticky,
            Topics: normal,
            FetchedAt: DateTimeOffset.Now
        );

        _cache.Set(cacheKey, result, TimeSpan.FromSeconds(45));
        return result;
    }

    public async Task<ThreadPage> GetThreadAsync(string path, int page, bool refresh, CancellationToken ct)
    {
        if (!IsAllowedPxbPath(path))
            throw new InvalidOperationException("Caminho de tópico inválido.");

        var normalizedPath = ToRelativePxbPath(path);
        var pagedPath = page > 1 ? BuildPagedPath(StripUnreadSuffix(normalizedPath), page) : normalizedPath;
        var cacheKey = $"pxb:thread:{pagedPath}";

        if (!refresh && _cache.TryGetValue(cacheKey, out ThreadPage? cached) && cached is not null)
            return cached;

        var html = await FetchStringAsync(pagedPath, ct);
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var title = CleanText(doc.DocumentNode.SelectSingleNode("//h1[contains(@class,'p-title-value')]")?.InnerText);
        if (string.IsNullOrWhiteSpace(title)) title = "Tópico PXB";

        // Breadcrumb forum
        var crumbs = doc.DocumentNode.SelectNodes("//ul[contains(@class,'p-breadcrumbs')]/li/a");
        var forumName = "Fórum PXB";
        var forumPath = "/comunidade/index.php?forums/geral.18/";
        if (crumbs is { Count: > 0 })
        {
            var lastCrumb = crumbs[^1];
            var candidateHref = lastCrumb.GetAttributeValue("href", "");
            if (candidateHref.Contains("forums/", StringComparison.OrdinalIgnoreCase))
            {
                forumName = CleanText(lastCrumb.InnerText);
                forumPath = ToRelativePxbPath(candidateHref);
            }
        }

        var (currentPage, totalPages) = ExtractPagination(doc, page);

        // Metacritic block if present
        var metaNode = doc.DocumentNode.SelectSingleNode("//div[contains(@class,'metacritic-scores-wrap')]");
        var metacriticHtml = metaNode?.OuterHtml ?? "";

        var posts = new List<PostItem>();
        var postNodes = doc.DocumentNode.SelectNodes("//article[contains(@class,'message--post')]");
        if (postNodes is not null)
        {
            foreach (var post in postNodes)
            {
                var parsed = ParsePost(post);
                if (parsed is not null) posts.Add(parsed);
            }
        }

        var canonical = doc.DocumentNode.SelectSingleNode("//link[@rel='canonical']")?.GetAttributeValue("href", "");
        var cleanThreadPath = !string.IsNullOrWhiteSpace(canonical)
            ? StripPageSuffix(ToRelativePxbPath(canonical))
            : StripPageSuffix(StripUnreadSuffix(normalizedPath));

        var result = new ThreadPage(
            Title: title,
            ForumName: forumName,
            ForumPath: forumPath,
            ThreadPath: cleanThreadPath,
            OfficialUrl: NormalizeUrl(pagedPath),
            CurrentPage: currentPage,
            TotalPages: totalPages,
            MetacriticHtml: metacriticHtml,
            Posts: posts,
            FetchedAt: DateTimeOffset.Now
        );

        _cache.Set(cacheKey, result, TimeSpan.FromSeconds(45));
        return result;
    }

    public async Task<List<TopicSummary>> QuickSearchAsync(string query, CancellationToken ct)
    {
        var q = query.Trim();
        if (q.Length < 2) return [];

        // Combine live topics across main forums + whats-new for instant client-ready results
        var sources = new[]
        {
            "/comunidade/index.php?whats-new/posts/",
            "/comunidade/index.php?forums/geral.18/",
            "/comunidade/index.php?forums/geral.18/page-2",
            "/comunidade/index.php?forums/boteco.20/",
            "/comunidade/index.php?forums/d%C3%9Avidas-ajuda.30/"
        };

        var tasks = sources.Select(async src =>
        {
            try
            {
                var p = await GetForumThreadsAsync(src, 1, false, ct);
                return p.StickyTopics.Concat(p.Topics).ToList();
            }
            catch
            {
                return new List<TopicSummary>();
            }
        });

        var all = (await Task.WhenAll(tasks)).SelectMany(x => x);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var matches = new List<TopicSummary>();

        foreach (var item in all)
        {
            if (!seen.Add(item.Id)) continue;
            if (item.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                item.Author.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                item.Prefix.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(item);
            }
        }

        return matches;
    }

    private TopicSummary? ParseTopicRow(HtmlNode row, string defaultForumName)
    {
        var titleLink = row.SelectSingleNode(".//div[contains(@class,'structItem-title')]//a[@data-tp-primary='on']")
                        ?? row.SelectSingleNode(".//div[contains(@class,'structItem-title')]//a[contains(@href,'threads/')]");
        if (titleLink is null) return null;

        var title = CleanText(titleLink.InnerText);
        var href = ToRelativePxbPath(titleLink.GetAttributeValue("href", ""));

        var cls = row.GetAttributeValue("class", "");
        var idMatch = Regex.Match(cls, @"js-threadListItem-(\d+)");
        var id = idMatch.Success ? idMatch.Groups[1].Value : Regex.Match(href, @"(\d+)").Value;

        var prefixNode = row.SelectSingleNode(".//span[contains(@class,'label')]");
        var prefix = CleanText(prefixNode?.InnerText);
        var prefixCls = prefixNode?.GetAttributeValue("class", "") ?? "";
        var prefixStyle = prefixCls.Contains("green") ? "green"
            : prefixCls.Contains("red") ? "red"
            : prefixCls.Contains("blue") || prefixCls.Contains("sky") ? "blue"
            : prefixCls.Contains("orange") || prefixCls.Contains("yellow") ? "amber"
            : prefixCls.Contains("purple") ? "purple"
            : "neutral";

        var author = CleanText(row.GetAttributeValue("data-author", ""));
        if (string.IsNullOrWhiteSpace(author))
            author = CleanText(row.SelectSingleNode(".//ul[contains(@class,'structItem-parts')]//a[contains(@class,'username')]")?.InnerText);

        var avatar = row.SelectSingleNode(".//div[contains(@class,'structItem-iconContainer')]//img")?.GetAttributeValue("src", "");

        var replies = CleanText(row.SelectSingleNode(".//div[contains(@class,'pxb-topic-stat-val')]")?.InnerText);
        if (string.IsNullOrWhiteSpace(replies))
            replies = CleanText(row.SelectSingleNode(".//div[contains(@class,'structItem-cell--meta')]//dl[1]/dd")?.InnerText);

        var lastTime = CleanText(row.SelectSingleNode(".//div[contains(@class,'structItem-cell--latest')]//time")?.InnerText);
        if (string.IsNullOrWhiteSpace(lastTime))
            lastTime = CleanText(row.SelectSingleNode(".//li[contains(@class,'structItem-startDate')]//time")?.InnerText);
        if (string.IsNullOrWhiteSpace(lastTime))
            lastTime = CleanText(row.SelectSingleNode(".//time")?.InnerText);

        var lastAuthor = CleanText(row.SelectSingleNode(".//div[contains(@class,'structItem-cell--latest')]//a[contains(@class,'username')]")?.InnerText);
        if (string.IsNullOrWhiteSpace(lastAuthor)) lastAuthor = author;

        var isSticky = row.SelectSingleNode(".//i[contains(@class,'structItem-status--sticky')]") is not null;
        var isLocked = row.SelectSingleNode(".//i[contains(@class,'structItem-status--locked')]") is not null;

        var forumNode = row.SelectSingleNode(".//ul[contains(@class,'structItem-parts')]//a[contains(@href,'forums/')]");
        var forumName = forumNode is not null ? CleanText(forumNode.InnerText) : defaultForumName;

        var baseHref = StripUnreadSuffix(href);
        var unreadHref = baseHref.EndsWith('/') ? baseHref + "unread" : baseHref + "/unread";

        return new TopicSummary(
            Id: id,
            Title: title,
            Url: baseHref,
            UnreadUrl: unreadHref,
            Prefix: prefix,
            PrefixStyle: prefixStyle,
            Author: author,
            AuthorAvatar: string.IsNullOrWhiteSpace(avatar) ? "" : NormalizeUrl(avatar),
            Replies: string.IsNullOrWhiteSpace(replies) ? "0" : replies,
            LastAuthor: lastAuthor,
            LastTime: lastTime,
            IsSticky: isSticky,
            IsLocked: isLocked,
            ForumName: forumName
        );
    }

    private PostItem? ParsePost(HtmlNode article)
    {
        var postId = article.GetAttributeValue("data-content", "").Replace("post-", "");
        var author = CleanText(article.GetAttributeValue("data-author", ""));
        if (string.IsNullOrWhiteSpace(author))
            author = CleanText(article.SelectSingleNode(".//h4[contains(@class,'message-name')]")?.InnerText);

        var authorLink = article.SelectSingleNode(".//h4[contains(@class,'message-name')]//a")?.GetAttributeValue("href", "");
        var avatar = article.SelectSingleNode(".//div[contains(@class,'message-avatar')]//img")?.GetAttributeValue("src", "");
        var isOnline = article.SelectSingleNode(".//div[contains(@class,'message-avatar--online')]") is not null;
        var userTitle = CleanText(article.SelectSingleNode(".//h5[contains(@class,'message-userTitle')]")?.InnerText);
        var userBanner = CleanText(article.SelectSingleNode(".//div[contains(@class,'userBanner')]")?.InnerText);

        var gamertag = CleanText(article.SelectSingleNode(".//div[contains(@class,'pxb-post-pill-gt')]")?.InnerText);
        var gamerscore = CleanText(article.SelectSingleNode(".//div[contains(@class,'pxb-post-pill-score')]")?.InnerText);
        if (gamerscore.StartsWith('G'))
            gamerscore = gamerscore[1..].Trim();
        if (!gamerscore.Any(char.IsDigit))
            gamerscore = "";

        var timeNode = article.SelectSingleNode(".//header[contains(@class,'message-attribution')]//time");
        var dateText = CleanText(timeNode?.GetAttributeValue("title", "")) is { Length: > 0 } t ? t : CleanText(timeNode?.InnerText);
        var dateIso = timeNode?.GetAttributeValue("datetime", "") ?? "";

        var postNumLink = article.SelectSingleNode(".//ul[contains(@class,'message-attribution-opposite')]/li[last()]/a");
        var postNum = CleanText(postNumLink?.InnerText);
        var postHref = postNumLink?.GetAttributeValue("href", "") ?? $"/comunidade/index.php?posts/{postId}/";

        var bodyNode = article.SelectSingleNode(".//article[contains(@class,'message-body')]//div[contains(@class,'bbWrapper')]");
        var sanitizedHtml = bodyNode is not null ? SanitizePostHtml(bodyNode) : "";

        var reactions = CleanText(article.SelectSingleNode(".//a[contains(@class,'reactionsBar-link')]")?.InnerText);

        return new PostItem(
            PostId: postId,
            Number: string.IsNullOrWhiteSpace(postNum) ? "#?" : postNum,
            Author: author,
            AuthorUrl: string.IsNullOrWhiteSpace(authorLink) ? "" : NormalizeUrl(authorLink),
            AuthorAvatar: string.IsNullOrWhiteSpace(avatar) ? "" : NormalizeUrl(avatar),
            AuthorTitle: userTitle,
            AuthorBanner: userBanner,
            IsOnline: isOnline,
            Gamertag: gamertag,
            Gamerscore: gamerscore,
            DateText: dateText,
            DateIso: dateIso,
            ContentHtml: sanitizedHtml,
            ReactionsText: reactions,
            OfficialPostUrl: NormalizeUrl(postHref)
        );
    }

    private static string SanitizePostHtml(HtmlNode bbWrapper)
    {
        var clone = bbWrapper.CloneNode(true);

        // Remove scripts, styles, iframes not from trusted video hosts
        foreach (var bad in clone.SelectNodes(".//script|.//style|.//ins|.//form")?.ToList() ?? [])
            bad.Remove();

        foreach (var iframe in clone.SelectNodes(".//iframe")?.ToList() ?? [])
        {
            var src = iframe.GetAttributeValue("src", "");
            var ok = src.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) ||
                     src.Contains("youtu.be", StringComparison.OrdinalIgnoreCase) ||
                     src.Contains("twitch.tv", StringComparison.OrdinalIgnoreCase) ||
                     src.Contains("vimeo.com", StringComparison.OrdinalIgnoreCase) ||
                     src.Contains("store.steampowered.com", StringComparison.OrdinalIgnoreCase) ||
                     src.Contains("twitter.com", StringComparison.OrdinalIgnoreCase) ||
                     src.Contains("platform.twitter.com", StringComparison.OrdinalIgnoreCase);
            if (!ok) iframe.Remove();
            else
            {
                iframe.SetAttributeValue("loading", "lazy");
                iframe.SetAttributeValue("class", "pxb-embed-frame");
            }
        }

        // Fix relative URLs on images & make them clickable for lightbox
        foreach (var img in clone.SelectNodes(".//img")?.ToList() ?? [])
        {
            var src = img.GetAttributeValue("data-src", "");
            if (string.IsNullOrWhiteSpace(src)) src = img.GetAttributeValue("src", "");
            if (!string.IsNullOrWhiteSpace(src))
            {
                img.SetAttributeValue("src", NormalizeUrl(src));
                img.SetAttributeValue("loading", "lazy");
                img.Attributes.Remove("width");
                img.Attributes.Remove("height");
                if (!img.GetAttributeValue("class", "").Contains("smilie"))
                    img.AddClass("pxb-post-img");
            }
        }

        // Fix relative URLs on anchors and route internal PXB thread links
        foreach (var a in clone.SelectNodes(".//a")?.ToList() ?? [])
        {
            var href = a.GetAttributeValue("href", "");
            if (string.IsNullOrWhiteSpace(href)) continue;

            if (href.StartsWith('#')) continue;
            var full = NormalizeUrl(href);
            a.SetAttributeValue("href", full);
            a.SetAttributeValue("target", "_blank");
            a.SetAttributeValue("rel", "noopener noreferrer");

            if (full.Contains("portalxbox.com.br/comunidade/index.php?threads/", StringComparison.OrdinalIgnoreCase))
            {
                a.SetAttributeValue("data-pxb-thread", ToRelativePxbPath(full));
            }
        }

        // Make XenForo spoilers clean and interactive
        foreach (var spoiler in clone.SelectNodes(".//div[contains(@class,'bbCodeSpoiler')]")?.ToList() ?? [])
        {
            var btn = spoiler.SelectSingleNode(".//button[contains(@class,'bbCodeSpoiler-button')]");
            btn?.SetAttributeValue("onclick", "this.closest('.bbCodeSpoiler').classList.toggle('is-open')");
            btn?.SetAttributeValue("type", "button");
        }

        return clone.InnerHtml;
    }

    private static (int Current, int Total) ExtractPagination(HtmlDocument doc, int requestedPage)
    {
        var current = Math.Max(1, requestedPage);
        var total = current;

        var currNode = doc.DocumentNode.SelectSingleNode("//li[contains(@class,'pageNav-page--current')]/a");
        if (currNode is not null && int.TryParse(CleanText(currNode.InnerText), out var parsedCurr))
            current = parsedCurr;

        var pageLinks = doc.DocumentNode.SelectNodes("//ul[contains(@class,'pageNav-main')]//li[contains(@class,'pageNav-page')]/a");
        if (pageLinks is not null)
        {
            foreach (var link in pageLinks)
            {
                if (int.TryParse(CleanText(link.InnerText), out var num) && num > total)
                    total = num;
            }
        }

        return (current, Math.Max(current, total));
    }

    private static string StripUnreadSuffix(string path)
    {
        return Regex.Replace(path, @"/(unread|latest)/?$", "/", RegexOptions.IgnoreCase);
    }

    private static string StripPageSuffix(string path)
    {
        return Regex.Replace(path, @"/page-\d+/?$", "/", RegexOptions.IgnoreCase);
    }

    private static string BuildPagedPath(string path, int page)
    {
        if (page <= 1) return path;
        var clean = StripPageSuffix(path);
        if (clean.Contains("whats-new/posts/", StringComparison.OrdinalIgnoreCase))
        {
            return clean.Contains('?') && !clean.EndsWith("whats-new/posts/", StringComparison.OrdinalIgnoreCase)
                ? $"{clean}&page={page}"
                : $"{clean.TrimEnd('/')}/?page={page}";
        }
        return $"{clean.TrimEnd('/')}/page-{page}";
    }
}
