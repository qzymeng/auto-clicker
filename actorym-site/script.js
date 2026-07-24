(() => {
  "use strict";

  const root = document.documentElement;
  const config = window.ACTORYM_SITE_CONFIG || {};
  const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  const qs = (selector, scope = document) => scope.querySelector(selector);
  const qsa = (selector, scope = document) => [...scope.querySelectorAll(selector)];

  function applyConfig() {
    const version = config.version || "1.0.0";
    const platform = config.platform || "Windows 10 / 11 · x64";
    const downloads = config.downloads || {};

    qsa("[data-version]").forEach((node) => { node.textContent = `v${version}`; });
    qsa("[data-platform]").forEach((node) => { node.textContent = platform; });
    qsa("[data-download]").forEach((link) => {
      const key = link.dataset.download;
      if (downloads[key]) link.href = downloads[key];
    });
    const year = qs("[data-year]");
    if (year) year.textContent = String(new Date().getFullYear());
  }

  function initTheme() {
    let saved = null;
    try { saved = localStorage.getItem("actorym-theme"); } catch (_) { /* local file preview may block storage */ }
    const preferred = window.matchMedia("(prefers-color-scheme: light)").matches ? "light" : "dark";
    root.dataset.theme = saved || preferred;

    qs("[data-theme-toggle]")?.addEventListener("click", () => {
      const next = root.dataset.theme === "dark" ? "light" : "dark";
      root.dataset.theme = next;
      try { localStorage.setItem("actorym-theme", next); } catch (_) { /* ignore storage failures */ }
    });
  }

  function initHeader() {
    const header = qs("[data-header]");
    const update = () => header?.classList.toggle("scrolled", window.scrollY > 18);
    update();
    window.addEventListener("scroll", update, { passive: true });

    const toggle = qs("[data-menu-toggle]");
    const menu = qs("[data-mobile-menu]");
    const closeMenu = () => {
      menu?.classList.remove("open");
      toggle?.setAttribute("aria-expanded", "false");
      document.body.classList.remove("menu-open");
    };

    toggle?.addEventListener("click", () => {
      const open = toggle.getAttribute("aria-expanded") === "true";
      toggle.setAttribute("aria-expanded", String(!open));
      menu?.classList.toggle("open", !open);
      document.body.classList.toggle("menu-open", !open);
    });
    qsa("a", menu || document).forEach((link) => link.addEventListener("click", closeMenu));
    window.addEventListener("resize", () => { if (window.innerWidth > 860) closeMenu(); });
  }

  function initReveal() {
    const elements = qsa(".reveal");
    if (reducedMotion || !("IntersectionObserver" in window)) {
      elements.forEach((el) => el.classList.add("visible"));
      return;
    }
    const observer = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        if (entry.isIntersecting) {
          entry.target.classList.add("visible");
          observer.unobserve(entry.target);
        }
      });
    }, { threshold: 0.08, rootMargin: "0px 0px -12px" });
    elements.forEach((el, index) => {
      el.style.transitionDelay = `${Math.min((index % 4) * 70, 210)}ms`;
      observer.observe(el);
    });
    const revealAtPageEnd = () => {
      if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 240) {
        elements.forEach((el) => el.classList.add("visible"));
      }
    };
    window.addEventListener("scroll", revealAtPageEnd, { passive: true });
  }

  function initCursorGlow() {
    const glow = qs(".cursor-glow");
    if (!glow || reducedMotion || window.matchMedia("(pointer: coarse)").matches) return;
    let targetX = innerWidth / 2;
    let targetY = innerHeight / 2;
    let x = targetX;
    let y = targetY;
    window.addEventListener("pointermove", (event) => {
      targetX = event.clientX;
      targetY = event.clientY;
    }, { passive: true });
    const render = () => {
      x += (targetX - x) * 0.09;
      y += (targetY - y) * 0.09;
      glow.style.left = `${x}px`;
      glow.style.top = `${y}px`;
      requestAnimationFrame(render);
    };
    render();
  }

  function initTilt() {
    if (reducedMotion || window.matchMedia("(pointer: coarse)").matches) return;
    qsa("[data-tilt]").forEach((card) => {
      const max = card.classList.contains("app-window") ? 4.5 : 2.2;
      card.addEventListener("pointermove", (event) => {
        const rect = card.getBoundingClientRect();
        const px = (event.clientX - rect.left) / rect.width - 0.5;
        const py = (event.clientY - rect.top) / rect.height - 0.5;
        card.style.transform = `perspective(1100px) rotateX(${-py * max}deg) rotateY(${px * max}deg) translateY(-2px)`;
      });
      card.addEventListener("pointerleave", () => { card.style.transform = ""; });
    });
  }

  function initMagneticButtons() {
    if (reducedMotion || window.matchMedia("(pointer: coarse)").matches) return;
    qsa(".magnetic").forEach((button) => {
      button.addEventListener("pointermove", (event) => {
        const rect = button.getBoundingClientRect();
        const x = (event.clientX - rect.left - rect.width / 2) * 0.12;
        const y = (event.clientY - rect.top - rect.height / 2) * 0.12;
        button.style.transform = `translate(${x}px, ${y}px)`;
      });
      button.addEventListener("pointerleave", () => { button.style.transform = ""; });
    });
  }

  function initHeroDemo() {
    const rows = qsa("[data-demo-row]");
    const status = qs("[data-demo-status]");
    const progress = qs("[data-demo-progress]");
    if (!rows.length || reducedMotion) return;
    const labels = ["等待目标窗口", "执行鼠标点击", "输入指定文本", "等待 1.5 秒", "提交操作"];
    let active = 0;
    setInterval(() => {
      rows.forEach((row, index) => {
        row.classList.toggle("is-running", index === active);
        const state = qs("em", row);
        if (state) state.textContent = index < active ? "完成" : (index === active ? "执行中" : "等待");
      });
      if (status) status.textContent = labels[active];
      if (progress) progress.textContent = `${(active + 1) * 20}%`;
      active = (active + 1) % rows.length;
    }, 1500);
  }

  function initWorkflow() {
    const tabs = qsa("[data-step]");
    const cards = qsa("[data-stage]");
    if (!tabs.length || !cards.length) return;
    let index = 0;
    let timer;

    const activate = (next) => {
      index = next;
      tabs.forEach((tab, i) => {
        const active = i === index;
        tab.classList.toggle("active", active);
        tab.setAttribute("aria-selected", String(active));
      });
      cards.forEach((card, i) => card.classList.toggle("active", i === index));
    };
    const start = () => {
      if (reducedMotion) return;
      clearInterval(timer);
      timer = setInterval(() => activate((index + 1) % tabs.length), 4800);
    };
    tabs.forEach((tab, i) => tab.addEventListener("click", () => { activate(i); start(); }));
    activate(0);
    start();
  }

  function initParticles() {
    const canvas = qs("#particle-canvas");
    if (!canvas || reducedMotion || window.innerWidth < 650) return;
    const ctx = canvas.getContext("2d", { alpha: true });
    if (!ctx) return;
    let width = 0;
    let height = 0;
    let ratio = 1;
    let particles = [];

    const resize = () => {
      ratio = Math.min(window.devicePixelRatio || 1, 2);
      width = window.innerWidth;
      height = window.innerHeight;
      canvas.width = width * ratio;
      canvas.height = height * ratio;
      canvas.style.width = `${width}px`;
      canvas.style.height = `${height}px`;
      ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
      const count = Math.min(64, Math.floor(width / 24));
      particles = Array.from({ length: count }, () => ({
        x: Math.random() * width,
        y: Math.random() * height,
        vx: (Math.random() - 0.5) * 0.16,
        vy: (Math.random() - 0.5) * 0.16,
        radius: Math.random() * 1.2 + 0.45
      }));
    };

    const render = () => {
      ctx.clearRect(0, 0, width, height);
      const light = root.dataset.theme === "light";
      particles.forEach((particle, i) => {
        particle.x += particle.vx;
        particle.y += particle.vy;
        if (particle.x < -20) particle.x = width + 20;
        if (particle.x > width + 20) particle.x = -20;
        if (particle.y < -20) particle.y = height + 20;
        if (particle.y > height + 20) particle.y = -20;

        ctx.beginPath();
        ctx.arc(particle.x, particle.y, particle.radius, 0, Math.PI * 2);
        ctx.fillStyle = light ? "rgba(59,95,155,.22)" : "rgba(146,166,255,.28)";
        ctx.fill();

        for (let j = i + 1; j < particles.length; j++) {
          const other = particles[j];
          const dx = particle.x - other.x;
          const dy = particle.y - other.y;
          const distance = Math.hypot(dx, dy);
          if (distance < 120) {
            ctx.beginPath();
            ctx.moveTo(particle.x, particle.y);
            ctx.lineTo(other.x, other.y);
            const alpha = (1 - distance / 120) * (light ? 0.045 : 0.06);
            ctx.strokeStyle = `rgba(104,130,255,${alpha})`;
            ctx.lineWidth = 0.65;
            ctx.stroke();
          }
        }
      });
      requestAnimationFrame(render);
    };
    resize();
    window.addEventListener("resize", resize, { passive: true });
    render();
  }

  function initDownloadFeedback() {
    const toast = qs("[data-toast]");
    const toastText = qs("p", toast || document);
    let timeout;
    const show = (text) => {
      if (!toast || !toastText) return;
      toastText.textContent = text;
      toast.classList.add("show");
      clearTimeout(timeout);
      timeout = setTimeout(() => toast.classList.remove("show"), 2800);
    };
    qsa("[data-download]").forEach((link) => {
      link.addEventListener("click", () => show("即将跳转到你配置的 HTTPS 下载地址。"));
    });
  }

  applyConfig();
  initTheme();
  initHeader();
  initReveal();
  initCursorGlow();
  initTilt();
  initMagneticButtons();
  initHeroDemo();
  initWorkflow();
  initParticles();
  initDownloadFeedback();
})();
