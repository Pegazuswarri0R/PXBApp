using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PXB.Desktop.Services;

public sealed class MobileServerManager : IDisposable
{
    private Process? _serverProcess;
    public const int DefaultPort = 5180;
    public string LocalUrl => $"http://127.0.0.1:{DefaultPort}";
    public string? LastError { get; private set; }

    public async Task<bool> EnsureStartedAsync()
    {
        LastError = null;
        if (await IsHealthyAsync())
            return true;

        var webProjectDir = LocateWebProjectDirectory();
        var webExe = LocateWebExe(webProjectDir);

        try
        {
            ProcessStartInfo psi;
            if (webExe is not null)
            {
                // Ensure WorkingDirectory points to the folder containing wwwroot
                var exeDir = Path.GetDirectoryName(webExe)!;
                var workingDir = Directory.Exists(Path.Combine(exeDir, "wwwroot"))
                    ? exeDir
                    : (webProjectDir ?? exeDir);

                psi = new ProcessStartInfo
                {
                    FileName = webExe,
                    Arguments = $"--urls http://0.0.0.0:{DefaultPort}",
                    WorkingDirectory = workingDir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true
                };
            }
            else if (webProjectDir is not null)
            {
                psi = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = $"run -c Release --no-launch-profile --urls http://0.0.0.0:{DefaultPort}",
                    WorkingDirectory = webProjectDir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true
                };
            }
            else
            {
                LastError = $"Pasta PXB.Web não encontrada a partir de: {AppContext.BaseDirectory}";
                return false;
            }

            _serverProcess = Process.Start(psi);
            if (_serverProcess is null)
            {
                LastError = "Falha ao iniciar o processo PXB.Web.";
                return false;
            }

            for (int i = 0; i < 40; i++)
            {
                await Task.Delay(250);
                if (await IsHealthyAsync()) return true;

                if (_serverProcess.HasExited)
                {
                    var err = await _serverProcess.StandardError.ReadToEndAsync();
                    LastError = string.IsNullOrWhiteSpace(err)
                        ? $"PXB.Web encerrou inesperadamente (código {_serverProcess.ExitCode})."
                        : err.Trim();
                    return false;
                }
            }

            LastError = "Tempo limite excedido aguardando o servidor responder na porta 5180.";
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }

        return false;
    }

    public async Task<bool> IsHealthyAsync()
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMilliseconds(900) };
            using var resp = await client.GetAsync($"{LocalUrl}/api/pxb/health");
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public static List<string> GetLanUrls()
    {
        var urls = new List<string>();
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var desc = (ni.Description + " " + ni.Name).ToLowerInvariant();
                if (desc.Contains("virtual") || desc.Contains("hyper-v") || desc.Contains("vethernet") ||
                    desc.Contains("loopback") || desc.Contains("wsl") || desc.Contains("docker") || desc.Contains("zerotier"))
                    continue;

                foreach (var ip in ni.GetIPProperties().UnicastAddresses)
                {
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip.Address))
                        urls.Add($"http://{ip.Address}:{DefaultPort}");
                }
            }
        }
        catch { }

        if (urls.Count == 0)
            urls.Add($"http://localhost:{DefaultPort}");

        return urls.Distinct().ToList();
    }

    private static string? LocateWebExe(string? webProjectDir)
    {
        var baseDir = AppContext.BaseDirectory;
        var candidates = new List<string>
        {
            Path.Combine(baseDir, "PXB.Web.exe"),
            Path.Combine(baseDir, "web", "PXB.Web.exe")
        };

        if (webProjectDir is not null)
        {
            candidates.Add(Path.Combine(webProjectDir, "bin", "Release", "net10.0", "PXB.Web.exe"));
            candidates.Add(Path.Combine(webProjectDir, "bin", "Debug", "net10.0", "PXB.Web.exe"));
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? LocateWebProjectDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 8 && dir is not null; i++)
        {
            var candidate = Path.Combine(dir.FullName, "PXB.Web");
            if (File.Exists(Path.Combine(candidate, "PXB.Web.csproj")))
                return candidate;
            dir = dir.Parent;
        }
        return null;
    }

    public void Dispose()
    {
        try
        {
            if (_serverProcess is { HasExited: false })
            {
                _serverProcess.Kill(entireProcessTree: true);
                _serverProcess.Dispose();
            }
        }
        catch { }
    }
}
