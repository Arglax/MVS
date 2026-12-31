(function () {
    "use strict";
    if (window.__mvsIcons) return;
    const APP = window.__mvaOpts ? "mva" : "mvs";
    const SIZE = 40;
    const store = {
        get(k, d) { try { const v = localStorage.getItem(APP + "." + k); return v === null ? d : JSON.parse(v); } catch (e) { return d; } },
        set(k, v) { try { localStorage.setItem(APP + "." + k, JSON.stringify(v)); } catch (e) { console.warn("icons: could not save", k, e); } }
    };
    function raw(name, ...args) {
        try {
            const p = document.querySelector("ruffle-player");
            return p && p.ruffle ? p.ruffle().callExternalInterface(name, ...args) : null;
        } catch (e) { return null; }
    }
    const call = (name, ...args) => raw(APP + name, ...args);
    function gameObj(path) {
        const r = raw("getGameObject", path);
        if (r == null || r === "") return null;
        try { return JSON.parse(r); } catch (e) { return null; }
    }
    function gameBox() {
        const p = document.querySelector("ruffle-player");
        const c = p && p.shadowRoot ? p.shadowRoot.querySelector("canvas") : null;
        const r = (c || p) ? (c || p).getBoundingClientRect() : null;
        if (!r || r.width < 50 || r.height < 50) return { x: 0, y: 0, w: window.innerWidth, h: window.innerHeight };
        const k = Math.min(r.width / 960, r.height / 550), w = 960 * k, h = 550 * k;
        return { x: r.left + (r.width - w) / 2, y: r.top + (r.height - h) / 2, w, h };
    }
    const svg = d => `<svg viewBox="0 0 24 24" width="21" height="21" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">${d}</svg>`;
    const ICONS = [
        {
            id: "chat", title: "Chat",
            art: svg(`<path d="M4 5h16v10H9l-5 4z"/><path d="M8 9h8M8 12h5"/>`),
            at: b => ({ x: b.x + 6, y: b.y + b.h * 0.555 }),
            run: () => {
                if (window.__mvsStreamerOn) {
                    if (window.MvsOverlays && window.MvsOverlays.note) window.MvsOverlays.note("Chat is hidden while Streamer Mode is on");
                    return;
                }
                if (!modern()) { call("Quick", "Chat"); return; }
                call("ChatToggle");
                setTimeout(syncChat, 150);
            }
        },
        {
            id: "guild", title: "Guild",
            art: svg(`<path d="M12 3l7 3v5c0 5-3 8-7 10-4-2-7-5-7-10V6z"/><path d="M9 11l2 2 4-4"/>`),
            at: b => ({ x: b.x + b.w * 0.715 - SIZE * 2 - 14, y: b.y + 6 }),
            show: () => modern(),
            run: () => { call("GuildOpen"); recheckSoon(); }
        },
        {
            id: "loadout", title: "Loadouts",
            art: svg(`<path d="M8 3l-5 3 2 4 2-1v11h10V9l2 1 2-4-5-3c-1 2-2 3-4 3S9 5 8 3z"/>`),
            at: b => ({ x: b.x + b.w * 0.715 - SIZE - 6, y: b.y + 6 }),
            run: () => { if (window.__mvsLoadouts) window.__mvsLoadouts.open(); }
        }
    ];
    let modernCache = null;
    function modern() {
        if (modernCache === null) {
            const s = call("ChatState");
            if (s !== "open" && s !== "closed") return false;
            modernCache = true;
        }
        return modernCache;
    }
    let chatWas = "";
    function syncChat() {
        if (!modernCache) return;
        const s = call("ChatState");
        if (els.chat) els.chat.classList.toggle("on", s === "open");
        if (chatWas === "open" && s === "closed" && window.__skuaKeyboard && window.__skuaKeyboard.dismiss) {
            try { window.__skuaKeyboard.dismiss(); } catch (e) { console.warn("icons: keyboard", e); }
        }
        chatWas = s;
    }
    function css() {
        if (document.getElementById("icons-css")) return;
        const s = document.createElement("style");
        s.id = "icons-css";
        s.textContent = `
.mvs-ic { position: fixed; z-index: 31; width: ${SIZE}px; height: ${SIZE}px; box-sizing: border-box; border-radius: 50%; padding: 0;
  display: flex; align-items: center; justify-content: center; border: 3px double #D4AE52;
  background: radial-gradient(circle at 50% 30%, #3A2E22 0%, #15110D 62%, #0A0806 100%); color: #F4E7C4; touch-action: none;
  box-shadow: 0 0 0 1px #000, inset 0 1px 0 rgba(255,236,180,.25), 0 2px 8px rgba(0,0,0,.6); -webkit-tap-highlight-color: transparent; }
.mvs-ic:active { transform: scale(.94); }
.mvs-ic.on { background: radial-gradient(circle at 50% 30%, #E0483A 0%, #A3231A 60%, #5E0F09 100%); color: #FFF; }
.mvs-ic svg { pointer-events: none; }`;
        document.head.appendChild(s);
    }
    const els = {};
    function placeOne(ic, x, y) {
        const el = els[ic.id];
        if (!el || el.style.display === "none") return;
        const b = gameBox(), pos = store.get("icon." + ic.id + ".pos", null), d = ic.at(b);
        const fx = x != null ? x : pos ? b.x + pos.x * b.w : d.x;
        const fy = y != null ? y : pos ? b.y + pos.y * b.h : d.y;
        el.style.left = Math.round(Math.min(Math.max(b.x, fx), b.x + b.w - SIZE)) + "px";
        el.style.top = Math.round(Math.min(Math.max(b.y, fy), b.y + b.h - SIZE)) + "px";
    }
    function make(ic) {
        const el = document.createElement("button");
        el.type = "button";
        el.className = "mvs-ic";
        el.title = ic.title;
        el.setAttribute("aria-label", ic.title);
        el.innerHTML = ic.art;
        let start = null, dragged = false;
        el.addEventListener("pointerdown", e => {
            dragged = false;
            start = { x: e.clientX, y: e.clientY, l: el.offsetLeft, t: el.offsetTop, moved: false };
            try { el.setPointerCapture(e.pointerId); } catch (err) { start.noCapture = true; }
        });
        el.addEventListener("pointermove", e => {
            if (!start) return;
            const dx = e.clientX - start.x, dy = e.clientY - start.y;
            if (!start.moved && Math.abs(dx) + Math.abs(dy) < 8) return;
            start.moved = true;
            placeOne(ic, start.l + dx, start.t + dy);
        });
        el.addEventListener("pointerup", () => {
            if (!start) return;
            if (start.moved) {
                dragged = true;
                const b = gameBox();
                store.set("icon." + ic.id + ".pos", { x: (el.offsetLeft - b.x) / b.w, y: (el.offsetTop - b.y) / b.h });
            }
            start = null;
        });
        el.addEventListener("pointercancel", () => { start = null; });
        el.addEventListener("click", e => {
            e.preventDefault();
            e.stopPropagation();
            if (dragged) { dragged = false; return; }
            if (performance.now() - shownAt < 600) return;
            try { ic.run(); } catch (err) { console.warn("icons: " + ic.id, err); }
        });
        document.body.appendChild(el);
        els[ic.id] = el;
        return el;
    }
    function panelOpen() {
        for (const sel of [".qk", ".gopt", ".lo"]) {
            const el = document.querySelector(sel);
            if (el && el.style.display !== "none") return true;
        }
        return !!(document.getElementById("mvs-menu") || document.getElementById("mvs-drops") ||
            document.getElementById("mvs-turnin") || document.getElementById("mvs-botonly"));
    }
    let winViaSwf = null;
    const CLOSED_LABEL = /^(|init|blank|none|empty|close|closed|hide|off)$/i;
    function readWindow() {
        if (winViaSwf !== false) {
            const w = call("WindowOpen");
            if (w === "1" || w === "0") { winViaSwf = true; return w === "1"; }
            if (inGame) winViaSwf = false;
        }
        if (gameObj("ui.mcPopup.visible") === true) {
            const label = gameObj("ui.mcPopup.currentLabel");
            if (typeof label !== "string" || !CLOSED_LABEL.test(label)) return true;
        }
        const n = gameObj("ui.ModalStack.numChildren");
        if (typeof n === "number" && n > 0) return true;
        return gameObj("mcO.visible") === true;
    }
    let inGame = false, gameWindow = false;
    function readInGame() {
        let st = null;
        try { const r = call("QuickState"); st = r ? JSON.parse(r) : null; } catch (e) { st = null; }
        inGame = !!(st && st.map);
    }
    function optionOn() { return !!(window.__mvsOpts && window.__mvsOpts.mvsIcons); }
    function wanted() {
        return optionOn() && inGame && !gameWindow && !window.__mvsNoDraw && !document.hidden && !panelOpen();
    }
    let shownAt = 0;
    function refresh() {
        const show = wanted();
        if (show) css();
        for (const ic of ICONS) {
            let el = els[ic.id];
            const on = show && (!ic.show || ic.show());
            if (!on) { if (el) el.style.display = "none"; continue; }
            if (!el) el = make(ic);
            if (el.style.display === "none") shownAt = performance.now();
            el.style.display = "";
            placeOne(ic);
        }
    }
    function poll() {
        readInGame();
        gameWindow = inGame && readWindow();
        if (inGame && modern()) syncChat();
    }
    let timer = 0;
    function tick() {
        timer = 0;
        if (!window.__mvsGameLoaded) return;
        if (!optionOn()) { inGame = false; refresh(); return; }
        if (!document.hidden) poll();
        refresh();
        timer = setTimeout(tick, 600);
    }
    function start() { if (!timer) tick(); }
    let soon = [];
    function recheckSoon() {
        if (!window.__mvsGameLoaded || !optionOn()) return;
        for (const t of soon) clearTimeout(t);
        soon = [120, 350, 1000].map(ms => setTimeout(() => { if (!document.hidden) { poll(); refresh(); } }, ms));
    }
    window.addEventListener("pointerup", e => {
        const p = document.querySelector("ruffle-player");
        if (p && e.composedPath && e.composedPath().includes(p)) recheckSoon();
    }, true);
    let pending = false;
    const watcher = new MutationObserver(muts => {
        if (pending || !optionOn()) return;
        if (!muts.some(m => !(m.target.classList && m.target.classList.contains("mvs-ic")))) return;
        pending = true;
        setTimeout(() => { pending = false; refresh(); }, 0);
    });
    function boot() {
        watcher.observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ["style"] });
        start();
    }
    window.addEventListener("mvsoption", e => {
        const k = e && e.detail ? e.detail.key : "";
        modernCache = null;
        winViaSwf = null;
        if (k === "mvsIcons") start();
        refresh();
    });
    window.addEventListener("mvsgameloaded", start);
    window.addEventListener("resize", () => { for (const ic of ICONS) placeOne(ic); });
    document.addEventListener("visibilitychange", () => { if (!document.hidden) start(); refresh(); });
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", boot); else boot();
    let origins = null, originsFailed = false;
    function feedOrigins() {
        if (originsFailed || document.hidden || !window.__mvsGameLoaded) return;
        let state = null;
        try { state = JSON.parse(call("QuestState") || "null"); } catch (e) { state = null; }
        if (!state || state.originNames > 0) return;
        if (origins) { call("QuestOrigins", origins); return; }
        fetch("item-origins.json")
            .then(r => (r.ok ? r.text() : Promise.reject(new Error("item-origins.json " + r.status))))
            .then(t => { origins = t; call("QuestOrigins", origins); })
            .catch(e => { originsFailed = true; console.warn("icons: quest item origins not loaded", e); });
    }
    setInterval(feedOrigins, 8000);
    window.__mvsIcons = { refresh, reset: () => { for (const ic of ICONS) store.set("icon." + ic.id + ".pos", null); refresh(); } };
})();
