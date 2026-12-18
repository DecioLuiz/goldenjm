// ==========================================================================
// SITE PÚBLICO — comportamento (adaptado do app.js do site cinematográfico).
//
// O Blazor troca o conteúdo da página sem recarregá-la ("navegação aprimorada").
// Por isso há duas partes:
//   - ligarUmaVez(): eventos globais (rolagem, menu, Esc), registrados uma única vez;
//   - iniciar(): prepara o que existe na página atual. É chamada no carregamento e a
//     cada navegação; antes, desliga a animação da página anterior.
//
// Não há mais config.js: links de WhatsApp vêm prontos do servidor e o formulário
// é enviado ao próprio GoldenJM (sem serviços de terceiros).
// ==========================================================================

const reduzir = () => matchMedia("(prefers-reduced-motion: reduce)").matches;
const celular = () => matchMedia("(max-width: 760px)").matches;

let pararCine = null;
let observadorRevelar = null;
let observadorForm = null;
let formNaTela = false; // o botão flutuante some para não cobrir o "Enviar"
let ligado = false;

/* ── Rolagem que toca o filme ─────────────────────────────────────────── */
function iniciarCine() {
  const cine = document.querySelector(".cine");
  const canvas = cine && cine.querySelector(".cine-canvas");
  const total = cine ? parseInt(cine.dataset.framesTotal || "0", 10) : 0;
  if (!cine || !canvas || !total) return null;

  const ctx = canvas.getContext("2d");
  const poster = cine.querySelector(".cine-poster");
  const padrao = celular() ? cine.dataset.framesMobile : cine.dataset.framesDesktop;
  const src = (i) => padrao.replace("{n}", String(i + 1).padStart(4, "0"));
  const quadros = new Array(total);
  const momentos = [...cine.querySelectorAll(".momento")];
  const etapas = [...cine.querySelectorAll(".cine-trilho li")];
  let topo = null; // posição vertical do quadro, definida no CSS do pôster (null = centralizado)
  let alvo = 0, atual = 0, desenhado = -1, ativo = true, timerLote = 0, raf = 0;

  const pronto = (i) => quadros[i] && quadros[i].complete && quadros[i].naturalWidth;
  const maisProximo = (i) => {
    for (let d = 0; d < total; d++) {
      if (pronto(i - d)) return i - d;
      if (pronto(i + d)) return i + d;
    }
    return -1;
  };

  function desenhar(i, forcar) {
    const j = maisProximo(i);
    if (j < 0 || (j === desenhado && !forcar)) return;
    const img = quadros[j];
    const cw = canvas.width, ch = canvas.height;
    const escala = Math.max(cw / img.naturalWidth, ch / img.naturalHeight); // "cover"
    const w = img.naturalWidth * escala, h = img.naturalHeight * escala;
    const y = topo ?? (ch - h) / 2;
    ctx.drawImage(img, (cw - w) / 2, y, w, h);
    // Quadro deslocado para cima: prolonga a última linha (fundo liso) até a base da tela
    const fim = Math.floor(y + h);
    if (fim < ch) ctx.drawImage(img, 0, img.naturalHeight - 1, img.naturalWidth, 1, (cw - w) / 2, fim, w, ch - fim);
    desenhado = j;
    canvas.classList.add("pronto");
  }

  const carregar = (i) => {
    if (quadros[i]) return quadros[i];
    const img = new Image();
    img.decoding = "async";
    img.src = src(i);
    img.onload = () => { if (ativo && (Math.round(atual) === i || desenhado === -1)) desenhar(i, true); };
    return (quadros[i] = img);
  };

  // Carrega em passadas (1 a cada 8, depois 1 a cada 4…) para cobrir o filme inteiro cedo
  carregar(0);
  if (!reduzir()) {
    const fila = [], vistos = new Set([0]);
    for (const passo of [8, 4, 2, 1]) for (let i = 0; i < total; i += passo) if (!vistos.has(i)) { vistos.add(i); fila.push(i); }
    let k = 0;
    const lote = () => {
      if (!ativo) return;
      for (let n = 0; n < 6 && k < fila.length; n++) carregar(fila[k++]);
      if (k < fila.length) timerLote = setTimeout(lote, 40);
    };
    lote();
  }

  const ajustar = () => {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    canvas.width = Math.round(canvas.clientWidth * dpr);
    canvas.height = Math.round(canvas.clientHeight * dpr);
    const y = getComputedStyle(poster).objectPosition.split(" ")[1];
    topo = y.endsWith("px") ? parseFloat(y) * dpr : null;
    desenhado = -1;
    desenhar(Math.round(atual), true);
  };

  const progresso = () => {
    const r = cine.getBoundingClientRect();
    const curso = cine.offsetHeight - innerHeight;
    return Math.min(1, Math.max(0, -r.top / (curso || 1)));
  };

  let ladoAtual = "";
  const atualizarMomentos = (p) => {
    let lado = "esquerda";
    for (const m of momentos) {
      const de = parseFloat(m.dataset.de || 0), ate = parseFloat(m.dataset.ate || 1);
      const ativoAqui = p >= de && (p < ate || (ate >= 1 && p >= 1));
      m.classList.toggle("ativo", ativoAqui);
      if (ativoAqui) lado = m.dataset.lado || lado;
    }
    if (lado !== ladoAtual) { cine.dataset.lado = lado; ladoAtual = lado; }
    // Trilho: a barra acompanha o filme e a etapa atual fica acesa
    cine.style.setProperty("--p", p.toFixed(4));
    for (const t of etapas) {
      const de = parseFloat(t.dataset.de || 0), ate = parseFloat(t.dataset.ate || 1);
      t.classList.toggle("ativo", p >= de && (p < ate || (ate >= 1 && p >= 1)));
    }
  };

  const quadro = () => {
    if (!ativo || !cine.isConnected) return; // a página mudou: para o laço
    alvo = progresso() * (total - 1);
    atual += (alvo - atual) * 0.18; // suaviza: sensação de filme, não de slide
    if (Math.abs(alvo - atual) < 0.05) atual = alvo;
    desenhar(Math.round(atual));
    atualizarMomentos(atual / (total - 1));
    raf = requestAnimationFrame(quadro);
  };

  addEventListener("resize", ajustar);
  ajustar();
  if (reduzir()) atualizarMomentos(0);
  else raf = requestAnimationFrame(quadro);

  // Função de limpeza: chamada quando a página muda
  return () => {
    ativo = false;
    cancelAnimationFrame(raf);
    clearTimeout(timerLote);
    removeEventListener("resize", ajustar);
  };
}

/* ── Topo e WhatsApp flutuante conforme a rolagem ─────────────────────── */
function aoRolar() {
  const topo = document.querySelector(".topo");
  const whats = document.querySelector(".whats");
  topo && topo.classList.toggle("rolou", scrollY > 40 || topo.classList.contains("menu-aberto"));
  whats && whats.classList.toggle("visivel", scrollY > innerHeight * 0.6 && !formNaTela);
}

/* ── Menu do celular ──────────────────────────────────────────────────── */
function abrirMenu(abrir) {
  const topo = document.querySelector(".topo");
  const menu = document.querySelector(".menu");
  const botao = document.querySelector(".menu-botao");
  if (!menu || !botao) return;
  menu.classList.toggle("aberto", abrir);
  topo && topo.classList.toggle("menu-aberto", abrir);
  botao.setAttribute("aria-expanded", String(abrir));
  botao.textContent = abrir ? "Fechar" : "Menu";
  aoRolar();
}

function ligarUmaVez() {
  if (ligado) return;
  ligado = true;
  addEventListener("scroll", aoRolar, { passive: true });
  // Delegação: funciona mesmo depois que o Blazor substitui o HTML da página
  document.addEventListener("click", (e) => {
    if (e.target.closest(".menu-botao")) {
      const menu = document.querySelector(".menu");
      abrirMenu(!(menu && menu.classList.contains("aberto")));
    } else if (e.target.closest(".menu a")) {
      abrirMenu(false);
    }
  });
  addEventListener("keydown", (e) => { if (e.key === "Escape") abrirMenu(false); });
  // Clique duplo no "Quero minha simulação" gravaria o pedido duas vezes.
  // O botão volta em 10 s para permitir nova tentativa se o envio falhar.
  document.addEventListener("submit", (e) => {
    const botao = e.target.matches("#contato form") && e.target.querySelector("[type=submit]");
    if (!botao) return;
    botao.disabled = true;
    setTimeout(() => { botao.disabled = false; }, 10000);
  });
}

/* ── Entrada discreta das seções (uma vez) ────────────────────────────── */
function iniciarRevelar() {
  observadorRevelar?.disconnect();
  const alvos = document.querySelectorAll("[data-revelar]:not(.visto)");
  if (reduzir() || !("IntersectionObserver" in window)) {
    alvos.forEach((el) => el.classList.add("visto"));
    return;
  }
  observadorRevelar = new IntersectionObserver((es) => es.forEach((e) => {
    if (e.isIntersecting) { e.target.classList.add("visto"); observadorRevelar.unobserve(e.target); }
  }), { rootMargin: "0px 0px -12% 0px" });
  alvos.forEach((el) => observadorRevelar.observe(el));
}

function iniciarFormVisivel() {
  observadorForm?.disconnect();
  formNaTela = false;
  const form = document.querySelector(".form");
  if (!form || !("IntersectionObserver" in window)) return;
  observadorForm = new IntersectionObserver(([e]) => { formNaTela = e.isIntersecting; aoRolar(); });
  observadorForm.observe(form);
}

/** Prepara a página atual. Pode ser chamada várias vezes (uma por navegação). */
export function iniciar() {
  document.documentElement.classList.add("js");
  ligarUmaVez();
  pararCine?.();
  pararCine = iniciarCine();
  iniciarRevelar();
  iniciarFormVisivel();
  abrirMenu(false);
  aoRolar();
}
