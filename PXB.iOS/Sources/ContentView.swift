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

                Text("PXB")
                    .font(.system(size: 16, weight: .black))
                    .foregroundColor(xboxGreen)
                    .onTapGesture {
                        activeTab = 0
                        store.load("https://www.portalxbox.com.br/")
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
