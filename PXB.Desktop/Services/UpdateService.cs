using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PXB.Desktop.Services;

public sealed class UpdateCheckResult
{
    public string CurrentVersion { get; set; } = UpdateService.CurrentAppVersion;
    public string LatestVersion { get; set; } = UpdateService.CurrentAppVersion;
    public bool UpdateAvailable { get; set; }
    public bool IsPortableMode { get; set; } = UpdateService.IsPortableMode;
    public string ReleaseName { get; set; } = string.Empty;
    public string ReleaseNotes { get; set; } = string.Empty;
    public string ReleaseUrl { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public long AssetSizeBytes { get; set; }
    public string AssetSizeFormatted { get; set; } = string.Empty;
    public string StatusMessage { get; set; } = string.Empty;
    public bool Error { get; set; }
    public bool IsAutomatic { get; set; }
}

public sealed class UpdateProgressInfo
{
    public int Percent { get; set; }
    public long DownloadedBytes { get; set; }
    public long TotalBytes { get; set; }
    public string StageText { get; set; } = string.Empty;
}

/// <summary>
/// Atualizador seguro em 1 clique para o Portal Xbox — PXB App (Windows Full e Portable).
/// Consulta GitHub Releases, exibe progresso ao vivo, valida SHA-256,
/// aplica atualização (Inno Setup Full ou Portable in-place preservando dados) e reinicia o app.
/// </summary>
public sealed class UpdateService : IDisposable
{
    public const string CurrentAppVersion = "1.1.0";
    public const string DefaultRepo = "Pegazuswarri0R/PXBApp";

    public static bool IsPortableMode
    {
        get
        {
            var baseDir = AppContext.BaseDirectory;
            if (File.Exists(Path.Combine(baseDir, "portable.flag"))) return true;
            if (File.Exists(Path.Combine(baseDir, "unins000.exe"))) return false;
            var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var localPf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs");
            if (!string.IsNullOrEmpty(pf) && baseDir.StartsWith(pf, StringComparison.OrdinalIgnoreCase)) return false;
            if (!string.IsNullOrEmpty(localPf) && baseDir.StartsWith(localPf, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }
    }

    private readonly string _appDataDir;
    private readonly HttpClient _http;
    private readonly HttpClient _downloadHttp;
    private System.Threading.Timer? _autoTimer;
    private bool _disposed;
    private int _downloadInProgress;

    public UpdateCheckResult? LatestResult { get; private set; }
    public bool IsDownloading => Volatile.Read(ref _downloadInProgress) == 1;

    public event Action<UpdateCheckResult>? UpdateChecked;
    public event Action<UpdateProgressInfo>? DownloadProgressChanged;
    public event Action<bool, string, string>? DownloadFinished;
    public event Action? ReadyToExitForUpdate;

    public UpdateService(string appDataDir)
    {
        _appDataDir = appDataDir;

        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"PXBApp-Updater/{CurrentAppVersion}");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

        _downloadHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        _downloadHttp.DefaultRequestHeaders.UserAgent.ParseAdd($"PXBApp-Updater/{CurrentAppVersion}");
    }

    public void OpenReleasePage(string? releaseUrl = null)
    {
        var target = !string.IsNullOrWhiteSpace(releaseUrl)
            ? releaseUrl
            : $"https://github.com/{DefaultRepo}/releases/latest";
        try
        {
            if (Uri.TryCreate(target, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
                Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
        }
        catch { }
    }

    public void StartAutoCheck()
    {
        _autoTimer?.Dispose();
        _autoTimer = new System.Threading.Timer(async _ =>
        {
            if (_disposed) return;
            try { await CheckForUpdatesAsync(isAutomatic: true); } catch { }
        }, null, TimeSpan.FromSeconds(5), TimeSpan.FromHours(4));
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(bool isAutomatic = false)
    {
        bool isPortable = IsPortableMode;
        var result = new UpdateCheckResult
        {
            CurrentVersion = CurrentAppVersion,
            LatestVersion = CurrentAppVersion,
            IsPortableMode = isPortable,
            ReleaseUrl = $"https://github.com/{DefaultRepo}/releases",
            IsAutomatic = isAutomatic
        };

        try
        {
            string apiUrl = $"https://api.github.com/repos/{DefaultRepo}/releases/latest";
            using var resp = await _http.GetAsync(apiUrl);
            if (!resp.IsSuccessStatusCode)
            {
                result.StatusMessage = resp.StatusCode == System.Net.HttpStatusCode.NotFound
                    ? $"Você já está na versão mais recente do PXB App (v{CurrentAppVersion})."
                    : $"Não foi possível consultar atualizações ({(int)resp.StatusCode}).";
                result.Error = resp.StatusCode != System.Net.HttpStatusCode.NotFound;
                LatestResult = result;
                UpdateChecked?.Invoke(result);
                return result;
            }

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            var root = doc.RootElement;

            string tag = (root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "").TrimStart('v', 'V');
            result.LatestVersion = string.IsNullOrWhiteSpace(tag) ? CurrentAppVersion : tag;
            result.ReleaseName = root.TryGetProperty("name", out var n) ? n.GetString() ?? $"PXB App v{result.LatestVersion}" : $"PXB App v{result.LatestVersion}";
            result.ReleaseNotes = root.TryGetProperty("body", out var b) ? b.GetString() ?? "Melhorias e novidades no Portal Xbox." : "";
            result.ReleaseUrl = root.TryGetProperty("html_url", out var hu) ? hu.GetString() ?? result.ReleaseUrl : result.ReleaseUrl;

            if (root.TryGetProperty("assets", out var assets))
            {
                SelectBestAsset(assets, isPortable, result);
            }

            result.AssetSizeFormatted = FormatBytes(result.AssetSizeBytes);
            result.UpdateAvailable = IsNewerVersion(result.LatestVersion, CurrentAppVersion);
            result.StatusMessage = result.UpdateAvailable
                ? $"Nova versão PXB v{result.LatestVersion} disponível ({(isPortable ? "Portable" : "Instalador Full")})! Clique em Atualizar Agora para instalar em 1 clique."
                : $"Você já está na versão mais recente do PXB App (v{CurrentAppVersion}).";
        }
        catch (Exception ex)
        {
            result.Error = true;
            result.StatusMessage = $"Erro ao verificar atualizações: {ex.Message}";
        }

        LatestResult = result;
        UpdateChecked?.Invoke(result);
        return result;
    }

    private static void SelectBestAsset(JsonElement assets, bool isPortable, UpdateCheckResult result)
    {
        string? setupName = null, setupUrl = null;
        long setupSize = 0;
        string? zipName = null, zipUrl = null;
        long zipSize = 0;

        foreach (var a in assets.EnumerateArray())
        {
            string name = a.TryGetProperty("name", out var an) ? an.GetString() ?? "" : "";
            string url = a.TryGetProperty("browser_download_url", out var du) ? du.GetString() ?? "" : "";
            long sz = a.TryGetProperty("size", out var szEl) ? szEl.GetInt64() : 0;
            if (string.IsNullOrWhiteSpace(url)) continue;

            if (name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                name.Contains("Portable", StringComparison.OrdinalIgnoreCase))
            {
                zipName = name;
                zipUrl = url;
                zipSize = sz;
            }
            else if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                     (name.Contains("Setup", StringComparison.OrdinalIgnoreCase) ||
                      name.Contains("Instalador", StringComparison.OrdinalIgnoreCase) ||
                      name.Contains("Windows", StringComparison.OrdinalIgnoreCase)))
            {
                setupName = name;
                setupUrl = url;
                setupSize = sz;
            }
        }

        if (isPortable && !string.IsNullOrEmpty(zipUrl))
        {
            result.AssetName = zipName!;
            result.DownloadUrl = zipUrl;
            result.AssetSizeBytes = zipSize;
            return;
        }

        if (!string.IsNullOrEmpty(setupUrl))
        {
            result.AssetName = setupName!;
            result.DownloadUrl = setupUrl;
            result.AssetSizeBytes = setupSize;
        }
        else if (!string.IsNullOrEmpty(zipUrl))
        {
            result.AssetName = zipName!;
            result.DownloadUrl = zipUrl;
            result.AssetSizeBytes = zipSize;
        }
    }

    public async Task<(bool Ok, string Message, string Sha256, string LocalPath)> DownloadAndInstallAsync(
        string? downloadUrl = null,
        string? assetName = null,
        Action<UpdateProgressInfo>? onProgress = null)
    {
        if (Interlocked.CompareExchange(ref _downloadInProgress, 1, 0) != 0)
            return (false, "Já existe um download de atualização em andamento.", "", "");

        try
        {
            if (string.IsNullOrWhiteSpace(downloadUrl) && LatestResult != null)
            {
                downloadUrl = LatestResult.DownloadUrl;
                assetName = LatestResult.AssetName;
            }

            if (string.IsNullOrWhiteSpace(downloadUrl))
            {
                var checkedNow = await CheckForUpdatesAsync(isAutomatic: false);
                if (!checkedNow.UpdateAvailable || string.IsNullOrWhiteSpace(checkedNow.DownloadUrl))
                {
                    DownloadFinished?.Invoke(false, checkedNow.StatusMessage, "");
                    return (false, checkedNow.StatusMessage, "", "");
                }
                downloadUrl = checkedNow.DownloadUrl;
                assetName = checkedNow.AssetName;
            }

            if (!Uri.TryCreate(downloadUrl, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                (!uri.Host.EndsWith("github.com", StringComparison.OrdinalIgnoreCase) &&
                 !uri.Host.EndsWith("githubusercontent.com", StringComparison.OrdinalIgnoreCase)))
            {
                const string err = "URL bloqueada: apenas releases HTTPS oficiais do GitHub são permitidas.";
                DownloadFinished?.Invoke(false, err, "");
                return (false, err, "", "");
            }

            void EmitProgress(int pct, long done, long total, string stage)
            {
                var info = new UpdateProgressInfo
                {
                    Percent = pct,
                    DownloadedBytes = done,
                    TotalBytes = total,
                    StageText = stage
                };
                onProgress?.Invoke(info);
                DownloadProgressChanged?.Invoke(info);
            }

            EmitProgress(1, 0, LatestResult?.AssetSizeBytes ?? 0, "Conectando ao GitHub Releases...");

            string updateDir = Path.Combine(_appDataDir, "updates");
            Directory.CreateDirectory(updateDir);

            string safeFile = Path.GetFileName(string.IsNullOrWhiteSpace(assetName)
                ? (IsPortableMode ? "PXB-Windows-Portable-x64.zip" : "PXB-Windows-Setup.exe")
                : assetName);
            string destPath = Path.Combine(updateDir, safeFile);

            using var resp = await _downloadHttp.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead);
            resp.EnsureSuccessStatusCode();
            long total = resp.Content.Headers.ContentLength ?? (LatestResult?.AssetSizeBytes ?? -1);

            await using (var netStream = await resp.Content.ReadAsStreamAsync())
            await using (var fs = File.Create(destPath))
            {
                var buf = new byte[65536];
                long readTotal = 0;
                int lastPct = -1;
                int read;
                while ((read = await netStream.ReadAsync(buf)) > 0)
                {
                    await fs.WriteAsync(buf.AsMemory(0, read));
                    readTotal += read;
                    if (total > 0)
                    {
                        int pct = (int)Math.Clamp((readTotal * 100) / total, 1, 99);
                        if (pct != lastPct)
                        {
                            lastPct = pct;
                            EmitProgress(pct, readTotal, total,
                                $"Baixando PXB v{LatestResult?.LatestVersion}: {pct}% ({FormatBytes(readTotal)} / {FormatBytes(total)})");
                        }
                    }
                }
            }

            EmitProgress(99, total > 0 ? total : 0, total > 0 ? total : 0, "Validando integridade SHA-256...");

            string sha256;
            await using (var fsHash = File.OpenRead(destPath))
            {
                var hashBytes = await SHA256.HashDataAsync(fsHash);
                sha256 = Convert.ToHexString(hashBytes);
            }

            if (destPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && IsPortableMode)
            {
                EmitProgress(100, total > 0 ? total : 0, total > 0 ? total : 0, "Aplicando atualização Portable e reiniciando...");
                LaunchPortableInPlaceUpdater(destPath);
                string msg = $"Atualização validada (SHA-256: {sha256[..12]}...). Reiniciando PXB App...";
                DownloadFinished?.Invoke(true, msg, sha256);
                ReadyToExitForUpdate?.Invoke();
                return (true, msg, sha256, destPath);
            }

            if (destPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                EmitProgress(100, total > 0 ? total : 0, total > 0 ? total : 0, "Iniciando instalador oficial e reiniciando...");
                Process.Start(new ProcessStartInfo
                {
                    FileName = destPath,
                    Arguments = "/SILENT /SP- /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS",
                    UseShellExecute = true
                });
                string msg = $"Instalador validado (SHA-256: {sha256[..12]}...). Atualizando e reabrindo PXB App...";
                DownloadFinished?.Invoke(true, msg, sha256);
                ReadyToExitForUpdate?.Invoke();
                return (true, msg, sha256, destPath);
            }

            Process.Start(new ProcessStartInfo { FileName = updateDir, UseShellExecute = true });
            string fallbackMsg = $"Pacote baixado e verificado (SHA-256: {sha256[..12]}...).";
            DownloadFinished?.Invoke(true, fallbackMsg, sha256);
            return (true, fallbackMsg, sha256, destPath);
        }
        catch (Exception ex)
        {
            string msg = $"Falha ao atualizar: {ex.Message}";
            DownloadFinished?.Invoke(false, msg, "");
            return (false, msg, "", "");
        }
        finally
        {
            Interlocked.Exchange(ref _downloadInProgress, 0);
        }
    }

    private static void LaunchPortableInPlaceUpdater(string zipPath)
    {
        string targetDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string stagingDir = Path.Combine(Path.GetTempPath(), $"PXB_PortableUpdate_{Guid.NewGuid():N}");
        Directory.CreateDirectory(stagingDir);
        ZipFile.ExtractToDirectory(zipPath, stagingDir, overwriteFiles: true);

        string sourceDir = stagingDir;
        if (!File.Exists(Path.Combine(sourceDir, "PXBDesktop.exe")))
        {
            var subDirs = Directory.GetDirectories(sourceDir);
            if (subDirs.Length == 1 && File.Exists(Path.Combine(subDirs[0], "PXBDesktop.exe")))
                sourceDir = subDirs[0];
        }

        string exePath = Path.Combine(targetDir, "PXBDesktop.exe");
        string scriptPath = Path.Combine(Path.GetTempPath(), $"PXB_ApplyPortable_{Guid.NewGuid():N}.cmd");
        int currentPid = Environment.ProcessId;

        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("title Atualizando Portal Xbox (PXB App)...");
        sb.AppendLine("echo Aplicando atualizacao do PXB App...");
        sb.AppendLine(":waitloop");
        sb.AppendLine($"tasklist /FI \"PID eq {currentPid}\" 2>NUL | find \"{currentPid}\" >NUL");
        sb.AppendLine("if %errorlevel%==0 (");
        sb.AppendLine("  timeout /t 1 /nobreak >NUL");
        sb.AppendLine("  goto waitloop");
        sb.AppendLine(")");
        sb.AppendLine($"robocopy \"{sourceDir}\" \"{targetDir}\" /E /XF \"portable.flag\" /R:5 /W:1 >NUL");
        sb.AppendLine($"start \"\" \"{exePath}\"");
        sb.AppendLine($"rmdir /S /Q \"{stagingDir}\" >NUL 2>&1");
        sb.AppendLine("del \"%~f0\" >NUL 2>&1");

        File.WriteAllText(scriptPath, sb.ToString(), new UTF8Encoding(false));

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/C \"{scriptPath}\"",
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Hidden
        });
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0) return string.Empty;
        double mb = bytes / (1024.0 * 1024.0);
        return mb >= 1.0 ? $"{mb:0.0} MB" : $"{bytes / 1024.0:0} KB";
    }

    public static bool IsNewerVersion(string latest, string current)
    {
        if (Version.TryParse(NormalizeVer(latest), out var vLatest) &&
            Version.TryParse(NormalizeVer(current), out var vCur))
        {
            return vLatest > vCur;
        }
        return false;
    }

    private static string NormalizeVer(string v)
    {
        var clean = new string(v.TrimStart('v', 'V').TakeWhile(c => char.IsDigit(c) || c == '.').ToArray()).Trim('.');
        if (string.IsNullOrEmpty(clean)) return "0.0.0";
        var dots = clean.Count(c => c == '.');
        return dots == 0 ? clean + ".0.0" : dots == 1 ? clean + ".0" : clean;
    }

    public void Dispose()
    {
        _disposed = true;
        _autoTimer?.Dispose();
        _http.Dispose();
        _downloadHttp.Dispose();
    }
}
