using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using QRCoder;

namespace PXB.Desktop;

public partial class MobileQrWindow : Window
{
    private readonly string _baseUrl;
    private string _currentUrl;

    public MobileQrWindow(string baseUrl)
    {
        InitializeComponent();
        _baseUrl = baseUrl.TrimEnd('/');
        _currentUrl = $"{_baseUrl}/download/pxb-android.apk";
        SelectApkTab();
    }

    private void SelectApkTab()
    {
        _currentUrl = $"{_baseUrl}/download/pxb-android.apk";
        UrlBox.Text = _currentUrl;
        GenerateQr(_currentUrl);

        BtnTabApk.Style = (Style)FindResource("GreenCtaButton");
        BtnTabPwa.Style = (Style)FindResource("SideNavButton");
        BtnTabPwa.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#161B26"));

        TxtGuideTitle.Text = "Como instalar o APK real no Android:";
        TxtGuideBody.Text =
            "1. Aponte a câmera do Android para o QR Code acima (na mesma Wi-Fi do PC).\n" +
            "2. Baixe o arquivo PXB-App.apk e toque nele para instalar.\n" +
            "3. Se o Android pedir, autorize 'Instalar apps desconhecidos' e aproveite o PXB nativo!";
    }

    private void SelectPwaTab()
    {
        _currentUrl = _baseUrl;
        UrlBox.Text = _currentUrl;
        GenerateQr(_currentUrl);

        BtnTabPwa.Style = (Style)FindResource("GreenCtaButton");
        BtnTabApk.Style = (Style)FindResource("SideNavButton");
        BtnTabApk.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#161B26"));

        TxtGuideTitle.Text = "Como instalar o App Web (iPhone e Android):";
        TxtGuideBody.Text =
            "• iPhone (Safari): escaneie o QR Code → toque em Compartilhar (⬆) → 'Adicionar à Tela de Início'.\n" +
            "• Android (Chrome): escaneie o QR Code → toque no menu (⋮) → 'Instalar aplicativo'.";
    }

    private void BtnTabApk_Click(object sender, RoutedEventArgs e) => SelectApkTab();
    private void BtnTabPwa_Click(object sender, RoutedEventArgs e) => SelectPwaTab();

    private void GenerateQr(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        var pngQr = new PngByteQRCode(data);
        var bytes = pngQr.GetGraphic(10);

        using var ms = new MemoryStream(bytes);
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.StreamSource = ms;
        bmp.EndInit();
        bmp.Freeze();
        QrImage.Source = bmp;
    }

    private void BtnCopy_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(_currentUrl);
        MessageBox.Show("Endereço copiado para a área de transferência!", "PXB App", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
