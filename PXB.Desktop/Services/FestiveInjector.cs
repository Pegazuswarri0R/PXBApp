using System.IO;
using System.Reflection;
using System.Text.Json;

namespace PXB.Desktop.Services;

public static class FestiveInjector
{
    private static readonly Lazy<string> FestiveCss = new(() => ReadEmbeddedText("PXB.Desktop.Assets.festive.css"));
    private static readonly Lazy<string> FestiveJs = new(() => ReadEmbeddedText("PXB.Desktop.Assets.festive.js"));
    private static readonly Lazy<string> LogoDataUri = new(() =>
    {
        var bytes = ReadEmbeddedBytes("PXB.Desktop.Assets.PXB.png");
        return bytes.Length > 0
            ? "data:image/png;base64," + Convert.ToBase64String(bytes)
            : "";
    });

    public static string GetDefaultSeasonalSkin()
    {
        var now = DateTime.Now;
        if (now.Month == 12 && now.Day <= 28) return "christmas";
        if ((now.Month == 12 && now.Day >= 29) || (now.Month == 1 && now.Day <= 6)) return "newyear";
        return "none";
    }

    public static string BuildApplyScript(string skin, bool snowAccumulate, bool forceWelcome)
    {
        var skinJson = JsonSerializer.Serialize(skin);
        var snowJson = snowAccumulate ? "true" : "false";
        var forceJson = forceWelcome ? "true" : "false";
        var cssJson = JsonSerializer.Serialize(FestiveCss.Value);
        var logoJson = JsonSerializer.Serialize(LogoDataUri.Value);

        return $@"
          (function() {{
            try {{
              if (typeof window.PXBAppSetFestive === 'function') {{
                window.PXBAppSetFestive({skinJson}, {snowJson}, {forceJson});
                return;
              }}

              let fst = document.getElementById('pxb-festive-style');
              if (!fst) {{
                fst = document.createElement('style');
                fst.id = 'pxb-festive-style';
                document.head.appendChild(fst);
              }}
              fst.textContent = {cssJson};

              if (!window.PXBFestive) {{
                {FestiveJs.Value}
              }}

              if (window.PXBFestive) {{
                window.PXBFestive.apply({{
                  skin: {skinJson},
                  snowAccumulate: {snowJson},
                  logoUrl: {logoJson},
                  forceWelcome: {forceJson}
                }});
              }}
            }} catch (e) {{}}
          }})();
        ";
    }

    public static string BuildTriggerFireworksScript()
    {
        return "if (window.PXBFestive) { window.PXBFestive.triggerFireworks('welcome', true); }";
    }

    private static string ReadEmbeddedText(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream is null) return "";
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static byte[] ReadEmbeddedBytes(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream is null) return [];
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
}
