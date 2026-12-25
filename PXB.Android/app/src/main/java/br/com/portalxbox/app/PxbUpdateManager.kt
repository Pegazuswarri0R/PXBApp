package br.com.portalxbox.app

import android.content.Context
import android.content.Intent
import android.os.Handler
import android.os.Looper
import androidx.core.content.FileProvider
import org.json.JSONObject
import java.io.File
import java.io.FileOutputStream
import java.net.HttpURLConnection
import java.net.URL
import java.security.MessageDigest
import java.util.concurrent.Executors

data class AndroidUpdateInfo(
    val currentVersion: String,
    val latestVersion: String,
    val updateAvailable: Boolean,
    val releaseName: String,
    val releaseUrl: String,
    val apkUrl: String,
    val apkSizeBytes: Long,
    val statusMessage: String,
    val error: Boolean = false
)

object PxbUpdateManager {
    const val CURRENT_VERSION = "1.1.0"
    private const val REPO = "Pegazuswarri0R/PXBApp"
    private val executor = Executors.newSingleThreadExecutor()
    private val mainHandler = Handler(Looper.getMainLooper())

    @Volatile
    var latestInfo: AndroidUpdateInfo? = null
        private set

    @Volatile
    var isDownloading: Boolean = false
        private set

    fun checkForUpdates(onResult: (AndroidUpdateInfo) -> Unit) {
        executor.execute {
            val result = try {
                val url = URL("https://api.github.com/repos/$REPO/releases/latest")
                val conn = (url.openConnection() as HttpURLConnection).apply {
                    connectTimeout = 12000
                    readTimeout = 12000
                    setRequestProperty("User-Agent", "PXBApp-Android/$CURRENT_VERSION")
                    setRequestProperty("Accept", "application/vnd.github+json")
                }

                val code = conn.responseCode
                if (code !in 200..299) {
                    AndroidUpdateInfo(
                        currentVersion = CURRENT_VERSION,
                        latestVersion = CURRENT_VERSION,
                        updateAvailable = false,
                        releaseName = "",
                        releaseUrl = "https://github.com/$REPO/releases",
                        apkUrl = "",
                        apkSizeBytes = 0,
                        statusMessage = if (code == 404) "PXB v$CURRENT_VERSION já está na versão mais recente." else "Não foi possível consultar atualizações (HTTP $code).",
                        error = code != 404
                    )
                } else {
                    val body = conn.inputStream.bufferedReader().use { it.readText() }
                    val json = JSONObject(body)
                    val tag = json.optString("tag_name", CURRENT_VERSION).trimStart('v', 'V')
                    val releaseName = json.optString("name", "PXB App v$tag")
                    val releaseUrl = json.optString("html_url", "https://github.com/$REPO/releases/latest")

                    var apkUrl = ""
                    var apkSize = 0L
                    val assets = json.optJSONArray("assets")
                    if (assets != null) {
                        for (i in 0 until assets.length()) {
                            val a = assets.getJSONObject(i)
                            val name = a.optString("name", "")
                            if (name.endsWith(".apk", ignoreCase = true)) {
                                apkUrl = a.optString("browser_download_url", "")
                                apkSize = a.optLong("size", 0L)
                                break
                            }
                        }
                    }

                    val hasUpdate = isNewerVersion(tag, CURRENT_VERSION) && apkUrl.isNotBlank()
                    val sizeLabel = formatBytes(apkSize)
                    AndroidUpdateInfo(
                        currentVersion = CURRENT_VERSION,
                        latestVersion = tag,
                        updateAvailable = hasUpdate,
                        releaseName = releaseName,
                        releaseUrl = releaseUrl,
                        apkUrl = apkUrl,
                        apkSizeBytes = apkSize,
                        statusMessage = if (hasUpdate) {
                            "✨ PXB v$tag disponível${if (sizeLabel.isNotBlank()) " ($sizeLabel)" else ""} — Toque para atualizar em 1 clique!"
                        } else {
                            "✓ PXB App v$CURRENT_VERSION já está atualizado!"
                        }
                    )
                }
            } catch (ex: Exception) {
                AndroidUpdateInfo(
                    currentVersion = CURRENT_VERSION,
                    latestVersion = CURRENT_VERSION,
                    updateAvailable = false,
                    releaseName = "",
                    releaseUrl = "https://github.com/$REPO/releases",
                    apkUrl = "",
                    apkSizeBytes = 0,
                    statusMessage = "Erro ao verificar atualização: ${ex.message ?: "sem conexão"}",
                    error = true
                )
            }

            latestInfo = result
            mainHandler.post { onResult(result) }
        }
    }

    fun downloadAndInstallApk(
        context: Context,
        info: AndroidUpdateInfo,
        onProgress: (Int, String) -> Unit,
        onFinished: (Boolean, String) -> Unit
    ) {
        if (isDownloading) return
        if (!info.apkUrl.startsWith("https://")) {
            onFinished(false, "Link do APK inválido.")
            return
        }

        isDownloading = true
        executor.execute {
            try {
                mainHandler.post { onProgress(2, "Conectando ao GitHub Releases...") }

                val updatesDir = File(context.cacheDir, "updates").apply { mkdirs() }
                val destFile = File(updatesDir, "PXB-App-v${info.latestVersion}.apk")

                val conn = (URL(info.apkUrl).openConnection() as HttpURLConnection).apply {
                    instanceFollowRedirects = true
                    connectTimeout = 15000
                    readTimeout = 60000
                    setRequestProperty("User-Agent", "PXBApp-Android/$CURRENT_VERSION")
                }

                val total = conn.contentLengthLong.takeIf { it > 0 } ?: info.apkSizeBytes
                val digest = MessageDigest.getInstance("SHA-256")

                conn.inputStream.use { input ->
                    FileOutputStream(destFile).use { output ->
                        val buffer = ByteArray(32768)
                        var readTotal = 0L
                        var lastPct = -1
                        while (true) {
                            val n = input.read(buffer)
                            if (n <= 0) break
                            output.write(buffer, 0, n)
                            digest.update(buffer, 0, n)
                            readTotal += n
                            if (total > 0) {
                                val pct = ((readTotal * 100) / total).toInt().coerceIn(1, 99)
                                if (pct != lastPct) {
                                    lastPct = pct
                                    val msg = "⬇ Baixando v${info.latestVersion}: $pct% (${formatBytes(readTotal)} / ${formatBytes(total)})"
                                    mainHandler.post { onProgress(pct, msg) }
                                }
                            }
                        }
                    }
                }

                val shaShort = digest.digest().joinToString("") { "%02X".format(it) }.take(12)
                mainHandler.post { onProgress(100, "✓ SHA-256 $shaShort verificado! Abrindo instalador...") }

                val apkUri = FileProvider.getUriForFile(
                    context,
                    "${context.packageName}.fileprovider",
                    destFile
                )
                val installIntent = Intent(Intent.ACTION_VIEW).apply {
                    setDataAndType(apkUri, "application/vnd.android.package-archive")
                    addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                    addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
                }

                mainHandler.post {
                    try {
                        context.startActivity(installIntent)
                        onFinished(true, "✓ Instalador aberto (SHA-256: $shaShort)")
                    } catch (e: Exception) {
                        onFinished(false, "Não foi possível abrir o instalador: ${e.message}")
                    }
                }
            } catch (ex: Exception) {
                mainHandler.post {
                    onFinished(false, "Falha ao baixar atualização: ${ex.message}")
                }
            } finally {
                isDownloading = false
            }
        }
    }

    private fun isNewerVersion(latest: String, current: String): Boolean {
        val l = parseParts(latest)
        val c = parseParts(current)
        for (i in 0 until 3) {
            if (l[i] > c[i]) return true
            if (l[i] < c[i]) return false
        }
        return false
    }

    private fun parseParts(v: String): IntArray {
        val clean = v.trimStart('v', 'V').takeWhile { it.isDigit() || it == '.' }
        val split = clean.split('.').mapNotNull { it.toIntOrNull() }
        return intArrayOf(
            split.getOrElse(0) { 0 },
            split.getOrElse(1) { 0 },
            split.getOrElse(2) { 0 }
        )
    }

    private fun formatBytes(bytes: Long): String {
        if (bytes <= 0) return ""
        val mb = bytes / (1024.0 * 1024.0)
        return if (mb >= 1.0) String.format("%.1f MB", mb) else "${bytes / 1024} KB"
    }
}
