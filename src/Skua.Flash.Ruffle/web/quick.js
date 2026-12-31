(function () {
    "use strict";
    if (window.__quick) return;
    const APP = window.__mvaOpts ? "mva" : "mvs";
    const T = "\uFE0E";
    const ACTIONS = {
        Fight: [["Target Random Monster", "Target a monster", "\u25CE"], ["Cancel Target", "Untarget", "\u2298"], ["Rest", "Rest", "\u263D"],
            ["Jump", "Jump", "\u21E7"], ["Decline All Drops", "Decline all drops", "\u2716"], ["Battle Analyzer Toggle", "Analyzer on / off", "\u25D1"]],
        Show: [["Area List", "Users here", "\u263A", "U"], ["Player HP Bar", "HP bars", "\u2665", "V"], ["Hide Players", "Hide players", "\u25CC"],
            ["Hide Monsters", "Hide monsters", "\u2620"], ["Hide UI", "Hide interface", "\u25A2"], ["Stats Overview", "Stats", "\u2261"],
            ["Battle Analyzer", "Battle analyzer", "\u25D4"]],
        Windows: [["Chat", "Chat keyboard", "\u270E"], ["Friends List", "Friends", "\u2661"], ["Friendships UI", "Friendships", "\u2726"],
            ["Character Panel", "Character", "\u265F"], ["Outfits", "Outfits", "\u273F"], ["Quest Log", "Quests", "\u2691"],
            ["Options", "Options", "\u2699"], ["World Camera", "World camera", "\u25C9"], ["@loadouts", "Loadouts", "\u2694"]]
    };
    const TABS = [["Fight", "\u2694"], ["Show", "\u25C9"], ["Windows", "\u25A4"], ["Travel", "\u2708"]];
    const PLACES = [["Battleon", "battleon"], ["Battleon Town", "battleontown"], ["Yulgar's Inn", "yulgar"], ["Forge", "forge"],
        ["Museum", "museum"], ["Swordhaven", "swordhaven"], ["Arcangrove", "arcangrove"], ["Shadowfall", "shadowfall"],
        ["The Lair", "lair"], ["Citadel", "citadel"], ["Doomwood", "doomwood"], ["Tercessuinotlim", "tercessuinotlim"]];
    const MAP_RE = /^[a-z0-9_]{2,40}(-[0-9]{1,6})?$/;
    const MAX_LOG = 40;
    const store = {
        get(k, d) { try { const v = localStorage.getItem(APP + "." + k); return v === null ? d : JSON.parse(v); } catch (e) { return d; } },
        set(k, v) { try { localStorage.setItem(APP + "." + k, JSON.stringify(v)); } catch (e) { } }
    };
    let mapsByName = null, mapsState = 0;
    const mapKey = t => String(t || "").trim().toLowerCase().replace(/[\u2018\u2019]/g, "'");
    function loadMaps() {
        if (mapsState) return;
        mapsState = 1;
        fetch("maps.json").then(r => (r.ok ? r.json() : Promise.reject(new Error("maps.json " + r.status)))).then(list => {
            const by = new Map(), dl = document.createElement("datalist");
            dl.id = "qk-maps";
            for (const e of list) {
                if (!Array.isArray(e) || !MAP_RE.test(e[1])) continue;
                by.set(mapKey(e[0]), e[1]);
                const o = document.createElement("option");
                o.value = e[0];
                o.label = e[1];
                dl.appendChild(o);
            }
            mapsByName = by;
            if (root) root.appendChild(dl);
            mapsState = 2;
        }).catch(err => { mapsState = 0; console.warn("quick: map list unavailable", err); });
    }
    function call(name, ...args) {
        try {
            const p = document.querySelector("ruffle-player");
            return p && p.ruffle ? p.ruffle().callExternalInterface(APP + name, ...args) : null;
        } catch (e) { return null; }
    }
    function esc(t) { return String(t == null ? "" : t).replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c])); }
    function gameBox() {
        const p = document.querySelector("ruffle-player");
        const c = p && p.shadowRoot ? p.shadowRoot.querySelector("canvas") : null;
        const r = (c || p) ? (c || p).getBoundingClientRect() : null;
        if (!r || r.width < 50 || r.height < 50) return { x: 0, y: 0, w: window.innerWidth, h: window.innerHeight };
        const k = Math.min(r.width / 960, r.height / 550), w = 960 * k, h = 550 * k;
        return { x: r.left + (r.width - w) / 2, y: r.top + (r.height - h) / 2, w, h };
    }
    function getLog() { const l = store.get("travelLog", []); return Array.isArray(l) ? l.filter(m => MAP_RE.test(m)) : []; }
    let here = "";
    const dropped = new Set();
    function syncLog() {
        let st = null;
        try { const r = call("QuickState"); st = r ? JSON.parse(r) : null; } catch (e) { st = null; }
        here = st && st.map ? String(st.map) : "";
        const fresh = (st && Array.isArray(st.log) ? st.log.slice() : []).filter(m => !dropped.has(m));
        if (here && !fresh.includes(here) && !dropped.has(here)) fresh.unshift(here);
        const old = getLog();
        const out = [];
        for (const m of fresh.concat(old)) if (MAP_RE.test(m) && !out.includes(m)) out.push(m);
        out.length = Math.min(out.length, MAX_LOG);
        if (out.join() !== old.join()) store.set("travelLog", out);
        return out;
    }
    document.addEventListener("visibilitychange", () => { if (document.hidden) syncLog(); });
    let root = null, tab = store.get("quickTab", "Fight"), note = "";
    if (tab === "travel") tab = "Travel";
    if (!TABS.some(t => t[0] === tab)) tab = "Fight";
    function css() {
        if (document.getElementById("quick-css")) return;
        const s = document.createElement("style");
        s.id = "quick-css";
        s.textContent = `
.qk { position: fixed; z-index: 60; display: flex; flex-direction: column; box-sizing: border-box;
  border: 3px double #C9A042; border-radius: 14px; background: linear-gradient(180deg, #16120E, #0A0807);
  box-shadow: 0 0 0 1px #000, 0 0 0 3px #3E2C0E, inset 0 0 0 1px rgba(255,220,140,.22), 0 10px 30px rgba(0,0,0,.85);
  color: #EDE3CC; font: 13px/1.25 system-ui, sans-serif; user-select: none; -webkit-user-select: none; touch-action: pan-y; }
.qk .hd { flex: none; display: flex; align-items: center; gap: 8px; padding: 6px 8px; border-bottom: 1px solid rgba(201,160,66,.55);
  background: linear-gradient(180deg, rgba(70,50,20,.55), rgba(20,14,8,0)); border-radius: 11px 11px 0 0; }
.qk .tb { min-height: 34px; padding: 0 14px; border: 1px solid #8A6A2E; border-radius: 7px; color: #EDE3CC; font: 700 13px system-ui, sans-serif;
  background: linear-gradient(180deg, #2C241B, #15110C); box-shadow: inset 0 1px 0 rgba(255,230,170,.12); }
.qk .tabs { flex: 1; display: flex; gap: 6px; overflow-x: auto; }
.qk .tabs .tb { flex: 1 1 0; min-width: 76px; min-height: 48px; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 1px; padding: 2px 8px;
  font: 700 13px Georgia, "Times New Roman", "Noto Serif", serif; letter-spacing: .04em; }
.qk .tabs .tb i { font-style: normal; font-size: 18px; line-height: 1; color: #D9B45A; }
.qk .tb.on, .qk .go .tb { border-color: #E3B94F; color: #FFF; text-shadow: 0 1px 1px #000;
  background: linear-gradient(180deg, #E8604A 0%, #BC2C1E 48%, #921A10 52%, #6E0F08 100%); box-shadow: 0 0 0 1px #000, inset 0 1px 0 rgba(255,215,195,.55); }
.qk .tabs .tb.on i { color: #FFE7A8; }
.qk .x { flex: none; width: 42px; height: 42px; border-radius: 50%; padding: 0; border: 2px solid #E3B94F; color: #FFF;
  font: 800 17px system-ui, sans-serif; text-shadow: 0 1px 1px #000;
  background: radial-gradient(circle at 50% 28%, #F27560 0%, #C42D1E 45%, #7A1009 100%);
  box-shadow: 0 0 0 1px #000, inset 0 1px 0 rgba(255,220,200,.55), 0 2px 5px rgba(0,0,0,.6); }
.qk .bd { flex: 1; overflow-y: auto; padding: 8px 10px 10px; overscroll-behavior: contain; }
.qk h4 { margin: 8px 2px 6px; color: #D9B45A; font: 700 11.5px system-ui, sans-serif; letter-spacing: .22em; text-transform: uppercase; }
.qk .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(128px, 1fr)); gap: 7px; }
.qk .t { position: relative; display: flex; align-items: center; justify-content: space-between; gap: 6px; min-height: 64px; padding: 6px 10px; text-align: left;
  border: 1px solid #3E321F; border-radius: 9px; background: linear-gradient(180deg, #1C1712, #120F0B); box-shadow: inset 0 1px 0 rgba(255,230,170,.08);
  color: #EDE3CC; font: 600 12.5px/1.2 system-ui, sans-serif; }
.qk .t.ic { flex-direction: column; justify-content: center; gap: 4px; text-align: center; padding: 8px 6px; }
.qk .t.ic i { font-style: normal; font-size: 24px; line-height: 1; color: #E3B94F; }
.qk .t.ic kbd { position: absolute; top: 4px; right: 4px; }
.qk .t:active { transform: scale(.97); border-color: #C9A042; background: linear-gradient(180deg, #3A2C14, #1C150B); }
.qk .t.here { border-color: #E3B94F; color: #FFE7A8; }
.qk .t kbd { flex: none; padding: 1px 6px; border-radius: 5px; border: 1px solid #5A4626; background: #0A0806; color: #C8B89A; font: 700 11px monospace; }
.qk .t .rm { flex: none; margin: -6px -10px -6px 0; padding: 0 12px; align-self: stretch; display: flex; align-items: center; color: #A89C84; font-size: 15px; }
.qk .t small { display: block; color: #A89C84; font-weight: 400; font-size: 11px; }
.qk .go { display: flex; gap: 6px; }
.qk .go input { flex: 1; min-width: 0; min-height: 48px; box-sizing: border-box; padding: 0 10px; border: 1px solid #8A6A2E; border-radius: 7px;
  background: #050403; color: #EDE3CC; font: 14px system-ui, sans-serif; user-select: text; -webkit-user-select: text; }
.qk .go button { min-width: 72px; min-height: 48px; }
.qk .ft { flex: none; display: flex; align-items: center; gap: 8px; min-height: 20px; padding: 6px 12px 8px; border-top: 1px solid rgba(201,160,66,.35);
  color: #CDBF9F; font-size: 11.5px; }
.qk .ft span { flex: 1; }
.qk .ft button, .qk .lk { border: 0; background: none; color: #D9B45A; font: 600 11.5px system-ui, sans-serif; text-decoration: underline; padding: 6px 2px; }
.qk .none { padding: 6px 2px; color: #A89C84; }
.qk-fab { position: fixed; z-index: 32; width: 40px; height: 40px; box-sizing: border-box; border-radius: 50%; border: 3px double #D4AE52; padding: 0;
  background: radial-gradient(circle at 50% 30%, #3A2E22 0%, #15110D 62%, #0A0806 100%); color: #F7C948; font: 400 18px/1 system-ui, sans-serif; touch-action: none;
  box-shadow: 0 0 0 1px #000, inset 0 1px 0 rgba(255,236,180,.25), 0 2px 8px rgba(0,0,0,.6); }`;
        document.head.appendChild(s);
    }
    function place() {
        if (!root || root.style.display === "none") return;
        const b = gameBox();
        const w = Math.min(b.w - 16, 600), h = Math.min(b.h - 16, Math.max(260, b.h * 0.9));
        root.style.width = w + "px";
        root.style.height = h + "px";
        root.style.left = Math.round(b.x + (b.w - w) / 2) + "px";
        root.style.top = Math.round(b.y + (b.h - h) / 2) + "px";
    }
    function render() {
        for (const b of root.querySelectorAll(".tb[data-tab]")) b.classList.toggle("on", b.dataset.tab === tab);
        const bd = root.querySelector(".bd");
        let html = "";
        const isActions = tab !== "Travel";
        if (isActions) {
            html += `<div class="grid">` + ACTIONS[tab].map(([n, label, icon, key]) =>
                `<button class="t ic" data-act="${esc(n)}"><i>${icon}${T}</i><span>${esc(label)}</span>${key ? `<kbd>${key}</kbd>` : ""}</button>`).join("") + `</div>`;
        } else {
            const log = syncLog();
            html += `<h4>Go to a map</h4><div class="go"><input type="text" list="qk-maps" placeholder="Map name, like /join" autocomplete="off" autocapitalize="off" spellcheck="false" maxlength="48">` +
                `<button class="tb" data-go="1">Go</button></div>`;
            html += `<h4>Places</h4><div class="grid">` + PLACES.map(([label, m]) =>
                `<button class="t ic${m === here ? " here" : ""}" data-map="${m}"><i>\u2302${T}</i><span>${esc(label)}</span></button>`).join("") + `</div>`;
            html += `<h4>Travel log</h4>` + (log.length ? `<div class="grid">` + log.map(m =>
                `<button class="t${m === here ? " here" : ""}" data-map="${esc(m)}"><span>${esc(m)}${m === here ? "<small>you are here</small>" : ""}</span><span class="rm" data-rm="${esc(m)}">×</span></button>`).join("") +
                `</div><button class="lk" data-clear="1">Clear the travel log</button>`
                : `<div class="none">Maps you visit show up here.</div>`);
        }
        bd.innerHTML = html;
        if (!isActions) loadMaps();
        root.querySelector(".ft span").textContent = note || (isActions ? "The game's own shortcut actions. Letters are the keyboard keys." : "Tap a map to join it. The game allows one trip every 5 seconds.");
        root.querySelector(".ft button").textContent = "Floating button: " + (store.get("quickFab", false) ? "On" : "Off");
    }
    function travel(map) {
        let m = String(map || "").trim().toLowerCase().replace(/^\/?join\s+/, "");
        if (mapsByName && mapsByName.has(mapKey(m))) m = mapsByName.get(mapKey(m));
        if (!MAP_RE.test(m)) { note = "That is not a map name."; render(); return; }
        const r = call("Travel", m);
        if (r === "ok") { note = ""; close(); return; }
        note = r === "bad" ? "That is not a map name." : "Travel works once you are in the game.";
        render();
    }
    function open(which) {
        css();
        if (which === "travel") which = "Travel";
        if (which && (which === "Travel" || ACTIONS[which])) tab = which;
        if (!root) {
            root = document.createElement("div");
            root.className = "qk";
            root.innerHTML = `<div class="hd"><div class="tabs">` + TABS.map(([n, icon]) =>
                `<button class="tb" data-tab="${n}"><i>${icon}${T}</i>${n}</button>`).join("") + `</div>` +
                `<button class="x" title="Close">✕</button></div><div class="bd"></div>` +
                `<div class="ft"><span></span><button></button></div>`;
            root.querySelector(".x").addEventListener("click", close);
            root.querySelector(".ft button").addEventListener("click", () => { store.set("quickFab", !store.get("quickFab", false)); fab(); render(); });
            root.addEventListener("keydown", e => { if (e.key === "Enter" && e.target.tagName === "INPUT") travel(e.target.value); });
            root.addEventListener("click", e => {
                const t = e.target;
                const tb = t.closest("[data-tab]");
                if (tb) { tab = tb.dataset.tab; store.set("quickTab", tab); note = ""; render(); return; }
                if (t.dataset.rm) { dropped.add(t.dataset.rm); store.set("travelLog", getLog().filter(m => m !== t.dataset.rm)); render(); return; }
                if (t.dataset.clear) { for (const m of syncLog()) dropped.add(m); store.set("travelLog", []); render(); return; }
                if (t.closest("[data-go]")) { travel(root.querySelector(".go input").value); return; }
                const a = t.closest("[data-act]");
                if (a && a.dataset.act === "@loadouts") {
                    close();
                    if (window.__mvsLoadouts) window.__mvsLoadouts.open();
                    return;
                }
                if (a) {
                    if (call("Quick", a.dataset.act) === true) { note = ""; close(); }
                    else { note = "Actions work once you are in the game."; render(); }
                    return;
                }
                const m = t.closest("[data-map]");
                if (m) travel(m.dataset.map);
            });
            document.body.appendChild(root);
            window.addEventListener("resize", () => { place(); placeFab(); });
        }
        note = "";
        root.style.display = "";
        render();
        place();
    }
    function close() { if (root) root.style.display = "none"; }
    let fabEl = null, fabDragged = false;
    function placeFab(x, y) {
        if (!fabEl || fabEl.style.display === "none") return;
        const b = gameBox(), pos = store.get("quickFabPos", null);
        const fx = x != null ? x : pos ? b.x + pos.x * b.w : b.x + b.w - 46;
        const fy = y != null ? y : pos ? b.y + pos.y * b.h : b.y + b.h * 0.3;
        fabEl.style.left = Math.round(Math.min(Math.max(b.x, fx), b.x + b.w - 38)) + "px";
        fabEl.style.top = Math.round(Math.min(Math.max(b.y, fy), b.y + b.h - 38)) + "px";
    }
    function fab() {
        const on = store.get("quickFab", false);
        if (!on) { if (fabEl) fabEl.style.display = "none"; return; }
        css();
        if (!fabEl) {
            fabEl = document.createElement("button");
            fabEl.className = "qk-fab";
            fabEl.textContent = "⚡";
            fabEl.title = "Quick actions and travel";
            let start = null;
            fabEl.addEventListener("pointerdown", e => {
                start = { x: e.clientX, y: e.clientY, l: fabEl.offsetLeft, t: fabEl.offsetTop, moved: false };
                try { fabEl.setPointerCapture(e.pointerId); } catch (err) { }
            });
            fabEl.addEventListener("pointermove", e => {
                if (!start) return;
                const dx = e.clientX - start.x, dy = e.clientY - start.y;
                if (!start.moved && Math.abs(dx) + Math.abs(dy) < 8) return;
                start.moved = true;
                placeFab(start.l + dx, start.t + dy);
            });
            fabEl.addEventListener("pointerup", () => {
                if (!start) return;
                fabDragged = start.moved;
                if (start.moved) {
                    const b = gameBox();
                    store.set("quickFabPos", { x: (fabEl.offsetLeft - b.x) / b.w, y: (fabEl.offsetTop - b.y) / b.h });
                }
                start = null;
            });
            fabEl.addEventListener("click", e => {
                e.preventDefault();
                e.stopPropagation();
                if (fabDragged) { fabDragged = false; return; }
                if (root && root.style.display !== "none") close(); else open();
            });
            fabEl.addEventListener("pointercancel", () => { start = null; });
            document.body.appendChild(fabEl);
        }
        fabEl.style.display = "";
        placeFab();
    }
    window.addEventListener("mvaloaded", () => placeFab());
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", fab); else fab();
    window.__quick = { open, close, back: () => { const up = !!root && root.style.display !== "none"; close(); return up; }, toggle: () => (root && root.style.display !== "none" ? close() : open()) };
})();
