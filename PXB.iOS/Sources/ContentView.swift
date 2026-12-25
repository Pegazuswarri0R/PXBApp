import SwiftUI

struct ContentView: View {
    @StateObject private var store = PxbWebStore()
    @State private var activeTab = 0
    @State private var showMenuSheet = false

    private let bgMain = Color(red: 0.055, green: 0.067, blue: 0.094)
    private let bgBar  = Color(red: 0.075, green: 0.090, blue: 0.125)
    private let xboxGreen = Color(red: 0.235, green: 0.678, blue: 0.031)

    var body: some View {
        VStack(spacing: 0) {
            // Native Top Header
            HStack(spacing: 10) {
                if store.canGoBack {
                    Button(action: { store.goBack() }) {
                        Image(systemName: "chevron.left")
                            .font(.system(size: 16, weight: .bold))
                            .foregroundColor(.white)
                            .frame(width: 34, height: 34)
                    }
                }

                ZStack(alignment: .topLeading) {
                    Text("PXB")
                        .font(.system(size: 16, weight: .black))
                        .foregroundColor(xboxGreen)
                        .onTapGesture {
                            activeTab = 0
                            store.load("https://www.portalxbox.com.br/")
                        }

                    if store.festiveSkin == "christmas" {
                        SantaHatView()
                            .frame(width: 22, height: 18)
                            .rotationEffect(.degrees(-16))
                            .offset(x: -8, y: -11)
                            .allowsHitTesting(false)
                    }
                }

                if store.festiveSkin == "newyear" {
                    Button(action: { store.triggerFireworks() }) {
                        Text("🥂 2027")
                            .font(.system(size: 10.5, weight: .bold))
                            .foregroundColor(Color(red: 1.0, green: 0.95, blue: 0.69))
                            .padding(.horizontal, 7)
                            .padding(.vertical, 3)
                            .background(Color.yellow.opacity(0.18))
                            .overlay(Capsule().stroke(Color.yellow.opacity(0.6), lineWidth: 1))
                            .clipShape(Capsule())
                    }
                }

                VStack(alignment: .leading, spacing: 1) {
                    Text(store.pageTitle)
                        .font(.system(size: 14, weight: .bold))
                        .foregroundColor(.white)
                        .lineLimit(1)
                    Text(store.isLoggedIn && !store.username.isEmpty ? "Conectado: \(store.username)" : "Comunidade Xbox do Brasil")
                        .font(.system(size: 10.5))
                        .foregroundColor(.gray)
                        .lineLimit(1)
                }

                Spacer()

                if store.isLoggedIn {
                    Button(action: { store.load("https://www.portalxbox.com.br/comunidade/index.php?account/alerts") }) {
                        Image(systemName: "bell.fill")
                            .foregroundColor(xboxGreen)
                            .frame(width: 34, height: 34)
                    }
                }

                Button(action: { store.load("https://www.portalxbox.com.br/comunidade/index.php?search/") }) {
                    Image(systemName: "magnifyingglass")
                        .foregroundColor(.white)
                        .frame(width: 34, height: 34)
                }
            }
            .padding(.horizontal, 12)
            .frame(height: 52)
            .background(store.isAmoled ? Color.black : bgBar)

            if store.isLoading {
                ProgressView()
                    .progressViewStyle(.linear)
                    .tint(xboxGreen)
            }

            if let banner = store.updateBannerText {
                HStack(spacing: 8) {
                    Text(banner)
                        .font(.system(size: 12, weight: .semibold))
                        .foregroundColor(.white)
                        .lineLimit(2)
                    Spacer()
                    if store.updateAvailable, let url = URL(string: store.updateDownloadUrl) {
                        Button("⬇ Atualizar") {
                            UIApplication.shared.open(url)
                        }
                        .font(.system(size: 11.5, weight: .bold))
                        .padding(.horizontal, 10)
                        .padding(.vertical, 5)
                        .background(xboxGreen)
                        .foregroundColor(.white)
                        .clipShape(Capsule())
                    }
                    Button(action: { store.updateBannerText = nil }) {
                        Image(systemName: "xmark")
                            .font(.system(size: 11, weight: .bold))
                            .foregroundColor(.gray)
                    }
                }
                .padding(.horizontal, 12)
                .padding(.vertical, 8)
                .background(Color(red: 0.08, green: 0.13, blue: 0.09))
            }

            PxbWebView(store: store)
                .ignoresSafeArea(.container, edges: [])

            // Native Bottom Tab Bar
            HStack {
                tabButton(idx: 0, icon: "house.fill", label: "Home", url: "https://www.portalxbox.com.br/")
                tabButton(idx: 1, icon: "bubble.left.and.bubble.right.fill", label: "Fórum", url: "https://www.portalxbox.com.br/comunidade/index.php?forums/geral.18/")
                tabButton(idx: 2, icon: "bolt.fill", label: "Novos", url: "https://www.portalxbox.com.br/comunidade/index.php?whats-new/posts/")
                tabButton(idx: 3, icon: "message.fill", label: "Chat", url: "https://www.portalxbox.com.br/chat/")
                Button(action: { showMenuSheet = true }) {
                    VStack(spacing: 3) {
                        Image(systemName: "line.3.horizontal")
                            .font(.system(size: 19))
                        Text("Mais")
                            .font(.system(size: 10, weight: .semibold))
                    }
                    .foregroundColor(.gray)
                    .frame(maxWidth: .infinity)
                }
            }
            .padding(.top, 8)
            .padding(.bottom, 6)
            .background(store.isAmoled ? Color.black : bgBar)
        }
        .background(store.isAmoled ? Color.black : bgMain)
        .sheet(isPresented: $showMenuSheet) {
            menuSheetView
        }
        .onAppear {
            store.checkForUpdates(manual: false)
        }
    }

    private func tabButton(idx: Int, icon: String, label: String, url: String) -> some View {
        Button(action: {
            if activeTab == idx {
                store.scrollToTop()
            } else {
                activeTab = idx
                store.load(url)
            }
        }) {
            VStack(spacing: 3) {
                Image(systemName: icon)
                    .font(.system(size: 19))
                Text(label)
                    .font(.system(size: 10, weight: .semibold))
            }
            .foregroundColor(activeTab == idx ? xboxGreen : .gray)
            .frame(maxWidth: .infinity)
        }
    }

    private var menuSheetView: some View {
        NavigationView {
            List {
                if store.isLoggedIn {
                    Section("Minha Conta PXB") {
                        navRow("🟢  \(store.username.isEmpty ? "Minha Conta" : store.username)", "https://www.portalxbox.com.br/comunidade/index.php?account/")
                        navRow("🔔  Alertas", "https://www.portalxbox.com.br/comunidade/index.php?account/alerts")
                        navRow("✉️  Mensagens Privadas", "https://www.portalxbox.com.br/comunidade/index.php?conversations/")
                    }
                } else {
                    Section {
                        navRow("🔐  Entrar na Conta PXB", "https://www.portalxbox.com.br/comunidade/index.php?login/")
                    }
                }

                Section("Seções do Fórum") {
                    navRow("💬  Todas as Categorias", "https://www.portalxbox.com.br/comunidade/")
                    navRow("🟢  Geral (Xbox Series X|S)", "https://www.portalxbox.com.br/comunidade/index.php?forums/geral.18/")
                    navRow("💡  Dúvidas & Ajuda", "https://www.portalxbox.com.br/comunidade/index.php?forums/d%C3%9Avidas-ajuda.30/")
                    navRow("🍻  Boteco", "https://www.portalxbox.com.br/comunidade/index.php?forums/boteco.20/")
                    navRow("🔵  PlayStation", "https://www.portalxbox.com.br/comunidade/index.php?forums/playstation.11/")
                    navRow("🔴  Nintendo", "https://www.portalxbox.com.br/comunidade/index.php?forums/nintendo.22/")
                    navRow("🎮  Game Pass", "https://www.portalxbox.com.br/gamepass/")
                    navRow("📅  Próximos Lançamentos", "https://www.portalxbox.com.br/jogos/")
                    navRow("🏆  Ranking Gamerscore", "https://www.portalxbox.com.br/ranking/")
                }

                Section("Atualização do App (v\(PxbWebStore.currentVersion))") {
                    if store.updateAvailable, let url = URL(string: store.updateDownloadUrl) {
                        Button("⬇ Atualizar para v\(store.latestVersion) (1 Toque)") {
                            showMenuSheet = false
                            UIApplication.shared.open(url)
                        }
                        .foregroundColor(xboxGreen)
                    } else {
                        Button("🔄 Verificar Atualização (v\(PxbWebStore.currentVersion))") {
                            showMenuSheet = false
                            store.checkForUpdates(manual: true)
                        }
                        .foregroundColor(.white)
                    }
                }

                Section("Temas Festivos (Natal & 2027)") {
                    Picker("Skin Festiva", selection: Binding(
                        get: { store.festiveSkin },
                        set: { store.setFestiveSkin($0) }
                    )) {
                        Text("Padrão").tag("none")
                        Text("🎄 Natal").tag("christmas")
                        Text("🎆 2027").tag("newyear")
                    }
                    .pickerStyle(.segmented)

                    if store.festiveSkin == "christmas" {
                        Toggle("❄️ Acumular neve no rodapé", isOn: Binding(
                            get: { store.snowAccumulate },
                            set: { store.setSnowAccumulate($0) }
                        ))
                        .tint(xboxGreen)
                    }

                    if store.festiveSkin == "newyear" {
                        Button("🎇 Soltar Fogos de Artifício Agora") {
                            showMenuSheet = false
                            store.triggerFireworks()
                        }
                        .foregroundColor(Color(red: 1.0, green: 0.85, blue: 0.25))
                    }
                }

                Section("Aparência") {
                    Toggle("Tema AMOLED Preto Puro", isOn: Binding(
                        get: { store.isAmoled },
                        set: { _ in store.toggleAmoled() }
                    ))
                    .tint(xboxGreen)
                }
            }
            .navigationTitle("Menu PXB")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .confirmationAction) {
                    Button("Fechar") { showMenuSheet = false }
                        .foregroundColor(xboxGreen)
                }
            }
        }
        .preferredColorScheme(.dark)
    }

    private func navRow(_ title: String, _ url: String) -> some View {
        Button(title) {
            showMenuSheet = false
            store.load(url)
        }
        .foregroundColor(.white)
    }
}

private struct SantaHatView: View {
    var body: some View {
        ZStack {
            Path { p in
                p.move(to: CGPoint(x: 4, y: 13))
                p.addCurve(to: CGPoint(x: 18, y: 4), control1: CGPoint(x: 5, y: 4), control2: CGPoint(x: 12, y: 1))
                p.addCurve(to: CGPoint(x: 16, y: 13), control1: CGPoint(x: 20, y: 7), control2: CGPoint(x: 19, y: 11))
                p.closeSubpath()
            }
            .fill(Color(red: 0.85, green: 0.08, blue: 0.14))

            Circle()
                .fill(Color.white)
                .frame(width: 5, height: 5)
                .position(x: 19, y: 9)

            Capsule()
                .fill(Color.white)
                .frame(width: 16, height: 4.5)
                .position(x: 10.5, y: 14)
        }
    }
}
