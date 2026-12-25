import SwiftUI
import WebKit

final class PxbWebStore: ObservableObject {
    @Published var currentUrl: String = "https://www.portalxbox.com.br/"
    @Published var pageTitle: String = "Portal Xbox"
    @Published var canGoBack: Bool = false
    @Published var isLoading: Bool = false
    @Published var isLoggedIn: Bool = false
    @Published var username: String = ""
    @Published var isAmoled: Bool = UserDefaults.standard.bool(forKey: "pxb_amoled")
    @Published var festiveSkin: String = UserDefaults.standard.string(forKey: "pxb_festive_skin") ?? PxbWebStore.defaultSeasonalSkin()
    @Published var snowAccumulate: Bool = UserDefaults.standard.object(forKey: "pxb_snow_accumulate") as? Bool ?? true
    @Published var updateBannerText: String? = nil
    @Published var updateAvailable: Bool = false
    @Published var latestVersion: String = "1.1.0"
    @Published var updateDownloadUrl: String = "https://github.com/Pegazuswarri0R/PXBApp/releases/latest"

    static let currentVersion = "1.1.0"

    weak var webView: WKWebView?

    static func defaultSeasonalSkin() -> String {
        let comps = Calendar.current.dateComponents([.month, .day], from: Date())
        let m = comps.month ?? 1
        let d = comps.day ?? 1
        if m == 12 && d <= 28 { return "christmas" }
        if (m == 12 && d >= 29) || (m == 1 && d <= 6) { return "newyear" }
        return "none"
    }

    func load(_ urlString: String) {
        guard let url = URL(string: urlString) else { return }
        webView?.load(URLRequest(url: url))
    }

    func goBack() {
        webView?.goBack()
    }

    func scrollToTop() {
        webView?.evaluateJavaScript("window.scrollTo({top:0,behavior:'smooth'})", completionHandler: nil)
    }

    func toggleAmoled() {
        isAmoled.toggle()
        UserDefaults.standard.set(isAmoled, forKey: "pxb_amoled")
        webView?.evaluateJavaScript(PxbWebView.injectionScript(amoled: isAmoled), completionHandler: nil)
    }

    func setFestiveSkin(_ skin: String) {
        let forceWelcome = (skin == "newyear" && festiveSkin != "newyear")
        festiveSkin = skin
        UserDefaults.standard.set(skin, forKey: "pxb_festive_skin")
        webView?.evaluateJavaScript(
            PxbWebView.festiveScript(skin: festiveSkin, snowAccumulate: snowAccumulate, forceWelcome: forceWelcome),
            completionHandler: nil
        )
    }

    func setSnowAccumulate(_ enabled: Bool) {
        snowAccumulate = enabled
        UserDefaults.standard.set(enabled, forKey: "pxb_snow_accumulate")
        webView?.evaluateJavaScript(
            PxbWebView.festiveScript(skin: festiveSkin, snowAccumulate: snowAccumulate, forceWelcome: false),
            completionHandler: nil
        )
    }

    func triggerFireworks() {
        webView?.evaluateJavaScript("if(window.PXBFestive){window.PXBFestive.triggerFireworks('welcome',true);}", completionHandler: nil)
    }

    func checkForUpdates(manual: Bool = false) {
        if manual {
            DispatchQueue.main.async {
                self.updateBannerText = "⏳ Verificando atualizações (v\(Self.currentVersion))..."
            }
        }
        guard let url = URL(string: "https://api.github.com/repos/Pegazuswarri0R/PXBApp/releases/latest") else { return }
        var req = URLRequest(url: url)
        req.setValue("PXBApp-iOS/\(Self.currentVersion)", forHTTPHeaderField: "User-Agent")
        req.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")

        URLSession.shared.dataTask(with: req) { data, _, _ in
            guard let data = data,
                  let json = try? JSONSerialization.jsonObject(with: data) as? [String: Any] else {
                if manual {
                    DispatchQueue.main.async {
                        self.updateBannerText = "Não foi possível consultar atualizações agora."
                    }
                }
                return
            }

            let tag = ((json["tag_name"] as? String) ?? Self.currentVersion).trimmingCharacters(in: CharacterSet(charactersIn: "vV"))
            let htmlUrl = (json["html_url"] as? String) ?? "https://github.com/Pegazuswarri0R/PXBApp/releases/latest"
            var ipaUrl = htmlUrl
            if let assets = json["assets"] as? [[String: Any]] {
                for a in assets {
                    if let name = a["name"] as? String, name.lowercased().hasSuffix(".ipa"),
                       let dl = a["browser_download_url"] as? String {
                        ipaUrl = dl
                        break
                    }
                }
            }

            let isNewer = tag.compare(Self.currentVersion, options: .numeric) == .orderedDescending
            DispatchQueue.main.async {
                self.latestVersion = tag
                self.updateAvailable = isNewer
                self.updateDownloadUrl = ipaUrl
                if isNewer {
                    self.updateBannerText = "✨ PXB v\(tag) disponível! Toque em Atualizar."
                } else if manual {
                    self.updateBannerText = "✓ PXB v\(Self.currentVersion) já está atualizado!"
                }
            }
        }.resume()
    }
}

struct PxbWebView: UIViewRepresentable {
    @ObservedObject var store: PxbWebStore

    func makeCoordinator() -> Coordinator {
        Coordinator(store: store)
    }

    func makeUIView(context: Context) -> WKWebView {
        let config = WKWebViewConfiguration()
        config.websiteDataStore = .default()
        config.allowsInlineMediaPlayback = true
        config.userContentController.add(context.coordinator, name: "pxbMeta")

        let webView = WKWebView(frame: .zero, configuration: config)
        webView.navigationDelegate = context.coordinator
        webView.allowsBackForwardNavigationGestures = true
        webView.isOpaque = false
        webView.backgroundColor = UIColor(red: 0.055, green: 0.067, blue: 0.094, alpha: 1.0)
        webView.scrollView.backgroundColor = webView.backgroundColor

        let refresh = UIRefreshControl()
        refresh.tintColor = UIColor(red: 0.235, green: 0.678, blue: 0.031, alpha: 1.0)
        refresh.addTarget(context.coordinator, action: #selector(Coordinator.handleRefresh(_:)), for: .valueChanged)
        webView.scrollView.refreshControl = refresh

        store.webView = webView
        if let url = URL(string: store.currentUrl) {
            webView.load(URLRequest(url: url))
        }
        return webView
    }

    func updateUIView(_ uiView: WKWebView, context: Context) {}

    static func injectionScript(amoled: Bool) -> String {
        let amoledCss = amoled
            ? ":root, html, body, .p-pageWrapper, .p-body { --bg:#000 !important; --bg2:#07090d !important; background:#000 !important; }"
            : ""
        let css = """
        .cookie-banner, #cookieBanner, .cxf-mobile-footer, #cxf_mobile_footer,
        header.pxb-custom-header, body > header, .p-header, .p-navSticky { display: none !important; }
        html, body { padding-top: 6px !important; padding-bottom: 64px !important; overflow-x: hidden !important; }
        .structItem--thread, .message--post, .node--forum {
            background: #131720 !important; border: 1px solid #1e2535 !important; border-radius: 14px !important;
        }
        .structItem--thread.is-unread { border-left: 3px solid #3CAD08 !important; }
        .bbCodeBlock--quote { border-left: 3px solid #3CAD08 !important; border-radius: 10px !important; }
        .message-body img { max-width: 100% !important; height: auto !important; border-radius: 10px !important; }
        \(amoledCss)
        """.replacingOccurrences(of: "\n", with: " ")

        return """
        (function(){
          try {
            let st = document.getElementById('pxb-ios-ux');
            if (!st) { st = document.createElement('style'); st.id = 'pxb-ios-ux'; document.head.appendChild(st); }
            st.textContent = \(String(reflecting: css));
            const xf = document.documentElement.getAttribute('data-logged-in') === 'true';
            const home = document.body && !document.body.classList.contains('logged-out') && !!document.querySelector('.nav-hamburger--user, .exo-card');
            const nameEl = document.querySelector('.p-navgroup-link--user .p-navgroup-linkText, .nav-hamburger-name, .exo-name');
            const name = nameEl ? nameEl.textContent.trim() : '';
            window.webkit.messageHandlers.pxbMeta.postMessage({ logged: xf || home, username: name });
          } catch(e) {}
        })();
        """
    }

    static func festiveScript(skin: String, snowAccumulate: Bool, forceWelcome: Bool) -> String {
        let css = (Bundle.main.url(forResource: "festive", withExtension: "css")
            .flatMap { try? String(contentsOf: $0, encoding: .utf8) }) ?? ""
        let js = (Bundle.main.url(forResource: "festive", withExtension: "js")
            .flatMap { try? String(contentsOf: $0, encoding: .utf8) }) ?? ""
        let logoUri: String = {
            guard let url = Bundle.main.url(forResource: "pxb-logo", withExtension: "png"),
                  let data = try? Data(contentsOf: url) else { return "" }
            return "data:image/png;base64," + data.base64EncodedString()
        }()

        return """
        (function(){
          try {
            let fst = document.getElementById('pxb-festive-style');
            if (!fst) { fst = document.createElement('style'); fst.id = 'pxb-festive-style'; document.head.appendChild(fst); }
            fst.textContent = \(String(reflecting: css));
            if (!window.PXBFestive) {
              \(js)
            }
            if (window.PXBFestive) {
              window.PXBFestive.apply({
                skin: \(String(reflecting: skin)),
                snowAccumulate: \(snowAccumulate ? "true" : "false"),
                logoUrl: \(String(reflecting: logoUri)),
                forceWelcome: \(forceWelcome ? "true" : "false")
              });
            }
          } catch(e) {}
        })();
        """
    }

    final class Coordinator: NSObject, WKNavigationDelegate, WKScriptMessageHandler {
        let store: PxbWebStore
        init(store: PxbWebStore) { self.store = store }

        @objc func handleRefresh(_ sender: UIRefreshControl) {
            store.webView?.reload()
            DispatchQueue.main.asyncAfter(deadline: .now() + 0.8) { sender.endRefreshing() }
        }

        func webView(_ webView: WKWebView, didStartProvisionalNavigation navigation: WKNavigation!) {
            DispatchQueue.main.async { self.store.isLoading = true }
        }

        func webView(_ webView: WKWebView, didFinish navigation: WKNavigation!) {
            DispatchQueue.main.async {
                self.store.isLoading = false
                self.store.canGoBack = webView.canGoBack
                self.store.currentUrl = webView.url?.absoluteString ?? self.store.currentUrl
                self.store.pageTitle = (webView.title ?? "Portal Xbox")
                    .replacingOccurrences(of: " | Portal Xbox", with: "")
                    .replacingOccurrences(of: " — Comunidade Xbox do Brasil", with: "")
                webView.scrollView.refreshControl?.endRefreshing()
            }
            if webView.url?.host?.hasSuffix("portalxbox.com.br") == true {
                webView.evaluateJavaScript(PxbWebView.injectionScript(amoled: store.isAmoled), completionHandler: nil)
                webView.evaluateJavaScript(
                    PxbWebView.festiveScript(skin: store.festiveSkin, snowAccumulate: store.snowAccumulate, forceWelcome: false),
                    completionHandler: nil
                )
            }
        }

        func webView(_ webView: WKWebView, decidePolicyFor navigationAction: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
            if let url = navigationAction.request.url,
               let host = url.host,
               !host.hasSuffix("portalxbox.com.br"),
               navigationAction.navigationType == .linkActivated {
                UIApplication.shared.open(url)
                decisionHandler(.cancel)
                return
            }
            decisionHandler(.allow)
        }

        func userContentController(_ userContentController: WKUserContentController, didReceive message: WKScriptMessage) {
            if message.name == "pxbMeta", let dict = message.body as? [String: Any] {
                DispatchQueue.main.async {
                    self.store.isLoggedIn = (dict["logged"] as? Bool) ?? false
                    if let u = dict["username"] as? String, !u.isEmpty {
                        self.store.username = u
                    }
                }
            }
        }
    }
}
