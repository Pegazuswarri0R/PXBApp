package br.com.portalxbox.app

import android.annotation.SuppressLint
import android.content.Intent
import android.graphics.Color
import android.graphics.drawable.GradientDrawable
import android.net.Uri
import android.os.Bundle
import android.view.Gravity
import android.view.View
import android.webkit.CookieManager
import android.webkit.JavascriptInterface
import android.webkit.ValueCallback
import android.webkit.WebChromeClient
import android.webkit.WebResourceRequest
import android.webkit.WebSettings
import android.webkit.WebView
import android.webkit.WebViewClient
import android.widget.FrameLayout
import android.widget.ImageButton
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.ProgressBar
import android.widget.ScrollView
import android.widget.TextView
import android.widget.Toast
import androidx.activity.OnBackPressedCallback
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AppCompatActivity
import androidx.swiperefreshlayout.widget.SwipeRefreshLayout
import com.google.android.material.bottomnavigation.BottomNavigationView
import com.google.android.material.bottomsheet.BottomSheetDialog
import org.json.JSONArray
import org.json.JSONObject

class MainActivity : AppCompatActivity() {

    private lateinit var webView: WebView
    private lateinit var swipeRefresh: SwipeRefreshLayout
    private lateinit var progressBar: ProgressBar
    private lateinit var txtTitle: TextView
    private lateinit var txtSubtitle: TextView
    private lateinit var btnBack: ImageButton
    private lateinit var btnAlerts: ImageButton
    private lateinit var btnBookmark: ImageButton
    private lateinit var imgSantaHat: ImageView
    private lateinit var txtNewYearBadge: TextView
    private lateinit var updateBanner: LinearLayout
    private lateinit var txtUpdateInfo: TextView
    private lateinit var btnUpdateNow: TextView
    private lateinit var btnUpdateDismiss: TextView
    private lateinit var updateProgressBar: ProgressBar
    private lateinit var bottomNav: BottomNavigationView
    private lateinit var fullscreenContainer: FrameLayout

    private var fileUploadCallback: ValueCallback<Array<Uri>>? = null
    private var customFullscreenView: View? = null
    private var customFullscreenCallback: WebChromeClient.CustomViewCallback? = null

    private var isAmoled = false
    private var textZoom = 100
    private var festiveSkin = "none"
    private var snowAccumulate = true
    private var isLoggedIn = false
    private var loggedUsername = ""
    private var unreadAlerts = 0

    private val prefs by lazy { getSharedPreferences("pxb_app_prefs", MODE_PRIVATE) }

    private val filePickerLauncher = registerForActivityResult(
        ActivityResultContracts.StartActivityForResult()
    ) { result ->
        val uris = WebChromeClient.FileChooserParams.parseResult(result.resultCode, result.data)
        fileUploadCallback?.onReceiveValue(uris)
        fileUploadCallback = null
    }

    companion object {
        const val URL_HOME = "https://www.portalxbox.com.br/"
        const val URL_FORUM = "https://www.portalxbox.com.br/comunidade/"
        const val URL_GERAL = "https://www.portalxbox.com.br/comunidade/index.php?forums/geral.18/"
        const val URL_WHATSNEW = "https://www.portalxbox.com.br/comunidade/index.php?whats-new/posts/"
        const val URL_CHAT = "https://www.portalxbox.com.br/chat/"
        const val URL_SEARCH = "https://www.portalxbox.com.br/comunidade/index.php?search/"
        const val URL_ALERTS = "https://www.portalxbox.com.br/comunidade/index.php?account/alerts"
        const val URL_ACCOUNT = "https://www.portalxbox.com.br/comunidade/index.php?account/"
        const val URL_CONVERSATIONS = "https://www.portalxbox.com.br/comunidade/index.php?conversations/"
        const val URL_LOGIN = "https://www.portalxbox.com.br/comunidade/index.php?login/"
    }

    inner class NativeBridge {
        @JavascriptInterface
        fun onPageMeta(logged: Boolean, username: String?, alerts: Int) {
            runOnUiThread {
                val cookieStr = CookieManager.getInstance().getCookie(URL_HOME).orEmpty()
                val hasXfUser = cookieStr.contains("xf_user=")
                isLoggedIn = logged || hasXfUser
                if (!username.isNullOrBlank()) loggedUsername = username
                unreadAlerts = alerts

                btnAlerts.visibility = if (isLoggedIn) View.VISIBLE else View.GONE
                btnAlerts.setColorFilter(
                    if (unreadAlerts > 0) Color.parseColor("#3CAD08") else Color.parseColor("#E4E8F0")
                )
            }
        }
    }

    @SuppressLint("SetJavaScriptEnabled")
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_main)

        isAmoled = prefs.getBoolean("amoled", false)
        textZoom = prefs.getInt("textZoom", 100)
        festiveSkin = prefs.getString("festiveSkin", null) ?: PxbMobileInjector.defaultSeasonalSkin()
        snowAccumulate = prefs.getBoolean("snowAccumulate", true)

        webView = findViewById(R.id.webView)
        swipeRefresh = findViewById(R.id.swipeRefresh)
        progressBar = findViewById(R.id.progressBar)
        txtTitle = findViewById(R.id.txtTitle)
        txtSubtitle = findViewById(R.id.txtSubtitle)
        btnBack = findViewById(R.id.btnBack)
        btnAlerts = findViewById(R.id.btnAlerts)
        btnBookmark = findViewById(R.id.btnBookmark)
        imgSantaHat = findViewById(R.id.imgSantaHat)
        txtNewYearBadge = findViewById(R.id.txtNewYearBadge)
        updateBanner = findViewById(R.id.updateBanner)
        txtUpdateInfo = findViewById(R.id.txtUpdateInfo)
        btnUpdateNow = findViewById(R.id.btnUpdateNow)
        btnUpdateDismiss = findViewById(R.id.btnUpdateDismiss)
        updateProgressBar = findViewById(R.id.updateProgressBar)
        bottomNav = findViewById(R.id.bottomNav)
        fullscreenContainer = findViewById(R.id.fullscreenContainer)

        applyFestiveHeaderUi()
        setupWebView()
        setupControls()
        setupUpdateBanner()
        checkUpdatesOnStartup()

        val deepLink = intent?.dataString
        webView.loadUrl(if (!deepLink.isNullOrBlank()) deepLink else URL_HOME)

        onBackPressedDispatcher.addCallback(this, object : OnBackPressedCallback(true) {
            override fun handleOnBackPressed() {
                if (customFullscreenView != null) {
                    exitFullscreenVideo()
                } else if (webView.canGoBack()) {
                    webView.goBack()
                } else {
                    finish()
                }
            }
        })
    }

    @SuppressLint("SetJavaScriptEnabled")
    private fun setupWebView() {
        webView.setBackgroundColor(Color.parseColor(if (isAmoled) "#000000" else "#0E1118"))

        val cookies = CookieManager.getInstance()
        cookies.setAcceptCookie(true)
        cookies.setAcceptThirdPartyCookies(webView, true)

        with(webView.settings) {
            javaScriptEnabled = true
            domStorageEnabled = true
            databaseEnabled = true
            loadsImagesAutomatically = true
            allowFileAccess = true
            useWideViewPort = true
            loadWithOverviewMode = true
            setSupportZoom(true)
            builtInZoomControls = true
            displayZoomControls = false
            mediaPlaybackRequiresUserGesture = false
            mixedContentMode = WebSettings.MIXED_CONTENT_COMPATIBILITY_MODE
            textZoom = this@MainActivity.textZoom
        }

        webView.addJavascriptInterface(NativeBridge(), "PXBBridge")

        // Only allow pull-to-refresh when WebView is strictly at the top
        webView.setOnScrollChangeListener { _, _, scrollY, _, _ ->
            swipeRefresh.isEnabled = scrollY == 0
        }

        webView.webViewClient = object : WebViewClient() {
            override fun shouldOverrideUrlLoading(view: WebView?, request: WebResourceRequest?): Boolean {
                val uri = request?.url ?: return false
                val host = uri.host.orEmpty()
                if (host.endsWith("portalxbox.com.br")) return false

                return try {
                    startActivity(Intent(Intent.ACTION_VIEW, uri))
                    true
                } catch (_: Exception) {
                    false
                }
            }

            override fun onPageFinished(view: WebView?, url: String?) {
                swipeRefresh.isRefreshing = false
                progressBar.visibility = View.GONE
                CookieManager.getInstance().flush()
                updateTopBarMeta(view?.title, url)
                if (url.orEmpty().contains("portalxbox.com.br")) {
                    webView.evaluateJavascript(PxbMobileInjector.buildInjectionScript(isAmoled), null)
                    webView.evaluateJavascript(
                        PxbMobileInjector.buildFestiveScript(this@MainActivity, festiveSkin, snowAccumulate, false),
                        null
                    )
                }
            }
        }

        webView.webChromeClient = object : WebChromeClient() {
            override fun onProgressChanged(view: WebView?, newProgress: Int) {
                progressBar.visibility = if (newProgress < 100) View.VISIBLE else View.GONE
                progressBar.progress = newProgress
            }

            override fun onReceivedTitle(view: WebView?, title: String?) {
                updateTopBarMeta(title, view?.url)
            }

            override fun onShowFileChooser(
                webView: WebView?,
                filePathCallback: ValueCallback<Array<Uri>>?,
                fileChooserParams: FileChooserParams?
            ): Boolean {
                fileUploadCallback?.onReceiveValue(null)
                fileUploadCallback = filePathCallback
                return try {
                    filePickerLauncher.launch(fileChooserParams?.createIntent())
                    true
                } catch (_: Exception) {
                    fileUploadCallback = null
                    false
                }
            }

            override fun onShowCustomView(view: View?, callback: CustomViewCallback?) {
                if (view == null) return
                customFullscreenView = view
                customFullscreenCallback = callback
                fullscreenContainer.removeAllViews()
                fullscreenContainer.addView(view)
                fullscreenContainer.visibility = View.VISIBLE
            }

            override fun onHideCustomView() {
                exitFullscreenVideo()
            }
        }
    }

    private fun exitFullscreenVideo() {
        fullscreenContainer.visibility = View.GONE
        fullscreenContainer.removeAllViews()
        customFullscreenCallback?.onCustomViewHidden()
        customFullscreenView = null
        customFullscreenCallback = null
    }

    private fun updateTopBarMeta(title: String?, url: String?) {
        val clean = title?.replace(" | Portal Xbox", "")?.replace(" — Comunidade Xbox do Brasil", "")?.trim()
        txtTitle.text = if (clean.isNullOrBlank()) "Portal Xbox" else clean

        val u = url.orEmpty()
        txtSubtitle.text = when {
            u.contains("threads/") -> "Discussão no Fórum"
            u.contains("whats-new") -> "Novos Posts"
            u.contains("forums/") -> "Categoria do Fórum"
            u.contains("/chat/") -> "PXB Chat ao vivo"
            u.contains("/gamepass/") -> "Xbox Game Pass"
            u.contains("/jogos/") -> "Lançamentos Xbox"
            u.contains("/ranking/") -> "Ranking Gamerscore"
            else -> if (isLoggedIn && loggedUsername.isNotBlank()) "Conectado como $loggedUsername" else "Comunidade Xbox do Brasil"
        }

        btnBack.visibility = if (webView.canGoBack() && u != URL_HOME) View.VISIBLE else View.GONE
        updateBookmarkIcon()
    }

    private fun setupControls() {
        swipeRefresh.setColorSchemeColors(Color.parseColor("#3CAD08"))
        swipeRefresh.setProgressBackgroundColorSchemeColor(Color.parseColor("#161B26"))
        swipeRefresh.setOnRefreshListener { webView.reload() }

        btnBack.setOnClickListener {
            if (webView.canGoBack()) webView.goBack()
        }
        findViewById<View>(R.id.imgLogo).setOnClickListener {
            webView.loadUrl(URL_HOME)
        }
        txtNewYearBadge.setOnClickListener {
            webView.evaluateJavascript("if(window.PXBFestive){window.PXBFestive.triggerFireworks('welcome',true);}", null)
        }
        btnAlerts.setOnClickListener {
            webView.loadUrl(URL_ALERTS)
        }
        findViewById<ImageButton>(R.id.btnSearch).setOnClickListener {
            webView.loadUrl(URL_SEARCH)
        }
        btnBookmark.setOnClickListener {
            toggleCurrentBookmark()
        }

        bottomNav.setOnItemSelectedListener { item ->
            when (item.itemId) {
                R.id.nav_home -> { webView.loadUrl(URL_HOME); true }
                R.id.nav_forum -> { webView.loadUrl(URL_GERAL); true }
                R.id.nav_whatsnew -> { webView.loadUrl(URL_WHATSNEW); true }
                R.id.nav_chat -> { webView.loadUrl(URL_CHAT); true }
                R.id.nav_menu -> { showMoreSheet(); false }
                else -> false
            }
        }

        // Re-tapping active tab scrolls smoothly to top
        bottomNav.setOnItemReselectedListener { item ->
            if (item.itemId != R.id.nav_menu) {
                webView.evaluateJavascript("window.scrollTo({top:0,behavior:'smooth'})", null)
            }
        }
    }

    private fun showMoreSheet() {
        val dialog = BottomSheetDialog(this)
        val scroll = ScrollView(this)
        val container = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setBackgroundColor(Color.parseColor(if (isAmoled) "#05070B" else "#131720"))
            setPadding(42, 32, 42, 54)
        }

        // Drag handle pill
        val handle = View(this).apply {
            background = GradientDrawable().apply {
                setColor(Color.parseColor("#2B354B"))
                cornerRadius = 99f
            }
            layoutParams = LinearLayout.LayoutParams(110, 12).apply {
                gravity = Gravity.CENTER_HORIZONTAL
                bottomMargin = 22
            }
        }
        container.addView(handle)

        fun addHeading(text: String) {
            container.addView(TextView(this).apply {
                this.text = text
                setTextColor(Color.parseColor("#3CAD08"))
                textSize = 11.5f
                setPadding(8, 26, 8, 10)
            })
        }

        fun addCardItem(label: String, accent: Boolean = false, onClick: () -> Unit) {
            val tv = TextView(this).apply {
                text = label
                setTextColor(Color.parseColor(if (accent) "#FFFFFF" else "#E4E8F0"))
                textSize = 14.5f
                setPadding(30, 26, 30, 26)
                background = GradientDrawable().apply {
                    setColor(Color.parseColor(if (accent) "#2E8A06" else "#161B26"))
                    setStroke(2, Color.parseColor(if (accent) "#3CAD08" else "#1E2535"))
                    cornerRadius = 26f
                }
                layoutParams = LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT,
                    LinearLayout.LayoutParams.WRAP_CONTENT
                ).apply { bottomMargin = 14 }
                setOnClickListener {
                    dialog.dismiss()
                    onClick()
                }
            }
            container.addView(tv)
        }

        // Account section — hides "Entrar" automatically when logged in!
        if (isLoggedIn) {
            addHeading("MINHA CONTA PXB")
            val userLabel = if (loggedUsername.isNotBlank()) "🟢  Conectado: $loggedUsername" else "🟢  Minha Conta PXB"
            addCardItem(userLabel) { webView.loadUrl(URL_ACCOUNT) }
            addCardItem(if (unreadAlerts > 0) "🔔  Alertas ($unreadAlerts novos)" else "🔔  Alertas") { webView.loadUrl(URL_ALERTS) }
            addCardItem("✉️  Mensagens Privadas") { webView.loadUrl(URL_CONVERSATIONS) }
        } else {
            addCardItem("🔐  Entrar na Conta PXB", accent = true) { webView.loadUrl(URL_LOGIN) }
        }

        addHeading("SEÇÕES DO FÓRUM")
        addCardItem("💬  Todas as Categorias") { webView.loadUrl(URL_FORUM) }
        addCardItem("🟢  Geral (Xbox Series X|S)") { webView.loadUrl(URL_GERAL) }
        addCardItem("💡  Dúvidas & Ajuda") { webView.loadUrl("https://www.portalxbox.com.br/comunidade/index.php?forums/d%C3%9Avidas-ajuda.30/") }
        addCardItem("🍻  Boteco (Off-Topic)") { webView.loadUrl("https://www.portalxbox.com.br/comunidade/index.php?forums/boteco.20/") }
        addCardItem("🔵  PlayStation") { webView.loadUrl("https://www.portalxbox.com.br/comunidade/index.php?forums/playstation.11/") }
        addCardItem("🔴  Nintendo") { webView.loadUrl("https://www.portalxbox.com.br/comunidade/index.php?forums/nintendo.22/") }
        addCardItem("🎮  Game Pass") { webView.loadUrl("https://www.portalxbox.com.br/gamepass/") }
        addCardItem("📅  Próximos Lançamentos") { webView.loadUrl("https://www.portalxbox.com.br/jogos/") }
        addCardItem("🏆  Ranking Xbox") { webView.loadUrl("https://www.portalxbox.com.br/ranking/") }

        addHeading("ATUALIZAÇÃO DO APP (v${PxbUpdateManager.CURRENT_VERSION})")
        val cachedUpdate = PxbUpdateManager.latestInfo
        if (cachedUpdate != null && cachedUpdate.updateAvailable) {
            addCardItem("⬇  Atualizar para v${cachedUpdate.latestVersion} (1 Clique)", accent = true) {
                startOneClickAndroidUpdate(cachedUpdate)
            }
        } else {
            addCardItem("🔄  Verificar Atualização em 1 Clique (v${PxbUpdateManager.CURRENT_VERSION})") {
                checkUpdatesManually()
            }
        }

        addHeading("TEMAS FESTIVOS (NATAL & ANO NOVO 2027)")
        addCardItem(
            if (festiveSkin == "christmas") "✓ 🎄  Skin de Natal (Gorro + Neve)" else "🎄  Ativar Skin de Natal (Gorro + Neve)",
            accent = festiveSkin == "christmas"
        ) {
            setFestiveSkin("christmas", forceWelcome = false)
            Toast.makeText(this, "🎄 Skin de Natal ativada!", Toast.LENGTH_SHORT).show()
        }
        if (festiveSkin == "christmas") {
            addCardItem(if (snowAccumulate) "❄️  Neve acumulando no rodapé: LIGADO" else "❄️  Neve acumulando no rodapé: DESLIGADO") {
                snowAccumulate = !snowAccumulate
                prefs.edit().putBoolean("snowAccumulate", snowAccumulate).apply()
                injectFestive(forceWelcome = false)
                Toast.makeText(this, if (snowAccumulate) "Chão de neve ativado ❄️" else "Chão de neve desativado", Toast.LENGTH_SHORT).show()
            }
        }
        addCardItem(
            if (festiveSkin == "newyear") "✓ 🎆  Skin Ano Novo 2027 (Fogos + Champanhe)" else "🎆  Ativar Ano Novo 2027 (Fogos + Champanhe)",
            accent = festiveSkin == "newyear"
        ) {
            setFestiveSkin("newyear", forceWelcome = true)
            Toast.makeText(this, "🥂 Feliz 2027! Fogos liberados!", Toast.LENGTH_SHORT).show()
        }
        if (festiveSkin == "newyear") {
            addCardItem("🎇  Soltar Fogos de Artifício Agora") {
                webView.evaluateJavascript("if(window.PXBFestive){window.PXBFestive.triggerFireworks('welcome',true);}", null)
            }
        }
        if (festiveSkin != "none") {
            addCardItem("⚪  Desativar Skin Festiva (Padrão)") {
                setFestiveSkin("none", forceWelcome = false)
                Toast.makeText(this, "Tema padrão restaurado", Toast.LENGTH_SHORT).show()
            }
        }

        addHeading("LEITURA & APARÊNCIA")
        addCardItem(if (isAmoled) "🌗  Tema PXB Dark Padrão" else "🌑  Ativar Tema AMOLED Preto Puro") {
            isAmoled = !isAmoled
            prefs.edit().putBoolean("amoled", isAmoled).apply()
            webView.setBackgroundColor(Color.parseColor(if (isAmoled) "#000000" else "#0E1118"))
            webView.evaluateJavascript(PxbMobileInjector.buildInjectionScript(isAmoled), null)
        }
        addCardItem("🔎  Tamanho da Fonte (Atual: ${textZoom}%)") {
            textZoom = when (textZoom) {
                90 -> 100
                100 -> 112
                112 -> 125
                else -> 90
            }
            prefs.edit().putInt("textZoom", textZoom).apply()
            webView.settings.textZoom = textZoom
            Toast.makeText(this, "Fonte ajustada para ${textZoom}%", Toast.LENGTH_SHORT).show()
        }

        val bookmarks = getBookmarks()
        if (bookmarks.length() > 0) {
            addHeading("⭐ MEUS FAVORITOS (${bookmarks.length()})")
            for (i in 0 until minOf(bookmarks.length(), 10)) {
                val obj = bookmarks.getJSONObject(i)
                addCardItem("⭐  ${obj.optString("title")}") {
                    webView.loadUrl(obj.optString("url"))
                }
            }
        }

        scroll.addView(container)
        dialog.setContentView(scroll)
        dialog.show()
    }

    private fun getBookmarks(): JSONArray {
        val raw = prefs.getString("bookmarks", "[]") ?: "[]"
        return try { JSONArray(raw) } catch (_: Exception) { JSONArray() }
    }

    private fun isBookmarked(url: String): Boolean {
        val arr = getBookmarks()
        for (i in 0 until arr.length()) {
            if (arr.getJSONObject(i).optString("url") == url) return true
        }
        return false
    }

    private fun toggleCurrentBookmark() {
        val url = webView.url ?: return
        val title = webView.title?.ifBlank { url } ?: url
        val arr = getBookmarks()
        val next = JSONArray()
        var removed = false

        for (i in 0 until arr.length()) {
            val item = arr.getJSONObject(i)
            if (item.optString("url") == url) removed = true
            else next.put(item)
        }

        if (!removed) {
            next.put(JSONObject().put("title", title).put("url", url))
            Toast.makeText(this, "Salvo nos favoritos ⭐", Toast.LENGTH_SHORT).show()
        } else {
            Toast.makeText(this, "Removido dos favoritos", Toast.LENGTH_SHORT).show()
        }

        prefs.edit().putString("bookmarks", next.toString()).apply()
        updateBookmarkIcon()
    }

    private fun setupUpdateBanner() {
        btnUpdateNow.background = GradientDrawable().apply {
            setColor(Color.parseColor("#3CAD08"))
            cornerRadius = 99f
        }
        btnUpdateDismiss.setOnClickListener {
            updateBanner.visibility = View.GONE
        }
        btnUpdateNow.setOnClickListener {
            val info = PxbUpdateManager.latestInfo
            if (info != null && info.updateAvailable) {
                startOneClickAndroidUpdate(info)
            } else {
                checkUpdatesManually()
            }
        }
    }

    private fun checkUpdatesOnStartup() {
        PxbUpdateManager.checkForUpdates { info ->
            if (info.updateAvailable) {
                showUpdateBanner(info.statusMessage, showAction = true, showProgress = false)
            }
        }
    }

    private fun checkUpdatesManually() {
        showUpdateBanner("⏳ Verificando atualizações no GitHub (v${PxbUpdateManager.CURRENT_VERSION})...", showAction = false, showProgress = false)
        PxbUpdateManager.checkForUpdates { info ->
            if (info.updateAvailable) {
                showUpdateBanner(info.statusMessage, showAction = true, showProgress = false)
            } else {
                showUpdateBanner(info.statusMessage, showAction = false, showProgress = false)
                updateBanner.postDelayed({
                    if (!PxbUpdateManager.isDownloading && PxbUpdateManager.latestInfo?.updateAvailable != true) {
                        updateBanner.visibility = View.GONE
                    }
                }, 5000)
            }
        }
    }

    private fun startOneClickAndroidUpdate(info: AndroidUpdateInfo) {
        showUpdateBanner("⬇ Iniciando download da v${info.latestVersion}...", showAction = false, showProgress = true)
        updateProgressBar.progress = 2
        PxbUpdateManager.downloadAndInstallApk(
            context = this,
            info = info,
            onProgress = { pct, stage ->
                showUpdateBanner(stage, showAction = false, showProgress = true)
                updateProgressBar.progress = pct
            },
            onFinished = { ok, msg ->
                showUpdateBanner(msg, showAction = !ok, showProgress = ok)
                if (ok) updateProgressBar.progress = 100
            }
        )
    }

    private fun showUpdateBanner(message: String, showAction: Boolean, showProgress: Boolean) {
        txtUpdateInfo.text = message
        btnUpdateNow.visibility = if (showAction) View.VISIBLE else View.GONE
        updateProgressBar.visibility = if (showProgress) View.VISIBLE else View.GONE
        updateBanner.visibility = View.VISIBLE
    }

    private fun applyFestiveHeaderUi() {
        imgSantaHat.visibility = if (festiveSkin == "christmas") View.VISIBLE else View.GONE
        txtNewYearBadge.visibility = if (festiveSkin == "newyear") View.VISIBLE else View.GONE
        if (festiveSkin == "newyear") {
            txtNewYearBadge.background = GradientDrawable().apply {
                setColor(Color.parseColor("#33FFD700"))
                setStroke(2, Color.parseColor("#99FFD700"))
                cornerRadius = 99f
            }
        }
    }

    private fun setFestiveSkin(skin: String, forceWelcome: Boolean) {
        festiveSkin = skin
        prefs.edit().putString("festiveSkin", skin).apply()
        applyFestiveHeaderUi()
        injectFestive(forceWelcome)
    }

    private fun injectFestive(forceWelcome: Boolean) {
        webView.evaluateJavascript(
            PxbMobileInjector.buildFestiveScript(this, festiveSkin, snowAccumulate, forceWelcome),
            null
        )
    }

    private fun updateBookmarkIcon() {
        val saved = isBookmarked(webView.url.orEmpty())
        btnBookmark.setImageResource(
            if (saved) R.drawable.ic_star_filled else R.drawable.ic_star_outline
        )
    }
}
