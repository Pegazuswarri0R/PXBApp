using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using PXB.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("PXB", client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 PXBApp/1.0");
    client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
    client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("pt-BR,pt;q=0.9,en;q=0.8");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AutomaticDecompression = DecompressionMethods.All,
    AllowAutoRedirect = true
});

builder.Services.AddHttpClient("GitHub", client =>
{
    client.Timeout = TimeSpan.FromSeconds(12);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("PXBApp-WebUpdater/1.1.0");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
});

builder.Services.AddSingleton<PxbService>();
builder.Services.AddResponseCompression();

var app = builder.Build();

app.UseResponseCompression();
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api/pxb");

api.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    app = "PXB App",
    version = "1.1.0",
    apkAvailable = LocateApkPath() is not null,
    lanUrls = GetLocalNetworkUrls(app.Urls)
}));

api.MapGet("/update-check", async (IHttpClientFactory httpFactory, IMemoryCache cache, string? refresh, CancellationToken ct) =>
{
    const string currentVersion = "1.1.0";
    const string cacheKey = "pxb_github_latest_release";

    if (!IsRefresh(refresh) && cache.TryGetValue(cacheKey, out object? cached) && cached is not null)
        return Results.Ok(cached);

    try
    {
        var client = httpFactory.CreateClient("GitHub");
        using var resp = await client.GetAsync("https://api.github.com/repos/Pegazuswarri0R/PXBApp/releases/latest", ct);
        if (!resp.IsSuccessStatusCode)
        {
            return Results.Ok(new
            {
                currentVersion,
                latestVersion = currentVersion,
                updateAvailable = false,
                releaseName = $"PXB App v{currentVersion}",
                releaseUrl = "https://github.com/Pegazuswarri0R/PXBApp/releases/latest",
                statusMessage = $"PXB App v{currentVersion} já está atualizado."
            });
        }

        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var root = doc.RootElement;

        var tag = (root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "").TrimStart('v', 'V');
        var latestVersion = string.IsNullOrWhiteSpace(tag) ? currentVersion : tag;
        var releaseName = root.TryGetProperty("name", out var n) ? n.GetString() ?? $"PXB App v{latestVersion}" : $"PXB App v{latestVersion}";
        var releaseUrl = root.TryGetProperty("html_url", out var hu) ? hu.GetString() ?? "https://github.com/Pegazuswarri0R/PXBApp/releases/latest" : "https://github.com/Pegazuswarri0R/PXBApp/releases/latest";

        string? windowsSetupUrl = null, windowsPortableUrl = null, androidApkUrl = null, iosIpaUrl = null;
        if (root.TryGetProperty("assets", out var assets))
        {
            foreach (var a in assets.EnumerateArray())
            {
                var name = a.TryGetProperty("name", out var an) ? an.GetString() ?? "" : "";
                var url = a.TryGetProperty("browser_download_url", out var du) ? du.GetString() ?? "" : "";
                if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) windowsSetupUrl = url;
                else if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) windowsPortableUrl = url;
                else if (name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) androidApkUrl = url;
                else if (name.EndsWith(".ipa", StringComparison.OrdinalIgnoreCase)) iosIpaUrl = url;
            }
        }

        var hasUpdate = IsNewerSemVer(latestVersion, currentVersion);
        var payload = new
        {
            currentVersion,
            latestVersion,
            updateAvailable = hasUpdate,
            releaseName,
            releaseUrl,
            windowsSetupUrl,
            windowsPortableUrl,
            androidApkUrl,
            iosIpaUrl,
            statusMessage = hasUpdate
                ? $"Nova versão PXB v{latestVersion} disponível! Clique para atualizar em 1 clique."
                : $"PXB App v{currentVersion} já está na versão mais recente!"
        };

        cache.Set(cacheKey, payload, TimeSpan.FromMinutes(10));
        return Results.Ok(payload);
    }
    catch (Exception ex)
    {
        return Results.Ok(new
        {
            currentVersion,
            latestVersion = currentVersion,
            updateAvailable = false,
            error = true,
            releaseUrl = "https://github.com/Pegazuswarri0R/PXBApp/releases/latest",
            statusMessage = $"Não foi possível consultar atualizações: {ex.Message}"
        });
    }
});

app.MapMethods("/download/pxb-android.apk", ["GET", "HEAD"], () =>
{
    var apkPath = LocateApkPath();
    if (apkPath is null)
        return Results.NotFound(new { error = "APK ainda não compilado." });

    return Results.File(apkPath, "application/vnd.android.package-archive", "PXB-App.apk", enableRangeProcessing: true);
});

api.MapGet("/home", async (PxbService pxb, string? refresh, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await pxb.GetHomeAsync(IsRefresh(refresh), ct));
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Erro ao carregar a Home do PXB", detail: ex.Message, statusCode: 502);
    }
});

api.MapGet("/forums", async (PxbService pxb, string? refresh, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await pxb.GetForumsAsync(IsRefresh(refresh), ct));
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Erro ao carregar categorias do fórum", detail: ex.Message, statusCode: 502);
    }
});

api.MapGet("/forum", async (PxbService pxb, string? path, int? page, string? refresh, CancellationToken ct) =>
{
    try
    {
        var target = string.IsNullOrWhiteSpace(path) ? "/comunidade/index.php?forums/geral.18/" : path;
        return Results.Ok(await pxb.GetForumThreadsAsync(target, Math.Max(1, page ?? 1), IsRefresh(refresh), ct));
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Erro ao carregar tópicos", detail: ex.Message, statusCode: 502);
    }
});

api.MapGet("/whats-new", async (PxbService pxb, int? page, string? refresh, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await pxb.GetForumThreadsAsync("/comunidade/index.php?whats-new/posts/", Math.Max(1, page ?? 1), IsRefresh(refresh), ct));
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Erro ao carregar novos posts", detail: ex.Message, statusCode: 502);
    }
});

api.MapGet("/thread", async (PxbService pxb, string path, int? page, string? refresh, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(await pxb.GetThreadAsync(path, Math.Max(1, page ?? 1), IsRefresh(refresh), ct));
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Erro ao carregar tópico", detail: ex.Message, statusCode: 502);
    }
});

api.MapGet("/search", async (PxbService pxb, string q, CancellationToken ct) =>
{
    try
    {
        return Results.Ok(new
        {
            query = q,
            officialSearchUrl = $"{PxbService.BaseUrl}/comunidade/index.php?search/search&keywords={Uri.EscapeDataString(q)}",
            results = await pxb.QuickSearchAsync(q, ct)
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Erro ao pesquisar no PXB", detail: ex.Message, statusCode: 502);
    }
});

// SPA fallback
app.MapFallbackToFile("index.html");

app.Run();

static List<string> GetLocalNetworkUrls(ICollection<string> urls)
{
    var port = 5180;
    foreach (var u in urls)
    {
        if (Uri.TryCreate(u.Replace("+", "localhost").Replace("*", "localhost"), UriKind.Absolute, out var uri))
        {
            port = uri.Port;
            break;
        }
    }

    var results = new List<string>();
    try
    {
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up) continue;
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            foreach (var ip in ni.GetIPProperties().UnicastAddresses)
            {
                if (ip.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip.Address))
                {
                    results.Add($"http://{ip.Address}:{port}");
                }
            }
        }
    }
    catch { }

    return results.Distinct().ToList();
}

static bool IsRefresh(string? value) =>
    string.Equals(value, "1", StringComparison.OrdinalIgnoreCase) ||
    string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

static bool IsNewerSemVer(string latest, string current)
{
    static Version Parse(string raw)
    {
        var clean = new string(raw.TrimStart('v', 'V').TakeWhile(c => char.IsDigit(c) || c == '.').ToArray()).Trim('.');
        if (string.IsNullOrEmpty(clean)) return new Version(0, 0, 0);
        var dots = clean.Count(c => c == '.');
        var norm = dots == 0 ? clean + ".0.0" : dots == 1 ? clean + ".0" : clean;
        return Version.TryParse(norm, out var v) ? v : new Version(0, 0, 0);
    }
    return Parse(latest) > Parse(current);
}

static string? LocateApkPath()
{
    var candidates = new[]
    {
        Path.Combine(Directory.GetCurrentDirectory(), "PXB-App.apk"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "PXB-App.apk"),
        Path.Combine(AppContext.BaseDirectory, "PXB-App.apk"),
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "PXB-App.apk")
    };
    return candidates.Select(Path.GetFullPath).FirstOrDefault(File.Exists);
}
