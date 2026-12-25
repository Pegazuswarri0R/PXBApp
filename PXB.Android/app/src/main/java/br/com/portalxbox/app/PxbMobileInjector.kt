package br.com.portalxbox.app

import android.content.Context
import android.util.Base64
import org.json.JSONObject
import java.util.Calendar

object PxbMobileInjector {

    private var cachedFestiveCss: String? = null
    private var cachedFestiveJs: String? = null
    private var cachedLogoDataUri: String? = null

    fun defaultSeasonalSkin(): String {
        val cal = Calendar.getInstance()
        val month = cal.get(Calendar.MONTH) + 1
        val day = cal.get(Calendar.DAY_OF_MONTH)
        return when {
            month == 12 && day <= 28 -> "christmas"
            (month == 12 && day >= 29) || (month == 1 && day <= 6) -> "newyear"
            else -> "none"
        }
    }

    fun buildFestiveScript(context: Context, skin: String, snowAccumulate: Boolean, forceWelcome: Boolean): String {
        val css = cachedFestiveCss ?: readAssetText(context, "festive.css").also { cachedFestiveCss = it }
        val js = cachedFestiveJs ?: readAssetText(context, "festive.js").also { cachedFestiveJs = it }
        val logoUri = cachedLogoDataUri ?: readAssetBase64Png(context, "pxb-logo.png").also { cachedLogoDataUri = it }

        return """
            (function() {
              try {
                let fst = document.getElementById('pxb-festive-style');
                if (!fst) {
                  fst = document.createElement('style');
                  fst.id = 'pxb-festive-style';
                  document.head.appendChild(fst);
                }
                fst.textContent = ${JSONObject.quote(css)};

                if (!window.PXBFestive) {
                  $js
                }

                if (window.PXBFestive) {
                  window.PXBFestive.apply({
                    skin: ${JSONObject.quote(skin)},
                    snowAccumulate: ${if (snowAccumulate) "true" else "false"},
                    logoUrl: ${JSONObject.quote(logoUri)},
                    forceWelcome: ${if (forceWelcome) "true" else "false"}
                  });
                }
              } catch (e) {}
            })();
        """.trimIndent()
    }

    private fun readAssetText(context: Context, name: String): String {
        return try {
            context.assets.open(name).bufferedReader().use { it.readText() }
        } catch (_: Exception) {
            ""
        }
    }

    private fun readAssetBase64Png(context: Context, name: String): String {
        return try {
            val bytes = context.assets.open(name).use { it.readBytes() }
            "data:image/png;base64," + Base64.encodeToString(bytes, Base64.NO_WRAP)
        } catch (_: Exception) {
            ""
        }
    }

    fun buildInjectionScript(isAmoled: Boolean): String {
        val amoledCss = if (isAmoled) {
            """
            :root, html, body, .p-pageWrapper, .p-body, .p-body-inner {
                --bg: #000000 !important;
                --bg2: #080a0f !important;
                --bg3: #0d1017 !important;
                --bg4: #141925 !important;
                background: #000000 !important;
            }
            .block-container, .message--post, .structItem--thread, .node--forum {
                background: #080a0f !important;
                border-color: #191f2c !important;
            }
            """
        } else ""

        val css = """
            /* 1. Remove cabeçalhos/rodapés duplicados e banners de cookie para experiência 100% nativa */
            .cookie-banner, #cookieBanner, .cxf-mobile-footer, #cxf_mobile_footer,
            header.pxb-custom-header, body > header, .p-header, .p-navSticky {
                display: none !important;
            }
            html, body {
                padding-top: 6px !important;
                padding-bottom: 72px !important;
                overflow-x: hidden !important;
                -webkit-font-smoothing: antialiased !important;
            }

            /* 2. Cards limpos e modernos para listas de tópicos e fóruns no celular */
            .p-body-inner { padding-left: 10px !important; padding-right: 10px !important; }
            .p-title-value {
                font-size: 19px !important;
                line-height: 1.3 !important;
                font-weight: 800 !important;
            }
            .structItemContainer-group { display: flex; flex-direction: column; gap: 8px; }
            .structItem--thread {
                background: #131720 !important;
                border: 1px solid #1e2535 !important;
                border-radius: 14px !important;
                padding: 10px 12px !important;
                margin: 0 !important;
                box-shadow: 0 2px 10px rgba(0,0,0,0.22);
            }
            .structItem--thread.is-unread {
                border-left: 3px solid #3CAD08 !important;
            }
            .structItem-title a {
                font-size: 14.8px !important;
                line-height: 1.38 !important;
                font-weight: 600 !important;
            }
            .node--forum {
                background: #131720 !important;
                border: 1px solid #1e2535 !important;
                border-radius: 14px !important;
                margin-bottom: 10px !important;
                overflow: hidden !important;
            }

            /* 3. Leitura confortável nos posts de tópicos */
            .message--post {
                background: #131720 !important;
                border: 1px solid #1e2535 !important;
                border-radius: 16px !important;
                margin-bottom: 12px !important;
                overflow: hidden !important;
            }
            .message-body .bbWrapper {
                font-size: 15.2px !important;
                line-height: 1.64 !important;
                word-break: break-word !important;
            }
            .message-body img {
                max-width: 100% !important;
                height: auto !important;
                border-radius: 10px !important;
            }
            .bbCodeBlock--quote {
                background: #161b26 !important;
                border: 1px solid #1e2535 !important;
                border-left: 3px solid #3CAD08 !important;
                border-radius: 10px !important;
            }

            /* 4. Paginação mais fácil de tocar com o polegar */
            .pageNav-page a, .pageNav-jump {
                min-height: 36px !important;
                min-width: 34px !important;
                display: inline-flex !important;
                align-items: center !important;
                justify-content: center !important;
                border-radius: 9px !important;
                font-weight: 700 !important;
            }
            .pageNav-page.pageNav-page--current a {
                background: #3CAD08 !important;
                border-color: #3CAD08 !important;
                color: #fff !important;
            }

            /* 5. Barra flutuante de ações rápidas para polegar */
            #pxb-mobile-fab-dock {
                position: fixed;
                right: 12px;
                bottom: 14px;
                z-index: 99999;
                display: flex;
                align-items: center;
                gap: 6px;
                padding: 6px;
                background: rgba(19, 23, 32, 0.92);
                backdrop-filter: blur(12px);
                border: 1px solid rgba(60, 173, 8, 0.42);
                border-radius: 999px;
                box-shadow: 0 10px 28px rgba(0, 0, 0, 0.55);
            }
            #pxb-mobile-fab-dock button {
                min-width: 38px;
                height: 38px;
                padding: 0 10px;
                border-radius: 999px;
                border: 1px solid #232c40;
                background: #161b26;
                color: #e4e8f0;
                font-size: 14px;
                font-weight: 800;
                display: inline-flex;
                align-items: center;
                justify-content: center;
            }
            #pxb-mobile-fab-dock button.pxb-fab-primary {
                background: #3CAD08;
                border-color: #3CAD08;
                color: #fff;
            }

            $amoledCss
        """.trimIndent()

        return """
            (function() {
              try {
                let st = document.getElementById('pxb-android-ux');
                if (!st) {
                  st = document.createElement('style');
                  st.id = 'pxb-android-ux';
                  document.head.appendChild(st);
                }
                st.textContent = ${JSONObject.quote(css)};

                // Report login status & unread alerts back to native Android shell
                const xfLogged = document.documentElement.getAttribute('data-logged-in') === 'true';
                const homeLogged = document.body && !document.body.classList.contains('logged-out') &&
                                   !!document.querySelector('.nav-hamburger--user, .exo-card, .nav-user-avatar');
                const logged = xfLogged || homeLogged;
                const nameEl = document.querySelector('.p-navgroup-link--user .p-navgroup-linkText, .nav-hamburger-name, .exo-name');
                const username = nameEl ? nameEl.textContent.trim() : '';
                const alertBadge = document.querySelector('.p-navgroup-link--alerts');
                const unreadAlerts = alertBadge ? parseInt(alertBadge.getAttribute('data-badge') || '0', 10) || 0 : 0;

                if (window.PXBBridge && typeof window.PXBBridge.onPageMeta === 'function') {
                  window.PXBBridge.onPageMeta(logged, username, unreadAlerts);
                }

                // Floating thumb quick-action dock (Previous/Next Page, Quick Reply, Scroll Top)
                const oldDock = document.getElementById('pxb-mobile-fab-dock');
                if (oldDock) oldDock.remove();

                const prevLink = document.querySelector('.pageNav-jump--prev, .pageNavSimple-el--prev');
                const nextLink = document.querySelector('.pageNav-jump--next, .pageNavSimple-el--next');
                const replyBox = document.querySelector('.js-quickReply .fr-element, textarea[name="message"], .js-quickReply');

                const dock = document.createElement('div');
                dock.id = 'pxb-mobile-fab-dock';

                if (prevLink && prevLink.href) {
                  const bPrev = document.createElement('button');
                  bPrev.textContent = '‹';
                  bPrev.title = 'Página anterior';
                  bPrev.onclick = () => { location.href = prevLink.href; };
                  dock.appendChild(bPrev);
                }

                if (nextLink && nextLink.href) {
                  const bNext = document.createElement('button');
                  bNext.textContent = '›';
                  bNext.title = 'Próxima página';
                  bNext.onclick = () => { location.href = nextLink.href; };
                  dock.appendChild(bNext);
                }

                if (replyBox) {
                  const bReply = document.createElement('button');
                  bReply.textContent = '💬';
                  bReply.className = 'pxb-fab-primary';
                  bReply.title = 'Responder tópico';
                  bReply.onclick = () => {
                    replyBox.scrollIntoView({ behavior: 'smooth', block: 'center' });
                    if (typeof replyBox.focus === 'function') replyBox.focus();
                  };
                  dock.appendChild(bReply);
                }

                const bTop = document.createElement('button');
                bTop.textContent = '↑';
                bTop.title = 'Voltar ao topo';
                bTop.style.display = window.scrollY > 360 ? 'inline-flex' : 'none';
                bTop.onclick = () => window.scrollTo({ top: 0, behavior: 'smooth' });
                dock.appendChild(bTop);

                const updateDockVis = () => {
                  bTop.style.display = window.scrollY > 360 ? 'inline-flex' : 'none';
                  dock.style.display = (dock.children.length > 1 || window.scrollY > 360) ? 'flex' : 'none';
                };
                updateDockVis();
                window.addEventListener('scroll', updateDockVis, { passive: true });

                document.body.appendChild(dock);
              } catch (e) {}
            })();
        """.trimIndent()
    }
}
