using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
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
    apkAvailable = LocateApkPath() is not null,
    lanUrls = GetLocalNetworkUrls(app.Urls)
}));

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
