/* ═══════════════════════════════════════════════════════════════════════════
   PXB FESTIVE ENGINE — Natal (Gorro + Neve + Acúmulo no Chão) & Ano Novo 2027
   Compatível com PXB.Web (PWA/Leitor), PXB.Desktop (WebView2), Android e iOS
   ═══════════════════════════════════════════════════════════════════════════ */
(() => {
  if (window.PXBFestive) return;

  // ── SVGs COMPARTILHADOS ──
  const SANTA_HAT_SVG = `
    <svg class="pxb-santa-hat" viewBox="0 0 64 54" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
      <defs>
        <linearGradient id="pxbHatRed" x1="16" y1="6" x2="48" y2="44" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stop-color="#ff3b47"/>
          <stop offset="55%" stop-color="#d41422"/>
          <stop offset="100%" stop-color="#8b0912"/>
        </linearGradient>
        <linearGradient id="pxbHatFur" x1="8" y1="36" x2="54" y2="48" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stop-color="#ffffff"/>
          <stop offset="100%" stop-color="#dde7f4"/>
        </linearGradient>
      </defs>
      <!-- Corpo vermelho do gorro -->
      <path d="M13 38 C16 14, 34 3, 52 13 C57 16, 59 23, 55 28 C51 22, 43 20, 38 25 C44 28, 49 33, 50 39 Z"
            fill="url(#pxbHatRed)" stroke="#7a0710" stroke-width="1.4" stroke-linejoin="round"/>
      <!-- Brilho suave no tecido -->
      <path d="M21 31 C24 17, 36 10, 48 14" stroke="rgba(255,255,255,0.34)" stroke-width="2.5" stroke-linecap="round"/>
      <!-- Pom-pom branco fofo -->
      <circle cx="56" cy="27" r="6.2" fill="url(#pxbHatFur)" stroke="#c8d6e8" stroke-width="1.2"/>
      <circle cx="54.2" cy="25" r="2" fill="#ffffff"/>
      <!-- Barra de pelúcia branca -->
      <path d="M9 39 C9 34, 15 33, 21 34.5 C26 32.5, 34 32.5, 40 34.5 C46 33, 53 34, 53 39.5 C53 45, 46 46.5, 40 45 C34 47, 26 47, 20 45 C14 46.5, 9 44.5, 9 39 Z"
            fill="url(#pxbHatFur)" stroke="#c8d6e8" stroke-width="1.2"/>
    </svg>`;

  const CHAMPAGNE_SVG = `
    <svg class="pxb-champagne-svg" viewBox="0 0 80 80" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
      <defs>
        <linearGradient id="pxbChampLiquid" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stop-color="#fff8cc"/>
          <stop offset="55%" stop-color="#ffd748"/>
          <stop offset="100%" stop-color="#e09f1f"/>
        </linearGradient>
        <linearGradient id="pxbChampGlass" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stop-color="rgba(255,255,255,0.85)"/>
          <stop offset="100%" stop-color="rgba(255,244,200,0.35)"/>
        </linearGradient>
      </defs>
      <!-- Brilho do brinde -->
      <g class="pxb-clink-spark">
        <path d="M40 5 L42 13 L50 15 L42 17 L40 25 L38 17 L30 15 L38 13 Z" fill="#ffe77a"/>
        <circle cx="31" cy="8" r="1.7" fill="#fff6cc"/>
        <circle cx="49" cy="8" r="1.7" fill="#7ee84b"/>
        <circle cx="40" cy="3" r="1.4" fill="#ffffff"/>
      </g>
      <!-- Taça esquerda -->
      <g class="pxb-glass-left">
        <path d="M22 22 L34 22 L32.5 41 C32.2 46, 29.8 49, 28 49 C26.2 49, 23.8 46, 23.5 41 Z"
              fill="rgba(255,255,255,0.12)" stroke="url(#pxbChampGlass)" stroke-width="1.8" stroke-linejoin="round"/>
        <path d="M23.5 31 L32.5 31 L31.8 40.5 C31.5 44.5, 29.5 47.2, 28 47.2 C26.5 47.2, 24.5 44.5, 24.2 40.5 Z"
              fill="url(#pxbChampLiquid)"/>
        <circle cx="27" cy="37" r="1.1" fill="#fff"/>
        <circle cx="29.5" cy="34" r="0.9" fill="#fff"/>
        <line x1="28" y1="49" x2="28" y2="66" stroke="url(#pxbChampGlass)" stroke-width="2" stroke-linecap="round"/>
        <ellipse cx="28" cy="67" rx="7.5" ry="2.2" fill="rgba(255,245,205,0.45)" stroke="url(#pxbChampGlass)" stroke-width="1.3"/>
      </g>
      <!-- Taça direita -->
      <g class="pxb-glass-right">
        <path d="M46 22 L58 22 L56.5 41 C56.2 46, 53.8 49, 52 49 C50.2 49, 47.8 46, 47.5 41 Z"
              fill="rgba(255,255,255,0.12)" stroke="url(#pxbChampGlass)" stroke-width="1.8" stroke-linejoin="round"/>
        <path d="M47.5 31 L56.5 31 L55.8 40.5 C55.5 44.5, 53.5 47.2, 52 47.2 C50.5 47.2, 48.5 44.5, 48.2 40.5 Z"
              fill="url(#pxbChampLiquid)"/>
        <circle cx="51" cy="38" r="1.1" fill="#fff"/>
        <circle cx="53.5" cy="34.5" r="0.9" fill="#fff"/>
        <line x1="52" y1="49" x2="52" y2="66" stroke="url(#pxbChampGlass)" stroke-width="2" stroke-linecap="round"/>
        <ellipse cx="52" cy="67" rx="7.5" ry="2.2" fill="rgba(255,245,205,0.45)" stroke="url(#pxbChampGlass)" stroke-width="1.3"/>
      </g>
    </svg>`;

  // Fallback vetorial fiel ao símbolo PXB (usado se logoUrl não for informado)
  const PXB_SYMBOL_SVG_DATA = 'data:image/svg+xml;utf8,' + encodeURIComponent(
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 220 116">
      <defs>
        <linearGradient id="g" x1="0" y1="0" x2="1" y2="0">
          <stop offset="0%" stop-color="#007A00"/>
          <stop offset="60%" stop-color="#3CAD08"/>
          <stop offset="100%" stop-color="#60D410"/>
        </linearGradient>
      </defs>
      <polygon points="0,0 118,0 88,30 94,36 130,0 220,0 160,58 220,116 130,116 93,80 56,116 52,116 52,72 68,56 62,50 44,68 44,116 0,116" fill="url(#g)"/>
      <polygon points="124,47 142,29 152,29 134,47" fill="#ffffff"/>
      <polygon points="124,69 134,69 152,87 142,87" fill="#ffffff"/>
    </svg>`
  );

  // ── ESTADO INTERNO ──
  const state = {
    skin: 'none', // 'none' | 'christmas' | 'newyear'
    snowAccumulate: true,
    logoUrl: PXB_SYMBOL_SVG_DATA,
    canvas: null,
    ctx: null,
    rafId: null,
    width: 0,
    height: 0,
    dpr: 1,
    // Neve
    flakes: [],
    snowBins: null,
    snowMaxBins: null,
    snowBinStep: 4,
    snowGlints: [],
    // Fogos
    rockets: [],
    sparks: [],
    ambientMotes: [],
    celebrationTimer: null,
    postHooksInstalled: false,
    lastNewPostFireAt: 0
  };

  function getBottomOffset() {
    // Em PXB.Web mobile, a neve acumula suavemente acima da barra inferior
    const bNav = document.getElementById('bottomNav');
    if (bNav) {
      const style = window.getComputedStyle(bNav);
      if (style.display !== 'none') {
        const rect = bNav.getBoundingClientRect();
        if (rect.height > 0) return Math.round(rect.height);
      }
    }
    return 0;
  }

  // ── CANVAS SETUP ──
  function ensureCanvas() {
    if (!state.canvas) {
      const c = document.createElement('canvas');
      c.id = 'pxb-festive-canvas';
      c.setAttribute('aria-hidden', 'true');
      document.body.appendChild(c);
      state.canvas = c;
      state.ctx = c.getContext('2d');
      window.addEventListener('resize', resizeCanvas, { passive: true });
    }
    resizeCanvas();
  }

  function removeCanvas() {
    if (state.rafId) {
      cancelAnimationFrame(state.rafId);
      state.rafId = null;
    }
    if (state.canvas) {
      state.canvas.remove();
      state.canvas = null;
      state.ctx = null;
    }
  }

  function resizeCanvas() {
    if (!state.canvas) return;
    state.dpr = Math.min(window.devicePixelRatio || 1, 2);
    state.width = window.innerWidth;
    state.height = window.innerHeight;
    state.canvas.width = Math.floor(state.width * state.dpr);
    state.canvas.height = Math.floor(state.height * state.dpr);
    state.ctx.setTransform(state.dpr, 0, 0, state.dpr, 0, 0);

    if (state.skin === 'christmas') {
      initSnowGround(false);
    }
  }

  // ═════════════════════════════════════════════════════════════════════════
  // 1. MODO NATAL — GORRO NO LOGO + NEVE CAINDO + ACÚMULO NO RODAPÉ
  // ═════════════════════════════════════════════════════════════════════════
  function decorateLogosWithSantaHat() {
    // 1) Wrappers explícitos (PXB.Web)
    document.querySelectorAll('.pxb-logo-wrap').forEach((wrap) => {
      if (!wrap.querySelector('.pxb-santa-hat')) {
        wrap.insertAdjacentHTML('beforeend', SANTA_HAT_SVG);
      }
    });

    // 2) Auto-detecção do logo PXB no fórum oficial (portalxbox.com.br)
    const selectors = [
      '.p-header-logo img',
      '.p-nav-smallLogo img',
      'header img[src*="pxb" i]',
      'header img[src*="logo" i]',
      'a.brand img',
      '.nav-logo img',
      'img[alt*="Portal Xbox" i]'
    ];
    const imgs = document.querySelectorAll(selectors.join(','));
    imgs.forEach((img) => {
      if (img.closest('.pxb-logo-wrap') || img.dataset.pxbHatAttached) return;
      const rect = img.getBoundingClientRect();
      if (rect.width === 0 && rect.height === 0 && !img.offsetParent) return;
      img.dataset.pxbHatAttached = '1';

      const wrap = document.createElement('span');
      wrap.className = 'pxb-logo-wrap' + (rect.height > 36 ? ' pxb-logo-wrap--lg' : '');
      img.parentNode.insertBefore(wrap, img);
      wrap.appendChild(img);
      wrap.insertAdjacentHTML('beforeend', SANTA_HAT_SVG);
    });
  }

  function ensureXmasLights() {
    if (document.getElementById('pxb-xmas-lights')) return;
    const bar = document.createElement('div');
    bar.id = 'pxb-xmas-lights';
    bar.setAttribute('aria-hidden', 'true');
    const count = Math.max(14, Math.min(34, Math.floor(window.innerWidth / 46)));
    for (let i = 0; i < count; i++) {
      const b = document.createElement('span');
      b.className = 'pxb-bulb';
      bar.appendChild(b);
    }
    document.body.appendChild(bar);
  }

  function removeXmasLights() {
    document.getElementById('pxb-xmas-lights')?.remove();
  }

  function initSnowflakes() {
    const mobile = window.innerWidth < 768;
    const count = mobile ? 72 : 115;
    state.flakes = [];
    for (let i = 0; i < count; i++) {
      state.flakes.push(createFlake(true));
    }
  }

  function createFlake(randomY = false) {
    const layer = Math.random(); // 0..1 profundidade
    const r = layer < 0.45 ? 1.1 + Math.random() * 1.1
            : layer < 0.85 ? 2.0 + Math.random() * 1.4
            : 3.2 + Math.random() * 1.9;
    return {
      x: Math.random() * (state.width || window.innerWidth),
      y: randomY ? Math.random() * (state.height || window.innerHeight) : -12 - Math.random() * 40,
      r,
      vy: 0.45 + layer * 1.35 + Math.random() * 0.45,
      vx: (Math.random() - 0.5) * 0.35,
      swayAmp: 0.25 + Math.random() * 0.65,
      swaySpeed: 0.008 + Math.random() * 0.015,
      phase: Math.random() * Math.PI * 2,
      alpha: 0.45 + layer * 0.5,
      crystal: r > 3.7 && Math.random() < 0.45,
      rot: Math.random() * Math.PI,
      rotSpeed: (Math.random() - 0.5) * 0.02
    };
  }

  function initSnowGround(resetAll = true) {
    const step = state.snowBinStep;
    const count = Math.ceil((state.width || window.innerWidth) / step) + 2;
    const maxCap = window.innerWidth < 768 ? 28 : 38;
    const prev = state.snowBins;

    state.snowBins = new Float32Array(count);
    state.snowMaxBins = new Float32Array(count);

    for (let i = 0; i < count; i++) {
      const t = i / Math.max(1, count - 1);
      // Perfil orgânico de dunas leves (um pouquinho mais alto nas bordas e suave no meio)
      const edgeLift = Math.pow(Math.abs(t - 0.5) * 2, 1.8) * 10;
      const dune = Math.sin(t * Math.PI * 3.2 + 0.6) * 5.5 + Math.cos(t * Math.PI * 7.4) * 2.5;
      state.snowMaxBins[i] = Math.max(14, maxCap + edgeLift + dune);

      if (!resetAll && prev && prev.length > 0) {
        const mapped = Math.min(prev.length - 1, Math.floor(t * (prev.length - 1)));
        state.snowBins[i] = Math.min(state.snowMaxBins[i], prev[mapped]);
      } else {
        // Começa com uma fininha camada inicial (3-7px) que vai crescendo conforme a neve cai
        state.snowBins[i] = 3.2 + Math.sin(t * Math.PI * 4.5) * 1.8 + Math.cos(t * Math.PI * 9) * 0.9;
      }
    }

    state.snowGlints = [];
  }

  function depositSnow(x, radius) {
    if (!state.snowBins || !state.snowAccumulate) return;
    const step = state.snowBinStep;
    const center = Math.floor(x / step);
    const spread = Math.max(4, Math.round(radius * 2.4));
    const amount = 0.24 + radius * 0.095;

    for (let d = -spread; d <= spread; d++) {
      const idx = center + d;
      if (idx < 0 || idx >= state.snowBins.length) continue;
      const weight = Math.exp(-(d * d) / (2 * (spread * 0.48) * (spread * 0.48)));
      state.snowBins[idx] = Math.min(state.snowMaxBins[idx], state.snowBins[idx] + amount * weight);
    }

    // Suavização local para manter o monte macio e natural
    const from = Math.max(1, center - spread - 1);
    const to = Math.min(state.snowBins.length - 2, center + spread + 1);
    for (let i = from; i <= to; i++) {
      state.snowBins[i] = state.snowBins[i - 1] * 0.16 + state.snowBins[i] * 0.68 + state.snowBins[i + 1] * 0.16;
    }

    // Ocasionalmente gera um brilho cristalino no chão de neve
    if (Math.random() < 0.08 && state.snowGlints.length < 18) {
      const h = state.snowBins[Math.max(0, Math.min(state.snowBins.length - 1, center))] || 4;
      state.snowGlints.push({
        x,
        hOffset: h * (0.4 + Math.random() * 0.55),
        life: 1,
        decay: 0.014 + Math.random() * 0.015,
        size: 1.5 + Math.random() * 2.2
      });
    }
  }

  function drawSnowFrame() {
    const ctx = state.ctx;
    const w = state.width;
    const h = state.height;
    const bottomOffset = getBottomOffset();
    const groundY = h - bottomOffset;

    ctx.clearRect(0, 0, w, h);

    // 1. Desenha flocos caindo
    for (let i = 0; i < state.flakes.length; i++) {
      const f = state.flakes[i];
      f.phase += f.swaySpeed;
      f.x += f.vx + Math.sin(f.phase) * f.swayAmp;
      f.y += f.vy;
      f.rot += f.rotSpeed;

      if (f.x < -12) f.x = w + 10;
      else if (f.x > w + 12) f.x = -10;

      // Checa colisão com o chão / monte de neve
      let hitY = groundY + 8;
      if (state.snowAccumulate && state.snowBins) {
        const bin = Math.max(0, Math.min(state.snowBins.length - 1, Math.floor(f.x / state.snowBinStep)));
        hitY = groundY - state.snowBins[bin] + 2;
      }

      if (f.y >= hitY) {
        if (state.snowAccumulate) {
          depositSnow(f.x, f.r);
        }
        state.flakes[i] = createFlake(false);
        continue;
      }

      ctx.save();
      ctx.globalAlpha = f.alpha;
      if (f.crystal) {
        ctx.translate(f.x, f.y);
        ctx.rotate(f.rot);
        ctx.strokeStyle = '#eef7ff';
        ctx.lineWidth = 1.1;
        for (let a = 0; a < 3; a++) {
          ctx.beginPath();
          ctx.moveTo(-f.r, 0);
          ctx.lineTo(f.r, 0);
          ctx.stroke();
          ctx.rotate(Math.PI / 3);
        }
      } else {
        const grad = ctx.createRadialGradient(f.x, f.y, 0, f.x, f.y, f.r * 1.25);
        grad.addColorStop(0, 'rgba(255, 255, 255, 0.98)');
        grad.addColorStop(0.6, 'rgba(228, 243, 255, 0.72)');
        grad.addColorStop(1, 'rgba(228, 243, 255, 0)');
        ctx.fillStyle = grad;
        ctx.beginPath();
        ctx.arc(f.x, f.y, f.r * 1.25, 0, Math.PI * 2);
        ctx.fill();
      }
      ctx.restore();
    }

    // 2. Desenha o acúmulo de neve no bottom ("chão juntando neve")
    if (state.snowAccumulate && state.snowBins && state.snowBins.length > 2) {
      const bins = state.snowBins;
      const step = state.snowBinStep;
      let maxH = 0;
      for (let i = 0; i < bins.length; i++) if (bins[i] > maxH) maxH = bins[i];

      const snowGrad = ctx.createLinearGradient(0, groundY - maxH - 4, 0, groundY + 4);
      snowGrad.addColorStop(0, 'rgba(255, 255, 255, 0.95)');
      snowGrad.addColorStop(0.45, 'rgba(232, 244, 255, 0.92)');
      snowGrad.addColorStop(1, 'rgba(186, 212, 240, 0.88)');

      ctx.save();
      ctx.beginPath();
      ctx.moveTo(0, groundY + 2);
      ctx.lineTo(0, groundY - bins[0]);

      for (let i = 0; i < bins.length - 1; i++) {
        const x0 = i * step;
        const y0 = groundY - bins[i];
        const x1 = (i + 1) * step;
        const y1 = groundY - bins[i + 1];
        const mx = (x0 + x1) * 0.5;
        const my = (y0 + y1) * 0.5;
        ctx.quadraticCurveTo(x0, y0, mx, my);
      }

      ctx.lineTo(w + step, groundY - bins[bins.length - 1]);
      ctx.lineTo(w + step, groundY + 2);
      ctx.closePath();

      ctx.shadowColor = 'rgba(165, 210, 255, 0.45)';
      ctx.shadowBlur = 12;
      ctx.shadowOffsetY = -2;
      ctx.fillStyle = snowGrad;
      ctx.fill();

      // Crista iluminada de gelo no topo do monte
      ctx.shadowBlur = 0;
      ctx.strokeStyle = 'rgba(255, 255, 255, 0.96)';
      ctx.lineWidth = 1.6;
      ctx.stroke();
      ctx.restore();

      // Brilhos cintilantes na neve acumulada
      for (let i = state.snowGlints.length - 1; i >= 0; i--) {
        const g = state.snowGlints[i];
        g.life -= g.decay;
        if (g.life <= 0) {
          state.snowGlints.splice(i, 1);
          continue;
        }
        const alpha = Math.sin(g.life * Math.PI) * 0.95;
        const gy = groundY - g.hOffset;
        ctx.save();
        ctx.globalAlpha = alpha;
        ctx.strokeStyle = '#ffffff';
        ctx.lineWidth = 1;
        ctx.beginPath();
        ctx.moveTo(g.x - g.size, gy);
        ctx.lineTo(g.x + g.size, gy);
        ctx.moveTo(g.x, gy - g.size);
        ctx.lineTo(g.x, gy + g.size);
        ctx.stroke();
        ctx.restore();
      }
    }
  }

  // ═════════════════════════════════════════════════════════════════════════
  // 2. MODO ANO NOVO 2027 — FOGOS DE ARTIFÍCIO + CHAMPANHE + MARCA D'ÁGUA PXB
  // ═════════════════════════════════════════════════════════════════════════
  const FW_PALETTES = [
    ['#FFD700', '#FFF6C9', '#F59E0B'], // Ouro Champanhe
    ['#3CAD08', '#7EE84B', '#FFD700'], // Verde Xbox + Ouro
    ['#38BDF8', '#BAE6FD', '#FFFFFF'], // Azul Gelo & Prata
    ['#F472B6', '#FDE047', '#FFF1F2'], // Festivo Rosa & Dourado
    ['#FFD700', '#FFFFFF', '#4ADE80']  // Réveillon PXB
  ];

  function launchRocket(targetXRatio = null) {
    const w = state.width || window.innerWidth;
    const h = state.height || window.innerHeight;
    const startX = targetXRatio !== null
      ? w * targetXRatio
      : w * (0.14 + Math.random() * 0.72);
    const targetY = h * (0.14 + Math.random() * 0.34);
    const palette = FW_PALETTES[Math.floor(Math.random() * FW_PALETTES.length)];
    const styles = ['chrysanthemum', 'willow', 'ring', 'pxbDouble'];
    const style = styles[Math.floor(Math.random() * styles.length)];

    state.rockets.push({
      x: startX,
      y: h - 10,
      vx: (Math.random() - 0.5) * 1.6,
      vy: -(9.5 + Math.random() * 4.2),
      targetY,
      color: palette[0],
      palette,
      style,
      trail: []
    });
  }

  function explodeRocket(r) {
    const count = r.style === 'ring' ? 42 : r.style === 'willow' ? 56 : 70;
    for (let i = 0; i < count; i++) {
      let angle, speed;
      if (r.style === 'ring') {
        angle = (Math.PI * 2 * i) / count;
        speed = 4.6 + (Math.random() - 0.5) * 0.45;
      } else if (r.style === 'pxbDouble') {
        const inner = i < count * 0.45;
        angle = Math.random() * Math.PI * 2;
        speed = inner ? 2.1 + Math.random() * 1.4 : 4.2 + Math.random() * 2.2;
      } else {
        angle = Math.random() * Math.PI * 2;
        speed = 1.4 + Math.random() * 5.2;
      }

      const color = r.style === 'pxbDouble'
        ? (i < count * 0.45 ? '#FFD700' : '#4ADE80')
        : r.palette[Math.floor(Math.random() * r.palette.length)];

      state.sparks.push({
        x: r.x,
        y: r.y,
        px: r.x,
        py: r.y,
        vx: Math.cos(angle) * speed,
        vy: Math.sin(angle) * speed,
        gravity: r.style === 'willow' ? 0.085 : 0.055,
        drag: r.style === 'willow' ? 0.968 : 0.975,
        color,
        alpha: 1,
        decay: r.style === 'willow' ? 0.009 + Math.random() * 0.008 : 0.013 + Math.random() * 0.012,
        size: 1.5 + Math.random() * 1.8,
        twinkle: Math.random() < 0.45
      });
    }
  }

  function initAmbientMotes() {
    const count = window.innerWidth < 768 ? 18 : 28;
    state.ambientMotes = [];
    for (let i = 0; i < count; i++) {
      state.ambientMotes.push({
        x: Math.random() * (state.width || window.innerWidth),
        y: Math.random() * (state.height || window.innerHeight),
        r: 1 + Math.random() * 1.8,
        vy: -(0.18 + Math.random() * 0.42),
        phase: Math.random() * Math.PI * 2,
        color: Math.random() < 0.25 ? '#7EE84B' : '#FFD700'
      });
    }
  }

  function drawFireworksFrame() {
    const ctx = state.ctx;
    const w = state.width;
    const h = state.height;

    ctx.clearRect(0, 0, w, h);

    // 1. Bolhinhas/partículas douradas sutis de champanhe subindo no fundo
    for (let i = 0; i < state.ambientMotes.length; i++) {
      const m = state.ambientMotes[i];
      m.phase += 0.02;
      m.y += m.vy;
      m.x += Math.sin(m.phase) * 0.22;
      if (m.y < -10) {
        m.y = h + 10;
        m.x = Math.random() * w;
      }
      const alpha = 0.16 + (Math.sin(m.phase * 1.6) + 1) * 0.14;
      ctx.save();
      ctx.globalAlpha = alpha;
      ctx.fillStyle = m.color;
      ctx.beginPath();
      ctx.arc(m.x, m.y, m.r, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();
    }

    // 2. Foguetes subindo
    for (let i = state.rockets.length - 1; i >= 0; i--) {
      const r = state.rockets[i];
      r.trail.push({ x: r.x, y: r.y });
      if (r.trail.length > 9) r.trail.shift();

      r.x += r.vx;
      r.y += r.vy;
      r.vy += 0.12;

      ctx.save();
      for (let t = 0; t < r.trail.length; t++) {
        const pt = r.trail[t];
        ctx.globalAlpha = (t / r.trail.length) * 0.75;
        ctx.fillStyle = r.color;
        ctx.beginPath();
        ctx.arc(pt.x, pt.y, 1.8, 0, Math.PI * 2);
        ctx.fill();
      }
      ctx.globalAlpha = 1;
      ctx.fillStyle = '#ffffff';
      ctx.shadowColor = r.color;
      ctx.shadowBlur = 10;
      ctx.beginPath();
      ctx.arc(r.x, r.y, 2.5, 0, Math.PI * 2);
      ctx.fill();
      ctx.restore();

      if (r.y <= r.targetY || r.vy >= -1.2) {
        explodeRocket(r);
        state.rockets.splice(i, 1);
      }
    }

    // 3. Faíscas das explosões
    for (let i = state.sparks.length - 1; i >= 0; i--) {
      const s = state.sparks[i];
      s.px = s.x;
      s.py = s.y;
      s.vx *= s.drag;
      s.vy *= s.drag;
      s.vy += s.gravity;
      s.x += s.vx;
      s.y += s.vy;
      s.alpha -= s.decay;

      if (s.alpha <= 0.02) {
        state.sparks.splice(i, 1);
        continue;
      }

      const flicker = s.twinkle ? (0.55 + Math.random() * 0.45) : 1;
      ctx.save();
      ctx.globalAlpha = Math.max(0, s.alpha * flicker);
      ctx.strokeStyle = s.color;
      ctx.lineWidth = s.size;
      ctx.lineCap = 'round';
      ctx.shadowColor = s.color;
      ctx.shadowBlur = 8;
      ctx.beginPath();
      ctx.moveTo(s.px, s.py);
      ctx.lineTo(s.x, s.y);
      ctx.stroke();
      ctx.restore();
    }
  }

  function ensureNewYearOverlays() {
    const logoSrc = state.logoUrl || PXB_SYMBOL_SVG_DATA;

    // 1. Marca d'água ambiente no fundo (PXB + 2027)
    if (!document.getElementById('pxb-ny-bg-watermark')) {
      const wm = document.createElement('div');
      wm.id = 'pxb-ny-bg-watermark';
      wm.setAttribute('aria-hidden', 'true');
      wm.innerHTML = `
        <div class="pxb-ny-wm-inner">
          <img class="pxb-ny-wm-logo" src="${logoSrc}" alt="" />
          <div class="pxb-ny-wm-year">2027</div>
        </div>
      `;
      document.body.appendChild(wm);
    }

    // 2. Selo flutuante de Taças de Champanhe + Feliz 2027 + Marca d'água PXB
    if (!document.getElementById('pxb-ny-badge')) {
      const badge = document.createElement('button');
      badge.id = 'pxb-ny-badge';
      badge.type = 'button';
      badge.title = 'Feliz 2027! Clique para soltar fogos de artifício 🎆';
      badge.innerHTML = `
        <img class="pxb-ny-badge-wm" src="${logoSrc}" alt="" />
        ${CHAMPAGNE_SVG}
        <span class="pxb-ny-badge-copy">
          <span class="pxb-ny-badge-title">FELIZ 2027</span>
          <span class="pxb-ny-badge-sub">Portal Xbox · 🎆 Fogos</span>
        </span>
      `;
      badge.addEventListener('click', () => triggerFireworks('manual', false));
      document.body.appendChild(badge);
    }

    // 3. Card de celebração (aparece no primeiro acesso e em novos posts)
    if (!document.getElementById('pxb-ny-celebration')) {
      const card = document.createElement('div');
      card.id = 'pxb-ny-celebration';
      card.setAttribute('role', 'status');
      card.innerHTML = `
        <img class="pxb-ny-card-wm" src="${logoSrc}" alt="" />
        <button type="button" class="pxb-ny-card-close" aria-label="Fechar">✕</button>
        <div class="pxb-ny-card-glasses">${CHAMPAGNE_SVG}</div>
        <div class="pxb-ny-card-kicker">✦ EDIÇÃO RÉVEILLON PXB ✦</div>
        <div class="pxb-ny-card-title">FELIZ 2027!</div>
        <div class="pxb-ny-card-sub" id="pxb-ny-card-sub">Um ano incrível de conquistas, jogatina e comunidade no Portal Xbox!</div>
        <div class="pxb-ny-card-actions">
          <button type="button" class="pxb-ny-btn" id="pxb-ny-btn-more">🎆 Mais Fogos</button>
        </div>
      `;
      card.querySelector('.pxb-ny-card-close').addEventListener('click', hideCelebrationCard);
      card.querySelector('#pxb-ny-btn-more').addEventListener('click', () => {
        triggerFireworks('manual', false);
        clearTimeout(state.celebrationTimer);
        state.celebrationTimer = setTimeout(hideCelebrationCard, 6500);
      });
      document.body.appendChild(card);
    }

    // Ajusta offset da sidebar no PXB.Web
    document.body.classList.toggle('pxb-has-sidebar', !!document.getElementById('sidebar'));
  }

  function removeNewYearOverlays() {
    clearTimeout(state.celebrationTimer);
    document.getElementById('pxb-ny-bg-watermark')?.remove();
    document.getElementById('pxb-ny-badge')?.remove();
    document.getElementById('pxb-ny-celebration')?.remove();
  }

  function showCelebrationCard(reason = 'welcome') {
    ensureNewYearOverlays();
    const card = document.getElementById('pxb-ny-celebration');
    const sub = document.getElementById('pxb-ny-card-sub');
    if (!card) return;

    if (sub) {
      if (reason === 'newpost') {
        sub.textContent = '🥂 Novo post celebrado! Feliz 2027 para toda a galera do PXB!';
      } else if (reason === 'whatsnew') {
        sub.textContent = '✨ Novas discussões chegando em 2027 na comunidade Portal Xbox!';
      } else {
        sub.textContent = '🥂 Um 2027 épico de conquistas, jogatina e boas conversas no Portal Xbox!';
      }
    }

    card.classList.add('is-visible');
    clearTimeout(state.celebrationTimer);
    state.celebrationTimer = setTimeout(hideCelebrationCard, reason === 'welcome' ? 7600 : 5200);
  }

  function hideCelebrationCard() {
    const card = document.getElementById('pxb-ny-celebration');
    if (card) card.classList.remove('is-visible');
  }

  function triggerFireworks(reason = 'manual', showCard = false) {
    if (state.skin !== 'newyear') return;
    ensureCanvas();
    startLoop();

    const salvo = reason === 'welcome' ? 7 : reason === 'newpost' ? 5 : 4;
    const ratios = [0.22, 0.78, 0.5, 0.34, 0.66, 0.18, 0.82];
    for (let i = 0; i < salvo; i++) {
      setTimeout(() => {
        if (state.skin === 'newyear') {
          launchRocket(ratios[i % ratios.length] + (Math.random() - 0.5) * 0.08);
        }
      }, i * 360 + Math.random() * 140);
    }

    if (showCard) {
      showCelebrationCard(reason);
    }
  }

  // ── HOOKS DE NOVOS POSTS NO FÓRUM OFICIAL (XENFORO / PORTAL XBOX) ──
  function installNewPostHooks() {
    if (state.postHooksInstalled) return;
    state.postHooksInstalled = true;

    const fireOnce = () => {
      if (state.skin !== 'newyear') return;
      const now = Date.now();
      if (now - state.lastNewPostFireAt < 2500) return;
      state.lastNewPostFireAt = now;
      triggerFireworks('newpost', true);
    };

    // 1. Submissão de resposta rápida ou criação de tópico no XenForo
    document.addEventListener('submit', (e) => {
      if (state.skin !== 'newyear') return;
      const form = e.target;
      if (!form || form.tagName !== 'FORM') return;
      const action = (form.getAttribute('action') || '').toLowerCase();
      if (
        form.classList.contains('js-quickReply') ||
        action.includes('add-reply') ||
        action.includes('post-thread') ||
        action.includes('reply') ||
        action.includes('posts')
      ) {
        fireOnce();
      }
    }, true);

    // 2. Clique direto no botão "Responder" / "Postar tópico"
    document.addEventListener('click', (e) => {
      if (state.skin !== 'newyear') return;
      const btn = e.target.closest('button[type="submit"], .button--icon--reply, .button--icon--write');
      if (!btn) return;
      if (btn.closest('.js-quickReply, form[action*="add-reply"], form[action*="post-thread"]')) {
        setTimeout(fireOnce, 250);
      }
    }, true);

    // 3. MutationObserver para detectar novos posts inseridos via AJAX pelo XenForo
    const observer = new MutationObserver((mutations) => {
      if (state.skin !== 'newyear') return;
      for (const m of mutations) {
        for (const node of m.addedNodes) {
          if (node.nodeType !== 1) continue;
          if (
            node.matches?.('article.message--post, .message--post') ||
            node.querySelector?.('article.message--post')
          ) {
            fireOnce();
            return;
          }
        }
      }
    });
    if (document.body) {
      observer.observe(document.body, { childList: true, subtree: true });
    }
  }

  // ── LOOP PRINCIPAL ──
  function startLoop() {
    if (state.rafId) return;
    const tick = () => {
      if (state.skin === 'christmas') {
        drawSnowFrame();
      } else if (state.skin === 'newyear') {
        drawFireworksFrame();
      } else {
        state.rafId = null;
        return;
      }
      state.rafId = requestAnimationFrame(tick);
    };
    state.rafId = requestAnimationFrame(tick);
  }

  // ── API PÚBLICA ──
  function apply(opts = {}) {
    const prevSkin = state.skin;
    const nextSkin = (opts.skin === 'christmas' || opts.skin === 'newyear') ? opts.skin : 'none';
    state.skin = nextSkin;
    if (typeof opts.snowAccumulate === 'boolean') {
      state.snowAccumulate = opts.snowAccumulate;
    }
    if (opts.logoUrl) {
      state.logoUrl = opts.logoUrl;
    }

    document.body.classList.toggle('skin-christmas', nextSkin === 'christmas');
    document.body.classList.toggle('skin-newyear', nextSkin === 'newyear');

    if (nextSkin === 'none') {
      removeCanvas();
      removeXmasLights();
      removeNewYearOverlays();
      return;
    }

    if (nextSkin === 'christmas') {
      removeNewYearOverlays();
      decorateLogosWithSantaHat();
      ensureXmasLights();
      ensureCanvas();
      if (prevSkin !== 'christmas' || state.flakes.length === 0) {
        initSnowflakes();
        initSnowGround(true);
      } else if (state.snowAccumulate && !state.snowBins) {
        initSnowGround(true);
      }
      startLoop();
      return;
    }

    if (nextSkin === 'newyear') {
      removeXmasLights();
      ensureCanvas();
      ensureNewYearOverlays();
      installNewPostHooks();
      if (state.ambientMotes.length === 0) {
        initAmbientMotes();
      }
      startLoop();

      // Dispara fogos na primeira vez que acessa a página, ao ativar a skin, ou em página de Novos Posts
      const isWhatsNewUrl = /whats-new|latest-activity/i.test(location.href);
      let firstAccess = false;
      try {
        if (!sessionStorage.getItem('pxb_ny2027_welcomed')) {
          firstAccess = true;
          sessionStorage.setItem('pxb_ny2027_welcomed', '1');
        }
      } catch {
        firstAccess = true;
      }

      if (opts.forceWelcome || (prevSkin !== 'newyear' && prevSkin !== 'none') || firstAccess) {
        triggerFireworks('welcome', true);
      } else if (isWhatsNewUrl) {
        triggerFireworks('whatsnew', false);
      }
    }
  }

  function clearSnowPile() {
    if (state.skin === 'christmas') {
      initSnowGround(true);
    }
  }

  window.PXBFestive = {
    apply,
    triggerFireworks,
    clearSnowPile,
    getState: () => ({ skin: state.skin, snowAccumulate: state.snowAccumulate })
  };
})();
