using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using PXB.Desktop.Models;
using PXB.Desktop.Services;

namespace PXB.Desktop;

public partial class MainWindow : Window
{
    private const string HomeUrl = "https://www.portalxbox.com.br/";
    private readonly string _appDataDir;
    private readonly string _bookmarksPath;
    private readonly string _settingsPath;
    private readonly MobileServerManager _mobileServer = new();
    private readonly UpdateService _updateService;
    private UpdateToastWindow? _updateToast;
    private System.Windows.Threading.DispatcherTimer? _bannerAutoHideTimer;

    private List<BookmarkItem> _bookmarks = [];
    private bool _isAmoled;
    private bool _isMobilePreview;
    private bool _isReaderMode;
    private bool _sidebarVisible = true;
    private double _zoomFactor = 1.0;
    private string _festiveSkin = FestiveInjector.GetDefaultSeasonalSkin();
    private bool _snowAccumulate = true;

    private sealed class DesktopSettings
    {
        public bool IsAmoled { get; set; }
        public string? FestiveSkin { get; set; }
        public bool SnowAccumulate { get; set; } = true;
    }

    public MainWindow()
    {
        InitializeComponent();
        _appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PXBApp");
        Directory.CreateDirectory(_appDataDir);
        _bookmarksPath = Path.Combine(_appDataDir, "bookmarks.json");
        _settingsPath = Path.Combine(_appDataDir, "settings.json");
        _updateService = new UpdateService(_appDataDir);
        WireUpdateService();

        LoadSettings();
        LoadBookmarks();
        ApplyFestiveChromeUi();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var userDataDir = Path.Combine(_appDataDir, "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, userDataDir);
            await Browser.EnsureCoreWebView2Async(env);

            var core = Browser.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = true;
            core.Settings.IsZoomControlEnabled = true;

            core.NavigationStarting += Core_NavigationStarting;
            core.NavigationCompleted += Core_NavigationCompleted;
            core.DocumentTitleChanged += (_, _) => UpdateHeaderState();
            core.SourceChanged += (_, _) => UpdateHeaderState();
            core.NewWindowRequested += Core_NewWindowRequested;
            core.WebMessageReceived += Core_WebMessageReceived;

            core.Navigate(HomeUrl);
            SplashOverlay.Visibility = Visibility.Collapsed;
            _updateService.StartAutoCheck();
        }
        catch (Exception ex)
        {
            SplashOverlay.Visibility = Visibility.Collapsed;
            MessageBox.Show(
                "Não foi possível inicializar o Microsoft Edge WebView2.\n" +
                "Verifique se o WebView2 Runtime está instalado no Windows.\n\nDetalhes: " + ex.Message,
                "PXB App", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Core_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        LoadBar.Visibility = Visibility.Visible;
        LoadBar.IsIndeterminate = true;
    }

    private async void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        LoadBar.IsIndeterminate = false;
        LoadBar.Visibility = Visibility.Collapsed;
        UpdateHeaderState();

        if (Browser.CoreWebView2 is null) return;
        var currentUrl = Browser.CoreWebView2.Source ?? "";
        if (currentUrl.Contains("portalxbox.com.br", StringComparison.OrdinalIgnoreCase))
        {
            await InjectPxbEnhancementsAsync();
            await RefreshLoginStateAsync();
        }
        else if (currentUrl.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                 currentUrl.Contains("localhost", StringComparison.OrdinalIgnoreCase))
        {
            await InjectFestiveAsync(forceWelcome: false);
        }
    }

    private async Task RefreshLoginStateAsync()
    {
        if (Browser.CoreWebView2 is null) return;
        bool isLoggedIn = false;
        string? username = null;

        try
        {
            var cookies = await Browser.CoreWebView2.CookieManager.GetCookiesAsync("https://www.portalxbox.com.br");
            if (cookies.Any(c => string.Equals(c.Name, "xf_user", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Value)))
            {
                isLoggedIn = true;
            }
        }
        catch { }

        try
        {
            var probeJson = await Browser.CoreWebView2.ExecuteScriptAsync(@"
                (function() {
                    const xf = document.documentElement.getAttribute('data-logged-in');
                    const homeLogged = document.body && !document.body.classList.contains('logged-out') && !!document.querySelector('.nav-hamburger--user, .exo-card, .nav-user-avatar');
                    const logged = xf === 'true' || homeLogged;
                    const nameEl = document.querySelector('.p-navgroup-link--user .p-navgroup-linkText, .nav-hamburger-name, .exo-name');
                    const name = nameEl ? nameEl.textContent.trim() : '';
                    return { logged, name };
                })()
            ");
            using var doc = JsonDocument.Parse(probeJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("logged", out var l) && l.ValueKind == JsonValueKind.True)
                    isLoggedIn = true;
                if (doc.RootElement.TryGetProperty("name", out var n) && n.GetString() is { Length: > 0 } nm)
                    username = nm;
            }
        }
        catch { }

        BtnLogin.Visibility = isLoggedIn ? Visibility.Collapsed : Visibility.Visible;
        LoggedAccountPanel.Visibility = isLoggedIn ? Visibility.Visible : Visibility.Collapsed;
        if (isLoggedIn)
        {
            BtnMyAccount.Content = string.IsNullOrWhiteSpace(username)
                ? "🟢  Minha Conta"
                : $"🟢  {(username.Length > 15 ? username[..15] + "…" : username)}";
        }
    }

    private void Core_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        if (e.Uri.Contains("portalxbox.com.br", StringComparison.OrdinalIgnoreCase))
        {
            e.Handled = true;
            Browser.CoreWebView2.Navigate(e.Uri);
        }
        else
        {
            e.Handled = true;
            try
            {
                Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true });
            }
            catch { }
        }
    }

    private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            if (!doc.RootElement.TryGetProperty("type", out var t)) return;
            var msgType = t.GetString();

            if (msgType == "openOfficial" &&
                doc.RootElement.TryGetProperty("url", out var urlProp) && urlProp.GetString() is { Length: > 0 } url)
            {
                _isReaderMode = false;
                BtnModeToggle.Content = "⚡ Modo Leitor";
                Browser.CoreWebView2.Navigate(url);
            }
            else if (msgType == "festiveChanged")
            {
                if (doc.RootElement.TryGetProperty("skin", out var skinProp) && skinProp.GetString() is { } s)
                    _festiveSkin = s is "christmas" or "newyear" ? s : "none";
                if (doc.RootElement.TryGetProperty("snowAccumulate", out var snowProp) &&
                    (snowProp.ValueKind == JsonValueKind.True || snowProp.ValueKind == JsonValueKind.False))
                    _snowAccumulate = snowProp.GetBoolean();
                SaveSettings();
                ApplyFestiveChromeUi();
            }
            else if (msgType == "triggerOneClickUpdate")
            {
                _ = HandleOneClickUpdateAsync();
            }
        }
        catch { }
    }

    private async Task InjectPxbEnhancementsAsync()
    {
        if (Browser.CoreWebView2 is null) return;

        var amoledCss = _isAmoled
            ? ":root, body, .p-pageWrapper, .p-body { --bg:#000000 !important; --bg2:#07090d !important; --bg3:#0d1017 !important; background:#000000 !important; }"
            : "";

        var css = $@"
          ::-webkit-scrollbar {{ width: 9px; height: 9px; }}
          ::-webkit-scrollbar-track {{ background: #0e1118; }}
          ::-webkit-scrollbar-thumb {{ background: #263044; border-radius: 99px; }}
          ::-webkit-scrollbar-thumb:hover {{ background: #3CAD08; }}
          .cookie-banner {{ display: none !important; }}
          {amoledCss}
        ";

        var js = $@"
          (function() {{
            let st = document.getElementById('pxb-desktop-style');
            if (!st) {{
              st = document.createElement('style');
              st.id = 'pxb-desktop-style';
              document.head.appendChild(st);
            }}
            st.textContent = {JsonSerializer.Serialize(css)};

            if (!document.getElementById('pxb-float-top')) {{
              const btn = document.createElement('button');
              btn.id = 'pxb-float-top';
              btn.textContent = '↑';
              btn.title = 'Voltar ao topo';
              Object.assign(btn.style, {{
                position: 'fixed', right: '20px', bottom: '22px', zIndex: '9999',
                width: '42px', height: '42px', borderRadius: '50%',
                border: '1px solid rgba(60,173,8,0.5)', background: '#3CAD08',
                color: '#fff', fontSize: '18px', fontWeight: '800', cursor: 'pointer',
                boxShadow: '0 8px 24px rgba(60,173,8,0.35)', display: 'none'
              }});
              btn.onclick = () => window.scrollTo({{ top: 0, behavior: 'smooth' }});
              document.body.appendChild(btn);
              window.addEventListener('scroll', () => {{
                btn.style.display = window.scrollY > 450 ? 'block' : 'none';
              }}, {{ passive: true }});
            }}
          }})();
        ";

        try { await Browser.CoreWebView2.ExecuteScriptAsync(js); } catch { }
        await InjectFestiveAsync(forceWelcome: false);
    }

    private async Task InjectFestiveAsync(bool forceWelcome)
    {
        if (Browser.CoreWebView2 is null) return;
        try
        {
            var script = FestiveInjector.BuildApplyScript(_festiveSkin, _snowAccumulate, forceWelcome);
            await Browser.CoreWebView2.ExecuteScriptAsync(script);
        }
        catch { }
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var cfg = JsonSerializer.Deserialize<DesktopSettings>(File.ReadAllText(_settingsPath));
                if (cfg is not null)
                {
                    _isAmoled = cfg.IsAmoled;
                    _festiveSkin = cfg.FestiveSkin is "none" or "christmas" or "newyear"
                        ? cfg.FestiveSkin
                        : FestiveInjector.GetDefaultSeasonalSkin();
                    _snowAccumulate = cfg.SnowAccumulate;
                    Background = new SolidColorBrush(_isAmoled ? Colors.Black : (Color)ColorConverter.ConvertFromString("#0E1118"));
                }
            }
        }
        catch { }
    }

    private void SaveSettings()
    {
        try
        {
            var cfg = new DesktopSettings
            {
                IsAmoled = _isAmoled,
                FestiveSkin = _festiveSkin,
                SnowAccumulate = _snowAccumulate
            };
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private void ApplyFestiveChromeUi()
    {
        var isXmas = _festiveSkin == "christmas";
        var isNy = _festiveSkin == "newyear";

        TitleSantaHat.Visibility = isXmas ? Visibility.Visible : Visibility.Collapsed;
        SplashSantaHat.Visibility = isXmas ? Visibility.Visible : Visibility.Collapsed;
        TitleNewYearBadge.Visibility = isNy ? Visibility.Visible : Visibility.Collapsed;

        BtnFestive.Content = isXmas ? "🎄" : isNy ? "🎆" : "✨";
        BtnFestive.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(
            isXmas ? "#DC2626" : isNy ? "#FFD700" : "#1E2535"));

        MenuSkinNone.Header = (_festiveSkin == "none" ? "✓ " : "   ") + "⚪  Tema Padrão (Sem efeito festivo)";
        MenuSkinChristmas.Header = (isXmas ? "✓ " : "   ") + "🎄  Skin de Natal (Gorro + Neve)";
        MenuSkinNewYear.Header = (isNy ? "✓ " : "   ") + "🎆  Ano Novo 2027 (Fogos + Champanhe)";
        MenuSnowAccumulate.IsChecked = _snowAccumulate;
        MenuSnowAccumulate.IsEnabled = isXmas;
        MenuTriggerFireworks.IsEnabled = isNy;
    }

    private void BtnFestive_Click(object sender, RoutedEventArgs e)
    {
        ApplyFestiveChromeUi();
        if (BtnFestive.ContextMenu is not null)
        {
            BtnFestive.ContextMenu.PlacementTarget = BtnFestive;
            BtnFestive.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            BtnFestive.ContextMenu.IsOpen = true;
        }
    }

    private async void MenuSkinNone_Click(object sender, RoutedEventArgs e)
    {
        _festiveSkin = "none";
        SaveSettings();
        ApplyFestiveChromeUi();
        await InjectFestiveAsync(forceWelcome: false);
    }

    private async void MenuSkinChristmas_Click(object sender, RoutedEventArgs e)
    {
        _festiveSkin = "christmas";
        SaveSettings();
        ApplyFestiveChromeUi();
        await InjectFestiveAsync(forceWelcome: false);
    }

    private async void MenuSnowAccumulate_Click(object sender, RoutedEventArgs e)
    {
        _snowAccumulate = MenuSnowAccumulate.IsChecked;
        SaveSettings();
        ApplyFestiveChromeUi();
        await InjectFestiveAsync(forceWelcome: false);
    }

    private async void MenuSkinNewYear_Click(object sender, RoutedEventArgs e)
    {
        _festiveSkin = "newyear";
        SaveSettings();
        ApplyFestiveChromeUi();
        await InjectFestiveAsync(forceWelcome: true);
    }

    private async void MenuTriggerFireworks_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 is null) return;
        try { await Browser.CoreWebView2.ExecuteScriptAsync(FestiveInjector.BuildTriggerFireworksScript()); } catch { }
    }

    private async void TitleNewYearBadge_Click(object sender, MouseButtonEventArgs e)
    {
        if (Browser.CoreWebView2 is null) return;
        try { await Browser.CoreWebView2.ExecuteScriptAsync(FestiveInjector.BuildTriggerFireworksScript()); } catch { }
    }

    private void UpdateHeaderState()
    {
        if (Browser.CoreWebView2 is null) return;
        var title = Browser.CoreWebView2.DocumentTitle;
        var url = Browser.CoreWebView2.Source ?? "";
        TxtPageTitle.Text = string.IsNullOrWhiteSpace(title) ? "Portal Xbox" : title;
        BtnBack.IsEnabled = Browser.CoreWebView2.CanGoBack;
        BtnForward.IsEnabled = Browser.CoreWebView2.CanGoForward;

        var saved = _bookmarks.Any(b => string.Equals(b.Url, url, StringComparison.OrdinalIgnoreCase));
        BtnBookmark.Content = saved ? "⭐" : "☆";
    }

    // ── NAVIGATION & ACTIONS ──
    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { CommandParameter: string url } && Browser.CoreWebView2 is not null)
        {
            _isReaderMode = false;
            BtnModeToggle.Content = "⚡ Modo Leitor";
            Browser.CoreWebView2.Navigate(url);
        }
    }

    private async void BtnModeToggle_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 is null) return;

        if (!_isReaderMode)
        {
            BtnModeToggle.IsEnabled = false;
            BtnModeToggle.Content = "Iniciando...";
            var ok = await _mobileServer.EnsureStartedAsync();
            BtnModeToggle.IsEnabled = true;

            if (!ok)
            {
                BtnModeToggle.Content = "⚡ Modo Leitor";
                MessageBox.Show(
                    "Não foi possível iniciar o servidor PXB.Web localmente.\n\nDetalhes: " + (_mobileServer.LastError ?? "Erro desconhecido"),
                    "PXB App", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _isReaderMode = true;
            BtnModeToggle.Content = "🌐 Fórum Oficial";
            Browser.CoreWebView2.Navigate(_mobileServer.LocalUrl);
        }
        else
        {
            _isReaderMode = false;
            BtnModeToggle.Content = "⚡ Modo Leitor";
            Browser.CoreWebView2.Navigate(HomeUrl);
        }
    }

    private async void BtnOpenMobileQr_Click(object sender, RoutedEventArgs e)
    {
        var ok = await _mobileServer.EnsureStartedAsync();
        if (!ok)
        {
            MessageBox.Show(
                "Não foi possível iniciar o servidor PWA local automaticamente.\n\nDetalhes: " +
                (_mobileServer.LastError ?? "Execute o projeto PXB.Web para acessar pelo celular."),
                "PXB App", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var lanUrl = MobileServerManager.GetLanUrls().First();
        var modal = new MobileQrWindow(lanUrl) { Owner = this };
        modal.ShowDialog();
    }

    private void BtnBack_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2?.CanGoBack == true) Browser.CoreWebView2.GoBack();
    }

    private void BtnForward_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2?.CanGoForward == true) Browser.CoreWebView2.GoForward();
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        Browser.CoreWebView2?.Reload();
    }

    private void BtnToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        _sidebarVisible = !_sidebarVisible;
        SidebarCol.Width = _sidebarVisible ? new GridLength(244) : new GridLength(0);
    }

    private async void BtnAmoled_Click(object sender, RoutedEventArgs e)
    {
        _isAmoled = !_isAmoled;
        SaveSettings();
        Background = new SolidColorBrush(_isAmoled ? Colors.Black : (Color)ColorConverter.ConvertFromString("#0E1118"));
        await InjectPxbEnhancementsAsync();
    }

    private void BtnZoomIn_Click(object sender, RoutedEventArgs e)
    {
        _zoomFactor = Math.Min(1.6, _zoomFactor + 0.1);
        Browser.ZoomFactor = _zoomFactor;
    }

    private void BtnZoomOut_Click(object sender, RoutedEventArgs e)
    {
        _zoomFactor = Math.Max(0.75, _zoomFactor - 0.1);
        Browser.ZoomFactor = _zoomFactor;
    }

    private void BtnMobilePreview_Click(object sender, RoutedEventArgs e)
    {
        _isMobilePreview = !_isMobilePreview;
        if (_isMobilePreview)
        {
            WebFrame.HorizontalAlignment = HorizontalAlignment.Center;
            WebFrame.Width = 430;
            WebFrame.Margin = new Thickness(0, 14, 0, 14);
            WebFrame.BorderThickness = new Thickness(2);
            WebFrame.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3CAD08"));
            WebFrame.CornerRadius = new CornerRadius(24);
        }
        else
        {
            WebFrame.HorizontalAlignment = HorizontalAlignment.Stretch;
            WebFrame.Width = double.NaN;
            WebFrame.Margin = new Thickness(0);
            WebFrame.BorderThickness = new Thickness(0);
            WebFrame.CornerRadius = new CornerRadius(0);
        }
    }

    // ── BOOKMARKS ──
    private void BtnBookmark_Click(object sender, RoutedEventArgs e)
    {
        if (Browser.CoreWebView2 is null) return;
        var url = Browser.CoreWebView2.Source;
        if (string.IsNullOrWhiteSpace(url)) return;

        var existing = _bookmarks.FirstOrDefault(b => string.Equals(b.Url, url, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            _bookmarks.Remove(existing);
        }
        else
        {
            var title = string.IsNullOrWhiteSpace(Browser.CoreWebView2.DocumentTitle) ? url : Browser.CoreWebView2.DocumentTitle;
            _bookmarks.Insert(0, new BookmarkItem { Title = title, Url = url, SavedAt = DateTime.Now });
        }

        SaveBookmarks();
        RenderBookmarks();
        UpdateHeaderState();
    }

    private void LoadBookmarks()
    {
        try
        {
            if (File.Exists(_bookmarksPath))
                _bookmarks = JsonSerializer.Deserialize<List<BookmarkItem>>(File.ReadAllText(_bookmarksPath)) ?? [];
        }
        catch { _bookmarks = []; }
        RenderBookmarks();
    }

    private void SaveBookmarks()
    {
        try { File.WriteAllText(_bookmarksPath, JsonSerializer.Serialize(_bookmarks, new JsonSerializerOptions { WriteIndented = true })); }
        catch { }
    }

    private void RenderBookmarks()
    {
        BookmarksStack.Children.Clear();
        TxtNoBookmarks.Visibility = _bookmarks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var item in _bookmarks.Take(15))
        {
            var grid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var openBtn = new Button
            {
                Content = "⭐  " + (item.Title.Length > 26 ? item.Title[..26] + "…" : item.Title),
                ToolTip = item.Title,
                Style = (Style)FindResource("SideNavButton"),
                Padding = new Thickness(10, 7, 6, 7),
                FontSize = 12
            };
            openBtn.Click += (_, _) => Browser.CoreWebView2?.Navigate(item.Url);

            var delBtn = new Button
            {
                Content = "✕",
                Width = 24,
                Height = 24,
                Background = Brushes.Transparent,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#647087")),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                ToolTip = "Remover favorito"
            };
            delBtn.Click += (_, _) =>
            {
                _bookmarks.Remove(item);
                SaveBookmarks();
                RenderBookmarks();
                UpdateHeaderState();
            };

            Grid.SetColumn(openBtn, 0);
            Grid.SetColumn(delBtn, 1);
            grid.Children.Add(openBtn);
            grid.Children.Add(delBtn);
            BookmarksStack.Children.Add(grid);
        }
    }

    // ── WINDOW CHROME & SHORTCUTS ──
    private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void BtnMaximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        BtnMaximize.Content = WindowState == WindowState.Maximized ? "❐" : "☐";
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5 || (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.R))
        {
            Browser.CoreWebView2?.Reload();
        }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.Key == Key.Left)
        {
            if (Browser.CoreWebView2?.CanGoBack == true) Browser.CoreWebView2.GoBack();
        }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.Key == Key.Right)
        {
            if (Browser.CoreWebView2?.CanGoForward == true) Browser.CoreWebView2.GoForward();
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.D)
        {
            BtnBookmark_Click(sender, e);
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.K)
        {
            Browser.CoreWebView2?.Navigate("https://www.portalxbox.com.br/comunidade/index.php?search/");
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && (e.Key == Key.OemPlus || e.Key == Key.Add))
        {
            BtnZoomIn_Click(sender, e);
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && (e.Key == Key.OemMinus || e.Key == Key.Subtract))
        {
            BtnZoomOut_Click(sender, e);
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.D0)
        {
            _zoomFactor = 1.0;
            Browser.ZoomFactor = 1.0;
        }
    }

    // ── 1-CLICK AUTO-UPDATER WITH ON-SCREEN INFO ──
    private void WireUpdateService()
    {
        _updateService.UpdateChecked += res => Dispatcher.Invoke(() => OnUpdateCheckedUi(res));
        _updateService.DownloadProgressChanged += prog => Dispatcher.Invoke(() => OnUpdateProgressUi(prog));
        _updateService.DownloadFinished += (ok, msg, _) => Dispatcher.Invoke(() => OnUpdateFinishedUi(ok, msg));
        _updateService.ReadyToExitForUpdate += () => Dispatcher.Invoke(async () =>
        {
            await Task.Delay(1200);
            Application.Current.Shutdown();
        });
    }

    private void OnUpdateCheckedUi(UpdateCheckResult res)
    {
        _bannerAutoHideTimer?.Stop();

        if (res.UpdateAvailable)
        {
            var mode = res.IsPortableMode ? "Portable" : "Full";
            var sizePart = string.IsNullOrWhiteSpace(res.AssetSizeFormatted) ? "" : $" • {res.AssetSizeFormatted}";

            BtnUpdate.Content = $"⬇ Atualizar v{res.LatestVersion}";
            BtnUpdate.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E8A06"));
            BtnUpdate.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#52D614"));
            BtnUpdate.Foreground = Brushes.White;

            BtnSidebarUpdate.Content = $"✨  Atualizar p/ v{res.LatestVersion} (1 Clique)";
            BtnSidebarUpdate.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#243CAD08"));
            BtnSidebarUpdate.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8FF060"));

            ShowUpdateBanner(
                badge: "✨ NOVA VERSÃO",
                badgeBg: "#283CAD08",
                badgeFg: "#7EE84B",
                message: $"PXB App v{res.LatestVersion} disponível ({mode}{sizePart}) — Você está na v{res.CurrentVersion}. Atualize em 1 clique!",
                showInstall: true,
                showNotes: true,
                showProgress: false);

            _updateToast ??= CreateUpdateToast();
            _updateToast.ShowUpdate(res);
            return;
        }

        BtnUpdate.Content = $"🔄 v{UpdateService.CurrentAppVersion}";
        BtnUpdate.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#161B26"));
        BtnUpdate.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E2535"));
        BtnUpdate.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E4E8F0"));

        BtnSidebarUpdate.Content = $"🔄  Atualizar PXB (v{UpdateService.CurrentAppVersion})";
        BtnSidebarUpdate.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#161B26"));
        BtnSidebarUpdate.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1"));

        if (!res.IsAutomatic)
        {
            ShowUpdateBanner(
                badge: res.Error ? "⚠ AVISO" : "✓ ATUALIZADO",
                badgeBg: res.Error ? "#33F59E0B" : "#223CAD08",
                badgeFg: res.Error ? "#FCD34D" : "#7EE84B",
                message: res.StatusMessage,
                showInstall: false,
                showNotes: true,
                showProgress: false,
                autoHideSeconds: 6);
        }
    }

    private void OnUpdateProgressUi(UpdateProgressInfo progress)
    {
        _bannerAutoHideTimer?.Stop();
        BtnUpdate.Content = $"⬇ {progress.Percent}%";
        BtnUpdate.IsEnabled = false;
        BtnSidebarUpdate.Content = $"⏳  Baixando ({progress.Percent}%)...";
        BtnSidebarUpdate.IsEnabled = false;

        ShowUpdateBanner(
            badge: $"⬇ {progress.Percent}%",
            badgeBg: "#283CAD08",
            badgeFg: "#7EE84B",
            message: progress.StageText,
            showInstall: false,
            showNotes: false,
            showProgress: true);
        UpdateBannerProgress.Value = Math.Clamp(progress.Percent, 0, 100);

        _updateToast?.UpdateDownloadProgress(progress);
    }

    private void OnUpdateFinishedUi(bool ok, string message)
    {
        BtnUpdate.IsEnabled = true;
        BtnSidebarUpdate.IsEnabled = true;
        ShowUpdateBanner(
            badge: ok ? "✓ INSTALANDO" : "✕ ERRO",
            badgeBg: ok ? "#283CAD08" : "#33EF4444",
            badgeFg: ok ? "#7EE84B" : "#FCA5A5",
            message: message,
            showInstall: !ok && (_updateService.LatestResult?.UpdateAvailable ?? false),
            showNotes: true,
            showProgress: ok);
        if (ok) UpdateBannerProgress.Value = 100;

        _updateToast?.NotifyDownloadFinished(ok, message);
    }

    private UpdateToastWindow CreateUpdateToast()
    {
        var toast = new UpdateToastWindow();
        toast.InstallNowRequested += info => _ = _updateService.DownloadAndInstallAsync(info.DownloadUrl, info.AssetName);
        toast.ViewNotesRequested += () => _updateService.OpenReleasePage(_updateService.LatestResult?.ReleaseUrl);
        return toast;
    }

    private void ShowUpdateBanner(
        string badge, string badgeBg, string badgeFg, string message,
        bool showInstall, bool showNotes, bool showProgress, int autoHideSeconds = 0)
    {
        TxtUpdateBannerBadge.Text = badge;
        UpdateBannerBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(badgeBg));
        TxtUpdateBannerBadge.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(badgeFg));
        TxtUpdateBannerInfo.Text = message;
        BtnBannerInstall.Visibility = showInstall ? Visibility.Visible : Visibility.Collapsed;
        BtnBannerNotes.Visibility = showNotes ? Visibility.Visible : Visibility.Collapsed;
        UpdateBannerProgressWrap.Visibility = showProgress ? Visibility.Visible : Visibility.Collapsed;
        UpdateBanner.Visibility = Visibility.Visible;

        _bannerAutoHideTimer?.Stop();
        if (autoHideSeconds > 0)
        {
            _bannerAutoHideTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(autoHideSeconds)
            };
            _bannerAutoHideTimer.Tick += (_, _) =>
            {
                _bannerAutoHideTimer.Stop();
                UpdateBanner.Visibility = Visibility.Collapsed;
            };
            _bannerAutoHideTimer.Start();
        }
    }

    private async Task HandleOneClickUpdateAsync()
    {
        if (_updateService.IsDownloading) return;

        // Se já sabe que existe atualização disponível, 1 clique já baixa e instala direto!
        if (_updateService.LatestResult is { UpdateAvailable: true } ready)
        {
            await _updateService.DownloadAndInstallAsync(ready.DownloadUrl, ready.AssetName);
            return;
        }

        // Caso contrário, consulta imediatamente exibindo o status ao vivo na tela
        BtnUpdate.Content = "⏳ Verificando...";
        BtnUpdate.IsEnabled = false;
        ShowUpdateBanner(
            badge: "⏳ BUSCANDO",
            badgeBg: "#2438BDF8",
            badgeFg: "#7DD3FC",
            message: $"Consultando GitHub Releases para o PXB App (versão atual: v{UpdateService.CurrentAppVersion})...",
            showInstall: false,
            showNotes: false,
            showProgress: false);

        await _updateService.CheckForUpdatesAsync(isAutomatic: false);
        BtnUpdate.IsEnabled = true;
    }

    private async void BtnUpdate_Click(object sender, RoutedEventArgs e)
    {
        await HandleOneClickUpdateAsync();
    }

    private async void BtnBannerInstall_Click(object sender, RoutedEventArgs e)
    {
        if (_updateService.IsDownloading) return;
        await _updateService.DownloadAndInstallAsync();
    }

    private void BtnBannerNotes_Click(object sender, RoutedEventArgs e)
    {
        _updateService.OpenReleasePage(_updateService.LatestResult?.ReleaseUrl);
    }

    private void BtnBannerClose_Click(object sender, RoutedEventArgs e)
    {
        _bannerAutoHideTimer?.Stop();
        UpdateBanner.Visibility = Visibility.Collapsed;
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _updateToast?.Close();
        _updateService.Dispose();
        _mobileServer.Dispose();
    }
}
