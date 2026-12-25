(() => {
  const OFFICIAL_BASE = 'https://www.portalxbox.com.br';
  const STORAGE_BOOKMARKS = 'pxb_bookmarks_v1';
  const STORAGE_HISTORY = 'pxb_history_v1';
  const STORAGE_PREFS = 'pxb_prefs_v1';

  const els = {
    content: document.getElementById('content'),
    topbarTitle: document.getElementById('topbarTitle'),
    topbarSub: document.getElementById('topbarSub'),
    btnBack: document.getElementById('btnBack'),
    mobileBrand: document.getElementById('mobileBrandBtn'),
    btnSearch: document.getElementById('btnSearch'),
    btnFestive: document.getElementById('btnFestive'),
    btnRefresh: document.getElementById('btnRefresh'),
    btnSettings: document.getElementById('btnSettings'),
    btnSettingsSide: document.getElementById('btnSettingsSide'),
    btnUpdateSide: document.getElementById('btnUpdateSide'),
    btnUpdateSideText: document.getElementById('btnUpdateSideText'),
    btnCheckUpdateModal: document.getElementById('btnCheckUpdateModal'),
    updateBanner: document.getElementById('updateBanner'),
    updateBadge: document.getElementById('updateBadge'),
    updateMsg: document.getElementById('updateMsg'),
    btnUpdateAction: document.getElementById('btnUpdateAction'),
    btnUpdateNotes: document.getElementById('btnUpdateNotes'),
    btnUpdateClose: document.getElementById('btnUpdateClose'),
    btnInstallPwa: document.getElementById('btnInstallPwa'),
    fabTop: document.getElementById('fabTop'),
    ptrBar: document.getElementById('ptrBar'),
    ptrText: document.getElementById('ptrText'),
    searchModal: document.getElementById('searchModal'),
    searchInput: document.getElementById('searchInput'),
    searchResults: document.getElementById('searchResults'),
    btnCloseSearch: document.getElementById('btnCloseSearch'),
    settingsModal: document.getElementById('settingsModal'),
    btnCloseSettings: document.getElementById('btnCloseSettings'),
    themeSegmented: document.getElementById('themeSegmented'),
    fontSegmented: document.getElementById('fontSegmented'),
    festiveSegmented: document.getElementById('festiveSegmented'),
    snowPileRow: document.getElementById('snowPileRow'),
    toggleSnowPile: document.getElementById('toggleSnowPile'),
    fireworksTestRow: document.getElementById('fireworksTestRow'),
    btnTriggerFireworks: document.getElementById('btnTriggerFireworks'),
    toggleCompact: document.getElementById('toggleCompact'),
    btnClearHistory: document.getElementById('btnClearHistory'),
    lightbox: document.getElementById('lightbox'),
    lightboxImg: document.getElementById('lightboxImg'),
    lightboxClose: document.getElementById('lightboxClose'),
    toast: document.getElementById('toast'),
    sideBookmarkCount: document.getElementById('sideBookmarkCount')
  };

  let currentView = { type: 'home' };
  const navStack = [];
  let deferredInstallPrompt = null;
  let latestUpdateData = null;

  // ── PREFERENCES & STORAGE ──
  function loadJson(key, fallback) {
    try { return JSON.parse(localStorage.getItem(key) || 'null') ?? fallback; }
    catch { return fallback; }
  }
  function saveJson(key, val) {
    try { localStorage.setItem(key, JSON.stringify(val)); } catch {}
  }

  function defaultSeasonalSkin() {
    const now = new Date();
    const m = now.getMonth() + 1;
    const d = now.getDate();
    if (m === 12 && d <= 28) return 'christmas';
    if ((m === 12 && d >= 29) || (m === 1 && d <= 6)) return 'newyear';
    return 'none';
  }

  let prefs = Object.assign(
    { theme: 'pxb', font: 'md', compact: false, festiveSkin: defaultSeasonalSkin(), snowAccumulate: true },
    loadJson(STORAGE_PREFS, {})
  );
  let bookmarks = loadJson(STORAGE_BOOKMARKS, []);
  let historyList = loadJson(STORAGE_HISTORY, []);

  function applyPrefs(forceWelcome = false) {
    document.body.classList.toggle('theme-amoled', prefs.theme === 'amoled');
    document.body.classList.remove('font-sm', 'font-md', 'font-lg', 'font-xl');
    document.body.classList.add(`font-${prefs.font}`);
    document.body.classList.toggle('compact-mode', !!prefs.compact);
    els.toggleCompact.checked = !!prefs.compact;

    els.themeSegmented.querySelectorAll('button').forEach((b) =>
      b.classList.toggle('active', b.dataset.theme === prefs.theme));
    els.fontSegmented.querySelectorAll('button').forEach((b) =>
      b.classList.toggle('active', b.dataset.font === prefs.font));

    if (els.festiveSegmented) {
      els.festiveSegmented.querySelectorAll('button').forEach((b) =>
        b.classList.toggle('active', b.dataset.festive === prefs.festiveSkin));
    }
    if (els.toggleSnowPile) els.toggleSnowPile.checked = prefs.snowAccumulate !== false;
    if (els.snowPileRow) els.snowPileRow.hidden = prefs.festiveSkin !== 'christmas';
    if (els.fireworksTestRow) els.fireworksTestRow.hidden = prefs.festiveSkin !== 'newyear';

    if (els.btnFestive) {
      els.btnFestive.classList.toggle('festive-christmas', prefs.festiveSkin === 'christmas');
      els.btnFestive.classList.toggle('festive-newyear', prefs.festiveSkin === 'newyear');
      els.btnFestive.textContent = prefs.festiveSkin === 'christmas' ? '🎄'
        : prefs.festiveSkin === 'newyear' ? '🎆' : '✨';
      els.btnFestive.title = prefs.festiveSkin === 'christmas'
        ? 'Skin de Natal ativa (clique para alternar p/ Ano Novo 2027)'
        : prefs.festiveSkin === 'newyear'
          ? 'Skin Ano Novo 2027 ativa (clique para voltar ao Padrão)'
          : 'Ativar Skin Festiva (Natal / Ano Novo 2027)';
    }

    if (window.PXBFestive) {
      window.PXBFestive.apply({
        skin: prefs.festiveSkin,
        snowAccumulate: prefs.snowAccumulate !== false,
        logoUrl: '/icons/pxb-logo.png',
        forceWelcome
      });
    }

    const metaTheme = document.querySelector('meta[name="theme-color"]');
    if (metaTheme) metaTheme.content = prefs.theme === 'amoled' ? '#000000' : '#0e1118';
  }

  window.PXBAppSetFestive = (skin, snowAccumulate, forceWelcome = false) => {
    prefs.festiveSkin = skin;
    if (typeof snowAccumulate === 'boolean') prefs.snowAccumulate = snowAccumulate;
    saveJson(STORAGE_PREFS, prefs);
    applyPrefs(forceWelcome);
  };

  function updateBookmarkBadge() {
    if (bookmarks.length > 0) {
      els.sideBookmarkCount.textContent = String(bookmarks.length);
      els.sideBookmarkCount.hidden = false;
    } else {
      els.sideBookmarkCount.hidden = true;
    }
  }

  function isBookmarked(path) {
    return bookmarks.some((b) => b.path === path);
  }

  function toggleBookmark(topic) {
    if (isBookmarked(topic.path)) {
      bookmarks = bookmarks.filter((b) => b.path !== topic.path);
      showToast('Removido dos favoritos');
    } else {
      bookmarks.unshift({
        path: topic.path,
        title: topic.title,
        forumName: topic.forumName || 'Fórum PXB',
        savedAt: Date.now()
      });
      bookmarks = bookmarks.slice(0, 60);
      showToast('Salvo nos favoritos ⭐');
    }
    saveJson(STORAGE_BOOKMARKS, bookmarks);
    updateBookmarkBadge();
  }

  function recordHistory(thread) {
    historyList = historyList.filter((h) => h.path !== thread.threadPath);
    historyList.unshift({
      path: thread.threadPath,
      title: thread.title,
      forumName: thread.forumName,
      page: thread.currentPage,
      visitedAt: Date.now()
    });
    historyList = historyList.slice(0, 30);
    saveJson(STORAGE_HISTORY, historyList);
  }

  // ── HELPERS ──
  function esc(str) {
    return String(str ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;');
  }

  function showToast(msg) {
    els.toast.textContent = msg;
    els.toast.classList.add('show');
    clearTimeout(showToast._t);
    showToast._t = setTimeout(() => els.toast.classList.remove('show'), 2600);
  }

  function openOfficial(url) {
    // If hosted inside PXB.Desktop WebView2 or PXB.Android WebView, notify native shell to open in authenticated mode!
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ type: 'openOfficial', url });
      return;
    }
    if (window.PXBAndroid && typeof window.PXBAndroid.openOfficial === 'function') {
      window.PXBAndroid.openOfficial(url);
      return;
    }
    window.open(url, '_blank', 'noopener,noreferrer');
  }

  function setHeader(title, sub, showBack = false) {
    els.topbarTitle.textContent = title;
    els.topbarSub.textContent = sub || '';
    els.btnBack.hidden = !showBack;
    if (els.mobileBrand) els.mobileBrand.style.display = showBack ? 'none' : '';
  }

  function setActiveTab(navKey, forumPath = null) {
    document.querySelectorAll('.side-link, .tab-btn').forEach((btn) => {
      const isMatch = forumPath
        ? btn.dataset.forum === forumPath
        : btn.dataset.nav === navKey;
      btn.classList.toggle('active', isMatch);
    });
  }

  function renderSkeletons(count = 6) {
    els.content.innerHTML = Array.from({ length: count }, () => '<div class="skeleton"></div>').join('');
  }

  async function apiGet(url) {
    const res = await fetch(url);
    if (!res.ok) {
      let detail = `Erro HTTP ${res.status}`;
      try { const j = await res.json(); detail = j.detail || j.title || detail; } catch {}
      throw new Error(detail);
    }
    return res.json();
  }

  function avatarHtml(url, name) {
    const initial = esc((name || 'P').trim().charAt(0).toUpperCase());
    if (url) {
      return `<img src="${esc(url)}" alt="${esc(name)}" loading="lazy" onerror="this.remove()" />`;
    }
    return initial;
  }

  function topicCardHtml(t) {
    const prefix = t.prefix
      ? `<span class="pill pill--${esc(t.prefixStyle || 'neutral')}">${esc(t.prefix)}</span>`
      : '';
    const sticky = t.isSticky ? '<span class="pill pill--green">Fixo</span>' : '';
    const locked = t.isLocked ? '<span class="pill pill--neutral">🔒</span>' : '';
    return `
      <button class="topic-card ${t.isSticky ? 'is-sticky' : ''}" data-thread="${esc(t.url)}">
        <div class="avatar">${avatarHtml(t.authorAvatar, t.author)}</div>
        <div class="topic-body">
          <div class="topic-top">${sticky}${locked}${prefix}<span class="topic-title">${esc(t.title)}</span></div>
          <div class="topic-meta">
            <span>${esc(t.author || 'Membro')}</span>
            ${t.lastTime ? `<span>· ${esc(t.lastTime)}</span>` : ''}
            ${t.forumName ? `<span>· ${esc(t.forumName)}</span>` : ''}
          </div>
        </div>
        <div class="topic-stat">
          <div class="topic-stat-val">${esc(t.replies)}</div>
          <div class="topic-stat-lbl">posts</div>
        </div>
      </button>`;
  }

  // ── VIEWS ──
  async function renderHome(refresh = false) {
    currentView = { type: 'home' };
    setHeader('Portal Xbox', 'A maior comunidade Xbox do Brasil', false);
    setActiveTab('home');
    renderSkeletons(5);

    try {
      const data = await apiGet(`/api/pxb/home?refresh=${refresh ? 'true' : 'false'}`);
      const feat = data.featured;

      els.content.innerHTML = `
        <section class="hero-card">
          <div class="hero-kicker"><span class="live-dot"></span> ${esc(data.stats.online)} membros online agora</div>
          <div class="hero-headline">A Última Comunidade Xbox</div>
          <p class="hero-sub">Navegação rápida, leitura limpa e acesso instantâneo às discussões, Game Pass e lançamentos do PXB.</p>
          <div class="hero-actions">
            <button class="btn btn-green" data-forum="/comunidade/index.php?forums/geral.18/">Abrir Fórum Geral</button>
            <button class="btn btn-ghost" data-nav="whats-new">⚡ Novos Posts</button>
            <button class="btn btn-ghost" data-official="${OFFICIAL_BASE}/comunidade/index.php?login/">🔐 Entrar no PXB</button>
          </div>
        </section>

        <section class="stats-grid">
          <div class="stat-card"><span class="stat-val">${esc(data.stats.members)}</span><span class="stat-lbl">Membros</span></div>
          <div class="stat-card"><span class="stat-val">${esc(data.stats.messages)}</span><span class="stat-lbl">Mensagens</span></div>
          <div class="stat-card"><span class="stat-val">${esc(data.stats.topics)}</span><span class="stat-lbl">Tópicos</span></div>
          <div class="stat-card stat-card--online"><span class="stat-val">${esc(data.stats.online)}</span><span class="stat-lbl">Online agora</span></div>
        </section>

        ${feat ? `
          <div class="section-head">
            <h2>Em Destaque</h2>
            <button class="section-more" data-nav="forums">Ver fóruns →</button>
          </div>
          <div class="featured-card" data-thread="${esc(feat.url)}">
            <div class="featured-bg" style="background-image:url('${esc(feat.imageUrl)}')"></div>
            <div class="featured-scrim"></div>
            <div class="featured-body">
              <span class="featured-badge">Destaque PXB</span>
              <div class="featured-title">${esc(feat.title)}</div>
              <div class="featured-summary">${esc(feat.summary)}</div>
              <div class="featured-meta">
                ${feat.authorAvatar ? `<img src="${esc(feat.authorAvatar)}" alt="" />` : ''}
                <strong>${esc(feat.author)}</strong>
                <span>· ${esc(feat.meta)}</span>
              </div>
            </div>
          </div>
        ` : ''}

        <div class="section-head">
          <h2>Últimas Discussões</h2>
          <button class="section-more" data-nav="whats-new">Ver tudo →</button>
        </div>
        <div class="topic-list">
          ${data.latestTopics.map(topicCardHtml).join('')}
        </div>

        ${data.upcomingGames?.length ? `
          <div class="section-head">
            <h2>Próximos Lançamentos</h2>
            <button class="section-more" data-nav="gamepass">Ver todos →</button>
          </div>
          <div class="h-scroll">
            ${data.upcomingGames.slice(0, 10).map((g) => `
              <a class="gp-card" href="${esc(g.url)}" target="_blank" rel="noopener">
                <div class="release-badge">
                  <span class="release-day">${esc(g.releaseDay)}</span>
                  ${g.releaseMonth ? `<span class="release-month">${esc(g.releaseMonth)}</span>` : ''}
                </div>
                <img src="${esc(g.cover)}" alt="${esc(g.name)}" loading="lazy" />
                <div class="gp-card-title">${esc(g.name)}</div>
              </a>
            `).join('')}
          </div>
        ` : ''}

        ${data.gamePass?.length ? `
          <div class="section-head">
            <h2>Novidades no Game Pass</h2>
            <button class="section-more" data-nav="gamepass">Catálogo →</button>
          </div>
          <div class="h-scroll">
            ${data.gamePass.slice(0, 12).map((g) => `
              <a class="gp-card" href="${esc(g.storeUrl)}" target="_blank" rel="noopener">
                <img src="${esc(g.imageUrl)}" alt="${esc(g.title)}" loading="lazy" />
                <div class="gp-card-title">${esc(g.title)}</div>
              </a>
            `).join('')}
          </div>
        ` : ''}
      `;
    } catch (err) {
      renderError('Não foi possível carregar a Home do PXB', err.message, () => renderHome(true));
    }
  }

  async function renderForums(refresh = false) {
    currentView = { type: 'forums' };
    setHeader('Fóruns PXB', 'Escolha uma categoria da comunidade', false);
    setActiveTab('forums');
    renderSkeletons(6);

    try {
      const forums = await apiGet(`/api/pxb/forums?refresh=${refresh ? 'true' : 'false'}`);
      els.content.innerHTML = `
        <div class="forum-grid">
          ${forums.map((f) => `
            <button class="forum-card" data-forum="${esc(f.url)}">
              <div class="forum-accent" style="background:${esc(f.accent)}"></div>
              <div class="forum-card-title">${esc(f.name)}</div>
              ${f.description ? `<div class="forum-card-desc">${esc(f.description)}</div>` : ''}
              <div class="forum-card-stats">
                <span>📌 ${esc(f.threadsCount)} tópicos</span>
                <span>💬 ${esc(f.messagesCount)} posts</span>
              </div>
              ${f.lastPostTitle ? `
                <div class="forum-card-last">
                  <strong>${esc(f.lastPostTitle)}</strong>
                  <span>${esc(f.lastPostAuthor)} · ${esc(f.lastPostTime)}</span>
                </div>
              ` : ''}
            </button>
          `).join('')}
        </div>
      `;
    } catch (err) {
      renderError('Erro ao carregar categorias', err.message, () => renderForums(true));
    }
  }

  async function renderForumList(path, page = 1, refresh = false, isWhatsNew = false) {
    currentView = { type: isWhatsNew ? 'whats-new' : 'forum', path, page };
    setHeader(isWhatsNew ? 'Novos Posts' : 'Carregando fórum...', `Página ${page}`, !isWhatsNew && navStack.length > 0);
    setActiveTab(isWhatsNew ? 'whats-new' : 'forums', isWhatsNew ? null : path);
    renderSkeletons(8);

    try {
      const endpoint = isWhatsNew
        ? `/api/pxb/whats-new?page=${page}&refresh=${refresh ? 'true' : 'false'}`
        : `/api/pxb/forum?path=${encodeURIComponent(path)}&page=${page}&refresh=${refresh ? 'true' : 'false'}`;
      const data = await apiGet(endpoint);

      setHeader(data.title, `Página ${data.currentPage} de ${data.totalPages}`, !isWhatsNew && navStack.length > 0);

      const stickySection = data.stickyTopics?.length ? `
        <div class="section-head"><h2>Tópicos Fixos</h2></div>
        <div class="topic-list">${data.stickyTopics.map(topicCardHtml).join('')}</div>
      ` : '';

      els.content.innerHTML = `
        <div style="display:flex; justify-content:space-between; align-items:center; gap:10px; margin-bottom:14px; flex-wrap:wrap;">
          <span style="font-size:12px; color:var(--muted2)">Exibindo tópicos ao vivo do PXB</span>
          <button class="btn btn-green btn-sm" data-official="${esc(data.officialUrl)}">✏️ Novo Tópico / Modo Logado</button>
        </div>
        ${stickySection}
        ${stickySection ? '<div class="section-head"><h2>Discussões</h2></div>' : ''}
        <div class="topic-list">
          ${data.topics.length ? data.topics.map(topicCardHtml).join('') : '<div class="empty-hint">Nenhum tópico encontrado nesta página.</div>'}
        </div>
        ${pagerHtml(data.currentPage, data.totalPages, 'forum')}
      `;
      window.scrollTo({ top: 0, behavior: 'instant' });
      if (isWhatsNew && prefs.festiveSkin === 'newyear' && window.PXBFestive) {
        window.PXBFestive.triggerFireworks('whatsnew', true);
      }
    } catch (err) {
      renderError('Erro ao carregar tópicos', err.message, () => renderForumList(path, page, true, isWhatsNew));
    }
  }

  async function renderThread(path, page = 1, refresh = false) {
    currentView = { type: 'thread', path, page };
    setHeader('Carregando tópico...', `Página ${page}`, true);
    renderSkeletons(5);

    try {
      const data = await apiGet(`/api/pxb/thread?path=${encodeURIComponent(path)}&page=${page}&refresh=${refresh ? 'true' : 'false'}`);
      currentView = { type: 'thread', path: data.threadPath, page: data.currentPage, officialUrl: data.officialUrl };
      recordHistory(data);
      setHeader(data.title, `${data.forumName} · Pág. ${data.currentPage}/${data.totalPages}`, true);

      const saved = isBookmarked(data.threadPath);
      els.content.innerHTML = `
        <section class="thread-header">
          <button class="thread-crumb" data-forum="${esc(data.forumPath)}">← ${esc(data.forumName)}</button>
          <h1 class="thread-title">${esc(data.title)}</h1>
          ${data.metacriticHtml ? `<div class="metacritic-holder">${data.metacriticHtml}</div>` : ''}
          <div class="thread-toolbar">
            <button class="btn btn-green btn-sm" data-official="${esc(data.officialUrl)}">💬 Responder / Curtir (Logado)</button>
            <button class="btn btn-ghost btn-sm" id="btnToggleBookmark">${saved ? '⭐ Salvo nos Favoritos' : '☆ Favoritar'}</button>
            ${data.totalPages > 1 && data.currentPage < data.totalPages
              ? `<button class="btn btn-ghost btn-sm" data-goto-page="${data.totalPages}">⏭️ Última Pág. (${data.totalPages})</button>`
              : ''}
          </div>
        </section>

        ${data.totalPages > 1 ? pagerHtml(data.currentPage, data.totalPages, 'thread') : ''}

        <section class="posts-stack">
          ${data.posts.map((p) => `
            <article class="post-card" id="post-${esc(p.postId)}">
              <header class="post-head">
                <div class="post-avatar-wrap">
                  <div class="avatar">${avatarHtml(p.authorAvatar, p.author)}</div>
                  ${p.isOnline ? '<span class="online-dot" title="Online no PXB"></span>' : ''}
                </div>
                <div class="post-author-info">
                  <div class="post-author-row">
                    <span class="post-author-name">${esc(p.author)}</span>
                    ${p.authorBanner ? `<span class="post-banner">${esc(p.authorBanner)}</span>` : ''}
                  </div>
                  <div class="post-submeta">
                    ${p.authorTitle ? `<span>${esc(p.authorTitle)}</span><span>·</span>` : ''}
                    <span>${esc(p.dateText)}</span>
                  </div>
                </div>
                ${p.gamertag ? `
                  <div class="xbox-pill" title="Xbox Gamertag">
                    <span>🎮 ${esc(p.gamertag)}</span>
                    ${p.gamerscore ? `<span><span class="xbox-g">G</span>${esc(p.gamerscore)}</span>` : ''}
                  </div>
                ` : ''}
                <span class="post-num">${esc(p.number)}</span>
              </header>
              <div class="post-body">${p.contentHtml}</div>
              <footer class="post-foot">
                <span>${p.reactionsText ? `👍 ${esc(p.reactionsText)}` : ''}</span>
                <button class="btn btn-ghost btn-sm" data-official="${esc(p.officialPostUrl)}">Responder / Citar ↗</button>
              </footer>
            </article>
          `).join('')}
        </section>

        ${pagerHtml(data.currentPage, data.totalPages, 'thread')}
      `;

      document.getElementById('btnToggleBookmark')?.addEventListener('click', (e) => {
        toggleBookmark({ path: data.threadPath, title: data.title, forumName: data.forumName });
        e.currentTarget.textContent = isBookmarked(data.threadPath) ? '⭐ Salvo nos Favoritos' : '☆ Favoritar';
      });

      window.scrollTo({ top: 0, behavior: 'instant' });
      if (isWhatsNew && prefs.festiveSkin === 'newyear' && window.PXBFestive) {
        window.PXBFestive.triggerFireworks('whatsnew', true);
      }
    } catch (err) {
      renderError('Erro ao carregar tópico', err.message, () => renderThread(path, page, true));
    }
  }

  async function renderGamePass(refresh = false) {
    currentView = { type: 'gamepass' };
    setHeader('Game Pass & Lançamentos', 'Radar de jogos Xbox no PXB', false);
    setActiveTab('gamepass');
    renderSkeletons(5);

    try {
      const data = await apiGet(`/api/pxb/home?refresh=${refresh ? 'true' : 'false'}`);
      els.content.innerHTML = `
        <div class="section-head">
          <h2>Próximos Lançamentos</h2>
          <button class="section-more" data-official="${OFFICIAL_BASE}/jogos/">Calendário completo ↗</button>
        </div>
        <div class="h-scroll">
          ${data.upcomingGames.map((g) => `
            <a class="gp-card" href="${esc(g.url)}" target="_blank" rel="noopener">
              <div class="release-badge">
                <span class="release-day">${esc(g.releaseDay)}</span>
                ${g.releaseMonth ? `<span class="release-month">${esc(g.releaseMonth)}</span>` : ''}
              </div>
              <img src="${esc(g.cover)}" alt="${esc(g.name)}" loading="lazy" />
              <div class="gp-card-title">${esc(g.name)}</div>
            </a>
          `).join('')}
        </div>

        <div class="section-head">
          <h2>Novidades no Xbox Game Pass</h2>
          <button class="section-more" data-official="${OFFICIAL_BASE}/gamepass/">Abrir no PXB ↗</button>
        </div>
        <div style="display:grid; grid-template-columns:repeat(auto-fill, minmax(145px, 1fr)); gap:12px;">
          ${data.gamePass.map((g) => `
            <a class="gp-card" style="width:auto" href="${esc(g.storeUrl)}" target="_blank" rel="noopener">
              <img src="${esc(g.imageUrl)}" alt="${esc(g.title)}" loading="lazy" />
              <div class="gp-card-title">${esc(g.title)}</div>
            </a>
          `).join('')}
        </div>
      `;
    } catch (err) {
      renderError('Erro ao carregar catálogo Game Pass', err.message, () => renderGamePass(true));
    }
  }

  function renderBookmarks() {
    currentView = { type: 'bookmarks' };
    setHeader('Favoritos & Histórico', 'Tópicos salvos neste dispositivo', false);
    setActiveTab('bookmarks');

    els.content.innerHTML = `
      <div class="section-head"><h2>⭐ Tópicos Favoritos (${bookmarks.length})</h2></div>
      <div class="topic-list">
        ${bookmarks.length ? bookmarks.map((b) => `
          <button class="topic-card" data-thread="${esc(b.path)}">
            <div class="avatar">⭐</div>
            <div class="topic-body">
              <div class="topic-title">${esc(b.title)}</div>
              <div class="topic-meta"><span>${esc(b.forumName)}</span></div>
            </div>
          </button>
        `).join('') : '<div class="empty-hint">Você ainda não favoritou nenhum tópico. Abra qualquer discussão e toque em ☆ Favoritar.</div>'}
      </div>

      <div class="section-head"><h2>🕒 Lidos Recentemente</h2></div>
      <div class="topic-list">
        ${historyList.length ? historyList.map((h) => `
          <button class="topic-card" data-thread="${esc(h.path)}" data-page="${h.page || 1}">
            <div class="avatar">🕒</div>
            <div class="topic-body">
              <div class="topic-title">${esc(h.title)}</div>
              <div class="topic-meta"><span>${esc(h.forumName)} · Última página lida: ${h.page || 1}</span></div>
            </div>
          </button>
        `).join('') : '<div class="empty-hint">Seu histórico de leitura aparecerá aqui automaticamente.</div>'}
      </div>
    `;
  }

  function renderMore() {
    currentView = { type: 'more' };
    setHeader('Menu PXB', 'Atalhos, conta oficial e preferências', false);
    setActiveTab('more');

    els.content.innerHTML = `
      <div class="more-grid">
        <a class="more-tile" href="/download/pxb-android.apk" download="PXB-App.apk" style="border-color:rgba(60,173,8,0.45); background:linear-gradient(135deg, rgba(60,173,8,0.16), var(--bg2)); text-decoration:none;">
          <span class="more-tile-ico">🤖</span>
          <span class="more-tile-title">Baixar APK Android</span>
          <span class="more-tile-sub">App nativo PXB-App.apk</span>
        </a>
        <button class="more-tile" id="moreCheckUpdate" style="border-color:rgba(60,173,8,0.45);">
          <span class="more-tile-ico">🔄</span>
          <span class="more-tile-title">Atualizar PXB (1 Clique)</span>
          <span class="more-tile-sub">${latestUpdateData?.updateAvailable ? `Nova v${esc(latestUpdateData.latestVersion)} pronta!` : 'Versão atual v1.1.0'}</span>
        </button>
        <button class="more-tile" data-nav="bookmarks">
          <span class="more-tile-ico">⭐</span>
          <span class="more-tile-title">Favoritos & Histórico</span>
          <span class="more-tile-sub">${bookmarks.length} tópicos salvos</span>
        </button>
        <button class="more-tile" data-official="${OFFICIAL_BASE}/comunidade/index.php?login/">
          <span class="more-tile-ico">🔐</span>
          <span class="more-tile-title">Entrar no PXB</span>
          <span class="more-tile-sub">Login, alertas e MPs</span>
        </button>
        <button class="more-tile" data-official="${OFFICIAL_BASE}/chat/">
          <span class="more-tile-ico">💭</span>
          <span class="more-tile-title">PXB Chat</span>
          <span class="more-tile-sub">Bate-papo ao vivo</span>
        </button>
        <button class="more-tile" data-official="${OFFICIAL_BASE}/ranking/">
          <span class="more-tile-ico">🏆</span>
          <span class="more-tile-title">Ranking Xbox</span>
          <span class="more-tile-sub">Gamerscore da galera</span>
        </button>
        <button class="more-tile" id="moreOpenSettings">
          <span class="more-tile-ico">🎨</span>
          <span class="more-tile-title">Aparência & Fonte</span>
          <span class="more-tile-sub">AMOLED, tamanho da letra</span>
        </button>
        <button class="more-tile" data-official="${OFFICIAL_BASE}/comunidade/">
          <span class="more-tile-ico">🌐</span>
          <span class="more-tile-title">Fórum Completo</span>
          <span class="more-tile-sub">Versão web oficial</span>
        </button>
      </div>

      <div class="section-head"><h2>Atalho Rápido das Categorias</h2></div>
      <div class="topic-list">
        <button class="topic-card" data-forum="/comunidade/index.php?forums/geral.18/"><div class="avatar">🟢</div><div class="topic-body"><div class="topic-title">Geral (Xbox Series X|S & Ecossistema)</div></div></button>
        <button class="topic-card" data-forum="/comunidade/index.php?forums/d%C3%9Avidas-ajuda.30/"><div class="avatar">💡</div><div class="topic-body"><div class="topic-title">Dúvidas & Ajuda</div></div></button>
        <button class="topic-card" data-forum="/comunidade/index.php?forums/boteco.20/"><div class="avatar">🍻</div><div class="topic-body"><div class="topic-title">Boteco (Off-topic)</div></div></button>
        <button class="topic-card" data-forum="/comunidade/index.php?forums/playstation.11/"><div class="avatar">🔵</div><div class="topic-body"><div class="topic-title">PlayStation</div></div></button>
        <button class="topic-card" data-forum="/comunidade/index.php?forums/nintendo.22/"><div class="avatar">🔴</div><div class="topic-body"><div class="topic-title">Nintendo</div></div></button>
      </div>
    `;

    document.getElementById('moreOpenSettings')?.addEventListener('click', () => { els.settingsModal.hidden = false; });
    document.getElementById('moreCheckUpdate')?.addEventListener('click', () => handleOneClickUpdate(false));
  }

  function pagerHtml(curr, total, kind) {
    if (total <= 1) return '';
    return `
      <div class="pager">
        <button class="btn btn-ghost btn-sm" ${curr <= 1 ? 'disabled style="opacity:.4"' : `data-goto-page="${curr - 1}"`}>← Anterior</button>
        <button class="pager-info" data-jump-page="${total}" data-current-page="${curr}">Pág. ${curr} / ${total}</button>
        <button class="btn btn-ghost btn-sm" ${curr >= total ? 'disabled style="opacity:.4"' : `data-goto-page="${curr + 1}"`}>Próxima →</button>
      </div>
    `;
  }

  function renderError(title, msg, retryFn) {
    els.content.innerHTML = `
      <div class="empty-hint">
        <div style="font-size:16px; font-weight:700; color:#fff; margin-bottom:6px;">${esc(title)}</div>
        <div style="margin-bottom:14px;">${esc(msg)}</div>
        <button class="btn btn-green" id="btnRetryErr">Tentar novamente</button>
      </div>
    `;
    document.getElementById('btnRetryErr')?.addEventListener('click', retryFn);
  }

  // ── NAVIGATION DISPATCH ──
  function pushAndNavigate(nextFn) {
    navStack.push({ ...currentView });
    if (navStack.length > 25) navStack.shift();
    nextFn();
  }

  function goBack() {
    const prev = navStack.pop();
    if (!prev) return renderHome();
    if (prev.type === 'home') return renderHome();
    if (prev.type === 'forums') return renderForums();
    if (prev.type === 'whats-new') return renderForumList(prev.path, prev.page || 1, false, true);
    if (prev.type === 'forum') return renderForumList(prev.path, prev.page || 1, false, false);
    if (prev.type === 'thread') return renderThread(prev.path, prev.page || 1, false);
    if (prev.type === 'gamepass') return renderGamePass();
    if (prev.type === 'bookmarks') return renderBookmarks();
    if (prev.type === 'more') return renderMore();
    return renderHome();
  }

  function refreshCurrent() {
    els.btnRefresh.classList.add('spinning');
    const finish = () => setTimeout(() => els.btnRefresh.classList.remove('spinning'), 350);
    if (currentView.type === 'home') return renderHome(true).finally(finish);
    if (currentView.type === 'forums') return renderForums(true).finally(finish);
    if (currentView.type === 'whats-new') return renderForumList(currentView.path, currentView.page, true, true).finally(finish);
    if (currentView.type === 'forum') return renderForumList(currentView.path, currentView.page, true, false).finally(finish);
    if (currentView.type === 'thread') return renderThread(currentView.path, currentView.page, true).finally(finish);
    if (currentView.type === 'gamepass') return renderGamePass(true).finally(finish);
    finish();
  }

  // ── GLOBAL CLICK DELEGATION ──
  document.addEventListener('click', (e) => {
    // Post images -> Lightbox
    const postImg = e.target.closest('img.pxb-post-img');
    if (postImg) {
      e.preventDefault();
      els.lightboxImg.src = postImg.src;
      els.lightbox.hidden = false;
      return;
    }

    // Internal thread link inside post body
    const internalLink = e.target.closest('a[data-pxb-thread]');
    if (internalLink) {
      e.preventDefault();
      pushAndNavigate(() => renderThread(internalLink.dataset.pxbThread, 1));
      return;
    }

    const navBtn = e.target.closest('[data-nav]');
    if (navBtn) {
      navStack.length = 0;
      const key = navBtn.dataset.nav;
      if (key === 'home') renderHome();
      else if (key === 'forums') renderForums();
      else if (key === 'whats-new') renderForumList('/comunidade/index.php?whats-new/posts/', 1, false, true);
      else if (key === 'gamepass') renderGamePass();
      else if (key === 'bookmarks') renderBookmarks();
      else if (key === 'more') renderMore();
      return;
    }

    const forumBtn = e.target.closest('[data-forum]');
    if (forumBtn) {
      pushAndNavigate(() => renderForumList(forumBtn.dataset.forum, 1, false, false));
      return;
    }

    const threadBtn = e.target.closest('[data-thread]');
    if (threadBtn) {
      els.searchModal.hidden = true;
      const p = Number(threadBtn.dataset.page || 1);
      pushAndNavigate(() => renderThread(threadBtn.dataset.thread, p));
      return;
    }

    const officialBtn = e.target.closest('[data-official]');
    if (officialBtn) {
      openOfficial(officialBtn.dataset.official);
      return;
    }

    const pageBtn = e.target.closest('[data-goto-page]');
    if (pageBtn) {
      const targetPage = Number(pageBtn.dataset.gotoPage);
      if (currentView.type === 'thread') renderThread(currentView.path, targetPage);
      else if (currentView.type === 'forum') renderForumList(currentView.path, targetPage, false, false);
      else if (currentView.type === 'whats-new') renderForumList(currentView.path, targetPage, false, true);
      return;
    }

    const jumpBtn = e.target.closest('[data-jump-page]');
    if (jumpBtn) {
      const max = Number(jumpBtn.dataset.jumpPage);
      const curr = Number(jumpBtn.dataset.currentPage);
      const raw = prompt(`Ir para qual página? (1 a ${max})`, String(curr));
      const p = Number(raw);
      if (p >= 1 && p <= max) {
        if (currentView.type === 'thread') renderThread(currentView.path, p);
        else renderForumList(currentView.path, p, false, currentView.type === 'whats-new');
      }
    }
  });

  // ── SEARCH ──
  let searchTimer = null;
  function openSearch() {
    els.searchModal.hidden = false;
    setTimeout(() => els.searchInput.focus(), 50);
  }
  els.btnSearch.addEventListener('click', openSearch);
  els.btnCloseSearch.addEventListener('click', () => { els.searchModal.hidden = true; });
  els.searchModal.addEventListener('click', (e) => { if (e.target === els.searchModal) els.searchModal.hidden = true; });

  els.searchInput.addEventListener('input', () => {
    clearTimeout(searchTimer);
    const q = els.searchInput.value.trim();
    if (q.length < 2) {
      els.searchResults.innerHTML = '<div class="empty-hint">Digite ao menos 2 letras para buscar discussões no PXB.</div>';
      return;
    }
    els.searchResults.innerHTML = '<div class="skeleton"></div><div class="skeleton"></div>';
    searchTimer = setTimeout(async () => {
      try {
        const data = await apiGet(`/api/pxb/search?q=${encodeURIComponent(q)}`);
        els.searchResults.innerHTML = `
          ${data.results.length
            ? `<div class="topic-list">${data.results.map(topicCardHtml).join('')}</div>`
            : '<div class="empty-hint">Nenhum tópico recente com esse termo.</div>'}
          <div style="margin-top:12px; text-align:center;">
            <button class="btn btn-green btn-sm" data-official="${esc(data.officialSearchUrl)}">Buscar no acervo completo do PXB ↗</button>
          </div>
        `;
      } catch (err) {
        els.searchResults.innerHTML = `<div class="empty-hint">Erro na busca: ${esc(err.message)}</div>`;
      }
    }, 320);
  });

  // ── SETTINGS ──
  els.btnSettings.addEventListener('click', () => { els.settingsModal.hidden = false; });
  els.btnSettingsSide.addEventListener('click', () => { els.settingsModal.hidden = false; });
  els.btnCloseSettings.addEventListener('click', () => { els.settingsModal.hidden = true; });
  els.settingsModal.addEventListener('click', (e) => { if (e.target === els.settingsModal) els.settingsModal.hidden = true; });

  els.themeSegmented.addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-theme]');
    if (!btn) return;
    prefs.theme = btn.dataset.theme;
    saveJson(STORAGE_PREFS, prefs);
    applyPrefs();
  });

  els.fontSegmented.addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-font]');
    if (!btn) return;
    prefs.font = btn.dataset.font;
    saveJson(STORAGE_PREFS, prefs);
    applyPrefs();
  });

  els.toggleCompact.addEventListener('change', () => {
    prefs.compact = els.toggleCompact.checked;
    saveJson(STORAGE_PREFS, prefs);
    applyPrefs();
  });

  els.festiveSegmented?.addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-festive]');
    if (!btn) return;
    const next = btn.dataset.festive;
    const changedToNewYear = next === 'newyear' && prefs.festiveSkin !== 'newyear';
    prefs.festiveSkin = next;
    saveJson(STORAGE_PREFS, prefs);
    applyPrefs(changedToNewYear);
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ type: 'festiveChanged', skin: prefs.festiveSkin, snowAccumulate: prefs.snowAccumulate });
    }
    showToast(next === 'christmas' ? '🎄 Skin de Natal ativada!' : next === 'newyear' ? '🎆 Feliz 2027! Skin Ano Novo ativada!' : 'Skin festiva desativada');
  });

  els.toggleSnowPile?.addEventListener('change', () => {
    prefs.snowAccumulate = els.toggleSnowPile.checked;
    saveJson(STORAGE_PREFS, prefs);
    applyPrefs();
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ type: 'festiveChanged', skin: prefs.festiveSkin, snowAccumulate: prefs.snowAccumulate });
    }
    showToast(prefs.snowAccumulate ? '❄️ Neve acumulando no rodapé ativada' : '❄️ Acúmulo no rodapé desativado');
  });

  els.btnTriggerFireworks?.addEventListener('click', () => {
    els.settingsModal.hidden = true;
    window.PXBFestive?.triggerFireworks('welcome', true);
  });

  els.btnFestive?.addEventListener('click', () => {
    const order = ['none', 'christmas', 'newyear'];
    const next = order[(order.indexOf(prefs.festiveSkin) + 1) % order.length];
    prefs.festiveSkin = next;
    saveJson(STORAGE_PREFS, prefs);
    applyPrefs(next === 'newyear');
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ type: 'festiveChanged', skin: prefs.festiveSkin, snowAccumulate: prefs.snowAccumulate });
    }
    showToast(next === 'christmas' ? '🎄 Skin de Natal ativada!' : next === 'newyear' ? '🎆 Feliz 2027! Fogos liberados!' : 'Tema PXB Padrão');
  });

  els.btnClearHistory.addEventListener('click', () => {
    historyList = [];
    saveJson(STORAGE_HISTORY, historyList);
    showToast('Histórico limpo');
    if (currentView.type === 'bookmarks') renderBookmarks();
  });

  // ── LIGHTBOX, TOP, BACK, REFRESH, SHORTCUTS ──
  els.lightboxClose.addEventListener('click', () => { els.lightbox.hidden = true; });
  els.lightbox.addEventListener('click', (e) => { if (e.target === els.lightbox) els.lightbox.hidden = true; });
  els.btnBack.addEventListener('click', goBack);
  els.btnRefresh.addEventListener('click', refreshCurrent);
  els.fabTop.addEventListener('click', () => window.scrollTo({ top: 0, behavior: 'smooth' }));

  window.addEventListener('scroll', () => {
    els.fabTop.hidden = window.scrollY < 420;
  }, { passive: true });

  document.addEventListener('keydown', (e) => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
      e.preventDefault();
      openSearch();
    } else if (e.key === 'Escape') {
      els.searchModal.hidden = true;
      els.settingsModal.hidden = true;
      els.lightbox.hidden = true;
    }
  });

  // ── PULL TO REFRESH (MOBILE TOUCH) ──
  let touchStartY = 0;
  let pulling = false;
  window.addEventListener('touchstart', (e) => {
    if (window.scrollY === 0 && e.touches.length === 1) {
      touchStartY = e.touches[0].clientY;
      pulling = true;
    }
  }, { passive: true });

  window.addEventListener('touchmove', (e) => {
    if (!pulling) return;
    const dy = e.touches[0].clientY - touchStartY;
    if (dy > 65) {
      els.ptrBar.classList.add('active');
      els.ptrText.textContent = 'Solte para atualizar...';
    }
  }, { passive: true });

  window.addEventListener('touchend', () => {
    if (pulling && els.ptrBar.classList.contains('active')) {
      els.ptrText.textContent = 'Atualizando...';
      refreshCurrent().finally(() => els.ptrBar.classList.remove('active'));
    }
    pulling = false;
  });

  // ── PWA INSTALL & SERVICE WORKER ──
  window.addEventListener('beforeinstallprompt', (e) => {
    e.preventDefault();
    deferredInstallPrompt = e;
    els.btnInstallPwa.hidden = false;
  });

  els.btnInstallPwa.addEventListener('click', async () => {
    if (!deferredInstallPrompt) return;
    deferredInstallPrompt.prompt();
    await deferredInstallPrompt.userChoice;
    deferredInstallPrompt = null;
    els.btnInstallPwa.hidden = true;
  });

  if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('/sw.js').catch(() => {});
  }

  // ── 1-CLICK UPDATE CHECK & ON-SCREEN BANNER ──
  function showWebUpdateBanner(badge, msg, showAction = false, notesUrl = null, autoHideMs = 0) {
    if (!els.updateBanner) return;
    els.updateBadge.textContent = badge;
    els.updateMsg.textContent = msg;
    els.btnUpdateAction.hidden = !showAction;
    if (notesUrl && els.btnUpdateNotes) {
      els.btnUpdateNotes.href = notesUrl;
      els.btnUpdateNotes.hidden = false;
    } else if (els.btnUpdateNotes) {
      els.btnUpdateNotes.hidden = true;
    }
    els.updateBanner.hidden = false;
    clearTimeout(showWebUpdateBanner._t);
    if (autoHideMs > 0) {
      showWebUpdateBanner._t = setTimeout(() => { els.updateBanner.hidden = true; }, autoHideMs);
    }
  }

  function triggerPlatformDownload(data) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ type: 'triggerOneClickUpdate' });
      return;
    }
    const ua = navigator.userAgent || '';
    const isAndroid = /Android/i.test(ua);
    const isIOS = /iPhone|iPad|iPod/i.test(ua);
    const url = isAndroid
      ? (data.androidApkUrl || data.releaseUrl)
      : isIOS
        ? (data.iosIpaUrl || data.releaseUrl)
        : (data.windowsSetupUrl || data.windowsPortableUrl || data.releaseUrl);
    if (url) window.open(url, '_blank', 'noopener,noreferrer');
  }

  async function handleOneClickUpdate(silent = false) {
    if (latestUpdateData?.updateAvailable && !silent) {
      triggerPlatformDownload(latestUpdateData);
      return;
    }

    if (!silent) {
      showWebUpdateBanner('⏳ BUSCANDO', 'Consultando GitHub Releases para o PXB App (v1.1.0)...', false, null, 0);
    }

    try {
      // Atualiza também o Service Worker do PWA se houver versão mais nova
      if ('serviceWorker' in navigator) {
        const reg = await navigator.serviceWorker.getRegistration();
        reg?.update().catch(() => {});
      }

      const data = await apiGet(`/api/pxb/update-check?refresh=${silent ? 'false' : 'true'}`);
      latestUpdateData = data;

      if (data.updateAvailable) {
        if (els.btnUpdateSideText) els.btnUpdateSideText.textContent = `✨ Atualizar p/ v${data.latestVersion}`;
        showWebUpdateBanner(
          `✨ v${data.latestVersion}`,
          data.statusMessage || `Nova versão PXB v${data.latestVersion} disponível!`,
          true,
          data.releaseUrl,
          0
        );
      } else if (!silent) {
        showWebUpdateBanner(
          data.error ? '⚠ AVISO' : '✓ ATUALIZADO',
          data.statusMessage || 'PXB App v1.1.0 já está na versão mais recente!',
          false,
          data.releaseUrl,
          5500
        );
      }
    } catch (err) {
      if (!silent) {
        showWebUpdateBanner('⚠ AVISO', `Erro ao consultar atualizações: ${err.message}`, false, null, 5500);
      }
    }
  }

  els.btnUpdateSide?.addEventListener('click', () => handleOneClickUpdate(false));
  els.btnCheckUpdateModal?.addEventListener('click', () => {
    els.settingsModal.hidden = true;
    handleOneClickUpdate(false);
  });
  els.btnUpdateAction?.addEventListener('click', () => {
    if (latestUpdateData) triggerPlatformDownload(latestUpdateData);
  });
  els.btnUpdateClose?.addEventListener('click', () => { els.updateBanner.hidden = true; });

  // ── INIT ──
  applyPrefs();
  updateBookmarkBadge();
  setTimeout(() => handleOneClickUpdate(true), 2500);
  const hash = location.hash.replace(/^#/, '');
  if (hash === 'whats-new') renderForumList('/comunidade/index.php?whats-new/posts/', 1, false, true);
  else if (hash === 'gamepass') renderGamePass();
  else if (hash.startsWith('forum:')) renderForumList(decodeURIComponent(hash.slice(6)), 1, false, false);
  else renderHome();
})();
