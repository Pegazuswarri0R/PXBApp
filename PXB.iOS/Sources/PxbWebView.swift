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

    weak var webView: WKWebView?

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
